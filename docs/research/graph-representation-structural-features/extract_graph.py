
import json
import sys
from pathlib import Path
from urllib.parse import unquote


def extract_graph(input_file):
    # 1. Read the canonicalized JSON produced by Blaze.
    with open(input_file, "r", encoding="utf-8-sig") as file:
        schema = json.load(file)

    if not isinstance(schema, dict):
        raise ValueError("The root JSON Schema must be an object.")

    definitions = schema.get("definitions", {})
    if not isinstance(definitions, dict):
        definitions = {}

    nodes = []
    edges = []
    root_refs = []

    inline_counter = 0
    created_nodes = set()
    processed_nodes = set()
    created_edges = set()
    created_root_refs = set()

    # 2. Create a graph node from a schema.
    def make_node(node_id, schema_value):
        node_id = str(node_id)

        if isinstance(schema_value, bool):
            return {
                "id": node_id,
                "type": "boolean_schema",
                "properties": {},
                "patternProperties": {},
                "additionalProperties": None,
                "constraints": {
                    "boolean_schema": schema_value
                },
            }

        if not isinstance(schema_value, dict):
            return {
                "id": node_id,
                "type": "unknown",
                "properties": {},
                "patternProperties": {},
                "additionalProperties": None,
                "constraints": {
                    "original_value": schema_value
                },
            }

        schema_type = schema_value.get("type", "unspecified")

        # A list of references is not a normal schema type.
        if not isinstance(schema_type, str):
            schema_type = "unspecified"

        constraints = {
            key: value
            for key, value in schema_value.items()
            if key not in {
                "properties",
                "patternProperties",
                "additionalProperties",
                "extends",
                "$ref",
                "type",
            }
        }

        # Preserve unusual non-string type values rather than losing them.
        if "type" in schema_value and not isinstance(
            schema_value["type"], str
        ):
            constraints["original_type"] = schema_value["type"]

        return {
            "id": node_id,
            "type": schema_type,
            "properties": schema_value.get("properties", {}),
            "patternProperties": schema_value.get(
                "patternProperties", {}
            ),
            "additionalProperties": schema_value.get(
                "additionalProperties"
            ),
            "constraints": constraints,
        }

    # 3. Add a node only once.
    def add_node(node_id, schema_value):
        node_id = str(node_id)

        if node_id not in created_nodes:
            nodes.append(make_node(node_id, schema_value))
            created_nodes.add(node_id)

    # 4. Add an edge only once.
    def add_edge(source, target, path, property_constraints=None):
        edge = {
            "source": str(source),
            "target": str(target),
            "path": path,
        }

        # Preserve property-specific keywords (for example required:false)
        # without creating an unnecessary intermediate property node.
        if property_constraints:
            edge["property_constraints"] = property_constraints

        edge_key = (
            edge["source"],
            edge["target"],
            edge["path"],
            json.dumps(edge.get("property_constraints", {}), sort_keys=True),
        )

        if edge_key not in created_edges:
            edges.append(edge)
            created_edges.add(edge_key)

    # 5. Extract references.
    def add_reference(ref, source_id=None, path="$", property_constraints=None):
        if not isinstance(ref, str):
            return

        prefix = "#/definitions/"

        if not ref.startswith(prefix):
            return

        target_id = unquote(ref[len(prefix):])

        if target_id not in definitions:
            return

        if source_id is None:
            ref_item = {
                "target": target_id,
                "path": path,
            }

            ref_key = (target_id, path)

            if ref_key not in created_root_refs:
                root_refs.append(ref_item)
                created_root_refs.add(ref_key)

        else:
            add_edge(source_id, target_id, path, property_constraints)

            # Keep top-level root references for compatibility with older
            # feature-extraction code, while also representing them as edges.
            if source_id == "root":
                ref_item = {
                    "target": target_id,
                    "path": path,
                }
                ref_key = (target_id, path)
                if ref_key not in created_root_refs:
                    root_refs.append(ref_item)
                    created_root_refs.add(ref_key)

        return target_id

    # 6. Extract properties.
    def extract_property(parent_id, value, path):
        # Blaze commonly represents a simple property as:
        # {"extends": [{"$ref": "#/definitions/N"}], "required": false}
        # Connect the parent directly to definition N. Keep sibling metadata
        # on the edge instead of creating an inline node just for the property.
        if isinstance(value, dict) and isinstance(value.get("extends"), list):
            refs = [
                item.get("$ref")
                for item in value["extends"]
                if isinstance(item, dict) and isinstance(item.get("$ref"), str)
            ]
            non_reference_items = [
                item for item in value["extends"]
                if not (isinstance(item, dict) and isinstance(item.get("$ref"), str))
            ]

            nested_keywords = {
                "properties", "patternProperties", "items",
                "additionalProperties", "allOf", "anyOf", "oneOf",
                "x-allOf", "x-anyOf", "x-oneOf",
            }
            has_nested_structure = any(key in value for key in nested_keywords)

            # Only simplify an unambiguous, single-reference property.
            if (
                len(refs) == 1
                and not non_reference_items
                and not has_nested_structure
            ):
                metadata = {
                    key: child_value
                    for key, child_value in value.items()
                    if key != "extends"
                }

                target_id = add_reference(
                    refs[0],
                    parent_id,
                    path,
                    property_constraints=metadata,
                )
                if target_id is not None:
                    return

        # Keep an inline node when the property has its own schema structure,
        # cannot be reduced to one known reference, or is a boolean schema.
        extract_nested(parent_id, value, path)

    # 7. Recursively extract nested schemas.
    def extract_nested(parent_id, value, path):
        nonlocal inline_counter

        # A Boolean schema is a real schema node.
        if isinstance(value, bool):
            child_schema = value

        elif isinstance(value, dict):
            # Preserve the reference as an edge.
            ref = value.get("$ref")

            if isinstance(ref, str):
                add_reference(ref, parent_id, path)

            # If it is only a reference, no inline node is needed.
            sibling_keys = set(value.keys()) - {"$ref"}

            if not sibling_keys:
                return

            # Keep any sibling schema keywords as an inline node.
            child_schema = {
                key: child_value
                for key, child_value in value.items()
                if key != "$ref"
            }

        else:
            return

        inline_counter += 1
        child_id = f"inline_{inline_counter}"

        add_node(child_id, child_schema)

        add_edge(parent_id, child_id, path)

        process_schema(child_id, child_schema)

    # 7. Process all structural schema keywords.
    def process_schema(source_id, current_schema):
        source_id = str(source_id)

        if source_id in processed_nodes:
            return

        processed_nodes.add(source_id)

        if isinstance(current_schema, bool):
            return

        if not isinstance(current_schema, dict):
            return

        # References directly attached to this schema.
        if "$ref" in current_schema:
            add_reference(
                current_schema["$ref"],
                source_id,
                "$ref",
            )

        # Blaze may encode a schema's type as a list of references.
        # Preserve these as graph edges instead of leaving them only inside
        # constraints.original_type.
        type_value = current_schema.get("type")
        if isinstance(type_value, list):
            def scan_type_references(value, value_path):
                if isinstance(value, dict):
                    if "$ref" in value:
                        add_reference(
                            value["$ref"],
                            source_id,
                            value_path,
                        )
                    for key, child in value.items():
                        if key != "$ref":
                            scan_type_references(
                                child,
                                f"{value_path}/{key}",
                            )
                elif isinstance(value, list):
                    for index, child in enumerate(value):
                        scan_type_references(
                            child,
                            f"{value_path}/{index}",
                        )

            scan_type_references(type_value, "type")

        # Properties.
        properties = current_schema.get("properties", {})

        if isinstance(properties, dict):
            for name, property_schema in properties.items():
                extract_property(
                    source_id,
                    property_schema,
                    f"properties/{name}",
                )

        # Pattern properties.
        pattern_properties = current_schema.get(
            "patternProperties", {}
        )

        if isinstance(pattern_properties, dict):
            for pattern, property_schema in pattern_properties.items():
                extract_nested(
                    source_id,
                    property_schema,
                    f"patternProperties/{pattern}",
                )

        # Items.
        items = current_schema.get("items")

        if isinstance(items, list):
            for index, item_schema in enumerate(items):
                extract_nested(
                    source_id,
                    item_schema,
                    f"items/{index}",
                )

        elif items is not None:
            extract_nested(
                source_id,
                items,
                "items",
            )

        # Additional properties.
        if "additionalProperties" in current_schema:
            additional = current_schema["additionalProperties"]

            if isinstance(additional, (dict, bool)):
                extract_nested(
                    source_id,
                    additional,
                    "additionalProperties",
                )

        # allOf, anyOf, oneOf and Blaze canonicalized names.
        structural_keywords = (
            "allOf",
            "anyOf",
            "oneOf",
            "x-allOf",
            "x-anyOf",
            "x-oneOf",
            "extends",
        )

        for keyword in structural_keywords:
            structural_value = current_schema.get(keyword)

            if isinstance(structural_value, list):
                for index, child_schema in enumerate(structural_value):
                    extract_nested(
                        source_id,
                        child_schema,
                        f"{keyword}/{index}",
                    )

            elif isinstance(structural_value, (dict, bool)):
                extract_nested(
                    source_id,
                    structural_value,
                    keyword,
                )

    # 9. Create all definition nodes first.
    for definition_id, definition in definitions.items():
        add_node(definition_id, definition)

    # 10. Process nested schemas in every definition.
    for definition_id, definition in definitions.items():
        process_schema(str(definition_id), definition)

    # 11. Process the root schema outside definitions.
    # Root references are represented as edges from the root node and are
    # also retained in root_refs for backward compatibility.
    root_schema = {
        key: value
        for key, value in schema.items()
        if key not in {"definitions", "$schema"}
    }

    if root_schema:
        add_node("root", root_schema)
        process_schema("root", root_schema)

    # 12. Return the completed graph.
    return {
        "nodes": nodes,
        "edges": edges,
        "root_refs": root_refs,
    }


def main():
    if len(sys.argv) != 3:
        print(
            "Usage: py extract_graph.py "
            "<canonicalized.json> <graph.json>"
        )
        sys.exit(1)

    input_file = Path(sys.argv[1])
    output_file = Path(sys.argv[2])

    if not input_file.exists():
        print(f"ERROR: Input file not found: {input_file}")
        sys.exit(1)

    try:
        graph = extract_graph(input_file)

    except (OSError, UnicodeError, json.JSONDecodeError, ValueError) as error:
        print(f"ERROR extracting graph: {error}")
        sys.exit(1)

    output_file.parent.mkdir(
        parents=True,
        exist_ok=True,
    )

    try:
        with open(output_file, "w", encoding="utf-8") as file:
            json.dump(
                graph,
                file,
                indent=2,
                ensure_ascii=False,
            )
            file.write("\n")

    except OSError as error:
        print(f"ERROR saving graph: {error}")
        sys.exit(1)

    print(f"Nodes: {len(graph['nodes'])}")
    print(f"Edges: {len(graph['edges'])}")
    print(f"Root references: {len(graph['root_refs'])}")
    print(f"Saved graph: {output_file}")


if __name__ == "__main__":
    main()
