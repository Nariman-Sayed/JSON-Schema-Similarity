import hashlib
import json
import os
import re
import sys
import time
from typing import Dict, List, Set, Tuple

# ---------------------------------------------------------------------------
# 1. Feature Extractors / Tokenizers (Raw Text & Syntactic JSON Tokens)
# ---------------------------------------------------------------------------

def tokenize_schema_syntactic(schema: dict) -> Set[str]:
    """
    Extracts high-level syntactic and structural tokens from a JSON schema object:
    - Types, property names, constraint presence, and $ref edges.
    """
    tokens = set()

    def walk(node, path=""):
        if not isinstance(node, dict):
            return

        if "type" in node:
            t = node["type"]
            if isinstance(t, list):
                for item in t:
                    tokens.add(f"type:{item}")
            else:
                tokens.add(f"type:{t}")

        if "properties" in node and isinstance(node["properties"], dict):
            for prop_name, prop_val in node["properties"].items():
                # Extract normalized tokens (splitting snake_case and camelCase)
                words = re.sub(r"([A-Z])", r" \1", prop_name).replace("_", " ").split()
                for w in words:
                    tokens.add(f"prop_token:{w.lower()}")
                tokens.add(f"prop_name:{prop_name}")
                walk(prop_val, f"{path}.{prop_name}")

        if "required" in node and isinstance(node["required"], list):
            for r in node["required"]:
                tokens.add(f"required:{r}")

        for constraint in ["minimum", "maximum", "minLength", "maxLength", "pattern", "format", "enum"]:
            if constraint in node:
                tokens.add(f"has_constraint:{constraint}")

        if "$ref" in node:
            tokens.add(f"ref:{node['$ref']}")

        if "items" in node:
            tokens.add("container:array")
            walk(node["items"], f"{path}[]")

    walk(schema)
    return tokens if tokens else {"empty_schema"}


# ---------------------------------------------------------------------------
# 2. Algorithm 1: Exact Baseline (SHA-256)
# ---------------------------------------------------------------------------

class Sha256Fingerprinter:
    name = "SHA-256 (Baseline)"

    @staticmethod
    def generate(tokens: Set[str]) -> str:
        canonical_str = json.dumps(sorted(list(tokens)))
        return hashlib.sha256(canonical_str.encode("utf-8")).hexdigest()

    @staticmethod
    def compare(fp1: str, fp2: str) -> float:
        return 1.0 if fp1 == fp2 else 0.0

    @staticmethod
    def size_in_bytes(fp: str) -> int:
        return len(fp.encode("utf-8"))  # 64 hex characters = 64 bytes (or 32 bytes raw)


# ---------------------------------------------------------------------------
# 3. Algorithm 2: MinHash (Jaccard Estimation)
# ---------------------------------------------------------------------------

class MinHashFingerprinter:
    def __init__(self, num_perm: int = 128):
        self.num_perm = num_perm
        self.name = f"MinHash (K={num_perm})"
        self.prime = 2147483647  # 2^31 - 1
        # Deterministic linear permutation parameters: h_i(x) = (a_i * x + b_i) % prime
        self.a = [(i * 10007 + 3) % self.prime for i in range(1, num_perm + 1)]
        self.b = [(i * 20011 + 7) % self.prime for i in range(1, num_perm + 1)]

    def _hash_token(self, token: str) -> int:
        return int(hashlib.md5(token.encode("utf-8")).hexdigest()[:8], 16)

    def generate(self, tokens: Set[str]) -> List[int]:
        token_hashes = [self._hash_token(t) for t in tokens]
        fingerprint = []
        for i in range(self.num_perm):
            min_val = min(((self.a[i] * x + self.b[i]) % self.prime) for x in token_hashes)
            fingerprint.append(min_val)
        return fingerprint

    def compare(self, fp1: List[int], fp2: List[int]) -> float:
        matches = sum(1 for a, b in zip(fp1, fp2) if a == b)
        return matches / float(self.num_perm)

    def size_in_bytes(self, fp: List[int]) -> int:
        return len(fp) * 4  # 4 bytes per 32-bit integer


# ---------------------------------------------------------------------------
# 4. Algorithm 3: SimHash (Cosine / Hamming Estimation)
# ---------------------------------------------------------------------------

class SimHashFingerprinter:
    def __init__(self, bit_length: int = 64):
        self.bit_length = bit_length
        self.name = f"SimHash ({bit_length}-bit)"

    def _hash_feature(self, token: str) -> int:
        h = hashlib.md5(token.encode("utf-8")).hexdigest()
        if self.bit_length == 64:
            return int(h[:16], 16)
        return int(h[:32], 16)

    def generate(self, tokens: Set[str]) -> int:
        v = [0] * self.bit_length
        for token in tokens:
            h = self._hash_feature(token)
            for i in range(self.bit_length):
                bit = (h >> i) & 1
                v[i] += 1 if bit == 1 else -1

        fingerprint = 0
        for i in range(self.bit_length):
            if v[i] > 0:
                fingerprint |= (1 << i)
        return fingerprint

    def compare(self, fp1: int, fp2: int) -> float:
        xor_res = fp1 ^ fp2
        hamming_dist = bin(xor_res).count("1")
        return 1.0 - (hamming_dist / float(self.bit_length))

    def size_in_bytes(self, fp: int) -> int:
        return self.bit_length // 8


# ---------------------------------------------------------------------------
# 5. Candidate Grouping: MinHash LSH Banding
# ---------------------------------------------------------------------------

class MinHashLSH:
    def __init__(self, b: int = 16, r: int = 8):
        """
        b: Number of bands (e.g., 16)
        r: Number of rows per band (e.g., 8)
        Total permutations K = b * r = 128
        """
        self.b = b
        self.r = r
        self.num_perm = b * r
        self.buckets: Dict[int, Dict[str, List[str]]] = {i: {} for i in range(b)}

    def insert(self, schema_id: str, minhash_signature: List[int]):
        for band_idx in range(self.b):
            start = band_idx * self.r
            end = start + self.r
            band_tuple = tuple(minhash_signature[start:end])
            bucket_key = hashlib.md5(str(band_tuple).encode("utf-8")).hexdigest()

            if bucket_key not in self.buckets[band_idx]:
                self.buckets[band_idx][bucket_key] = []
            self.buckets[band_idx][bucket_key].append(schema_id)

    def get_candidate_pairs(self) -> Set[Tuple[str, str]]:
        candidates = set()
        for band_idx in range(self.b):
            for bucket_key, schema_ids in self.buckets[band_idx].items():
                if len(schema_ids) > 1:
                    for i in range(len(schema_ids)):
                        for j in range(i + 1, len(schema_ids)):
                            pair = tuple(sorted([schema_ids[i], schema_ids[j]]))
                            candidates.add(pair)
        return candidates


# ---------------------------------------------------------------------------
# 6. Main Execution & Empirical Benchmarking
# ---------------------------------------------------------------------------

def run_benchmarks():
    dataset_dir = "docs/research/dataset/schemas"
    labelled_pairs_path = "docs/research/dataset/labelled-pairs.json"

    # Fallback paths if script is run directly from repo root
    if not os.path.exists(labelled_pairs_path):
        labelled_pairs_path = os.path.join("JSON-Schema-Similarity", labelled_pairs_path)
        dataset_dir = os.path.join("JSON-Schema-Similarity", dataset_dir)

    if not os.path.exists(labelled_pairs_path):
        print(f"Error: Could not locate {labelled_pairs_path}. Please run from repo root.")
        return

    with open(labelled_pairs_path, "r", encoding="utf-8") as f:
        raw_data = json.load(f)

    # Handle dictionary wrapper vs direct list
    if isinstance(raw_data, dict):
        pairs = raw_data.get("pairs") or raw_data.get("test_cases") or list(raw_data.values())[0]
    else:
        pairs = raw_data

    if not isinstance(pairs, list):
        print(f"Error: Expected a list of pairs in {labelled_pairs_path}, got {type(pairs)}")
        return

    algorithms = [
        Sha256Fingerprinter(),
        MinHashFingerprinter(num_perm=64),
        MinHashFingerprinter(num_perm=128),
        SimHashFingerprinter(bit_length=64),
        SimHashFingerprinter(bit_length=128),
    ]

    print("\n" + "=" * 95)
    print("PHASE 2 EMPIRICAL BENCHMARKS: FINGERPRINT SIZE & EXECUTION LATENCY")
    print("=" * 95)

    sample_file = os.path.join(dataset_dir, "person-a.json")
    if not os.path.exists(sample_file):
        available_files = [f for f in os.listdir(dataset_dir) if f.endswith(".json")]
        if not available_files:
            print(f"Error: No schema files found in {dataset_dir}")
            return
        sample_file = os.path.join(dataset_dir, available_files[0])

    with open(sample_file, "r", encoding="utf-8") as f:
        sample_schema = json.load(f)
    tokens = tokenize_schema_syntactic(sample_schema)

    print(f"Sample Schema: {os.path.basename(sample_file)} ({len(tokens)} extracted features)")
    print("-" * 95)
    print(f"{'Algorithm':<28} | {'FP Size (Bytes)':<18} | {'Gen Time (avg us)':<20} | {'Pair Comp Time (ns)':<20}")
    print("-" * 95)

    for algo in algorithms:
        runs = 1000
        start = time.perf_counter()
        for _ in range(runs):
            fp = algo.generate(tokens)
        gen_time_us = ((time.perf_counter() - start) / runs) * 1_000_000

        comp_runs = 10000
        fp2 = algo.generate(tokens)
        start = time.perf_counter()
        for _ in range(comp_runs):
            _ = algo.compare(fp, fp2)
        comp_time_ns = ((time.perf_counter() - start) / comp_runs) * 1_000_000_000

        size_b = algo.size_in_bytes(fp)
        print(f"{algo.name:<28} | {size_b:<18} | {gen_time_us:>14.2f} us   | {comp_time_ns:>14.2f} ns")

    print("\n" + "=" * 95)
    print("EVALUATION ON LABELLED DATASET PAIRS (SIMILARITY SCORES)")
    print("=" * 95)

    header = f"{'Pair ID':<25} | {'Expected':<12} | {'SHA-256':<8} | {'MH-64':<8} | {'MH-128':<8} | {'SH-64':<8} | {'SH-128':<8}"
    print(header)
    print("-" * len(header))

    for p in pairs:
        if not isinstance(p, dict):
            continue

        schema_a_name = p.get("schema_a") or p.get("schemaA") or p.get("source")
        schema_b_name = p.get("schema_b") or p.get("schemaB") or p.get("target")

        if not schema_a_name or not schema_b_name:
            continue

        file_a = os.path.join(dataset_dir, schema_a_name)
        file_b = os.path.join(dataset_dir, schema_b_name)

        if not os.path.exists(file_a) and os.path.exists(file_a + ".json"):
            file_a += ".json"
        if not os.path.exists(file_b) and os.path.exists(file_b + ".json"):
            file_b += ".json"

        if not os.path.exists(file_a) or not os.path.exists(file_b):
            continue

        with open(file_a, "r", encoding="utf-8") as f:
            t_a = tokenize_schema_syntactic(json.load(f))
        with open(file_b, "r", encoding="utf-8") as f:
            t_b = tokenize_schema_syntactic(json.load(f))

        scores = []
        for algo in algorithms:
            fp_a = algo.generate(t_a)
            fp_b = algo.generate(t_b)
            score = algo.compare(fp_a, fp_b)
            scores.append(f"{score:.2f}")

        expected = str(p.get("expected_relationship") or p.get("expected") or "N/A")[:12]
        pair_id = str(p.get("id") or f"{schema_a_name} vs {schema_b_name}")[:25]
        print(f"{pair_id:<25} | {expected:<12} | {scores[0]:<8} | {scores[1]:<8} | {scores[2]:<8} | {scores[3]:<8} | {scores[4]:<8}")

    # -----------------------------------------------------------------------
    # Run LSH Candidate Grouping Experiment
    # -----------------------------------------------------------------------
    print("\n" + "=" * 95)
    print("MINHASH LSH CANDIDATE GROUPING BENCHMARK (b=16 bands, r=8 rows)")
    print("=" * 95)

    all_schema_files = [f for f in sorted(os.listdir(dataset_dir)) if f.endswith(".json")]
    minhash128 = MinHashFingerprinter(num_perm=128)
    lsh = MinHashLSH(b=16, r=8)

    schema_fps = {}
    valid_schemas = []

    for filename in all_schema_files:
        path = os.path.join(dataset_dir, filename)
        # Skip empty files (such as ested-profile-b.json)
        if os.path.getsize(path) == 0:
            continue
        try:
            with open(path, "r", encoding="utf-8") as f:
                content = json.load(f)
            t = tokenize_schema_syntactic(content)
            fp = minhash128.generate(t)
            schema_fps[filename] = fp
            lsh.insert(filename, fp)
            valid_schemas.append(filename)
        except json.JSONDecodeError:
            print(f"Skipping corrupt/empty JSON file: {filename}")
            continue

    n = len(valid_schemas)
    total_possible_pairs = (n * (n - 1)) // 2
    candidate_pairs = lsh.get_candidate_pairs()
    comparisons_avoided = total_possible_pairs - len(candidate_pairs)
    reduction_pct = (comparisons_avoided / total_possible_pairs) * 100 if total_possible_pairs > 0 else 0

    print(f"Total Valid Schemas Indexed:       {n}")
    print(f"Total Possible Pairs (N*(N-1)/2):     {total_possible_pairs}")
    print(f"Candidate Pairs Grouped by LSH:       {len(candidate_pairs)}")
    print(f"Comparisons Avoided:                 {comparisons_avoided} ({reduction_pct:.1f}% reduction)")
    print("-" * 95)
    print("Candidate Pairs Retained for Detailed Comparison:")
    for a, b in sorted(list(candidate_pairs)):
        sim = minhash128.compare(schema_fps[a], schema_fps[b])
        print(f"  • {a:<32} <--> {b:<32} (MinHash Sim: {sim:.2f})")


if __name__ == "__main__":
    run_benchmarks()