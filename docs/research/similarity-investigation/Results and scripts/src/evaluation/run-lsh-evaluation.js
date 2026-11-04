const fs = require("fs");
const path = require("path");

const projectRoot = path.join(__dirname, "../..");

const resultsPath = path.join(
  projectRoot,
  "results/jaccard-results.json"
);

const outputPath = path.join(
  projectRoot,
  "results/lsh-evaluation.json"
);

const candidates = [
  ["nested-profile-a", "nested-profile-b"],
  ["person-a", "person-age-minimum-18"],
  ["person-a", "person-age-number"],
  ["person-a", "person-email-added"],
  ["person-a", "person-identical-copy"],
  ["person-a", "person-property-order"],
  ["person-age-minimum-18", "person-identical-copy"],
  ["person-age-minimum-18", "person-property-order"],
  ["person-age-number", "person-identical-copy"],
  ["person-age-number", "person-property-order"],
  ["person-email-added", "person-identical-copy"],
  ["person-email-added", "person-property-order"],
  ["person-identical-copy", "person-property-order"]
];

const schemaCount = 14;

function normalizeFilename(filename) {
  return path.basename(filename, ".json");
}

function pairKey(a, b) {
  const names = [
    normalizeFilename(a),
    normalizeFilename(b)
  ].sort();

  return names.join("::");
}

const data = JSON.parse(
  fs.readFileSync(resultsPath, "utf8")
);

const candidateSet = new Set(
  candidates.map(([a, b]) => pairKey(a, b))
);

const labelledCases = data.results.map(item => {
  const key = pairKey(item.schema_a, item.schema_b);

  return {
    case_id: item.case_id,
    schema_a: item.schema_a,
    schema_b: item.schema_b,
    expected: item.expected_relationship,
    related: item.expected_relationship !== "unrelated",
    retained: candidateSet.has(key)
  };
});

const positiveCases = labelledCases.filter(item => item.related);
const negativeCases = labelledCases.filter(item => !item.related);

const retainedPositive = positiveCases.filter(item => item.retained);
const missedPositive = positiveCases.filter(item => !item.retained);

const retainedNegative = negativeCases.filter(item => item.retained);
const rejectedNegative = negativeCases.filter(item => !item.retained);

const totalPossiblePairs = schemaCount * (schemaCount - 1) / 2;

const candidateRecall = positiveCases.length === 0
  ? 0
  : retainedPositive.length / positiveCases.length;

const negativeRejectionRate = negativeCases.length === 0
  ? 0
  : rejectedNegative.length / negativeCases.length;

const comparisonsAvoided =
  totalPossiblePairs - candidates.length;

const comparisonReduction =
  comparisonsAvoided / totalPossiblePairs;

const output = {
  algorithm: "MinHash LSH",
  configuration: {
    hash_count: 128,
    bands: 16,
    rows_per_band: 8
  },
  dataset: {
    schemas: schemaCount,
    possible_pairs: totalPossiblePairs,
    labelled_cases: labelledCases.length,
    labelled_related: positiveCases.length,
    labelled_unrelated: negativeCases.length
  },
  candidate_generation: {
    candidates_retained: candidates.length,
    comparisons_avoided: comparisonsAvoided,
    comparison_reduction_percent:
      +(comparisonReduction * 100).toFixed(2)
  },
  labelled_evaluation: {
    positive_pairs_retained: retainedPositive.length,
    positive_pairs_missed: missedPositive.length,
    candidate_recall_percent:
      +(candidateRecall * 100).toFixed(2),
    unrelated_pairs_rejected: rejectedNegative.length,
    unrelated_pairs_retained: retainedNegative.length,
    negative_rejection_percent:
      +(negativeRejectionRate * 100).toFixed(2)
  },
  cases: labelledCases,
  missed_positive_cases: missedPositive,
  retained_labelled_unrelated_cases: retainedNegative,
  unlabelled_candidates: candidates.filter(([a, b]) => {
    const key = pairKey(a, b);

    return !labelledCases.some(
      item => pairKey(item.schema_a, item.schema_b) === key
    );
  })
};

fs.writeFileSync(
  outputPath,
  JSON.stringify(output, null, 2)
);

console.log("\nLSH evaluation completed.\n");

console.log("Possible pairs:", totalPossiblePairs);
console.log("Candidates retained:", candidates.length);
console.log("Comparisons avoided:", comparisonsAvoided);
console.log(
  "Comparison reduction:",
  output.candidate_generation.comparison_reduction_percent + "%"
);

console.log(
  "Positive recall:",
  output.labelled_evaluation.candidate_recall_percent + "%"
);

console.log(
  "Unrelated rejection:",
  output.labelled_evaluation.negative_rejection_percent + "%"
);

console.log("\nMissed positive cases:");

for (const item of missedPositive) {
  console.log(
    `${item.case_id}: ${item.schema_a} vs ${item.schema_b}`
  );
}

console.log("\nSaved:", outputPath);
