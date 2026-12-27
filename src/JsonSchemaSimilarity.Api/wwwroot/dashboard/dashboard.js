"use strict";

const REVIEWER_STORAGE_KEY = "review-dashboard:reviewer";
const DECISIONS_STORAGE_KEY = "review-dashboard:decisions";
const SAMPLE_REPORT_URL = "/dashboard/sample-report.json";
const SAMPLE_REPORT_NAME = "sample-report.json (small test dataset)";

const DECISION_BUTTONS = [
  ["decision-same", "same"],
  ["decision-near-duplicate", "near-duplicate"],
  ["decision-different", "different"],
  ["decision-unsure", "unsure"]
];
const DECISION_VALUES = DECISION_BUTTONS.map(([, value]) => value);

const RUN_FIELDS = [
  "algorithm",
  "granularity",
  "canonicalize",
  "threshold",
  "inputFolder",
  "fileCount",
  "fingerprintedCount",
  "failedCount",
  "comparedPairs",
  "incomparablePairs",
  "repoCommit",
  "blazeCommit"
];

const NEWLINE_PATTERN = /\r\n|\r|\n/;
const SCORE_BUCKETS = [
  { label: "0-19", min: 0, max: 20 },
  { label: "20-39", min: 20, max: 40 },
  { label: "40-59", min: 40, max: 60 },
  { label: "60-79", min: 60, max: 80 },
  { label: "80-100", min: 80, max: 101 }
];

const state = {
  reports: [],
  selectedIndex: -1,
  pairIndex: null,
  reviewer: "",
  decisions: {}
};

function byId(id) {
  return document.getElementById(id);
}

function loadStored(key, fallback) {
  try {
    const raw = window.localStorage.getItem(key);
    if (raw === null) {
      return fallback;
    }
    return JSON.parse(raw);
  } catch {
    return fallback;
  }
}

function saveStored(key, value) {
  try {
    window.localStorage.setItem(key, JSON.stringify(value));
    return true;
  } catch {
    return false;
  }
}

function showError(message) {
  const output = byId("error-output");
  output.textContent = message;
  output.hidden = false;
}

function clearError() {
  const output = byId("error-output");
  output.textContent = "";
  output.hidden = true;
}

function showStatus(message) {
  const output = byId("import-status");
  output.textContent = message;
  output.hidden = false;
}

function clearStatus() {
  const output = byId("import-status");
  output.textContent = "";
  output.hidden = true;
}

function describeValue(value) {
  if (value === undefined) {
    return "?";
  }
  return String(value);
}

function normalizePair(pair) {
  if (!pair || typeof pair !== "object") {
    return null;
  }
  if (typeof pair.left !== "string" || typeof pair.right !== "string") {
    return null;
  }
  return {
    left: pair.left,
    right: pair.right,
    score: typeof pair.score === "number" && Number.isFinite(pair.score) ? pair.score : null
  };
}

function parseReport(text, name) {
  let parsed;
  try {
    parsed = JSON.parse(text);
  } catch (err) {
    return { error: `Could not parse ${name} as JSON: ${err.message}` };
  }

  if (!parsed || typeof parsed !== "object" || Array.isArray(parsed)) {
    return { error: `${name} does not contain a report object.` };
  }

  if (parsed.formatVersion !== 1) {
    const found = parsed.formatVersion === undefined ? "missing" : String(parsed.formatVersion);
    return { error: `${name} has formatVersion ${found}. This dashboard only reads formatVersion 1.` };
  }

  if (!parsed.run || typeof parsed.run !== "object" || Array.isArray(parsed.run)) {
    return { error: `${name} has no run object.` };
  }

  if (!Array.isArray(parsed.pairs)) {
    return { error: `${name} has no pairs array.` };
  }

  const schemaText = parsed.schemaText &&
    typeof parsed.schemaText === "object" &&
    !Array.isArray(parsed.schemaText)
    ? parsed.schemaText
    : {};

  return {
    report: {
      name,
      note: typeof parsed.note === "string" ? parsed.note : "",
      run: parsed.run,
      failures: Array.isArray(parsed.failures) ? parsed.failures : [],
      schemas: Array.isArray(parsed.schemas) ? parsed.schemas : [],
      pairs: parsed.pairs.map(normalizePair).filter(Boolean),
      schemaText
    }
  };
}

function currentReport() {
  return state.selectedIndex >= 0 ? state.reports[state.selectedIndex] : null;
}

function currentPair() {
  const report = currentReport();
  if (!report || state.pairIndex === null || state.pairIndex >= report.pairs.length) {
    return null;
  }
  return report.pairs[state.pairIndex];
}

async function handleReportFiles(event) {
  clearError();
  clearStatus();
  const input = event.target;
  const files = Array.from(input.files || []);
  input.value = "";

  if (files.length === 0) {
    return;
  }

  let lastLoaded = -1;
  for (const file of files) {
    try {
      const text = await file.text();
      const result = parseReport(text, file.name);
      if (result.error) {
        showError(result.error);
        continue;
      }
      state.reports.push(result.report);
      lastLoaded = state.reports.length - 1;
    } catch (err) {
      showError(`Could not read ${file.name}: ${err.message}`);
    }
  }

  if (lastLoaded >= 0) {
    selectReport(lastLoaded);
  } else {
    refreshReportSelect();
  }
}

function refreshReportSelect() {
  const select = byId("report-select");
  select.replaceChildren();

  if (state.reports.length === 0) {
    const option = document.createElement("option");
    option.value = "";
    option.textContent = "No reports loaded.";
    select.appendChild(option);
    return;
  }

  state.reports.forEach((report, index) => {
    const option = document.createElement("option");
    option.value = String(index);
    const algorithm = typeof report.run.algorithm === "string" ? report.run.algorithm : "?";
    const granularity = typeof report.run.granularity === "string" ? report.run.granularity : "?";
    const canonicalize = report.run.canonicalize === true
      ? " / canonicalize on"
      : report.run.canonicalize === false
        ? " / canonicalize off"
        : "";
    option.textContent = `${report.name} — ${algorithm} / ${granularity}${canonicalize}`;
    select.appendChild(option);
  });

  select.value = String(state.selectedIndex);
}

function selectReport(index) {
  state.selectedIndex = index;
  state.pairIndex = null;
  refreshReportSelect();
  renderReport();
}

async function loadSampleReport() {
  clearError();
  clearStatus();

  try {
    const response = await fetch(SAMPLE_REPORT_URL);
    if (!response.ok) {
      showError(`Could not load the sample report (HTTP ${response.status}).`);
      return;
    }

    const text = await response.text();
    const result = parseReport(text, SAMPLE_REPORT_NAME);
    if (result.error) {
      showError(result.error);
      return;
    }

    state.reports.push(result.report);
    selectReport(state.reports.length - 1);
    showStatus("Loaded sample report from a small test dataset. It is not a benchmark result.");
  } catch (err) {
    showError(`Could not load the sample report: ${err.message}`);
  }
}

function renderReport() {
  renderNote();
  renderSummary();
  renderRunMetadata();
  renderFailures();
  renderDistribution();
  renderPairs();
  renderPairView();
  renderDecidedCount();
}

function renderNote() {
  const report = currentReport();
  const output = byId("report-note");
  if (report && report.note) {
    output.textContent = report.note;
    output.hidden = false;
  } else {
    output.textContent = "";
    output.hidden = true;
  }
}

function renderSummary() {
  const report = currentReport();
  const schemasValue = byId("summary-schemas");
  const schemasMeta = byId("summary-schemas-meta");
  const pairsValue = byId("summary-pairs");
  const pairsMeta = byId("summary-pairs-meta");
  const failuresValue = byId("summary-failures");
  const failuresMeta = byId("summary-failures-meta");

  byId("report-overview").hidden = report === null;
  if (!report) {
    schemasValue.textContent = "-";
    schemasMeta.textContent = "No report loaded.";
    pairsValue.textContent = "-";
    pairsMeta.textContent = "No report loaded.";
    failuresValue.textContent = "-";
    failuresMeta.textContent = "No report loaded.";
    return;
  }

  const fileCount = typeof report.run.fileCount === "number" ? report.run.fileCount : null;
  const fingerprinted = typeof report.run.fingerprintedCount === "number" ? report.run.fingerprintedCount : null;
  schemasValue.textContent = fileCount === null ? String(report.schemas.length) : String(fileCount);
  schemasMeta.textContent = fingerprinted === null
    ? `${report.schemas.length} schema entries in report`
    : `${fingerprinted} fingerprinted`;

  const comparedPairs = typeof report.run.comparedPairs === "number" ? report.run.comparedPairs : null;
  const incomparable = typeof report.run.incomparablePairs === "number" ? report.run.incomparablePairs : 0;
  pairsValue.textContent = comparedPairs === null ? String(report.pairs.length) : String(comparedPairs);
  pairsMeta.textContent = `${report.pairs.length} listed, ${incomparable} incomparable`;

  const failedCount = typeof report.run.failedCount === "number" ? report.run.failedCount : report.failures.length;
  failuresValue.textContent = String(failedCount);
  failuresMeta.textContent = failedCount === 0 ? "No processing failures" : (report.failures.length + ' ' + (report.failures.length === 1 ? 'failure detail' : 'failure details') + ' listed');
}

function renderRunMetadata() {
  const dl = byId("run-metadata");
  dl.replaceChildren();

  const report = currentReport();
  if (!report) {
    return;
  }

  for (const field of RUN_FIELDS) {
    if (!Object.prototype.hasOwnProperty.call(report.run, field)) {
      continue;
    }
    const dt = document.createElement("dt");
    dt.textContent = field;
    const dd = document.createElement("dd");
    dd.textContent = describeValue(report.run[field]);
    dl.appendChild(dt);
    dl.appendChild(dd);
  }
}

function renderFailures() {
  const list = byId("failures-list");
  list.replaceChildren();

  const report = currentReport();
  if (!report) {
    return;
  }

  if (report.failures.length === 0) {
    const item = document.createElement("li");
    item.textContent = "No failures reported.";
    list.appendChild(item);
    return;
  }

  for (const failure of report.failures) {
    const item = document.createElement("li");
    const id = failure && typeof failure.id === "string" ? failure.id : "?";
    const reason = failure && typeof failure.reason === "string" ? failure.reason : "No reason given.";
    item.textContent = `${id}: ${reason}`;
    list.appendChild(item);
  }
}

function renderDistribution() {
  const container = byId("score-distribution");
  const totalLabel = byId("distribution-total");
  container.replaceChildren();

  const report = currentReport();
  if (!report) {
    totalLabel.textContent = "";
    return;
  }

  const counts = SCORE_BUCKETS.map((bucket) => ({ label: bucket.label, count: 0 }));
  let unknown = 0;
  for (const pair of report.pairs) {
    if (typeof pair.score !== "number" || !Number.isFinite(pair.score)) {
      unknown += 1;
      continue;
    }
    const score = pair.score;
    const bucketIndex = SCORE_BUCKETS.findIndex((bucket) => score >= bucket.min && score < bucket.max);
    const safeIndex = bucketIndex === -1 ? counts.length - 1 : bucketIndex;
    counts[safeIndex].count += 1;
  }

  if (unknown > 0) {
    counts.push({ label: "Unknown", count: unknown });
  }

  const maxCount = Math.max(1, ...counts.map((item) => item.count));
  const scoredCount = report.pairs.length - unknown;
  totalLabel.textContent = `${scoredCount} scored pair(s) from report`;

  for (const item of counts) {
    const row = document.createElement("div");
    row.className = "dist-row";

    const label = document.createElement("div");
    label.className = "dist-label";
    label.textContent = item.label;

    const track = document.createElement("div");
    track.className = "dist-track";
    track.setAttribute("role", "img");
    track.setAttribute("aria-label", `${item.label}: ${item.count} pairs`);

    const bar = document.createElement("div");
    bar.className = "dist-bar";
    const width = item.count === 0 ? 0 : (item.count / maxCount) * 100;
    bar.style.width = `${width}%`;
    track.appendChild(bar);

    const count = document.createElement("div");
    count.className = "dist-count";
    count.textContent = String(item.count);

    row.append(label, track, count);
    container.appendChild(row);
  }
}

function pairMatchesFilters(pair, minScore, idFilter) {
  if (pair.score === null || pair.score < minScore) {
    return false;
  }
  if (idFilter === "") {
    return true;
  }
  return pair.left.toLowerCase().includes(idFilter) ||
    pair.right.toLowerCase().includes(idFilter);
}

function renderPairs() {
  const body = byId("pairs-body");
  body.replaceChildren();

  const report = currentReport();
  byId("pairs-section").hidden = report === null;
  if (!report) {
    byId("pairs-shown").textContent = "";
    return;
  }

  const parsedMin = Number(byId("min-score").value);
  const minScore = Number.isFinite(parsedMin) ? Math.min(Math.max(parsedMin, 0), 100) : 0;
  const idFilter = byId("id-filter").value.trim().toLowerCase();
  let shown = 0;

  report.pairs.forEach((pair, index) => {
    if (!pairMatchesFilters(pair, minScore, idFilter)) {
      return;
    }
    shown += 1;

    const row = document.createElement("tr");
    row.tabIndex = 0;

    const rankCell = document.createElement("td");
    rankCell.textContent = String(index + 1);

    const leftCell = document.createElement("td");
    leftCell.textContent = pair.left;

    const rightCell = document.createElement("td");
    rightCell.textContent = pair.right;

    const scoreCell = document.createElement("td");
    scoreCell.className = "score-cell";
    const scoreInner = document.createElement("div");
    scoreInner.className = "score-cell-inner";
    const scoreValue = document.createElement("span");
    scoreValue.className = "score-value";
    scoreValue.textContent = pair.score === null ? "?" : String(pair.score);
    const scoreTrack = document.createElement("span");
    scoreTrack.className = "score-bar-track";
    scoreTrack.setAttribute("aria-hidden", "true");
    const scoreFill = document.createElement("span");
    scoreFill.className = "score-bar-fill";
    const width = typeof pair.score === "number" ? Math.max(0, Math.min(100, pair.score)) : 0;
    scoreFill.style.width = `${width}%`;
    scoreTrack.appendChild(scoreFill);
    scoreInner.append(scoreValue, scoreTrack);
    scoreCell.appendChild(scoreInner);

    const decisionCell = document.createElement("td");
    const decisionBadge = document.createElement("span");
    const decisionLabel = pairDecisionLabel(report, pair);
    decisionBadge.className = decisionLabel === "-" ? "decision-badge is-empty" : "decision-badge";
    decisionBadge.textContent = decisionLabel;
    decisionCell.appendChild(decisionBadge);

    row.append(rankCell, leftCell, rightCell, scoreCell, decisionCell);
    if (index === state.pairIndex) {
      row.classList.add("selected");
    }

    const open = () => openPair(index);
    row.addEventListener("click", open);
    row.addEventListener("keydown", (event) => {
      if (event.key === "Enter" || event.key === " ") {
        event.preventDefault();
        open();
      }
    });

    body.appendChild(row);
  });

  byId("pairs-shown").textContent = `Showing ${shown} of ${report.pairs.length} pairs.`;
}

function openPair(index) {
  state.pairIndex = index;
  renderPairs();
  renderPairView();
}

function renderPairView() {
  const section = byId("pair-view");
  const report = currentReport();
  const pair = currentPair();

  section.hidden = pair === null;
  if (!pair) {
    return;
  }

  byId("pair-title").textContent = `${pair.left} vs ${pair.right}`;
  byId("pair-score").textContent = pair.score === null ? "?" : String(pair.score);
  byId("left-pane-title").textContent = `Left: ${pair.left}`;
  byId("right-pane-title").textContent = `Right: ${pair.right}`;

  const leftText = report.schemaText[pair.left];
  const rightText = report.schemaText[pair.right];
  renderSchemaLines("left-pane", pair.left, leftText, rightText, "left");
  renderSchemaLines("right-pane", pair.right, rightText, leftText, "right");

  const entry = decisionEntry(state.reviewer, report, pair);
  byId("decision-note").value = entry && typeof entry.note === "string" ? entry.note : "";
  renderDecisionButtons();
}

function renderSchemaLines(paneId, schemaId, text, otherText, side) {
  const pane = byId(paneId);
  pane.replaceChildren();

  if (typeof text !== "string") {
    const message = document.createElement("p");
    message.className = "pane-message";
    message.textContent = `No schema text for ${schemaId} in this report.`;
    pane.appendChild(message);
    return;
  }

  const hasOther = typeof otherText === "string";
  const otherLines = new Set();
  if (hasOther) {
    for (const line of otherText.split(NEWLINE_PATTERN)) {
      const trimmed = line.trim();
      if (trimmed) {
        otherLines.add(trimmed);
      }
    }
  }

  const lines = text.split(NEWLINE_PATTERN);
  lines.forEach((line, index) => {
    const row = document.createElement("div");
    const trimmed = line.trim();
    const isDifferent = hasOther && trimmed && !otherLines.has(trimmed);
    row.className = "schema-line";

    const lineNo = document.createElement("span");
    lineNo.className = "line-no";
    lineNo.textContent = String(index + 1);

    const marker = document.createElement("span");
    marker.className = "line-marker";

    const content = document.createElement("span");
    content.className = "line-text";
    content.textContent = line;

    if (isDifferent) {
      if (side === "right") {
        row.className = "schema-line diff-add";
        marker.textContent = "+";
        marker.setAttribute("aria-label", "Line only in right schema");
      } else {
        row.className = "schema-line diff-del";
        marker.textContent = "-";
        marker.setAttribute("aria-label", "Line only in left schema");
      }
    } else {
      marker.textContent = " ";
    }

    row.append(lineNo, marker, content);
    pane.appendChild(row);
  });
}

function decisionKey(reviewer, report, pair) {
  return JSON.stringify([
    reviewer,
    typeof report.run.algorithm === "string" ? report.run.algorithm : "",
    typeof report.run.granularity === "string" ? report.run.granularity : "",
    pair.left,
    pair.right
  ]);
}

function decisionEntry(reviewer, report, pair) {
  const entry = state.decisions[decisionKey(reviewer, report, pair)];
  return entry && typeof entry === "object" ? entry : null;
}

function pairDecisionLabel(report, pair) {
  const entry = decisionEntry(state.reviewer, report, pair);
  return entry && typeof entry.decision === "string" ? entry.decision : "-";
}

function setReviewer(event) {
  state.reviewer = event.target.value;
  if (!saveStored(REVIEWER_STORAGE_KEY, state.reviewer)) {
    showError("Could not save the reviewer name. Storage may be unavailable; decisions will not survive a reload.");
  }
  renderPairs();
  renderDecisionButtons();
  renderDecidedCount();
}

function handleDecision(decision) {
  const report = currentReport();
  const pair = currentPair();
  if (!report || !pair) {
    return;
  }

  state.decisions[decisionKey(state.reviewer, report, pair)] = {
    decision,
    note: byId("decision-note").value
  };
  if (!saveStored(DECISIONS_STORAGE_KEY, state.decisions)) {
    showError("Could not save the decision. Storage may be unavailable.");
  }

  renderPairs();
  renderDecisionButtons();
  renderDecidedCount();
}

function renderDecisionButtons() {
  const report = currentReport();
  const pair = currentPair();
  const entry = pair ? decisionEntry(state.reviewer, report, pair) : null;
  const current = entry && typeof entry.decision === "string" ? entry.decision : "";

  for (const [buttonId, value] of DECISION_BUTTONS) {
    byId(buttonId).setAttribute("aria-pressed", value === current ? "true" : "false");
  }
}

function renderDecidedCount() {
  const output = byId("decided-count");
  const report = currentReport();
  if (!report) {
    output.textContent = "";
    return;
  }

  const decided = report.pairs
    .filter((pair) => decisionEntry(state.reviewer, report, pair) !== null)
    .length;
  const reviewerLabel = state.reviewer === "" ? "an unnamed reviewer" : `reviewer ${state.reviewer}`;
  output.textContent = `Decided ${decided} of ${report.pairs.length} pairs for ${reviewerLabel}.`;
}

function exportDecisions() {
  clearStatus();
  clearError();

  const list = [];
  for (const [key, entry] of Object.entries(state.decisions)) {
    let parts;
    try {
      parts = JSON.parse(key);
    } catch {
      continue;
    }
    if (!Array.isArray(parts) || parts.length !== 5) {
      continue;
    }
    if (!entry || typeof entry !== "object") {
      continue;
    }
    const [reviewer, algorithm, granularity, left, right] = parts;
    if (typeof reviewer !== "string" || typeof algorithm !== "string" ||
      typeof granularity !== "string" || typeof left !== "string" ||
      typeof right !== "string") {
      continue;
    }
    list.push({
      reviewer,
      algorithm,
      granularity,
      left,
      right,
      decision: typeof entry.decision === "string" ? entry.decision : "",
      note: typeof entry.note === "string" ? entry.note : ""
    });
  }

  const payload = { formatVersion: 1, decisions: list };
  const blob = new Blob([JSON.stringify(payload, null, 2)], { type: "application/json" });
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = "review-decisions.json";
  document.body.appendChild(link);
  link.click();
  link.remove();
  URL.revokeObjectURL(url);

  showStatus(`Exported ${list.length} decisions to review-decisions.json.`);
}

async function handleDecisionImport(event) {
  clearStatus();
  clearError();

  const input = event.target;
  const file = input.files && input.files[0];
  input.value = "";
  if (!file) {
    return;
  }

  let parsed;
  try {
    const text = await file.text();
    parsed = JSON.parse(text);
  } catch (err) {
    showError(`Could not read ${file.name} as JSON: ${err.message}`);
    return;
  }

  if (!parsed || typeof parsed !== "object" || Array.isArray(parsed)) {
    showError(`${file.name} does not contain a decisions object.`);
    return;
  }

  if (parsed.formatVersion !== 1) {
    const found = parsed.formatVersion === undefined ? "missing" : String(parsed.formatVersion);
    showError(`${file.name} has formatVersion ${found}. This dashboard only imports formatVersion 1.`);
    return;
  }

  if (!Array.isArray(parsed.decisions)) {
    showError(`${file.name} has no decisions array.`);
    return;
  }

  let imported = 0;
  let skipped = 0;
  for (const entry of parsed.decisions) {
    if (!entry || typeof entry !== "object" ||
      typeof entry.reviewer !== "string" ||
      typeof entry.algorithm !== "string" ||
      typeof entry.granularity !== "string" ||
      typeof entry.left !== "string" ||
      typeof entry.right !== "string" ||
      typeof entry.decision !== "string" ||
      !DECISION_VALUES.includes(entry.decision)) {
      skipped += 1;
      continue;
    }
    const key = JSON.stringify([
      entry.reviewer, entry.algorithm, entry.granularity, entry.left, entry.right
    ]);
    state.decisions[key] = {
      decision: entry.decision,
      note: typeof entry.note === "string" ? entry.note : ""
    };
    imported += 1;
  }

  if (!saveStored(DECISIONS_STORAGE_KEY, state.decisions)) {
    showError("Decisions were merged in this page but could not be saved. Storage may be unavailable.");
  }

  renderPairs();
  renderDecisionButtons();
  renderDecidedCount();
  showStatus(`Imported ${imported} decisions, skipped ${skipped} entries from ${file.name}.`);
}

document.addEventListener("DOMContentLoaded", () => {
  const storedReviewer = loadStored(REVIEWER_STORAGE_KEY, "");
  state.reviewer = typeof storedReviewer === "string" ? storedReviewer : "";
  byId("reviewer-name").value = state.reviewer;

  const storedDecisions = loadStored(DECISIONS_STORAGE_KEY, {});
  state.decisions = storedDecisions && typeof storedDecisions === "object" &&
    !Array.isArray(storedDecisions)
    ? storedDecisions
    : {};

  byId("report-file").addEventListener("change", handleReportFiles);
  byId("report-select").addEventListener("change", (event) => {
    if (event.target.value === "") {
      return;
    }
    const index = Number(event.target.value);
    if (Number.isInteger(index) && index >= 0 && index < state.reports.length) {
      selectReport(index);
    }
  });

  byId("min-score").addEventListener("input", renderPairs);
  byId("id-filter").addEventListener("input", renderPairs);
  byId("reviewer-name").addEventListener("input", setReviewer);

  for (const [buttonId, value] of DECISION_BUTTONS) {
    byId(buttonId).addEventListener("click", () => handleDecision(value));
  }

  byId("export-decisions").addEventListener("click", exportDecisions);
  byId("import-decisions").addEventListener("change", handleDecisionImport);
  byId("load-sample-report").addEventListener("click", loadSampleReport);

  refreshReportSelect();
  renderReport();
});
