# MinHash: C# implementation compared with the Python prototype

* Scope: `src/JsonSchemaSimilarity.Core/Algorithms/MinHashFingerprinter.cs` and
  `MinHashSimilarityComparer.cs` versus
  `docs/research/fingerprint-candidates/prototype_fingerprinters.py`.
* MinHash is a worked example in this repository. This note records how the two
  implementations behave; it does not decide which algorithm the product will use.
* The remark in `MinHashSimilarityComparer.cs:8-14` applies to both sides: the
  score is a provisional software metric, not a research result.

## 1. Differences checked in code

1. **Tokenization and shingling.** Both walk the JSON tree and put single string
   tokens into a set. Neither builds shingles or n-grams. C#: `MinHashFingerprinter.cs:87-129`
   (HashSet at 89), the walk visits only JSON objects (93). Python:
   `prototype_fingerprinters.py:13-56` (set at 18), the walk visits only dicts (21-23).
2. **Which tokens are produced.** Both emit the same token families: `type:*`
   (C# 95-96, Python 24-30), `prop_token:*` from a camel-case and underscore
   split (C# 102-104, Python 34-36), `prop_name:*` (C# 106, Python 37),
   `required:*` (C# 111-114, Python 40-42), `has_constraint:*` (C# 117-121,
   Python 44-46), and `ref:*` (C# 123-124, Python 48-49). Three differences:
   * List-valued `type`: Python adds one token per list item (Python 26-29);
     C# interpolates the whole `JsonElement`, so `["integer","null"]` becomes
     the single token `type:["integer","null"]` (C# 95-96).
   * Constraint names: C# covers minimum, maximum, minLength, maxLength and
     pattern (C# 117); Python also covers format and enum (Python 44).
   * Arrays: Python adds `container:array` and walks into `items` (Python 51-53);
     C# has no items branch, so content reachable only through `items` is not
     tokenized (C# 91-125).
3. **Constraints: presence or value.** Both record only that a constraint is
   present, never its value (C# 117-121, Python 44-46). In CASE-04
   (minimum: 0 to 18, checked in `person-a.json` and `person-age-minimum-18.json`)
   the token set changes by exactly one token, `has_constraint:minimum`.
4. **Hash function.** Both hash a token with MD5 over its UTF-8 bytes and read
   the first 4 bytes. Neither uses .NET `string.GetHashCode` (checked: no
   occurrence in either file), so nothing here is randomized per process. The
   readings differ: C# takes a signed little-endian int32 and applies `Math.Abs`
   (C# 80-85), which yields 0 to 2^31-1 and throws `OverflowException` for
   int.MinValue (caught at 74-77); Python parses the first 8 hex digits as an
   unsigned int (Python 141-142), which yields 0 to 2^32-1. Together with the
   tokenizer differences in item 2, this is why the table columns below differ
   for the non-identical pairs.
5. **Seeds.** Identical formulas and values: C# `(i+1)*10007+3` and
   `(i+1)*20011+7` mod 2147483647 for i in 0..127 (C# 33-34); Python
   `(i*10007+3)` and `(i*20011+7)` for i in 1..128 (Python 138-139). The prime
   2147483647 (2^31-1) is the same in both (C# 20, Python 137).
6. **Number of hash functions.** Default 128 in both (C# 25, Python 134). The
   Python benchmark also instantiates K=64 (Python 250-251).
7. **Signature size and format.** C# holds an `int[128]` in the
   `MinHashFingerprint` record and serializes it as comma-joined decimal text
   (C# 12-16). Python returns a list of 128 ints and reports its size as
   4 bytes per entry (Python 156-157). The C# form is text, the Python form is
   an in-memory list.
8. **Similarity estimator.** Both count equal signature positions and divide by
   K (C#: `MinHashSimilarityComparer.cs:38-47`, Python: 152-154). The scale
   differs: the C# result is a decimal percentage with `MaximumScore` 100
   (`SimilarityResult.cs:25`); Python returns a float fraction in 0 to 1.
9. **Empty token set.** Both substitute the single token `empty_schema`
   (C# 46-49, Python 56), so two empty schemas score 1.00 on both sides.
10. **Duplicate tokens.** Both deduplicate with a set (C# 89, Python 18) and
    both take the minimum over the token hashes (C# 60-65, Python 148), so set
    iteration order does not affect the result.
11. **Error handling.** C# wraps the whole pipeline: `JsonException` or any
    other exception becomes `FingerprintResult.Failure(SchemaInputError)`
    (C# 70-77). A non-string entry in a `required` array throws in `GetString`
    (C# 114) and surfaces as the same failure. Python has no handling around
    the labelled-pairs evaluation (Python 295-310): malformed JSON stops the
    run there. Only the LSH loop catches `JSONDecodeError` (Python 366-378).
12. **Output length.** The C# `Representation` is a comma-joined string of 128
    values with up to 10 digits each (C# 15). The Python signature is a
    128-element list reported as 4 bytes per entry (Python 156-157). The C#
    compare result is a decimal in 0 to 100, the Python result a float in 0 to 1.

## 2. Scores on the same labelled pairs

Both tools read `docs/research/dataset/labelled-pairs.json` and score 8 pairs,
including CASE-04 (the minimum-changed case). Both use K=128 (the C# default
constructor, `num_perm=128` in Python) and print the score as a fraction with
two decimals. Recorded with Python 3.13.9 (`py -3`) and .NET SDK 10.0.301.

| Pair    | Expected     | Python MinHash-128 | C# MinHash-128 |
| ------- | ------------ | -----------------: | -------------: |
| CASE-01 | identical    | 1.00               | 1.00           |
| CASE-02 | equivalent   | 1.00               | 1.00           |
| CASE-04 | very_similar | 0.92               | 0.88           |
| CASE-05 | similar      | 0.74               | 0.78           |
| CASE-08 | very_similar | 0.77               | 0.77           |
| CASE-09 | unrelated    | 0.12               | 0.10           |
| CASE-10 | very_similar | 0.91               | 0.86           |
| CASE-11 | unrelated    | 0.09               | 0.05           |

Both columns score 1.00 for the identical pair and the reordered pair. On the
remaining pairs the columns differ by 0.02 to 0.05, which follows from items 2
and 4 above.

Note on labels: the Phase 2 table (PHASE2_EMPIRICAL_BENCHMARKS.md, section 3)
describes CASE-05 as the age-removed case and CASE-06 as the email-added case,
while `labelled-pairs.json` labels CASE-05 as email-added and CASE-06 as
age-removed. This note follows `labelled-pairs.json`.

Commands to reproduce (from the repository root):

```text
py -3 tools/minhash-compare/compare_minhash.py
dotnet run --project tools/minhash-compare/MinHashCompare
```

The `python` command is a Store stub on the machine used here, so the note uses
the `py` launcher. Both code paths are deterministic (fixed seeds, MD5), so
reruns should repeat these values.

## Which one to treat as the reference

Treat the C# implementation as the reference for behavior that ships. It is the
code the Core library and API call, it reports success and failure as typed
results (`FingerprintResult`, `SimilarityResult` with error categories), and it
is the version covered by the Core test suite. Treat the Python prototype as
the record of the Phase 2 experiments, and keep its tokenizer in view when
comparing notes, because it tokenizes more node kinds than the C# version
(format, enum, items). This is a statement about which code defines behavior,
not about which implementation is closer to Jaccard similarity; no such claim
is made here. Signature values should not be compared across the two
implementations because the token hash ranges differ (item 4); only scores on
the same pair set are comparable, and only as two-decimal approximations.

What was not verified:

* The `Math.Abs` overflow edge (C# 84) was not exercised with a crafted token.
* Non-string entries in a `required` array (C# 114 versus Python 40-42) were
  not exercised.
* Schemas with a list-valued `type`, or content reachable only through `items`:
  no pair in the run covers these, so the tokenizer differences in item 2 were
  not measured beyond the `format` tokens in CASE-05 and CASE-10.
* CASE-03, CASE-06 and CASE-07 were not run, so agreement with the Phase 2
  table beyond the eight pairs above is unchecked.
* The timing and latency figures in PHASE2_EMPIRICAL_BENCHMARKS.md section 2
  were not re-measured and are not repeated here.
