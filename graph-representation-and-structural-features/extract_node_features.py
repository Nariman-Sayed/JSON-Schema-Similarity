import json
from pathlib import Path
from collections import Counter

BASE = Path("Graph Representation and Structural Features")
GRAPHS_FOLDER = BASE / "Outputs" / "Graphs"
OUTPUT_FOLDER = BASE / "Outputs" / "Features" / "NodeFeatures"
OUTPUT_FOLDER.mkdir(parents=True, exist_ok=True)


def canonical_value(value):
    if isinstance(value, (dict, list)):
        return json.dumps(value, sort_keys=True, ensure_ascii=False)
    if isinstance(value, bool):
        return str(value).lower()
    return str(value)


def add_feature(features, token):
    features[token] += 1


def relationship_name(part):
    return {
        "x-allOf": "allOf", "allOf": "allOf",
        "x-anyOf": "anyOf", "anyOf": "anyOf",
        "x-oneOf": "oneOf", "oneOf": "oneOf",
        "extends": "extends",
        "additionalProperties": "additionalProperties",
        "items": "items",
        "definitions": "definitions",
    }.get(part)


def extract_node_features(graph):
    nodes = graph.get("nodes", [])
    edges = graph.get("edges", [])
    root_refs = graph.get("root_refs", [])

    node_types = {
        str(node["id"]): node.get("type", "unspecified")
        for node in nodes
    }
    counters = {str(node["id"]): Counter() for node in nodes}

    # 1. Features stored directly on each node
    for node in nodes:
        features = counters[str(node["id"])]
        node_type = node.get("type", "unspecified")
        add_feature(features, f"node:{node_type}")

        for key, value in node.get("constraints", {}).items():
            add_feature(features, f"constraint:{key}={canonical_value(value)}")

        for name, prop_schema in node.get("properties", {}).items():
            add_feature(features, f"property:{name}")
            if isinstance(prop_schema, dict):
                for key, value in prop_schema.items():
                    if key in (
                        "extends", "$ref", "properties",
                        "patternProperties", "additionalProperties"
                    ):
                        continue
                    add_feature(
                        features,
                        f"property_constraint:{name}:{key}={canonical_value(value)}"
                    )
                if prop_schema.get("required") is False:
                    add_feature(features, f"optional:{name}")

        for name, schema in node.get("patternProperties", {}).items():
            add_feature(features, f"pattern_property:{name}")
            if isinstance(schema, dict):
                for key, value in schema.items():
                    if key in (
                        "extends", "$ref", "properties",
                        "patternProperties", "additionalProperties"
                    ):
                        continue
                    add_feature(
                        features,
                        f"pattern_property_constraint:{name}:{key}={canonical_value(value)}"
                    )

        additional = node.get("additionalProperties")
        if isinstance(additional, dict):
            add_feature(features, "additionalProperties:schema")
            if "$ref" in additional or "extends" in additional:
                add_feature(features, "additionalProperties:reference")
        elif additional is False:
            add_feature(features, "additionalProperties:false")
        elif additional is True:
            add_feature(features, "additionalProperties:true")

    # 2. Edges and relationships. Each real edge is counted separately,
    # preserving multiple allOf/anyOf/oneOf branches.
    for edge in edges:
        source_id = str(edge.get("source"))
        target_id = str(edge.get("target"))
        if source_id not in counters:
            continue

        features = counters[source_id]
        source_type = node_types.get(source_id, "unknown")
        target_type = node_types.get(target_id, "unknown")
        path = edge.get("path", "")
        parts = path.split("/") if path else []

        add_feature(features, f"edge:{source_type}->{target_type}")
        add_feature(features, f"edge_path:{path}:{source_type}->{target_type}")

        property_name = None
        if "properties" in parts:
            index = parts.index("properties")
            if index + 1 < len(parts):
                property_name = parts[index + 1]
                add_feature(features, f"edge_property:{property_name}")
                add_feature(
                    features,
                    f"property_edge:{property_name}:{source_type}->{target_type}"
                )

        edge_property_name = property_name or (parts[-1] if parts else path)
        for key, value in edge.get("property_constraints", {}).items():
            token = (
                f"property_constraint:{edge_property_name}:"
                f"{key}={canonical_value(value)}"
            )
            # The same property constraint may already have been read from
            # the node's properties object. Do not count that copy again.
            if features[token] == 0:
                add_feature(features, token)

        if "extends" in parts:
            add_feature(features, f"reference:{source_type}->{target_type}")
            add_feature(features, f"reference_path:{path}")

        seen_relationships = set()
        for part in parts:
            relationship = relationship_name(part)
            if relationship and relationship not in seen_relationships:
                add_feature(features, f"relationship:{relationship}")
                seen_relationships.add(relationship)

    # 3. Root references
    for ref in root_refs:
        target_id = str(ref.get("target"))
        if target_id not in counters:
            continue
        features = counters[target_id]
        target_type = node_types.get(target_id, "unknown")
        add_feature(features, f"root_reference:{target_type}")
        add_feature(features, f"root_reference_path:{ref.get('path', '')}")

    # 4. Output records
    results = []
    for node in nodes:
        node_id = str(node["id"])
        counter = counters[node_id]
        results.append({
            "node_id": node_id,
            "node_type": node.get("type", "unspecified"),
            "features": sorted(counter.keys()),
            "feature_counts": dict(sorted(counter.items())),
            "feature_count": len(counter),
            "total_feature_occurrences": sum(counter.values()),
        })
    return results


graph_files = sorted(GRAPHS_FOLDER.glob("*-updated-v2-graph.json"))

if not graph_files:
    print(f"No updated-v2 graph files found in: {GRAPHS_FOLDER}")
else:
    print(f"Found {len(graph_files)} graph file(s).")
    for graph_file in graph_files:
        with open(graph_file, "r", encoding="utf-8-sig") as file:
            graph = json.load(file)

        node_features = extract_node_features(graph)
        output_data = {
            "schema_id": graph_file.stem,
            "node_features": node_features,
            "total_nodes": len(node_features),
            "total_feature_occurrences": sum(
                item["total_feature_occurrences"] for item in node_features
            ),
        }

        output_file = OUTPUT_FOLDER / f"{graph_file.stem}-node-features.json"
        with open(output_file, "w", encoding="utf-8") as file:
            json.dump(output_data, file, indent=2, ensure_ascii=False)

        print(f"Created: {output_file.name} ({len(node_features)} nodes)")

    print("\nNode-level feature extraction completed.")
