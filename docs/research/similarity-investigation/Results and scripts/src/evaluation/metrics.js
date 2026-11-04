function classifyScore(score, threshold) {
  return score >= threshold ? "related" : "unrelated";
}

function getBinaryLabel(relationship) {
  return relationship === "unrelated" ? "unrelated" : "related";
}

function calculateClassification(results, threshold) {
  let TP = 0;
  let TN = 0;
  let FP = 0;
  let FN = 0;

  const cases = results.map(item => {
    const actual = getBinaryLabel(item.expected_relationship);
    const predicted = classifyScore(item.scores.similarity, threshold);

    if (actual === "related" && predicted === "related") TP++;
    else if (actual === "unrelated" && predicted === "unrelated") TN++;
    else if (actual === "unrelated" && predicted === "related") FP++;
    else FN++;

    return {
      case_id: item.case_id,
      expected: actual,
      predicted,
      score: item.scores.similarity,
      correct: actual === predicted
    };
  });

  const precision = TP + FP === 0 ? 0 : TP / (TP + FP);
  const recall = TP + FN === 0 ? 0 : TP / (TP + FN);
  const f1 = precision + recall === 0
    ? 0
    : 2 * precision * recall / (precision + recall);

  const accuracy = (TP + TN) / results.length;

  return {
    threshold,
    confusion_matrix: { TP, TN, FP, FN },
    precision: +(precision * 100).toFixed(2),
    recall: +(recall * 100).toFixed(2),
    f1: +(f1 * 100).toFixed(2),
    accuracy: +(accuracy * 100).toFixed(2),
    cases
  };
}

function getRanks(values) {
  const sorted = values
    .map((value, index) => ({ value, index }))
    .sort((a, b) => a.value - b.value);

  const ranks = Array(values.length);

  let i = 0;

  while (i < sorted.length) {
    let j = i;

    while (j + 1 < sorted.length &&
           sorted[j + 1].value === sorted[i].value) {
      j++;
    }

    const averageRank = (i + 1 + j + 1) / 2;

    for (let k = i; k <= j; k++) {
      ranks[sorted[k].index] = averageRank;
    }

    i = j + 1;
  }

  return ranks;
}

function pearsonCorrelation(a, b) {
  const meanA = a.reduce((sum, x) => sum + x, 0) / a.length;
  const meanB = b.reduce((sum, x) => sum + x, 0) / b.length;

  let numerator = 0;
  let denominatorA = 0;
  let denominatorB = 0;

  for (let i = 0; i < a.length; i++) {
    const x = a[i] - meanA;
    const y = b[i] - meanB;

    numerator += x * y;
    denominatorA += x * x;
    denominatorB += y * y;
  }

  const denominator = Math.sqrt(denominatorA * denominatorB);

  return denominator === 0 ? null : numerator / denominator;
}

function calculateSpearman(results) {
  const relationshipOrder = {
    unrelated: 0,
    similar: 1,
    very_similar: 2,
    equivalent: 3,
    identical: 4
  };

  const actual = results.map(
    item => relationshipOrder[item.expected_relationship]
  );

  const predicted = results.map(
    item => item.scores.similarity
  );

  return pearsonCorrelation(
    getRanks(actual),
    getRanks(predicted)
  );
}

function calculateKendall(results) {
  const relationshipOrder = {
    unrelated: 0,
    similar: 1,
    very_similar: 2,
    equivalent: 3,
    identical: 4
  };

  let concordant = 0;
  let discordant = 0;
  let tiedActual = 0;
  let tiedPredicted = 0;

  for (let i = 0; i < results.length; i++) {
    for (let j = i + 1; j < results.length; j++) {
      const actualA = relationshipOrder[results[i].expected_relationship];
      const actualB = relationshipOrder[results[j].expected_relationship];

      const predictedA = results[i].scores.similarity;
      const predictedB = results[j].scores.similarity;

      if (actualA === actualB && predictedA === predictedB) continue;
      if (actualA === actualB) {
        tiedActual++;
        continue;
      }
      if (predictedA === predictedB) {
        tiedPredicted++;
        continue;
      }

      if ((actualA - actualB) * (predictedA - predictedB) > 0) {
        concordant++;
      } else {
        discordant++;
      }
    }
  }

  const denominator = Math.sqrt(
    (concordant + discordant + tiedActual) *
    (concordant + discordant + tiedPredicted)
  );

  return denominator === 0
    ? null
    : (concordant - discordant) / denominator;
}

module.exports = {
  calculateClassification,
  calculateSpearman,
  calculateKendall
};
