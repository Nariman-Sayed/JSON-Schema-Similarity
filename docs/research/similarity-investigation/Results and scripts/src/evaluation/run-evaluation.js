const fs = require("fs");
const path = require("path");

const { compareSchemas } = require("../baselines/jaccard");

const {
  loadCases,
  loadSchema
} = require("../utils/load-dataset");

function runEvaluation() {
  const dataset = loadCases();

  const results = [];

  console.log("\nStarting Jaccard evaluation...\n");

  for (const testCase of dataset.pairs) {
    try {
      const schemaA = loadSchema(testCase.schema_a);
      const schemaB = loadSchema(testCase.schema_b);

      const scores = compareSchemas(schemaA, schemaB);

      const result = {
        case_id: testCase.id,
        schema_a: testCase.schema_a,
        schema_b: testCase.schema_b,
        expected_relationship: testCase.expected_relationship,
        hypothesis: testCase.hypothesis,
        scores
      };

      results.push(result);

      console.log(
        `${testCase.id}: ${scores.similarity}%`
      );

    } catch (error) {
      console.error(
        `Failed ${testCase.id}: ${error.message}`
      );

      throw error;
    }
  }

  const output = {
    dataset_name: dataset.dataset_name,
    algorithm: "Weighted Jaccard",
    weights: {
      nodes: 0.5,
      edges: 0.3,
      constraints: 0.2
    },
    total_cases: results.length,
    results
  };

  const outputPath = path.join(
    __dirname,
    "../../results/jaccard-results.json"
  );

  fs.mkdirSync(path.dirname(outputPath), {
    recursive: true
  });

  fs.writeFileSync(
    outputPath,
    JSON.stringify(output, null, 2)
  );

  console.log("\nEvaluation completed.");
  console.log(`Total cases: ${results.length}`);
  console.log(`Results saved to: ${outputPath}`);
}

runEvaluation();
