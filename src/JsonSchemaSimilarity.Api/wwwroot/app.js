"use strict";

const REPRESENTATION_PREVIEW_LENGTH = 200;

const examples = {
  identical: {
    left: `{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "type": "object",
  "properties": {
    "name": { "type": "string" },
    "age": { "type": "integer" }
  },
  "required": ["name"]
}`,
    right: `{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "type": "object",
  "properties": {
    "name": { "type": "string" },
    "age": { "type": "integer" }
  },
  "required": ["name"]
}`
  },
  reordered: {
    left: `{
  "type": "object",
  "properties": {
    "name": { "type": "string" },
    "age": { "type": "integer" }
  },
  "required": ["name"]
}`,
    right: `{
  "type": "object",
  "properties": {
    "age": { "type": "integer" },
    "name": { "type": "string" }
  },
  "required": ["name"]
}`
  },
  "changed-minimum": {
    left: `{
  "type": "object",
  "properties": {
    "age": { "type": "integer", "minimum": 0 }
  }
}`,
    right: `{
  "type": "object",
  "properties": {
    "age": { "type": "integer", "minimum": 18 }
  }
}`
  },
  "renamed-property": {
    left: `{
  "type": "object",
  "properties": {
    "name": { "type": "string" }
  },
  "required": ["name"]
}`,
    right: `{
  "type": "object",
  "properties": {
    "fullName": { "type": "string" }
  },
  "required": ["fullName"]
}`
  }
};

const fingerprintState = {
  left: { full: "", showAll: false },
  right: { full: "", showAll: false }
};

function byId(id) {
  return document.getElementById(id);
}

function showError(title, detail) {
  const errorOutput = byId("error-output");
  errorOutput.textContent = detail ? `${title}: ${detail}` : title;
  errorOutput.hidden = false;
}

function clearError() {
  const errorOutput = byId("error-output");
  errorOutput.textContent = "";
  errorOutput.hidden = true;
}

function updateAlgorithmNotes() {
  const value = byId("algorithm-select").value;
  byId("fake-note").hidden = value !== "fake";
  byId("canonicalize-note").hidden = value !== "compact";
}

async function readJson(response) {
  const text = await response.text();
  if (!text) {
    return null;
  }

  try {
    return JSON.parse(text);
  } catch {
    return null;
  }
}

async function postJson(url, body) {
  const response = await fetch(url, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body)
  });
  const data = await readJson(response);
  return { ok: response.ok, status: response.status, data };
}

function reportRequestFailure(result, fallbackTitle) {
  const title = result.data?.title || fallbackTitle || "Request failed";
  const detail = result.data?.detail || `HTTP ${result.status}`;
  showError(title, detail);
}

async function loadAlgorithms() {
  const select = byId("algorithm-select");

  try {
    const response = await fetch("/api/similarity/algorithms");
    const data = await readJson(response);

    if (!response.ok || !data || !Array.isArray(data.algorithms)) {
      showError("Could not load algorithms", `HTTP ${response.status}`);
      return;
    }

    select.replaceChildren();
    for (const name of data.algorithms) {
      const option = document.createElement("option");
      option.value = name;
      option.textContent = name;
      select.appendChild(option);
    }

    if (data.algorithms.includes("compact")) {
      select.value = "compact";
    } else if (data.default) {
      select.value = data.default;
    }
    updateAlgorithmNotes();
  } catch {
    showError("Could not load algorithms", "The API did not respond.");
  }
}

function applyExample() {
  const example = examples[byId("example-select").value] || examples.identical;
  byId("left-schema").value = example.left;
  byId("right-schema").value = example.right;
}

function renderFingerprint(side) {
  const state = fingerprintState[side];
  const output = byId(`${side}-fingerprint`);
  const button = byId(`${side}-show-all`);

  if (!state.full) {
    output.textContent = "Not fingerprinted yet.";
    button.hidden = true;
    return;
  }

  const isLong = state.full.length > REPRESENTATION_PREVIEW_LENGTH;
  if (!isLong) {
    output.textContent = state.full;
    button.hidden = true;
    return;
  }

  output.textContent = state.showAll
    ? state.full
    : `${state.full.slice(0, REPRESENTATION_PREVIEW_LENGTH)}…`;
  button.textContent = state.showAll ? "Show less" : "Show all";
  button.hidden = false;
}

function setFingerprint(side, representation, metrics) {
  fingerprintState[side].full = representation;
  fingerprintState[side].showAll = false;
  renderFingerprint(side);

  const metricsOutput = byId(`${side}-metrics`);
  if (metrics) {
    metricsOutput.textContent = JSON.stringify(metrics, null, 2);
    metricsOutput.hidden = false;
  } else {
    metricsOutput.textContent = "";
    metricsOutput.hidden = true;
  }
}

function requestBody(schema) {
  const body = {
    schema,
    algorithm: byId("algorithm-select").value
  };

  if (byId("include-metrics").checked) {
    body.includeMetrics = true;
  }

  return body;
}

async function fingerprint(side) {
  clearError();

  const schema = byId(`${side}-schema`).value;
  const result = await postJson("/api/similarity/fingerprint", requestBody(schema));

  if (!result.ok) {
    reportRequestFailure(result, "Fingerprint failed");
    return;
  }

  if (!result.data || typeof result.data.representation !== "string") {
    showError("Fingerprint failed", "The response did not contain a representation.");
    return;
  }

  setFingerprint(side, result.data.representation, result.data.metrics);
}

async function compare() {
  clearError();

  const body = {
    leftSchema: byId("left-schema").value,
    rightSchema: byId("right-schema").value,
    algorithm: byId("algorithm-select").value
  };

  if (byId("include-metrics").checked) {
    body.includeMetrics = true;
  }

  const result = await postJson("/api/similarity/compare", body);

  if (!result.ok) {
    reportRequestFailure(result, "Comparison failed");
    return;
  }

  if (!result.data || typeof result.data.score !== "number") {
    showError("Comparison failed", "The response did not contain a score.");
    return;
  }

  byId("result-score").textContent = String(result.data.score);

  const metricsOutput = byId("result-metrics");
  if (result.data.metrics) {
    metricsOutput.textContent = JSON.stringify(result.data.metrics, null, 2);
    metricsOutput.hidden = false;
  } else {
    metricsOutput.textContent = "";
    metricsOutput.hidden = true;
  }
}

function toggleFingerprint(side) {
  fingerprintState[side].showAll = !fingerprintState[side].showAll;
  renderFingerprint(side);
}

function clearFingerprint(side) {
  fingerprintState[side].full = "";
  fingerprintState[side].showAll = false;
  renderFingerprint(side);

  const metricsOutput = byId(`${side}-metrics`);
  metricsOutput.textContent = "";
  metricsOutput.hidden = true;
}

function clearComparison() {
  byId("result-score").textContent = "-";

  const metricsOutput = byId("result-metrics");
  metricsOutput.textContent = "";
  metricsOutput.hidden = true;
}

function clearResults() {
  clearFingerprint("left");
  clearFingerprint("right");
  clearComparison();
  clearError();
}

document.addEventListener("DOMContentLoaded", () => {
  byId("algorithm-select").addEventListener("change", () => {
    updateAlgorithmNotes();
    clearResults();
  });
  byId("example-select").addEventListener("change", () => {
    applyExample();
    clearResults();
  });
  byId("include-metrics").addEventListener("change", clearResults);
  byId("left-schema").addEventListener("input", () => {
    clearFingerprint("left");
    clearComparison();
  });
  byId("right-schema").addEventListener("input", () => {
    clearFingerprint("right");
    clearComparison();
  });
  byId("fingerprint-left").addEventListener("click", () => fingerprint("left"));
  byId("fingerprint-right").addEventListener("click", () => fingerprint("right"));
  byId("compare").addEventListener("click", compare);
  byId("left-show-all").addEventListener("click", () => toggleFingerprint("left"));
  byId("right-show-all").addEventListener("click", () => toggleFingerprint("right"));

  applyExample();
  loadAlgorithms();
});
