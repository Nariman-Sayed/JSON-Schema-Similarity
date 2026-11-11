
import json
from pathlib import Path

# Project folders
BASE = Path("Graph Representation and Structural Features")

GRAPHS_FOLDER = BASE / "Outputs" / "Graphs"
OUTPUT_FOLDER = BASE / "Outputs" / "Features" / "NodeFeatures"

OUTPUT_FOLDER.mkdir(parents=True, exist_ok=True)


def extract_node_features(graph):

    nodes = graph.get("nodes", [])
    edges = graph.get("edges", [])
    root_refs = graph.get("root_refs", [])

    # Map node IDs to node types
    node_types = {
        str(node["id"]): node.get("type", "unspecified")
        for node in nodes
    }

    results = []

    for node in nodes:

        node_id = str(node["id"])
        node_type = node.get("type", "unspecified")

        features = set()

        # 1. Node type
        features.add(f"node:{node_type}")

        # 2. Constraints
        for key, value in node.get("constraints", {}).items():
            value_text = json.dumps(
                value, sort_keys=True, ensure_ascii=False
            )
            features.add(f"constraint:{key}={value_text}")

        # 3. Properties
        for name, prop_schema in node.get("properties", {}).items():

            features.add(f"property:{name}")

            if isinstance(prop_schema, dict):
                if prop_schema.get("required") is False:
                    features.add(f"optional:{name}")

        # 4. Additional properties
        additional = node.get("additionalProperties")

        if isinstance(additional, dict):
            features.add("additionalProperties:schema")
        elif additional is False:
            features.add("additionalProperties:false")
        elif additional is True:
            features.add("additionalProperties:true")

        # 5. Outgoing relationships
        for edge in edges:

            if str(edge.get("source")) != node_id:
                continue

            target_id = str(edge.get("target"))
            target_type = node_types.get(target_id, "unknown")

            features.add(
                f"edge:{node_type}->{target_type}"
            )

            path = edge.get("path", "")
            parts = path.split("/")

            if "properties" in parts:
                index = parts.index("properties")

                if index + 1 < len(parts):
                    property_name = parts[index + 1]

                    features.add(
                        f"edge_property:{property_name}"
                    )

                    features.add(
                        f"property_edge:{property_name}:"
                        f"{node_type}->{target_type}"
                    )

            for keyword in (
                "extends",
                "additionalProperties",
                "items",
                "allOf",
                "anyOf",
                "oneOf"
            ):
                if keyword in parts:
                    features.add(f"relationship:{keyword}")

        # 6. Root references
        for ref in root_refs:

            if str(ref.get("target")) == node_id:
                features.add(f"root_reference:{node_type}")

        results.append({
            "node_id": node_id,
            "node_type": node_type,
            "features": sorted(features),
            "feature_count": len(features)
        })

    return results


# Process all graph files
graph_files = sorted(GRAPHS_FOLDER.glob("*_graph.json"))

if not graph_files:
    print("No graph files found. Check the Graphs folder.")
else:

    for graph_file in graph_files:

        with open(graph_file, "r", encoding="utf-8-sig") as file:
            graph = json.load(file)

        node_features = extract_node_features(graph)

        output_data = {
            "schema_id": graph_file.stem.replace("_graph", ""),
            "node_features": node_features
        }

        output_file = OUTPUT_FOLDER / (
            graph_file.stem.replace("_graph", "")
            + "_node_features.json"
        )

        with open(output_file, "w", encoding="utf-8") as file:
            json.dump(
                output_data,
                file,
                indent=2,
                ensure_ascii=False
            )

        print(
            f"Created: {output_file.name} "
            f"({len(node_features)} nodes)"
        )

    print("\nNode-level feature extraction completed.")
