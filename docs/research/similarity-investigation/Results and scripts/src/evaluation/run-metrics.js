const fs = require("fs");
const path = require("path");

const {
  calculateClassification,
  calculateSpearman,
  calculateKendall
} = require("./metrics");

const projectRoot = path.join(__dirname, "../..");

const resultsPath = path.join(
  projectRoot,
  "results/jaccard-results.json"
);

const outputPath = path.join(
  projectRoot,
  "results/evaluation-metrics.json"
);

const data = JSON.parse(
  fs.readFileSync(resultsPath, "utf8")
);

const thresholds = [10, 20, 30, 40, 50, 60, 70, 80, 90];

const thresholdResults = thresholds.map(threshold =>
  calculateClassification(data.results, threshold)
);

const output = {
  dataset_name: data.dataset_name,
  algorithm: data.algorithm,
  total_cases: data.total_cases,

  ranking: {
    spearman: calculateSpearman(data.results),
    kendall: calculateKendall(data.results)
  },

  threshold_evaluation: thresholdResults
};

fs.writeFileSync(
  outputPath,
  JSON.stringify(output, null, 2)
);

console.log("\nEvaluation metrics completed.\n");

console.log("Threshold | Precision | Recall | F1 | Accuracy");

for (const result of thresholdResults) {
  console.log(
    `${result.threshold}% | ` +
    `${result.precision}% | ` +
    `${result.recall}% | ` +
    `${result.f1}% | ` +
    `${result.accuracy}%`
  );
}

console.log("\nRanking metrics:");
console.log("Spearman:", output.ranking.spearman);
console.log("Kendall:", output.ranking.kendall);

console.log("\nSaved:", outputPath);