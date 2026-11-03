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
  "results/cross-algorithm-comparison.json"
);

const baseline = JSON.parse(
  fs.readFileSync(resultsPath, "utf8")
);


const fingerprintScores = {
  "address-inline.json::address-ref.json": {
    minhash: 26,
    simhash: 67
  },

  "nested-profile-a.json::nested-profile-b.json": {
    minhash: 91,
    simhash: 84
  },

  "person-a.json::person-age-minimum-18.json": {
    minhash: 92,
    simhash: 91
  },

  "person-a.json::person-age-number.json": {
    minhash: 77,
    simhash: 91
  },

  "person-a.json::person-age-removed.json": {
    minhash: 74,
    simhash: 84
  },

  "person-a.json::person-email-added.json": {
    minhash: 59,
    simhash: 85
  },

  "person-a.json::person-fullname-renamed.json": {
    minhash: 61,
    simhash: 73
  },

  "person-a.json::person-identical-copy.json": {
    minhash: 100,
    simhash: 100
  },

  "person-a.json::person-property-order.json": {
    minhash: 100,
    simhash: 100
  },

  "person-a.json::product.json": {
    minhash: 12,
    simhash: 60
  },

  "event.json::product.json": {
    minhash: 9,
    simhash: 50
  }
};

function pairKey(a, b) {
  return [a, b].sort().join("::");
}

const algorithms = {
  "Weighted Jaccard": item => item.scores.similarity,
  "MinHash-128": item =>
    fingerprintScores[pairKey(item.schema_a, item.schema_b)].minhash,
  "SimHash-128": item =>
    fingerprintScores[pairKey(item.schema_a, item.schema_b)].simhash
};

const thresholds = [10, 20, 30, 40, 50, 60, 70, 80, 90];

const comparison = {};

for (const [algorithm, getScore] of Object.entries(algorithms)) {
  const algorithmResults = baseline.results.map(item => ({
    ...item,
    scores: {
      similarity: getScore(item)
    }
  }));

  comparison[algorithm] = {
    ranking: {
      spearman: calculateSpearman(algorithmResults),
      kendall: calculateKendall(algorithmResults)
    },

    threshold_evaluation: thresholds.map(threshold =>
      calculateClassification(algorithmResults, threshold)
    )
  };
}

const output = {
  dataset_name: baseline.dataset_name,
  total_cases: baseline.total_cases,
  score_source: {
    "Weighted Jaccard": "Jaccard JavaScript baseline",
    "MinHash-128": "reported fingerprinting results",
    "SimHash-128": "reported fingerprinting results"
  },
  comparison
};

fs.writeFileSync(
  outputPath,
  JSON.stringify(output, null, 2)
);

console.log("\nCross-algorithm evaluation completed.\n");

for (const [algorithm, result] of Object.entries(comparison)) {
  console.log(`\n${algorithm}`);

  console.log(
    "Spearman:",
    result.ranking.spearman?.toFixed(4)
  );

  console.log(
    "Kendall:",
    result.ranking.kendall?.toFixed(4)
  );

  console.log("\nThreshold | Precision | Recall | F1 | Accuracy");

  for (const item of result.threshold_evaluation) {
    console.log(
      `${item.threshold}% | ` +
      `${item.precision}% | ` +
      `${item.recall}% | ` +
      `${item.f1}% | ` +
      `${item.accuracy}%`
    );
  }
}

console.log("\nSaved:", outputPath);
