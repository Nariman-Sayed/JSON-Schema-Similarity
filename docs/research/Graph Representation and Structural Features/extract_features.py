
import json
import sys
from pathlib import Path
from urllib.parse import unquote


def canonical_value(value):
    """Convert a constraint value into deterministic text."""
    if isinstance(value, (dict, list)):
        return json.dumps(
            value,
            sort_keys=True,
            separators=(",", ":"),
            ensure_ascii=False
        )

    if isinstance(value, bool):
        return str(value).lower()

    return str(value)


def decode_path_segment(segment):
    """Decode JSON Pointer escaped property names."""
    return unquote(segment).replace("~1", "/").replace("~0", "~")


def extract_features(graph):
    features = set()

    nodes = graph.get("nodes", [])
    edges = graph.get("edges", [])
    root_refs = graph.get("root_refs", [])

    # Map node IDs to node types.
    node_types = {
        str(node["id"]): node.get("type", "unspecified")
        for node in nodes
    }

    # 1. Extract node features.
    for node in nodes:
        node_type = node.get("type", "unspecified")
        features.add(f"node:{node_type}")

        # 2. Extract property names and property metadata.
        for property_name, property_data in node.get(
            "properties", {}
        ).items():

            features.add(f"property:{property_name}")

            if isinstance(property_data, dict):
                if property_data.get("required") is True:
                    features.add(
                        f"required:{property_name}"
                    )

                if property_data.get("required") is False:
                    features.add(
                        f"optional:{property_name}"
                    )

        # 3. Extract pattern properties.
        for pattern in node.get("patternProperties", {}):
            features.add(f"pattern_property:{pattern}")

        # 4. Extract constraints.
        for constraint_name, constraint_value in (
            node.get("constraints", {}).items()
        ):
            value = canonical_value(constraint_value)

            features.add(
                f"constraint:{constraint_name}={value}"
            )

        # 5. Extract additionalProperties information.
        additional = node.get("additionalProperties")

        if additional is True:
            features.add("additionalProperties:allowed")

        elif additional is False:
            features.add("additionalProperties:forbidden")

        elif isinstance(additional, dict):
            features.add("additionalProperties:schema")

    # 6. Extract edge and relationship features.
    for edge in edges:
        source_id = str(edge.get("source"))
        target_id = str(edge.get("target"))

        source_type = node_types.get(source_id, "unknown")
        target_type = node_types.get(target_id, "unknown")

        features.add(
            f"edge:{source_type}->{target_type}"
        )

        path = edge.get("path", "")
        segments = [
            decode_path_segment(part)
            for part in path.split("/")
            if part
        ]

        # Identify the property associated with the edge.
        property_name = None

        if "properties" in segments:
            index = segments.index("properties")

            if index + 1 < len(segments):
                property_name = segments[index + 1]

                features.add(
                    f"edge_property:{property_name}"
                )

                features.add(
                    f"property_edge:{property_name}:"
                    f"{source_type}->{target_type}"
                )

        # Identify the relationship type.
        if "extends" in segments:
            features.add("relationship:extends")

        if "additionalProperties" in segments:
            features.add("relationship:additionalProperties")

        if "patternProperties" in segments:
            features.add("relationship:patternProperties")

        features.add(
            f"reference:{source_type}->{target_type}"
        )

    # 7. Extract root reference features.
    for root_ref in root_refs:
        target_id = str(root_ref.get("target"))
        target_type = node_types.get(target_id, "unknown")

        features.add(f"root_reference:{target_type}")

    # Return unique and consistently ordered tokens.
    return sorted(features)


def main():
    if len(sys.argv) != 3:
        print(
            "Usage: py extract_features.py "
            "<graph.json> <features.json>"
        )
        sys.exit(1)

    input_file = Path(sys.argv[1])
    output_file = Path(sys.argv[2])

    if not input_file.exists():
        print(f"ERROR: Graph file not found: {input_file}")
        sys.exit(1)

    try:
        with open(
            input_file, "r", encoding="utf-8-sig"
        ) as file:
            graph = json.load(file)

        features = extract_features(graph)

        result = {
            "schema_id": input_file.stem,
            "features": features,
            "feature_count": len(features)
        }

        output_file.parent.mkdir(
            parents=True, exist_ok=True
        )

        with open(
            output_file, "w", encoding="utf-8"
        ) as file:
            json.dump(
                result,
                file,
                indent=2,
                ensure_ascii=False
            )
            file.write("\n")

        print(f"Features extracted: {len(features)}")
        print(f"Saved to: {output_file}")

    except (OSError, UnicodeError, json.JSONDecodeError) as error:
        print(f"ERROR: {error}")
        sys.exit(1)


if __name__ == "__main__":
    main()
