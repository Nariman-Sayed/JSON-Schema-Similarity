#!/usr/bin/env python3
"""Convert Blaze canonical output into independent node strings and edges.

Format version: 1.0
"""

import json
import sys
from pathlib import Path

FORMAT_VERSION = "1.0"
REF_MARKER = "<edge>"


def escape_pointer_part(value):
    return str(value).replace("~", "~0").replace("/", "~1")


def decode_pointer_part(value):
    return value.replace("~1", "/").replace("~0", "~")


def get_ref(value):
    if isinstance(value, dict):
        target = value.get("$ref")
        if isinstance(target, str):
            return target
    return None


def serialize_file(path):
    with open(path, encoding="utf-8") as handle:
        data = json.load(handle)

    schema_uri = data.get("$schema", "")
    is_draft3 = "draft-03" in schema_uri

    definitions = data.get("definitions")
    numbered_graph = (
        isinstance(definitions, dict)
        and bool(definitions)
        and all(str(key).isdigit() for key in definitions)
    )

    source_nodes = {}
    reference_map = {}

    if numbered_graph:
        for node_id, node in definitions.items():
            source_nodes[str(node_id)] = node
            reference_map[f"#/definitions/{node_id}"] = str(node_id)

        root_id = "0" if "0" in source_nodes else sorted(
            source_nodes, key=int
        )[0]

        root_refs = data.get("extends", data.get("allOf", []))
        if isinstance(root_refs, list) and root_refs:
            target = get_ref(root_refs[0])
            if target in reference_map:
                root_id = reference_map[target]

    else:
        root = dict(data)
        root.pop("$defs", None)
        root.pop("definitions", None)
        source_nodes["0"] = root
        root_id = "0"

        for keyword in ("$defs", "definitions"):
            named = data.get(keyword)
            if isinstance(named, dict):
                for name, node in named.items():
                    node_id = f"{keyword}/{name}"
                    source_nodes[node_id] = node
                    pointer = (
                        f"#/{keyword}/"
                        f"{escape_pointer_part(name)}"
                    )
                    reference_map[pointer] = node_id

    nodes = {}
    edges = []

    def serialize_node(node_id, node):
        def walk(value, path="$", property_path=None,
                 property_required=None):
            if isinstance(value, dict):
                target = get_ref(value)

                if target is not None:
                    edge = {
                        "from": node_id,
                        "relation": path,
                        "to": reference_map.get(target, target)
                    }

                    # Required describes the property itself, not
                    # every nested reference inside its schema.
                    if (
                        property_path is not None
                        and (
                            path == property_path
                            or path.startswith(property_path + "/extends/")
                        )
                        and property_required is not None
                    ):
                        edge["required"] = property_required

                    edges.append(edge)

                result = {}

                for key, child in value.items():
                    if key == "$ref" and target is not None:
                        result[key] = REF_MARKER
                        continue

                    child_path = f"{path}/{escape_pointer_part(key)}"

                    if key == "properties" and isinstance(child, dict):
                        properties = {}

                        for name, prop_schema in child.items():
                            prop_path = (
                                f"{child_path}/"
                                f"{escape_pointer_part(name)}"
                            )

                            required = None
                            if isinstance(prop_schema, dict):
                                explicit = prop_schema.get("required")
                                if isinstance(explicit, bool):
                                    required = explicit
                                elif is_draft3:
                                    required = False
                            elif is_draft3:
                                required = False

                            properties[name] = walk(
                                prop_schema,
                                prop_path,
                                prop_path,
                                required
                            )

                        result[key] = properties
                    else:
                        result[key] = walk(
                            child,
                            child_path,
                            property_path,
                            property_required
                        )

                return result

            if isinstance(value, list):
                return [
                    walk(
                        item,
                        f"{path}/{index}",
                        property_path,
                        property_required
                    )
                    for index, item in enumerate(value)
                ]

            return value

        transformed = walk(node)

        return json.dumps(
            transformed,
            ensure_ascii=False,
            sort_keys=True,
            separators=(",", ":")
        )

    for node_id in sorted(source_nodes):
        nodes[node_id] = serialize_node(
            node_id,
            source_nodes[node_id]
        )

    edges.sort(key=lambda edge: (
        edge["from"],
        edge["relation"],
        edge["to"]
    ))

    return {
        "file": str(path),
        "format_version": FORMAT_VERSION,
        "root": root_id,
        "nodes": nodes,
        "edges": edges
    }


def main():
    if len(sys.argv) < 2:
        print("Usage: python3 serialize_nodes.py file1.json [file2.json ...]")
        sys.exit(1)

    results = [serialize_file(path) for path in sys.argv[1:]]
    json.dump(results, sys.stdout, ensure_ascii=False, indent=2)
    print()


if __name__ == "__main__":
    main()
