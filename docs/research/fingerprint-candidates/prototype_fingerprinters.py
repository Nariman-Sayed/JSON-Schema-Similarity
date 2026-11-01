import hashlib
import json
import os
import re
import sys
import time
from typing import Dict, List, Set, Tuple

# ---------------------------------------------------------------------------
# 1. Feature Extractors / Tokenizers (Syntactic & Graph-Based)
# ---------------------------------------------------------------------------

def tokenize_schema_syntactic(schema: dict) -> Set[str]:
    """
    Extracts high-level syntactic and structural tokens from a raw JSON schema object:
    - Types, property tokens, constraint presence, and $ref edges.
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


def tokenize_mohamed_graph(graph_json_path: str) -> Set[str]:
    """
    Extracts structural feature tokens from Mohamed's extracted graph JSON files:
    docs/research/schema-graph-experiments/outputs/graphs/*.json
    """
    with open(graph_json_path, "r", encoding="utf-8") as f:
        graph = json.load(f)

    tokens = set()
    # 1. Node-level structural tokens
    for node in graph.get("nodes", []):
        node_type = node.get("type", "unknown")
        tokens.add(f"node_type:{node_type}")
        
        props = node.get("properties", [])
        if isinstance(props, list):
            for p in props:
                tokens.add(f"graph_prop:{p}")
                
        constraints = node.get("constraints", {})
        if isinstance(constraints, dict):
            for c_key in constraints.keys():
                tokens.add(f"graph_constraint:{c_key}")

    # 2. Edge-level topological tokens
    for edge in graph.get("edges", []):
        rel = edge.get("relationship", "edge")
        tokens.add(f"edge_rel:{rel}")

    return tokens if tokens else {"empty_graph"}


def extract_node_level_tokens(schema: dict) -> Dict[str, Set[str]]:
    """
    Extracts individual token sets per subschema/definition node (Node-Level Fingerprinting).
    Enables partial matching and localized sub-tree diffing.
    """
    node_tokens = {}
    
    # Root node tokens (excluding definitions)
    root_shallow = {k: v for k, v in schema.items() if k not in ["$defs", "definitions"]}
    node_tokens["# (root)"] = tokenize_schema_syntactic(root_shallow)
    
    # Defs / subschema nodes
    defs = schema.get("$defs") or schema.get("definitions") or {}
    if isinstance(defs, dict):
        for def_name, def_body in defs.items():
            if isinstance(def_body, dict):
                node_tokens[f"#/$defs/{def_name}"] = tokenize_schema_syntactic(def_body)
                
    return node_tokens


# ---------------------------------------------------------------------------
# 2. Fingerprinting Algorithms (SHA-256, MinHash, SimHash)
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
        return len(fp.encode("utf-8"))


class MinHashFingerprinter:
    def __init__(self, num_perm: int = 128):
        self.num_perm = num_perm
        self.name = f"MinHash (K={num_perm})"
        self.prime = 2147483647  # 2^31 - 1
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
        return len(fp) * 4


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
# 3. Candidate Grouping via MinHash LSH Banding
# ---------------------------------------------------------------------------

class MinHashLSH:
    def __init__(self, b: int = 16, r: int = 8):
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
# 4. Main Execution & Benchmarking
# ---------------------------------------------------------------------------

def run_benchmarks():
    base_dir = os.getcwd()
    dataset_dir = os.path.join(base_dir, "docs/research/dataset/schemas")
    labelled_pairs_path = os.path.join(base_dir, "docs/research/dataset/labelled-pairs.json")
    mohamed_graphs_dir = os.path.join(base_dir, "docs/research/schema-graph-experiments/outputs/graphs")

    if not os.path.exists(labelled_pairs_path):
        dataset_dir = os.path.join(base_dir, "JSON-Schema-Similarity/docs/research/dataset/schemas")
        labelled_pairs_path = os.path.join(base_dir, "JSON-Schema-Similarity/docs/research/dataset/labelled-pairs.json")
        mohamed_graphs_dir = os.path.join(base_dir, "JSON-Schema-Similarity/docs/research/schema-graph-experiments/outputs/graphs")

    with open(labelled_pairs_path, "r", encoding="utf-8") as f:
        raw_data = json.load(f)

    pairs = raw_data.get("pairs") if isinstance(raw_data, dict) else raw_data

    algorithms = [
        Sha256Fingerprinter(),
        MinHashFingerprinter(num_perm=64),
        MinHashFingerprinter(num_perm=128),
        SimHashFingerprinter(bit_length=64),
        SimHashFingerprinter(bit_length=128),
    ]

    print("\n" + "=" * 95)
    print("PHASE 2 EMPIRICAL BENCHMARKS: FINGERPRINT SIZE & LATENCY")
    print("=" * 95)

    sample_file = os.path.join(dataset_dir, "person-a.json")
    with open(sample_file, "r", encoding="utf-8") as f:
        sample_tokens = tokenize_schema_syntactic(json.load(f))

    print(f"Sample Schema: person-a.json ({len(sample_tokens)} features)")
    print("-" * 95)
    print(f"{'Algorithm':<28} | {'FP Size (Bytes)':<18} | {'Gen Time (avg us)':<20} | {'Pair Comp Time (ns)':<20}")
    print("-" * 95)

    for algo in algorithms:
        runs = 1000
        start = time.perf_counter()
        for _ in range(runs):
            fp = algo.generate(sample_tokens)
        gen_time_us = ((time.perf_counter() - start) / runs) * 1_000_000

        comp_runs = 10000
        fp2 = algo.generate(sample_tokens)
        start = time.perf_counter()
        for _ in range(comp_runs):
            _ = algo.compare(fp, fp2)
        comp_time_ns = ((time.perf_counter() - start) / comp_runs) * 1_000_000_000

        print(f"{algo.name:<28} | {algo.size_in_bytes(fp):<18} | {gen_time_us:>14.2f} us   | {comp_time_ns:>14.2f} ns")

    # -----------------------------------------------------------------------
    # Labelled Pairs Evaluation
    # -----------------------------------------------------------------------
    print("\n" + "=" * 95)
    print("EVALUATION ON LABELLED DATASET PAIRS (SIMILARITY SCORES)")
    print("=" * 95)
    header = f"{'Pair ID':<25} | {'Expected':<12} | {'SHA-256':<8} | {'MH-64':<8} | {'MH-128':<8} | {'SH-64':<8} | {'SH-128':<8}"
    print(header)
    print("-" * len(header))

    for p in pairs:
        if not isinstance(p, dict):
            continue
        file_a = os.path.join(dataset_dir, p.get("schema_a") or "")
        file_b = os.path.join(dataset_dir, p.get("schema_b") or "")

        if not os.path.exists(file_a) or not os.path.exists(file_b):
            continue

        with open(file_a, "r", encoding="utf-8") as f:
            t_a = tokenize_schema_syntactic(json.load(f))
        with open(file_b, "r", encoding="utf-8") as f:
            t_b = tokenize_schema_syntactic(json.load(f))

        scores = [f"{algo.compare(algo.generate(t_a), algo.generate(t_b)):.2f}" for algo in algorithms]
        print(f"{p.get('id')[:25]:<25} | {p.get('expected_relationship')[:12]:<12} | {scores[0]:<8} | {scores[1]:<8} | {scores[2]:<8} | {scores[3]:<8} | {scores[4]:<8}")

    # -----------------------------------------------------------------------
    # Node-Level / Subschema Fingerprinting Experiment
    # -----------------------------------------------------------------------
    print("\n" + "=" * 95)
    print("NODE-LEVEL (SUBSCHEMA) FINGERPRINTING DEMONSTRATION")
    print("=" * 95)
    nested_file = os.path.join(dataset_dir, "nested-profile-a.json")
    if os.path.exists(nested_file):
        with open(nested_file, "r", encoding="utf-8") as f:
            node_map = extract_node_level_tokens(json.load(f))
        simhash = SimHashFingerprinter(64)
        for node_id, tokens in node_map.items():
            node_fp = simhash.generate(tokens)
            print(f"  Node [{node_id:<20}] -> SimHash-64: {hex(node_fp)} ({len(tokens)} tokens)")

    # -----------------------------------------------------------------------
    # Ingestion of Mohamed's Extracted Graphs
    # -----------------------------------------------------------------------
    print("\n" + "=" * 95)
    print("INGESTION OF MOHAMED'S EXTRACTED GRAPH FILES (docs/research/schema-graph-experiments)")
    print("=" * 95)
    if os.path.exists(mohamed_graphs_dir):
        graph_files = [f for f in sorted(os.listdir(mohamed_graphs_dir)) if f.endswith(".json")]
        mh = MinHashFingerprinter(128)
        sh = SimHashFingerprinter(64)
        
        # Test original vs renamed vs reordered graphs
        g_orig = os.path.join(mohamed_graphs_dir, "schema_a_original_graph.json")
        g_reorder = os.path.join(mohamed_graphs_dir, "schema_c_reordered_graph.json")
        g_renamed = os.path.join(mohamed_graphs_dir, "schema_b_renamed_graph.json")
        
        if os.path.exists(g_orig) and os.path.exists(g_reorder):
            t_orig = tokenize_mohamed_graph(g_orig)
            t_reorder = tokenize_mohamed_graph(g_reorder)
            t_renamed = tokenize_mohamed_graph(g_renamed) if os.path.exists(g_renamed) else set()
            
            sim_reorder = mh.compare(mh.generate(t_orig), mh.generate(t_reorder))
            sim_renamed = mh.compare(mh.generate(t_orig), mh.generate(t_renamed)) if t_renamed else 0.0
            
            print(f"Graph Features Count: schema_a ({len(t_orig)} tokens)")
            print(f"Graph Similarity (Original vs Reordered): MinHash = {sim_reorder:.2f} (Expected 1.00)")
            print(f"Graph Similarity (Original vs Renamed):   MinHash = {sim_renamed:.2f}")

    # -----------------------------------------------------------------------
    # LSH Candidate Grouping
    # -----------------------------------------------------------------------
    print("\n" + "=" * 95)
    print("MINHASH LSH CANDIDATE GROUPING BENCHMARK (b=16 bands, r=8 rows)")
    print("=" * 95)
    all_files = [f for f in sorted(os.listdir(dataset_dir)) if f.endswith(".json")]
    minhash128 = MinHashFingerprinter(128)
    lsh = MinHashLSH(b=16, r=8)
    schema_fps, valid_schemas = {}, []

    for fn in all_files:
        path = os.path.join(dataset_dir, fn)
        if os.path.getsize(path) == 0:
            continue
        try:
            with open(path, "r", encoding="utf-8") as f:
                t = tokenize_schema_syntactic(json.load(f))
            fp = minhash128.generate(t)
            schema_fps[fn] = fp
            lsh.insert(fn, fp)
            valid_schemas.append(fn)
        except json.JSONDecodeError:
            continue

    n = len(valid_schemas)
    total_pairs = (n * (n - 1)) // 2
    candidates = lsh.get_candidate_pairs()
    avoided = total_pairs - len(candidates)
    reduction = (avoided / total_pairs) * 100 if total_pairs > 0 else 0

    print(f"Total Valid Schemas Indexed:       {n}")
    print(f"Total Possible Pairs (N*(N-1)/2):     {total_pairs}")
    print(f"Candidate Pairs Grouped by LSH:       {len(candidates)}")
    print(f"Comparisons Avoided:                 {avoided} ({reduction:.1f}% reduction)")
    print("-" * 95)
    print("Candidate Pairs Retained for Detailed Comparison:")
    for a, b in sorted(list(candidates)):
        print(f"  • {a:<32} <--> {b:<32} (MinHash: {minhash128.compare(schema_fps[a], schema_fps[b]):.2f})")


if __name__ == "__main__":
    run_benchmarks()