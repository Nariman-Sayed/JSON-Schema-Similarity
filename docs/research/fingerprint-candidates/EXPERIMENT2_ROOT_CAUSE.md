# Experiment 2 Root-Cause Note & Sanity Guard Verification (Items 1 & 2)

- **Repository Commit:** `2360843`
- **Blaze Submodule Commit:** `4ae44feca874fa8476f52fbbbb07dd787bf17d9f`
- **Affected File:** `docs/research/fingerprint-candidates/phase3_benchmark.py`
- **Upstream Serializer Change:** `docs/research/blaze-canonicalization/serialize_nodes.py` (`e642e8b` → `89b9e19`)

---

## 1. Root Cause Summary

After Menna merged commit `89b9e19` (`Complete Blaze canonicalization integration`), `phase3_benchmark.py` silently printed **`100.00%` for all 8 pairs** in Experiment 2 (both Whole-Schema and Per-Node) while exiting with status `0`.

Two breaking shape changes in `serialize_nodes.py` caused the bug without raising an exception:

1. **`root` changed from serialized tree text to a node ID string (`"0"`):**
   - Pre-merge (`e642e8b`): `serialize_file()` inlined child `$ref` nodes recursively and returned `{"root": "<full serialized root string>", "nodes": ["<node str>", ...]}`.
   - Post-merge (`89b9e19`, Format `1.0`): `serialize_file()` keeps references out-of-line in `edges` and returns `{"format_version": "1.0", "root": "0", "nodes": {"0": "<json>", ...}, "edges": [...]}`.
   - Because `phase3_benchmark.py` passed `sa["root"]` directly to `fp_bbit_minhash(...)`, every schema hashed the literal string `"0"` (`exact_hash_prefix("0") == exact_hash_prefix("0")`) and hit the `100.00%` exact-equality short-circuit.
2. **`nodes` changed from a `list[str]` to a `dict[str, str]`:**
   - Iterating `for n in sa["nodes"]` iterated over **dict keys** (`"0"`, `"1"`, `"2"`, ...), not node contents, and `if sa["root"] == sb["root"]` compared `"0" == "0"`, forcing `Per-Node Avg` to `100.00%` as well.
3. **Important secondary trap:** Even replacing `sa["root"]` with `sa["nodes"][sa["root"]]` is **not sufficient** in Format `1.0`, because `$ref` targets are replaced by `"$ref": "<edge>"` inside node `"0"`, while property types and constraints (`minimum: 0` vs `minimum: 18`) live in child nodes (`"2"`, `"3"`, etc.). Thus `nodes["0"]` is identical between `01-basic` and `17-min-changed`. Whole-schema hashing must therefore consume the entire node-ID-independent graph (`root` content + sorted `nodes.values()` + resolved `edges`).

---

## 2. Before vs. Broken vs. Fixed Outputs (Measured)

### A. Pre-merge `serialize_nodes.py` (`e642e8b`, using original `node_tokens` & BLAKE2b)

```text
01-basic.canonical.jso vs 02-reordered.canonical | 100.00% | 100.00% | 4/4 | Identical after canonicalization
01-basic.canonical.jso vs 03-renamed.canonical.j |  79.80% |  94.95% | 4/4 | Property renamed
01-basic.canonical.jso vs 17-min-changed.canonic |  92.73% |  91.72% | 4/4 | Small constraint change
01-basic.canonical.jso vs 18-prop-added.canonica |  98.38% |  99.60% | 4/4 | Property added
01-basic.canonical.jso vs 19-prop-removed.canoni |  61.21% |  77.07% | 4/3 | Property removed
05-with-ref.canonical. vs 06-inline.canonical.js | 100.00% | 100.00% | 4/4 | $ref vs inline
16a-integer.canonical. vs 16b-number.canonical.j |  58.79% |  55.29% | 3/3 | integer vs number
01-basic.canonical.jso vs 09-unrelated.canonical |   7.07% |  16.57% | 4/2 | Unrelated
```

### B. Broken post-merge `main` (`2360843` before fix)

```text
01-basic.canonical.jso vs 02-reordered.canonical |     100.00% |     100.00% | 4/4        | Identical after canonicalization
01-basic.canonical.jso vs 03-renamed.canonical.j |     100.00% |     100.00% | 4/4        | Property renamed
01-basic.canonical.jso vs 17-min-changed.canonic |     100.00% |     100.00% | 4/4        | Small constraint change
01-basic.canonical.jso vs 18-prop-added.canonica |     100.00% |     100.00% | 4/4        | Property added
01-basic.canonical.jso vs 19-prop-removed.canoni |     100.00% |     100.00% | 4/3        | Property removed
05-with-ref.canonical. vs 06-inline.canonical.js |     100.00% |     100.00% | 4/4        | $ref vs inline
16a-integer.canonical. vs 16b-number.canonical.j |     100.00% |     100.00% | 3/3        | integer vs number
01-basic.canonical.jso vs 09-unrelated.canonical |     100.00% |     100.00% | 4/2        | Unrelated
```

### C. Fixed `phase3_benchmark.py` on current `main` (Format v1.0 graph adapter + `compact-bbit-minhash-v1`)

```text
01-basic.canonical.jso vs 02-reordered.canonical |     100.00% |     100.00% | 4/4        | Identical after canonicalization
01-basic.canonical.jso vs 03-renamed.canonical.j |      45.86% |      79.60% | 4/4        | Property renamed
01-basic.canonical.jso vs 17-min-changed.canonic |      94.34% |      94.34% | 4/4        | Small constraint change
01-basic.canonical.jso vs 18-prop-added.canonica |      82.22% |      93.54% | 4/4        | Property added
01-basic.canonical.jso vs 19-prop-removed.canoni |      49.90% |      76.70% | 4/3        | Property removed
05-with-ref.canonical. vs 06-inline.canonical.js |      63.64% |      87.27% | 4/4        | $ref vs inline (v1.0 keeps $ref shape distinct)
16a-integer.canonical. vs 16b-number.canonical.j |      69.29% |      79.53% | 3/3        | integer vs number
01-basic.canonical.jso vs 09-unrelated.canonical |      10.30% |      23.54% | 4/2        | Unrelated
```

Note that `05-with-ref` vs `06-inline` scores `63.64%` (whole-schema) rather than `100.00%` on current `main` because `serialize_nodes.py` Format `1.0` no longer rewrites bare `{"$ref": ...}` properties into `{"extends": [...], "required": false}` (so their serialized graphs remain structurally distinct).

---

## 3. Sanity Guard Added (Item 2)

`assert_experiment_sanity(...)` in `docs/research/fingerprint-candidates/phase3_benchmark.py` now validates every experiment and exits with **`sys.exit(1)`** if:
- All collected fingerprints collapse to a single unique string (`len(set(fingerprints)) == 1`), **or**
- All pair similarity scores collapse to a single rounded value (`len({round(s, 6) for s in scores}) == 1`).

Verification run:

```powershell
> python docs/research/fingerprint-candidates/phase3_benchmark.py --verify-guard
Simulating broken Experiment 2 output (all pairs = 100.00%)...
[SANITY GUARD FAILED] Experiment 2 (Simulated Broken): all 16 fingerprints are identical (0:abc).
EXIT_CODE=1
```

