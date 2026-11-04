function extractFeatures(schema) {
  const nodes = new Set();
  const edges = new Set();
  const constraints = new Set();

  function visit(current, path = "$", parentType = null) {
    if (
      !current ||
      typeof current !== "object" ||
      Array.isArray(current)
    ) {
      return;
    }

    const type = current.type || "any";

    nodes.add(`node:${path}:${type}`);

    if (parentType !== null) {
      edges.add(`edge:${parentType}->${path}:${type}`);
    }

    const constraintKeys = [
      "minLength",
      "maxLength",
      "minimum",
      "maximum",
      "exclusiveMinimum",
      "exclusiveMaximum",
      "minItems",
      "maxItems",
      "minProperties",
      "maxProperties",
      "pattern",
      "format",
      "enum",
      "const"
    ];

    for (const key of constraintKeys) {
      if (current[key] !== undefined) {
        constraints.add(
          `constraint:${path}:${key}:${JSON.stringify(current[key])}`
        );
      }
    }

    if (Array.isArray(current.required)) {
      for (const name of current.required) {
        constraints.add(`required:${path}:${name}`);
      }
    }

    if (current.properties) {
      for (const [name, child] of Object.entries(current.properties)) {
        const childPath = `${path}.${name}`;

        nodes.add(`property:${childPath}`);
        edges.add(`property-edge:${path}->${childPath}`);

        visit(child, childPath, type);
      }
    }

    if (
      current.items &&
      typeof current.items === "object"
    ) {
      const childPath = `${path}[]`;

      nodes.add(`items:${childPath}`);
      edges.add(`items-edge:${path}->${childPath}`);

      visit(current.items, childPath, type);
    }

    if (current.$defs) {
      for (const [name, child] of Object.entries(current.$defs)) {
        const childPath = `${path}.$defs.${name}`;

        nodes.add(`definition:${childPath}`);
        edges.add(`definition-edge:${path}->${childPath}`);

        visit(child, childPath, type);
      }
    }

    if (current.definitions) {
      for (const [name, child] of Object.entries(current.definitions)) {
        const childPath = `${path}.definitions.${name}`;

        nodes.add(`definition:${childPath}`);
        edges.add(`definition-edge:${path}->${childPath}`);

        visit(child, childPath, type);
      }
    }
  }

  visit(schema);

  return { nodes, edges, constraints };
}

function jaccard(setA, setB) {
  const union = new Set([...setA, ...setB]);

  if (union.size === 0) {
    return 1;
  }

  let shared = 0;

  for (const item of setA) {
    if (setB.has(item)) {
      shared++;
    }
  }

  return shared / union.size;
}



function compareSchemas(schemaA, schemaB) {
  const featuresA = extractFeatures(schemaA);
  const featuresB = extractFeatures(schemaB);

  const nodeSimilarity = jaccard(
    featuresA.nodes,
    featuresB.nodes
  );

  const edgeSimilarity = jaccard(
    featuresA.edges,
    featuresB.edges
  );

  const bothHaveNoConstraints =
    featuresA.constraints.size === 0 &&
    featuresB.constraints.size === 0;

  let constraintSimilarity;

  if (bothHaveNoConstraints) {
    constraintSimilarity = 0;
  } else {
    constraintSimilarity = jaccard(
      featuresA.constraints,
      featuresB.constraints
    );
  }


  let similarity;

  if (bothHaveNoConstraints) {
    similarity =
      (0.5 / 0.8) * nodeSimilarity +
      (0.3 / 0.8) * edgeSimilarity;
  } else {
    similarity =
      0.5 * nodeSimilarity +
      0.3 * edgeSimilarity +
      0.2 * constraintSimilarity;
  }

  return {
    nodeSimilarity: +(nodeSimilarity * 100).toFixed(2),
    edgeSimilarity: +(edgeSimilarity * 100).toFixed(2),
    constraintSimilarity: +(constraintSimilarity * 100).toFixed(2),
    similarity: +(similarity * 100).toFixed(2)
  };
}


module.exports = {
  extractFeatures,
  jaccard,
  compareSchemas
};
