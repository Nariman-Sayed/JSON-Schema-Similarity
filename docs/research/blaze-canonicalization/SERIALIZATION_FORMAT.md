# Serialization Format – Version 1.0

## 1. Purpose

This format converts Blaze canonicalized JSON Schema output into independent serialized nodes and explicit reference edges.

It supports:
- Numbered graph output.
- Inline schema output.
- Named definitions under `definitions` and `$defs`.
- Recursive and shared references.

## 2. Output Structure

Each input schema produces one JSON object containing:

- `file`: Input file path.
- `format_version`: Serialization format version (`1.0`).
- `root`: ID of the root node.
- `nodes`: Mapping of node IDs to serialized JSON strings.
- `edges`: List of explicit reference relationships.

## 3. Node Representation

Each node is serialized as a deterministic JSON string:
- Object keys are sorted.
- Whitespace is removed.
- Unicode characters are preserved.
- References are replaced by the marker `<edge>`.

## 4. Edge Representation

Each reference is stored separately as an edge containing:

- `from`: Source node ID.
- `relation`: JSON Pointer-like path describing the reference location.
- `to`: Target node ID when the target is a recognized local node; otherwise, the original reference URI.
- `required`: Included when required-property metadata is available.

## 5. Node IDs

- Numbered graph nodes retain their numeric IDs.
- Inline schemas use `0` as the root node ID.
- Named definitions use IDs such as `$defs/address` or `definitions/address`.

## 6. Reference Handling

References are represented explicitly as edges rather than expanded into target node contents.

This preserves shared references and recursive relationships without duplicating referenced schemas.

External references are retained as their original URI when they cannot be mapped to a local node.

## 7. Usage

Run:

    python3 serialize_nodes.py schemas/*.canonical.json > serialization-results.json

Validate the output:

    python3 -m json.tool serialization-results.json > /dev/null

## 8. Current Test Results

Tested on 28 sample schemas:

- Total schemas: 28
- Total nodes: 104
- Total edges: 94
- Format version: 1.0
- JSON validation: Passed

## 9. Limitations

- Nested named definitions are not recursively extracted into separate nodes.
- External references are preserved as URI targets; they are not resolved or downloaded.
- The format describes Blaze canonicalization output and does not independently validate schema equivalence.
