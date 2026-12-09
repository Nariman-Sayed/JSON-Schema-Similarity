# Compact JSON Schema Fingerprint Specification (`compact-bbit-minhash-v1`)

- **Algorithm ID / Name:** `compact-bbit-minhash-v1` (recommended C# registry name: `"compact"` or `"bbit-minhash"`)
- **Reference Implementation (Python):** [`phase3_benchmark.py`](./phase3_benchmark.py)
- **Golden Test Vectors:** [`golden_fingerprints.json`](./golden_fingerprints.json) (23 schemas + 15 pairwise scores, verified bit-for-bit against .NET 10 BCL with 0 mismatches)
- **Target C# Integration:** `src/JsonSchemaSimilarity.Core` (`IFingerprinter`, `ISimilarityComparer`, `CompactFingerprintContractTests`, `ExactnessContractTests`)

---

## 1. Constants & Fingerprint Layout

| Parameter | Value | Meaning |
| :--- | :--- | :--- |
| `SEED` | `42` | Fixed deterministic seed for all slot hashes |
| `EXACT_BYTES` | `8` (64 bits) | First 8 bytes of SHA-256 over canonical JSON UTF-8 bytes |
| `EXACT_CHARS` | `11` | Unpadded Base64URL encoding of 8 bytes ($\lceil 64/6 \rceil = 11$) |
| `b` | `4` bits | Bits retained per MinHash permutation slot (`mask = 0x0F`) |
| `K` | `132` | Number of MinHash permutation slots ($132 \times 4 = 528$ bits $= 66$ bytes) |
| `SIG_CHARS` | `88` | Unpadded Base64URL encoding of 66 bytes ($66 \times 8 / 6 = 88$ exact) |
| **Total Length** | **`100` chars** | `<11-char exact prefix>:<88-char signature>` ($11 + 1 + 88 = 100$) |

Every generated fingerprint is **always exactly 100 ASCII characters** (strictly $\le 100$ for `CompactFingerprintContractTests`), using only `[A-Za-z0-9_-]` and `:`.

---

## 2. Canonical JSON Bytes (Exact-Equality Input)

Before computing the 11-char exact-equality prefix, parse the input schema JSON and serialize it deterministically into UTF-8 bytes (`canonical_json_bytes`):

1. **Whitespace:** Zero whitespace between tokens (only `:` and `,`).
2. **Object key ordering:** Sort keys lexicographically by ordinal UTF-16 / Unicode code point order (`sorted()` in Python, `StringComparer.Ordinal` in C#).
3. **String escaping (Raw UTF-8, NOT `\uXXXX` ASCII-escaping):**
   - Wrap in `"..."`.
   - Escape **only** `"` (`\"`), `\` (`\\`), `\b` (`\b`), `\f` (`\f`), `\n` (`\n`), `\r` (`\r`), `\t` (`\t`), and control characters `< 0x20` as lowercase `\u00xx`.
   - Emit all other valid UTF-8 characters (including non-ASCII letters such as `prénom`, `имя`, `名前`, and `<`, `>`, `&`, `'`, `/`) literally as UTF-8 bytes.
4. **Booleans & null:** Lowercase `true`, `false`, `null`.
5. **Numbers:**
   - If finite and integer-valued with $|v| < 2^{53}$ (`9_007_199_254_740_992`), format as an integer with no decimal point (e.g., `0`, `18`, `-5`; `-0.0` becomes `"0"`).
   - Otherwise format using shortest IEEE 754 round-trip invariant decimal notation (`repr(v)` in Python 3.14 / `v.ToString("G", CultureInfo.InvariantCulture)` in .NET 10).
6. **Exact-equality prefix:**
   - Compute `digest = SHA256(canonical_json_bytes)`.
   - Take `digest[0..8]` (first 8 bytes) and encode with **unpadded Base64URL** (`+` → `-`, `/` → `_`, strip trailing `=`).

> **Why this satisfies Juan's Rule 2:** Key-reordered schemas (e.g. `CASE-02`) share identical canonical bytes and therefore score `100%`, whereas any difference in values, constraints, `$ref`, or metadata (`title`, `description`, `$schema`) produces a different 64-bit exact prefix and is prevented from ever scoring `100%`.

---

## 3. Structural Tokenizer (`extract_tokens`)

Walk the parsed JSON tree starting at `path = "$"` to produce a deduplicated `set<string>` (`HashSet<string>` with `StringComparer.Ordinal` in C#):

1. **Skip metadata keys** when iterating JSON objects:
   `"$schema"`, `"$id"`, `"id"`, `"title"`, `"description"`, `"$comment"`, `"examples"`, `"default"`.
   *(They still affect the exact-equality prefix above, so metadata-only edits score `99.9%`, not `100%`.)*
2. **Scalar helper `canon_scalar(v)`:**
   - `null` → `"null"`
   - `bool` → `"true"` / `"false"`
   - `number` → canonical number string from Section 2.5
   - `string` → raw unquoted string text
   - `object`/`array` (inside `enum`) → `canonical_json_str(v)` from Section 2
3. **Object key rules** (`key_path = f"{path}.{k}"`):
   - `k == "required"` and `v` is an array:
     For each `item` in `v`: add `f"{path}.required:{canon_scalar(item)}"`.
   - `k in {"properties", "definitions", "$defs"}` and `v` is an object:
     For each `(prop_name, prop_val)` in `v`:
       add `f"{key_path}:{prop_name}"` and recurse at `f"{key_path}.{prop_name}"`.
   - `k in {"allOf", "anyOf", "oneOf"}` and `v` is an array:
     add `f"{key_path}:count={len(v)}"`; for each `(idx, sub)` recurse at `f"{key_path}[{idx}]"`.
   - `k == "enum"` and `v` is an array:
     add `f"{key_path}:present"`; for each `item` add `f"{key_path}={canon_scalar(item)}"`.
   - `k in NUMERIC_CONSTRAINT_KEYS` (`minimum`, `maximum`, `exclusiveMinimum`, `exclusiveMaximum`, `minLength`, `maxLength`, `minItems`, `maxItems`, `minProperties`, `maxProperties`, `multipleOf`, `divisibleBy`) and `v` is a JSON number:
     Emit graded + exact tokens:
     - `f"{key_path}:present"`
     - `f"{key_path}:sign={'neg' if v < 0 else 'nonneg'}"`
     - `f"{key_path}:scale={scale}"` where `scale = "small"` if `|v| < 100`, `"medium"` if `|v| < 10000`, else `"large"`
     - `f"{key_path}={canon_scalar(v)}"`
   - Any other object or array `v`:
     add `f"{key_path}:present"` and recurse at `key_path`.
   - Any other scalar `v`:
     add `f"{key_path}:present"` and `f"{key_path}={canon_scalar(v)}"`.
4. **Array traversal rule** (when `obj` itself is an array):
   For each `(idx, item)` in `obj`: if object/array recurse at `f"{path}[{idx}]"`, else add `f"{path}[]={canon_scalar(item)}"`.
5. **Empty-token fallback:**
   After walking from `"$"`, if the resulting set is empty (e.g., `{}` or metadata-only schema), insert `"__empty__"`.

---

## 4. `b`-Bit MinHash Signature & Bit Packing

Use **SHA-256** (natively available in both Python `hashlib.sha256` and .NET 10 `System.Security.Cryptography.SHA256.HashData` without external packages):

1. **64-bit salted token hash `hash64(token, salt)`:**
   - Input bytes: UTF-8 encoding of ASCII/UTF-8 string `f"42:{salt}:{token}"`.
   - Digest: `d = SHA256(input_bytes)`.
   - Output: `uint64` read as **little-endian** from `d[0..8]`.
2. **Compute `K = 132` slots** for `i = 0, 1, ..., 131`:
   - `slot[i] = (min(hash64(t, i) for t in tokens)) & 0x0F` (4-bit integer in `0..15`).
3. **Pack into 66 bytes (low nibble first):**
   - For `j = 0, 1, ..., 65`:
     `packed[j] = (slot[2 * j] & 0x0F) | ((slot[2 * j + 1] & 0x0F) << 4)`.
4. **Encode & assemble:**
   - `sig = Base64UrlNoPadding(packed)` (exact length 88).
   - `fingerprint = f"{exact_prefix}:{sig}"` (exact length 100).

---

## 5. Pairwise Comparison Formula

Given two fingerprints `fp_a = "{ex_a}:{sig_a}"` and `fp_b = "{ex_b}:{sig_b}"`:

1. **Incompatible / malformed check (in C#):** Return `SimilarityError.IncompatibleFingerprints` if either is not the compact fingerprint subtype.
2. **Exact-match check (Juan's Rule 2):**
   If `ex_a == ex_b`: return **`100.0`** (`SimilarityResult.MaximumScore`).
3. **Signature match rate:**
   Decode `sig_a` and `sig_b` from Base64URL into 66-byte arrays, unpack all `K = 132` 4-bit nibbles, and count `matches` where `slotA[i] == slotB[i]`.
   $$p_{\text{match}} = \frac{\text{matches}}{132}$$
4. **Unbiased $b$-bit MinHash estimator ($b = 4$, $2^{-b} = 1/16 = 0.0625$):**
   $$\hat{J} = \frac{p_{\text{match}} - 0.0625}{0.9375}$$
5. **Non-exact cap & clamping (Juan's Rule 2):**
   $$\text{similarity\_fraction} = \min(\max(\hat{J},\ 0.0),\ 0.999)$$
   $$\text{score\_percent} = \text{similarity\_fraction} \times 100$$
   A pair with `ex_a != ex_b` can **never** return `100` (maximum possible non-exact score is `99.9`).

---

## 6. Sample Golden Vectors (Excerpt from `golden_fingerprints.json`)

| ID | Tokens | Len | Expected Fingerprint (100 chars) |
| :--- | :---: | :---: | :--- |
| `contract:empty_object` (`{}`) | 1 | 100 | `RBNvo1WzZ4o:C7F_XmGy1oeLmMq37ovfe9Azlfvcu4eL4-Ct8xrT7IL3j5tk6qKJoTGdhx1u7HcGfiOLNySKnKjrzBx-311OvQCk` |
| `contract:compact_object` | 2 | 100 | `oseZJio848E:NfiAu3bPQzKLZsh2dGBdJdC5uk9Pz2f5p4M74ROnACdkgL-7nFR8TPs2wDuZX9uvo2xK470VAOavxYwNWCF2wwiL` |
| `contract:non_ascii` | 11 | 100 | `sS2MKoqg56U:QfiAW3PIg7prueSWQv32c8u00YVJ_QckWLkF_QP3vRGp2nF7LARwlJIHiTfZf9tytqCA87vBDi3htommxeOCgJb8` |
| `exactness:minimum_0` | 9 | 100 | `glQtLK-tEow:OjYQS_F3YzI1bFiGhK31x1DRsO-fmscbUgNekfXVN6RsZSJ2fGR_M-E4N2B5OMshA2rRU72LCuIP9YwL6gKPO3iG` |
| `exactness:minimum_18` | 9 | 100 | `_e1jPyxZtFk:qjgQS_FHYzI1DF2GhK31x7DRsO-fusM7VwNekVXVV6ZsZyJ2fGR_I5H4MGB_OMsqAWrRo72LCuIP94wLsQIPPHiD` |
| `dataset/person-a.json` | 9 | 100 | `oTtc_szZgmE:omigV9zKMxreSsgKyXEkkE1utz84in2pp1OTIb8fkg5izTJ7XxRxBfIycAM13xCkriz1Y7sVAesHZaUD5_p0TBuE` |
| `dataset/person-property-order.json` | 9 | 100 | `oTtc_szZgmE:omigV9zKMxreSsgKyXEkkE1utz84in2pp1OTIb8fkg5izTJ7XxRxBfIycAM13xCkriz1Y7sVAesHZaUD5_p0TBuE` |
| `dataset/person-age-minimum-18.json` | 13 | 100 | `DQqhPFsloSc:vmigVNz6MxreSsgKyTEk8L0Ote84it2pV1OTsb8fki5iziJxHxRxe_IycAeV3xCkpywlY6sRAe5nZaUD5_B0RBuA` |

Full 23-schema + 15-pair golden test suite (including `many_properties_300` and `deeply_nested_30`): [`golden_fingerprints.json`](./golden_fingerprints.json).

---

## 7. C# Porting Checklist for Nariman

1. Use `System.Security.Cryptography.SHA256.HashData(...)` + `System.Buffers.Binary.BinaryPrimitives.ReadUInt64LittleEndian(...)` + `System.Text.Json.JsonDocument` (zero external dependencies).
2. Avoid `JsonSerializerOptions` default `JavaScriptEncoder`, which escapes non-ASCII characters (`prénom` → `pr\u00e9nom`) and `<` / `>` / `&` (`\u003C`); write canonical UTF-8 JSON manually with minimal control-character escaping per Section 2.
3. Convert `double` score to `decimal` (`(decimal)Math.Clamp(est, 0.0, 0.999) * 100m`) for `SimilarityResult.Success(...)`.
4. Add subclasses of `FingerprinterContractTests`, `SimilarityComparerContractTests`, `CompactFingerprintContractTests`, and `ExactnessContractTests`, plus a golden-vector test loading `golden_fingerprints.json` to assert exact string equality (`fp_actual == fp_expected`) and score match within `1e-4`.

