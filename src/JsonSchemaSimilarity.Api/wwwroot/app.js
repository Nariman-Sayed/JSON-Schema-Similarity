"use strict";

const REPRESENTATION_PREVIEW_LENGTH = 200;
const MAX_HIGHLIGHT_LINES = 3000;

const examples = {
  identical: {
    label: "Identical schemas",
    description: "Byte-for-byte identical text. Compact returns 100 from its exact-prefix match.",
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
    label: "Reordered JSON properties",
    description: "Property order differs while canonical content matches. Compact returns 100 here.",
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
    label: "Changed minimum constraint",
    description: "minimum 0 becomes 18. Compact scores this below 100; small constraint changes may still score high.",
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
    label: "Renamed property",
    description: "name becomes fullName, including required. Token-based fingerprints score this much lower.",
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
  },
  "allof-wrapper": {
    label: "allOf wrapper variant",
    description: "The same object rules wrapped in allOf. Without canonicalization compact scores this near 0; it is not treated as equivalent.",
    left: `{
  "type": "object",
  "properties": {
    "name": { "type": "string" },
    "age": { "type": "integer" }
  },
  "required": ["name"]
}`,
    right: `{
  "allOf": [
    {
      "type": "object",
      "properties": {
        "name": { "type": "string" },
        "age": { "type": "integer" }
      },
      "required": ["name"]
    }
  ]
}`
  }
};

const fingerprintState = {
  left: { full: "", showAll: false },
  right: { full: "", showAll: false }
};

let requestInFlight = false;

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

  const badge = byId("header-algorithm");
  if (badge) {
    badge.textContent = value ? `algorithm: ${value}` : "algorithm loading";
    badge.className = `badge ${value === "fake" ? "badge-red" : value === "minhash" ? "badge-amber" : "badge-blue"}`;
  }

  byId("result-algorithm").textContent = value || "—";
  byId("result-algorithm-meta").textContent = value || "—";
}

function setBusy(busy, label) {
  requestInFlight = busy;
  const buttons = [byId("compare"), byId("fingerprint-left"), byId("fingerprint-right")];
  for (const button of buttons) {
    button.disabled = busy;
  }
  byId("compare-text").textContent = busy && label ? label : "Compare schemas";
  byId("compare").setAttribute("aria-busy", busy ? "true" : "false");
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

/* Lightweight JSON editor: line numbers, syntax highlighting, and
   non-color-independent line status tints behind a real textarea. */
const JSON_TOKEN = /("(?:\\.|[^"\\])*"(?=\s*:))|("(?:\\.|[^"\\])*")|(-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?)|\b(true|false|null)\b|([{}[\]:,])/g;

function appendHighlightedText(parent, text, tokenClass) {
  const span = document.createElement("span");
  span.className = tokenClass;
  span.textContent = text;
  parent.appendChild(span);
}

function highlightLine(lineElement, text) {
  let lastIndex = 0;
  JSON_TOKEN.lastIndex = 0;
  let match;
  while ((match = JSON_TOKEN.exec(text)) !== null) {
    if (match.index > lastIndex) {
      appendHighlightedText(lineElement, text.slice(lastIndex, match.index), "tok-punct");
    }
    const tokenClass = match[1] ? "tok-key"
      : match[2] ? "tok-string"
      : match[3] ? "tok-number"
      : match[4] ? "tok-literal"
      : "tok-punct";
    appendHighlightedText(lineElement, match[0], tokenClass);
    lastIndex = JSON_TOKEN.lastIndex;
  }
  if (lastIndex < text.length) {
    appendHighlightedText(lineElement, text.slice(lastIndex), "tok-punct");
  }
}

function keyOfLine(line) {
  const match = /^\s*"((?:\\.|[^"\\])*)"\s*:/.exec(line);
  return match ? match[1] : "";
}

function lineStatusMaps(leftLines, rightLines) {
  const leftPool = new Map();
  const rightPool = new Map();
  const leftKeys = new Set();
  const rightKeys = new Set();

  for (const line of leftLines) {
    const trimmed = line.trim();
    if (trimmed) {
      leftPool.set(trimmed, (leftPool.get(trimmed) || 0) + 1);
    }
    const key = keyOfLine(line);
    if (key) leftKeys.add(key);
  }
  for (const line of rightLines) {
    const trimmed = line.trim();
    if (trimmed) {
      rightPool.set(trimmed, (rightPool.get(trimmed) || 0) + 1);
    }
    const key = keyOfLine(line);
    if (key) rightKeys.add(key);
  }

  return {
    leftPool,
    rightPool,
    consume(pool, trimmed) {
      const count = pool.get(trimmed) || 0;
      if (count > 0) {
        if (count === 1) pool.delete(trimmed);
        else pool.set(trimmed, count - 1);
        return true;
      }
      return false;
    },
    leftKeys,
    rightKeys
  };
}

function renderEditor(side) {
  const textarea = byId(`${side}-schema`);
  const highlight = byId(`${side}-highlight`);
  const numbers = byId(`${side}-lines`);
  const status = byId(`${side}-status`);
  const pane = byId(`pane-${side}`);
  const value = textarea.value;
  const lines = value.split("\n");
  const otherLines = byId(`${side === "left" ? "right" : "left"}-schema`).value.split("\n");
  const maps = lineStatusMaps(
    side === "left" ? lines : otherLines,
    side === "left" ? otherLines : lines
  );
  const onlyKeyInOther = side === "left" ? maps.rightKeys : maps.leftKeys;
  const otherPool = side === "left" ? maps.rightPool : maps.leftPool;
  const caretLine = value.slice(0, textarea.selectionStart).split("\n").length;

  highlight.replaceChildren();
  numbers.replaceChildren();

  const limit = Math.min(lines.length, MAX_HIGHLIGHT_LINES);
  for (let i = 0; i < limit; i++) {
    const text = lines[i];
    const lineNumber = document.createTextNode(`${i + 1}\n`);
    numbers.appendChild(lineNumber);

    const lineElement = document.createElement("span");
    lineElement.className = "code-line";
    const trimmed = text.trim();
    const key = keyOfLine(text);

    if (i + 1 === caretLine && document.activeElement === textarea) {
      lineElement.classList.add("is-active");
    } else if (trimmed && !maps.consume(otherPool, trimmed)) {
      if (key && onlyKeyInOther.has(key)) lineElement.classList.add("is-modified");
      else lineElement.classList.add(side === "left" ? "is-removed" : "is-added");
    }

    highlightLine(lineElement, text);
    highlight.appendChild(lineElement);
  }

  if (lines.length > MAX_HIGHLIGHT_LINES) {
    highlight.appendChild(document.createTextNode(`\n… ${lines.length - MAX_HIGHLIGHT_LINES} additional lines not syntax-highlighted`));
  }

  let valid = true;
  let message = "Valid JSON";
  if (!value.trim()) {
    message = "Empty schema";
  } else {
    try {
      JSON.parse(value);
    } catch (error) {
      valid = false;
      message = `Invalid JSON: ${error.message}`;
    }
  }
  status.textContent = message;
  pane.classList.toggle("is-invalid", !valid);
  updateValidityBadge();
}

function updateValidityBadge() {
  const leftValid = !byId("pane-left").classList.contains("is-invalid");
  const rightValid = !byId("pane-right").classList.contains("is-invalid");
  const badge = byId("header-validity");
  if (badge) {
    if (leftValid && rightValid) {
      badge.textContent = "JSON valid";
      badge.className = "badge badge-green";
    } else {
      badge.textContent = "Invalid JSON";
      badge.className = "badge badge-red";
    }
  }
}

function syncScroll(side) {
  const textarea = byId(`${side}-schema`);
  const highlight = byId(`${side}-highlight`);
  const numbers = byId(`${side}-lines`);
  highlight.scrollTop = textarea.scrollTop;
  highlight.scrollLeft = textarea.scrollLeft;
  numbers.scrollTop = textarea.scrollTop;
}

function renderBothEditors() {
  renderEditor("left");
  renderEditor("right");
}

function applyExample() {
  const key = byId("example-select").value;
  const example = examples[key] || examples.identical;
  byId("left-schema").value = example.left;
  byId("right-schema").value = example.right;
  byId("example-description").textContent = example.description;
  renderBothEditors();
}

function applyHandoffIfPresent() {
  const left = sessionStorage.getItem("compare.left");
  const right = sessionStorage.getItem("compare.right");
  if (typeof left !== "string" || typeof right !== "string") {
    return false;
  }
  byId("left-schema").value = left;
  byId("right-schema").value = right;
  sessionStorage.removeItem("compare.left");
  sessionStorage.removeItem("compare.right");
  sessionStorage.removeItem("compare.leftName");
  sessionStorage.removeItem("compare.rightName");
  return true;
}

function renderFingerprint(side) {
  const state = fingerprintState[side];
  const output = byId(`${side}-fingerprint`);
  const button = byId(`${side}-show-all`);
  const copy = byId(`${side}-copy`);

  if (!state.full) {
    output.textContent = "Not fingerprinted yet.";
    button.hidden = true;
    copy.hidden = true;
    return;
  }

  const isLong = state.full.length > REPRESENTATION_PREVIEW_LENGTH;
  output.textContent = isLong && !state.showAll
    ? `${state.full.slice(0, REPRESENTATION_PREVIEW_LENGTH)}…`
    : state.full;
  button.textContent = state.showAll ? "Show less" : "Show all";
  button.hidden = !isLong;
  copy.hidden = false;
  copy.textContent = "Copy";
}

function setFingerprint(side, representation, metrics) {
  fingerprintState[side].full = representation;
  fingerprintState[side].showAll = false;
  renderFingerprint(side);

  const metricsOutput = byId(`${side}-metrics`);
  const details = byId(`${side}-metrics-details`);
  if (metrics) {
    metricsOutput.textContent = JSON.stringify(metrics, null, 2);
    details.hidden = false;
  } else {
    metricsOutput.textContent = "";
    details.hidden = true;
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
  if (requestInFlight) return;
  clearError();
  setBusy(true, "Working…");

  const schema = byId(`${side}-schema`).value;
  try {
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
  } catch {
    showError("Fingerprint failed", "The API did not respond.");
  } finally {
    setBusy(false);
  }
}

async function compare() {
  if (requestInFlight) return;
  clearError();
  setBusy(true, "Comparing…");

  const body = {
    leftSchema: byId("left-schema").value,
    rightSchema: byId("right-schema").value,
    algorithm: byId("algorithm-select").value
  };

  if (byId("include-metrics").checked) {
    body.includeMetrics = true;
  }

  try {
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
    byId("result-algorithm").textContent = body.algorithm;
    byId("result-algorithm-meta").textContent = body.algorithm;
    byId("score-caption").textContent =
      `${body.algorithm} returned this score from the two API fingerprints. It measures fingerprint overlap, not semantic equivalence.`;
    byId("output").querySelector(".result-primary").classList.add("has-score");

    const metricsOutput = byId("result-metrics");
    const details = byId("result-metrics-details");
    if (result.data.metrics) {
      metricsOutput.textContent = JSON.stringify(result.data.metrics, null, 2);
      details.hidden = false;
    } else {
      metricsOutput.textContent = "";
      details.hidden = true;
    }
  } catch {
    showError("Comparison failed", "The API did not respond.");
  } finally {
    setBusy(false);
  }
}

function toggleFingerprint(side) {
  fingerprintState[side].showAll = !fingerprintState[side].showAll;
  renderFingerprint(side);
}

async function copyFingerprint(side, button) {
  const text = fingerprintState[side].full;
  if (!text) return;
  try {
    await navigator.clipboard.writeText(text);
    button.textContent = "Copied";
  } catch {
    showError("Copy failed", "Clipboard access is unavailable in this browser.");
  }
}

function clearFingerprint(side) {
  fingerprintState[side].full = "";
  fingerprintState[side].showAll = false;
  renderFingerprint(side);

  const metricsOutput = byId(`${side}-metrics`);
  metricsOutput.textContent = "";
  byId(`${side}-metrics-details`).hidden = true;
}

function clearComparison() {
  byId("result-score").textContent = "—";
  byId("score-caption").textContent = "Run Compare schemas to score the two fingerprints returned by the API.";
  byId("output").querySelector(".result-primary").classList.remove("has-score");

  const metricsOutput = byId("result-metrics");
  metricsOutput.textContent = "";
  byId("result-metrics-details").hidden = true;
}

function clearResults() {
  clearFingerprint("left");
  clearFingerprint("right");
  clearComparison();
  clearError();
}

function handleEditorTab(event) {
  if (event.key !== "Tab") return;
  event.preventDefault();
  const textarea = event.currentTarget;
  const start = textarea.selectionStart;
  const end = textarea.selectionEnd;
  textarea.setRangeText("  ", start, end, "end");
  renderEditor(textarea.id === "left-schema" ? "left" : "right");
}

document.addEventListener("DOMContentLoaded", () => {
  const leftTextarea = byId("left-schema");
  const rightTextarea = byId("right-schema");

  byId("algorithm-select").addEventListener("change", () => {
    updateAlgorithmNotes();
    clearResults();
  });
  byId("example-select").addEventListener("change", () => {
    applyExample();
    clearResults();
  });
  byId("include-metrics").addEventListener("change", clearResults);

  for (const [side, textarea] of [["left", leftTextarea], ["right", rightTextarea]]) {
    textarea.addEventListener("input", () => {
      renderBothEditors();
      syncScroll(side);
      clearFingerprint(side);
      clearComparison();
    });
    textarea.addEventListener("scroll", () => syncScroll(side));
    textarea.addEventListener("click", () => renderEditor(side));
    textarea.addEventListener("keyup", () => renderEditor(side));
    textarea.addEventListener("keydown", handleEditorTab);
  }

  byId("left-reset").addEventListener("click", () => {
    byId("left-schema").value = (examples[byId("example-select").value] || examples.identical).left;
    renderBothEditors();
    clearFingerprint("left");
    clearComparison();
  });
  byId("right-reset").addEventListener("click", () => {
    byId("right-schema").value = (examples[byId("example-select").value] || examples.identical).right;
    renderBothEditors();
    clearFingerprint("right");
    clearComparison();
  });

  byId("fingerprint-left").addEventListener("click", () => fingerprint("left"));
  byId("fingerprint-right").addEventListener("click", () => fingerprint("right"));
  byId("compare").addEventListener("click", compare);
  byId("left-show-all").addEventListener("click", () => toggleFingerprint("left"));
  byId("right-show-all").addEventListener("click", () => toggleFingerprint("right"));
  byId("left-copy").addEventListener("click", (event) => copyFingerprint("left", event.currentTarget));
  byId("right-copy").addEventListener("click", (event) => copyFingerprint("right", event.currentTarget));

  if (!applyHandoffIfPresent()) {
    applyExample();
  } else {
    byId("example-description").textContent = "Schemas handed off from Find Similar.";
    renderBothEditors();
  }
  loadAlgorithms();
});






