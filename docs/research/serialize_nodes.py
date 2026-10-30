#!/usr/bin/env python3
"""Turn Blaze `canonicalize` output (Draft 3 graph form) into one string per node.

Approach B: an edge ({"$ref": "#/definitions/N"}) is replaced by the serialized
content of the node it points to, so node numbers never appear in the output.
Keys are sorted, so property order in the input does not change the strings.
A node that is reached again while it is still being serialized (a cycle)
is written as <cycle>.

Normalisation: under "properties", a bare {"$ref": ...} (what Blaze writes for a
property that is a $ref) is treated as {"extends": [<ref>], "required": false}.
Blaze writes the inline form of the same property that way, and the two mean the
same thing in Draft 3 (properties are optional by default).

Usage:
    python3 serialize_nodes.py schemas/01-basic.canonical.json [more files...]

Output: JSON on stdout, one object per input file:
    {"file": ..., "root": "<string of the root node>", "nodes": ["<string>", ...]}
"""

import json
import sys

sys.setrecursionlimit(10000)

REF_PREFIX = "#/definitions/"
CYCLE = "<cycle>"


def ref_id(value):
    """Return the node id if value is a bare {"$ref": "#/definitions/N"}, else None."""
    if isinstance(value, dict) and set(value.keys()) == {"$ref"}:
        ref = value["$ref"]
        if isinstance(ref, str) and ref.startswith(REF_PREFIX):
            return ref[len(REF_PREFIX):]
    return None


def serialize_value(value, defs, visiting, memo):
    node_id = ref_id(value)
    if node_id is not None:
        return serialize_node(node_id, defs, visiting, memo)
    if isinstance(value, dict):
        parts = []
        for key in sorted(value):
            inner = value[key]
            if key == "properties" and isinstance(inner, dict):
                text = serialize_properties(inner, defs, visiting, memo)
            else:
                text = serialize_value(inner, defs, visiting, memo)
            parts.append(f"{key}={text}")
        return "{" + ";".join(parts) + "}"
    if isinstance(value, list):
        return "[" + ",".join(serialize_value(v, defs, visiting, memo) for v in value) + "]"
    return json.dumps(value, ensure_ascii=False)


def serialize_properties(props, defs, visiting, memo):
    parts = []
    for name in sorted(props):
        prop = props[name]
        if ref_id(prop) is not None:
            prop = {"extends": [prop], "required": False}
        parts.append(f"{name}={serialize_value(prop, defs, visiting, memo)}")
    return "{" + ";".join(parts) + "}"


def serialize_node(node_id, defs, visiting, memo):
    if node_id in visiting:
        return CYCLE
    if node_id in memo:
        return memo[node_id]
    result = serialize_value(defs[node_id], defs, visiting | {node_id}, memo)
    # A result without a cycle marker does not depend on who is being visited,
    # so it is safe to reuse. This avoids re-serializing shared nodes.
    if CYCLE not in result:
        memo[node_id] = result
    return result


def serialize_file(path):
    with open(path, encoding="utf-8") as handle:
        data = json.load(handle)
    defs = data["definitions"]

    root_id = "0"
    extends = data.get("extends")
    if isinstance(extends, list) and extends:
        found = ref_id(extends[0])
        if found is not None:
            root_id = found

    memo = {}
    root = serialize_node(root_id, defs, frozenset(), memo)
    nodes = sorted({serialize_node(node_id, defs, frozenset(), memo) for node_id in defs})
    return {"file": path, "root": root, "nodes": nodes}


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        sys.exit(1)
    results = [serialize_file(path) for path in sys.argv[1:]]
    json.dump(results, sys.stdout, ensure_ascii=False, indent=2)
    print()


if __name__ == "__main__":
    main()
