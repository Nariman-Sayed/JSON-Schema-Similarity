"use strict";

const MAX_FILES = 10;
const MAX_BYTES = 1024 * 1024;
const SAMPLE_FILES = [
  "/samples/person-a.json",
  "/samples/person-fullname-renamed.json",
  "/samples/person-age-minimum-18.json",
  "/samples/product.json",
  "/samples/event.json"
];

const state = {
  files: [],
  busy: false
};

function byId(id) {
  return document.getElementById(id);
}

function showError(message) {
  const el = byId("error-output");
  el.textContent = message;
  el.hidden = false;
}

function clearError() {
  const el = byId("error-output");
  el.textContent = "";
  el.hidden = true;
}

function showStatus(message) {
  const el = byId("status-output");
  el.textContent = message;
  el.hidden = false;
}

function clearStatus() {
  const el = byId("status-output");
  el.textContent = "";
  el.hidden = true;
}

function setProgress(text) {
  byId("progress-text").textContent = text;
}

function formatBytes(bytes) {
  if (bytes < 1024) {
    return `${bytes} B`;
  }
  return `${(bytes / 1024).toFixed(1)} KB`;
}

function renderFileList() {
  const list = byId("file-list");
  list.replaceChildren();
  for (const file of state.files) {
    const li = document.createElement("li");
    const name = document.createElement("span");
    name.textContent = file.name;
    const meta = document.createElement("span");
    meta.className = "file-meta";
    meta.textContent = formatBytes(file.size);
    li.append(name, meta);
    list.appendChild(li);
  }
  const count = state.files.length;
  byId("file-count").textContent = count === 0
    ? "No files selected."
    : `${count} file${count === 1 ? "" : "s"} selected (${pairCount(count)} pair${pairCount(count) === 1 ? "" : "s"}).`;
}

function pairCount(n) {
  return (n * (n - 1)) / 2;
}

function validateSelectedFiles(files) {
  if (files.length < 2) {
    return "Select at least 2 JSON schema files.";
  }
  if (files.length > MAX_FILES) {
    return `Select no more than ${MAX_FILES} files. You selected ${files.length}.`;
  }
  for (const file of files) {
    if (!file.name.toLowerCase().endsWith(".json")) {
      return `${file.name}: only .json files are supported.`;
    }
    if (file.size > MAX_BYTES) {
      return `${file.name}: file is ${formatBytes(file.size)}, which exceeds the 1 MB API request limit.`;
    }
  }
  return null;
}

async function readFiles(fileList) {
  const files = Array.from(fileList || []);
  const validationError = validateSelectedFiles(files);
  if (validationError) {
    showError(validationError);
    return;
  }

  clearError();
  clearStatus();
  const loaded = [];
  for (const file of files) {
    let text;
    try {
      text = await file.text();
    } catch (err) {
      showError(`Could not read ${file.name}: ${err.message}`);
      return;
    }
    try {
      JSON.parse(text);
    } catch (err) {
      showError(`${file.name}: invalid JSON (${err.message}).`);
      return;
    }
    loaded.push({ name: file.name, size: file.size, text });
  }

  state.files = loaded;
  renderFileList();
  byId("results-panel").hidden = true;
  byId("results-body").replaceChildren();
  setProgress(`Ready to compare ${pairCount(loaded.length)} pairs.`);
}

async function loadSamples() {
  clearError();
  clearStatus();
  setProgress("Loading sample files...");
  const loaded = [];
  try {
    for (const url of SAMPLE_FILES) {
      const response = await fetch(url);
      if (!response.ok) {
        showError(`Could not load sample file ${url} (HTTP ${response.status}).`);
        setProgress("Sample load failed.");
        return;
      }
      const text = await response.text();
      JSON.parse(text);
      const name = url.split("/").pop();
      loaded.push({ name, size: new Blob([text]).size, text });
    }
  } catch (err) {
    showError(`Could not load sample files: ${err.message}`);
    setProgress("Sample load failed.");
    return;
  }

  state.files = loaded;
  renderFileList();
  byId("results-panel").hidden = true;
  byId("results-body").replaceChildren();
  showStatus("Loaded 5 sample schemas from the test dataset.");
  setProgress(`Ready to compare ${pairCount(loaded.length)} pairs.`);
}

function makePairRow(index, left, right) {
  const row = document.createElement("tr");
  row.tabIndex = 0;

  const rank = document.createElement("td");
  rank.textContent = String(index + 1);
  const leftCell = document.createElement("td");
  leftCell.textContent = left;
  const rightCell = document.createElement("td");
  rightCell.textContent = right;

  const scoreCell = document.createElement("td");
  scoreCell.className = "score-cell";
  const scoreInner = document.createElement("div");
  scoreInner.className = "score-cell-inner";
  const scoreValue = document.createElement("span");
  scoreValue.className = "score-value";
  scoreValue.textContent = "…";
  const scoreTrack = document.createElement("span");
  scoreTrack.className = "score-bar-track";
  scoreTrack.setAttribute("aria-hidden", "true");
  const scoreFill = document.createElement("span");
  scoreFill.className = "score-bar-fill";
  scoreFill.style.width = "0%";
  scoreTrack.appendChild(scoreFill);
  scoreInner.append(scoreValue, scoreTrack);
  scoreCell.appendChild(scoreInner);

  const statusCell = document.createElement("td");
  const pill = document.createElement("span");
  pill.className = "status-pill";
  pill.textContent = "Pending";
  statusCell.appendChild(pill);

  row.append(rank, leftCell, rightCell, scoreCell, statusCell);
  return { row, scoreValue, scoreFill, pill };
}

async function comparePair(left, right) {
  const response = await fetch("/api/similarity/compare", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({
      leftSchema: left.text,
      rightSchema: right.text,
      algorithm: "compact"
    })
  });
  const text = await response.text();
  let data = null;
  if (text) {
    try { data = JSON.parse(text); } catch { data = null; }
  }
  if (!response.ok) {
    const detail = data && data.detail ? data.detail : `HTTP ${response.status}`;
    return { ok: false, error: detail };
  }
  if (!data || typeof data.score !== "number") {
    return { ok: false, error: "Response did not contain a score." };
  }
  return { ok: true, score: data.score };
}

function openInCompare(left, right) {
  sessionStorage.setItem("compare.left", left.text);
  sessionStorage.setItem("compare.right", right.text);
  sessionStorage.setItem("compare.leftName", left.name);
  sessionStorage.setItem("compare.rightName", right.name);
  window.location.href = "/";
}

async function runComparisons() {
  if (state.busy) {
    return;
  }
  clearError();
  clearStatus();

  const validationError = validateSelectedFiles(state.files);
  if (validationError) {
    showError(validationError);
    return;
  }

  state.busy = true;
  byId("run-compare").disabled = true;
  byId("load-samples").disabled = true;

  const files = state.files;
  const total = pairCount(files.length);
  const body = byId("results-body");
  body.replaceChildren();
  byId("results-panel").hidden = false;

  const pairs = [];
  for (let i = 0; i < files.length; i += 1) {
    for (let j = i + 1; j < files.length; j += 1) {
      pairs.push({ left: files[i], right: files[j] });
    }
  }

  const rows = [];
  for (let i = 0; i < pairs.length; i += 1) {
    const pair = pairs[i];
    const rowParts = makePairRow(i, pair.left.name, pair.right.name);
    rowParts.pair = pair;
    rows.push(rowParts);
    body.appendChild(rowParts.row);
  }

  let completed = 0;
  for (const item of rows) {
    setProgress(`Comparing ${completed + 1} of ${total} pairs...`);
    const result = await comparePair(item.pair.left, item.pair.right);
    completed += 1;
    if (result.ok) {
      item.scoreValue.textContent = String(result.score);
      item.scoreFill.style.width = `${Math.max(0, Math.min(100, result.score))}%`;
      item.pill.textContent = "Compared";
      item.pill.className = "status-pill ok";
      item.score = result.score;
      item.error = null;
    } else {
      item.scoreValue.textContent = "—";
      item.pill.textContent = "Error";
      item.pill.className = "status-pill err";
      item.pill.title = result.error;
      item.score = -1;
      item.error = result.error;
    }
    setProgress(`Completed ${completed} of ${total} pairs.`);
  }

  rows.sort((a, b) => {
    if (b.score !== a.score) return b.score - a.score;
    return a.pair.left.name.localeCompare(b.pair.left.name);
  });
  body.replaceChildren();
  rows.forEach((item, index) => {
    item.row.firstChild.textContent = String(index + 1);
    item.row.onclick = () => openInCompare(item.pair.left, item.pair.right);
    item.row.onkeydown = (event) => {
      if (event.key === "Enter" || event.key === " ") {
        event.preventDefault();
        openInCompare(item.pair.left, item.pair.right);
      }
    };
    body.appendChild(item.row);
  });

  const errors = rows.filter((r) => r.error).length;
  if (errors > 0) {
    showError(`${errors} pair${errors === 1 ? "" : "s"} could not be compared. See row status for details.`);
  } else {
    showStatus(`Compared ${total} pairs with compact.`);
  }

  state.busy = false;
  byId("run-compare").disabled = false;
  byId("load-samples").disabled = false;
}

document.addEventListener("DOMContentLoaded", () => {
  const input = byId("schema-files");
  input.addEventListener("change", (event) => readFiles(event.target.files));
  input.addEventListener("dragover", (event) => { event.preventDefault(); input.classList.add("dragover"); });
  input.addEventListener("dragleave", () => input.classList.remove("dragover"));
  input.addEventListener("drop", (event) => {
    event.preventDefault();
    input.classList.remove("dragover");
    if (event.dataTransfer && event.dataTransfer.files && event.dataTransfer.files.length > 0) {
      readFiles(event.dataTransfer.files);
    }
  });

  byId("load-samples").addEventListener("click", loadSamples);
  byId("run-compare").addEventListener("click", runComparisons);
  renderFileList();
});

