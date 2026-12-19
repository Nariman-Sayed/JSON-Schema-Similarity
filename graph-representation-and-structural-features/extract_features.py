
import json
import sys
from pathlib import Path
from urllib.parse import unquote
from collections import Counter


# These keywords are represented by graph relationships, not value constraints.
STRUCTURAL_KEYWORDS = {
    "items", "allOf", "anyOf", "oneOf",
    "x-allOf", "x-anyOf", "x-oneOf", "original_type",
}


def canonical_value(value):
    """Convert a feature value into deterministic text."""
    if isinstance(value, (dict, list)):
        return json.dumps(
            value,
            sort_keys=True,
            separators=(",", ":"),
            ensure_ascii=False
        )

    if isinstance(value, bool):
        return str(value).lower()

    if value is None:
        return "null"

    return str(value)


def decode_path_segment(segment):
    """Decode JSON Pointer escaped path segments."""
    return unquote(segment).replace("~1", "/").replace("~0", "~")


def path_segments(path):
    return [
        decode_path_segment(part)
        for part in path.split("/")
        if part
    ]


def add_constraint_features(features, prefix, constraints):
    """Add exact-value tokens, excluding graph-structural keywords."""
    if not isinstance(constraints, dict):
        return

    for name, value in constraints.items():
        if name in STRUCTURAL_KEYWORDS:
            continue

        feature = f"{prefix}:{name}={canonical_value(value)}"
        features[feature] += 1


def extract_features(graph):
    # Counter keeps the occurrence count of every feature.
    features = Counter()

    nodes = graph.get("nodes", [])
    edges = graph.get("edges", [])
    root_refs = graph.get("root_refs", [])

    node_types = {
        str(node.get("id")): node.get("type", "unspecified")
        for node in nodes
    }

    # 1. Node-level features.
    for node in nodes:
        node_type = node.get("type", "unspecified")
        features[f"node:{node_type}"] += 1

        # 2. Properties and metadata stored directly on property schemas.
        properties = node.get("properties", {})

        if isinstance(properties, dict):
            for property_name, property_data in properties.items():
                features[f"property:{property_name}"] += 1

                if isinstance(property_data, dict):
                    property_constraints = {
                        key: value
                        for key, value in property_data.items()
                        if key not in ("$ref", "extends")
                    }

                    add_constraint_features(
                        features,
                        f"property_constraint:{property_name}",
                        property_constraints
                    )

        # 3. Pattern properties.
        pattern_properties = node.get("patternProperties", {})

        if isinstance(pattern_properties, dict):
            for pattern in pattern_properties:
                features[f"pattern_property:{pattern}"] += 1

        # 4. Exact-value constraints.
        constraints = node.get("constraints", {})

        add_constraint_features(
            features,
            "constraint",
            constraints
        )

        # 5. additionalProperties.
        additional = node.get("additionalProperties")

        if additional is True:
            features["additionalProperties:true"] += 1

        elif additional is False:
            features["additionalProperties:false"] += 1

        elif isinstance(additional, dict):
            features["additionalProperties:schema"] += 1

            if "$ref" in additional:
                features["additionalProperties:reference"] += 1

       # elif additional is None:
           # features["additionalProperties:unspecified"] += 1

    # 6. Edge and relationship features.
    relationship_keywords = {
        "extends": "extends",
        "additionalProperties": "additionalProperties",
        "patternProperties": "patternProperties",
        "items": "items",
        "allOf": "allOf",
        "x-allOf": "allOf",
        "anyOf": "anyOf",
        "x-anyOf": "anyOf",
        "oneOf": "oneOf",
        "x-oneOf": "oneOf",
    }

    for edge in edges:
        source_id = str(edge.get("source"))
        target_id = str(edge.get("target"))

        source_type = node_types.get(source_id, "unknown")
        target_type = node_types.get(target_id, "unknown")

        features[f"edge:{source_type}->{target_type}"] += 1

        path = edge.get("path", "")
        segments = path_segments(path)
        decoded_path = "/".join(segments)

        if path:
            features[f"reference_path:{decoded_path}"] += 1

        # 7. Property edge and edge-level property constraints.
        if "properties" in segments:
            index = segments.index("properties")

            if index + 1 < len(segments):
                property_name = segments[index + 1]

                features[f"edge_property:{property_name}"] += 1

                features[
                    f"property_edge:{property_name}:{source_type}->{target_type}"
                ] += 1

                property_constraints = edge.get(
                    "property_constraints", {}
                )

                add_constraint_features(
                    features,
                    f"property_constraint:{property_name}",
                    property_constraints
                )

        # 8. Relationship features.
        for segment, relationship in relationship_keywords.items():
            if segment in segments:
                features[f"relationship:{relationship}"] += 1

        # 9. Graph-link features.
        features[f"reference:{source_type}->{target_type}"] += 1

        edge_label = decoded_path if decoded_path else "unspecified"

        features[
            f"edge_path:{edge_label}:{source_type}->{target_type}"
        ] += 1

    # 10. Root-reference features.
    for root_ref in root_refs:
        target_id = str(root_ref.get("target"))
        target_type = node_types.get(target_id, "unknown")

        features[f"root_reference:{target_type}"] += 1

        root_path = root_ref.get("path", "")

        if root_path:
            decoded_root_path = "/".join(path_segments(root_path))

            features[
                f"root_reference_path:{decoded_root_path}"
            ] += 1

    # Format:
    # One occurrence: node:integer
    # Multiple occurrences: node:integer count=3
    formatted_features = []

    for feature, count in sorted(features.items()):
        if count > 1:
            formatted_features.append(f"{feature} count={count}")
        else:
            formatted_features.append(feature)

    return formatted_features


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
        with open(input_file, "r", encoding="utf-8-sig") as file:
            graph = json.load(file)

        features = extract_features(graph)

        result = {
            "schema_id": input_file.stem,
            "features": features,
            "feature_count": len(features)
        }

        output_file.parent.mkdir(parents=True, exist_ok=True)

        with open(output_file, "w", encoding="utf-8") as file:
            json.dump(
                result,
                file,
                indent=2,
                ensure_ascii=False
            )
            file.write("\n")

        print(f"Distinct features: {len(features)}")
        print(f"Saved to: {output_file}")

    except (OSError, UnicodeError, json.JSONDecodeError) as error:
        print(f"ERROR: {error}")
        sys.exit(1)


if __name__ == "__main__":
    main()
