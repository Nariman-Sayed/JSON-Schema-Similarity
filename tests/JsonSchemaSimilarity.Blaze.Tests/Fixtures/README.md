# Test fixtures

The `*.canonical.json` files here are copies of
`docs/research/blaze-canonicalization/schemas/01-basic.canonical.json`,
`21-draft04.canonical.json`, and `27-d04-shared-ref.canonical.json`. The
matching `*.json` files are copies of the corresponding input schemas.

The canonical copies were produced by the Blaze `canonicalize` tool at commit
`a5a019a` (recorded in `docs/research/blaze-canonicalization/BLAZE_COMMIT.txt`).
The tests use them through a fake process runner. They are not new run results
and they do not represent the output of current Blaze `main`.
