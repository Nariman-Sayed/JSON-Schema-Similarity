import json
import sys
from pathlib import Path


def extract_graph(input_file):
    # 1. Read the canonicalized JSON produced by Blaze.
    with open(input_file, "r", encoding="utf-8-sig") as file:
        schema = json.load(file)

    # 2. Get the definitions.
    definitions = schema.get("definitions", {})

    # 3. Create containers for the graph.
    nodes = []
    edges = []
    root_refs = []

    # 4. Create a node for every definition.
    for definition_id, definition in definitions.items():

        # Keep constraints that are not stored separately.
        constraints = {
            key: value
            for key, value in definition.items()
            if key not in {
                "properties",
                "patternProperties",
                "additionalProperties",
                "extends",
                "$ref",
                "type",
            }
        }

        # Preserve the definition's information in its node.
        nodes.append({
            "id": str(definition_id),
            "type": definition.get("type", "unspecified"),
            "properties": definition.get("properties", {}),
            "patternProperties": definition.get("patternProperties", {}),
            "additionalProperties": definition.get("additionalProperties"),
            "constraints": constraints,
        })

    # 5. Recursively find references and record edges.
    def scan(value, source_id=None, path="$"):

        if isinstance(value, dict):
            ref = value.get("$ref")

            # Check whether the reference targets a known definition.
            if isinstance(ref, str) and ref.startswith("#/definitions/"):
                target_id = ref[len("#/definitions/"):]

                if target_id in definitions:
                    if source_id is None:
                        # Reference originating outside definitions.
                        root_refs.append({
                            "target": target_id,
                            "path": path,
                        })
                    else:
                        # Reference originating inside a definition.
                        edges.append({
                            "source": source_id,
                            "target": target_id,
                            "path": path,
                        })

            # Search all child values in this JSON object.
            for key, child in value.items():
                scan(child, source_id, f"{path}/{key}")

        elif isinstance(value, list):
            # Search all elements in this JSON array.
            for index, child in enumerate(value):
                scan(child, source_id, f"{path}/{index}")

    # 6. Extract edges from every definition.
    for definition_id, definition in definitions.items():
        scan(
            definition,
            source_id=str(definition_id),
            path=f"definitions/{definition_id}",
        )

    # 7. Find references outside the definitions.
    for key, value in schema.items():
        if key != "definitions":
            scan(value, source_id=None, path=key)

    # 8. Return the graph.
    return {
        "nodes": nodes,
        "edges": edges,
        "root_refs": root_refs,
    }


def main():
    # Expect an input JSON file and an output graph file.
    if len(sys.argv) != 3:
        print(
            "Usage: py extract_graph.py "
            "<canonicalized.json> <graph.json>"
        )
        sys.exit(1)

    input_file = Path(sys.argv[1])
    output_file = Path(sys.argv[2])

    # Check that the input file exists.
    if not input_file.exists():
        print(f"ERROR: Input file not found: {input_file}")
        sys.exit(1)

    # Extract the graph and handle common input errors.
    try:
        graph = extract_graph(input_file)
    except (OSError, UnicodeError, json.JSONDecodeError) as error:
        print(f"ERROR reading JSON: {error}")
        sys.exit(1)

    # Create the output directory if necessary.
    output_file.parent.mkdir(parents=True, exist_ok=True)

    # Save the graph as UTF-8 JSON.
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

    # Display the result summary.
    print(f"Nodes: {len(graph['nodes'])}")
    print(f"Edges: {len(graph['edges'])}")
    print(f"Root references: {len(graph['root_refs'])}")
    print(f"Saved graph: {output_file}")


if __name__ == "__main__":
    main()