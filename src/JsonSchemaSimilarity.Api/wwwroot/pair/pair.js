"use strict";

const SAMPLE_REPORT_URL = "/dashboard/sample-report.json";
const SAMPLE_REPORT_NAME = "sample-report.json (small test dataset)";
const DECISIONS_KEY = "review-dashboard:decisions";
const REVIEWER_KEY = "review-dashboard:reviewer";

const state = { reports: [], selectedReport: -1, selectedPair: -1, decisions: loadDecisions(), reviewer: loadReviewer() };

function byId(id) { return document.getElementById(id); }
function showError(msg) { const el = byId("error-output"); el.textContent = msg; el.hidden = !msg; }
function showNote(msg) { byId("report-note").textContent = msg; }
function loadDecisions() { try { return JSON.parse(localStorage.getItem(DECISIONS_KEY) || "{}") || {}; } catch { return {}; } }
function saveDecisions() { try { localStorage.setItem(DECISIONS_KEY, JSON.stringify(state.decisions)); } catch { /* ignore */ } }
function loadReviewer() { try { return localStorage.getItem(REVIEWER_KEY) || ""; } catch { return ""; } }
function saveReviewer(v) { try { localStorage.setItem(REVIEWER_KEY, v); } catch { /* ignore */ } }

function normalizeReport(raw, fileName) {
  if (!raw || typeof raw !== "object" || Array.isArray(raw)) throw new Error("report root must be a JSON object.");
  if (raw.formatVersion !== 1) throw new Error("expected formatVersion 1.");
  if (!raw.run || typeof raw.run !== "object") throw new Error("missing run metadata.");
  if (!Array.isArray(raw.schemas) || !Array.isArray(raw.pairs) || !Array.isArray(raw.failures)) throw new Error("missing schemas/pairs/failures arrays.");
  if (!raw.schemaText || typeof raw.schemaText !== "object" || Array.isArray(raw.schemaText)) throw new Error("missing schemaText map.");
  return { fileName, note: typeof raw.note === "string" ? raw.note : "", run: raw.run, schemas: raw.schemas, pairs: raw.pairs, failures: raw.failures, schemaText: raw.schemaText };
}
function currentReport() { return state.reports[state.selectedReport] || null; }
function currentPair() { const r = currentReport(); if (!r) return null; return r.pairs[state.selectedPair] || null; }

function decisionKey(report, pair) {
  const algo = report && report.run && report.run.algorithm ? report.run.algorithm : "";
  const gran = report && report.run && report.run.granularity ? report.run.granularity : "";
  return [state.reviewer || "(no reviewer)", algo, gran, pair.left, pair.right].join("|");
}
function pairDecision(report, pair) {
  const e = state.decisions[decisionKey(report, pair)];
  return e && typeof e.decision === "string" ? e.decision : "";
}

function renderReportSelect() {
  const select = byId("report-select");
  select.replaceChildren();
  if (state.reports.length === 0) {
    const opt = document.createElement("option"); opt.value = ""; opt.textContent = "No reports loaded."; select.appendChild(opt); return;
  }
  state.reports.forEach((r, i) => {
    const opt = document.createElement("option"); opt.value = String(i);
    opt.textContent = r.fileName + " (" + r.pairs.length + " pairs)"; select.appendChild(opt);
  });
  select.value = String(state.selectedReport);
}

function filteredPairs(report) {
  if (!report) return [];
  const min = Number(byId("min-score").value || 0);
  const q = byId("id-filter").value.trim().toLowerCase();
  return report.pairs.map((p, index) => ({ p, index })).filter(({ p }) => {
    if (Number.isFinite(min) && p.score < min) return false;
    if (q && !(String(p.left).toLowerCase().includes(q) || String(p.right).toLowerCase().includes(q))) return false;
    return true;
  });
}

function scoreClass(score) {
  if (score >= 80) return "high";
  if (score >= 20) return "mid";
  return "low";
}

function renderPairs() {
  const report = currentReport();
  const body = byId("pairs-body");
  body.replaceChildren();
  if (!report) {
    const tr = document.createElement("tr"); const td = document.createElement("td");
    td.colSpan = 5; td.style.color = "#9a9da5"; td.style.padding = "16px"; td.textContent = "Load a report to inspect pairs."; tr.appendChild(td); body.appendChild(tr);
    byId("stat-shown").textContent = "0"; byId("stat-total").textContent = "0"; byId("pairs-status").textContent = "No report loaded."; return;
  }
  const rows = filteredPairs(report);
  rows.forEach(({ p, index }, i) => {
    const tr = document.createElement("tr");
    tr.tabIndex = 0;
    if (index === state.selectedPair) tr.className = "selected";
    const tdRank = document.createElement("td"); tdRank.className = "num"; tdRank.textContent = String(i + 1);
    const tdLeft = document.createElement("td"); tdLeft.textContent = p.left;
    const tdRight = document.createElement("td"); tdRight.textContent = p.right;
    const tdScore = document.createElement("td");
    const pill = document.createElement("span"); pill.className = "score-pill " + scoreClass(p.score);
    pill.textContent = Number(p.score).toFixed(2); tdScore.appendChild(pill);
    const tdDecision = document.createElement("td");
    const d = pairDecision(report, p);
    const dp = document.createElement("span"); dp.className = "decision-pill"; dp.textContent = d || "-"; tdDecision.appendChild(dp);
    tr.append(tdRank, tdLeft, tdRight, tdScore, tdDecision);
    const open = () => { state.selectedPair = index; renderPairs(); renderPair(); };
    tr.addEventListener("click", open);
    tr.addEventListener("keydown", (e) => { if (e.key === "Enter" || e.key === " ") { e.preventDefault(); open(); } });
    body.appendChild(tr);
  });
  byId("stat-shown").textContent = String(rows.length);
  byId("stat-total").textContent = String(report.pairs.length);
  byId("pairs-status").textContent = "Showing " + rows.length + " of " + report.pairs.length + " pairs. Decisions stored locally in this browser.";
}

function escapeHtml(s) { return s.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;"); }

function renderDiffPane(containerId, ownText, otherText) {
  const container = byId(containerId);
  container.replaceChildren();
  const ownLines = String(ownText || "").replace(/\r\n/g, "\n").split("\n");
  const otherSet = new Set(String(otherText || "").replace(/\r\n/g, "\n").split("\n"));
  const frag = document.createDocumentFragment();
  ownLines.forEach((line, i) => {
    const same = otherSet.has(line);
    const row = document.createElement("div");
    row.className = "diff-line " + (same ? "diff-same" : "diff-del");
    const ln = document.createElement("span"); ln.className = "diff-ln"; ln.textContent = String(i + 1);
    const mark = document.createElement("span"); mark.className = "diff-mark"; mark.textContent = same ? " " : "-";
    const tx = document.createElement("span"); tx.className = "diff-tx"; tx.textContent = line;
    row.append(ln, mark, tx);
    frag.appendChild(row);
  });
  container.appendChild(frag);
}
function renderDiffPaneRight(containerId, ownText, otherText) {
  const container = byId(containerId);
  container.replaceChildren();
  const ownLines = String(ownText || "").replace(/\r\n/g, "\n").split("\n");
  const otherSet = new Set(String(otherText || "").replace(/\r\n/g, "\n").split("\n"));
  const frag = document.createDocumentFragment();
  ownLines.forEach((line, i) => {
    const same = otherSet.has(line);
    const row = document.createElement("div");
    row.className = "diff-line " + (same ? "diff-same" : "diff-add");
    const ln = document.createElement("span"); ln.className = "diff-ln"; ln.textContent = String(i + 1);
    const mark = document.createElement("span"); mark.className = "diff-mark"; mark.textContent = same ? " " : "+";
    const tx = document.createElement("span"); tx.className = "diff-tx"; tx.textContent = line;
    row.append(ln, mark, tx);
    frag.appendChild(row);
  });
  container.appendChild(frag);
}

function renderPair() {
  const report = currentReport();
  const pair = currentPair();
  if (!report || !pair) {
    byId("pair-subtitle").textContent = "Select a pair to inspect the real left/right schema text.";
    byId("pair-score-badge").textContent = "-"; byId("pair-score-badge").className = "score-pill";
    byId("left-title").textContent = "Left schema"; byId("left-sub").textContent = "-";
    byId("right-title").textContent = "Right schema"; byId("right-sub").textContent = "-";
    byId("left-pane").replaceChildren(); byId("right-pane").replaceChildren();
    updateDecisionButtons();
    return;
  }
  byId("pair-subtitle").textContent = pair.left + " vs " + pair.right;
  const badge = byId("pair-score-badge");
  badge.textContent = Number(pair.score).toFixed(2);
  badge.className = "score-pill " + scoreClass(pair.score);
  const leftText = report.schemaText[pair.left] || "// Schema text not found in report.";
  const rightText = report.schemaText[pair.right] || "// Schema text not found in report.";
  byId("left-title").textContent = pair.left;
  byId("left-sub").textContent = "Source: " + report.fileName;
  byId("right-title").textContent = pair.right;
  byId("right-sub").textContent = "Source: " + report.fileName;
  renderDiffPane("left-pane", leftText, rightText);
  renderDiffPaneRight("right-pane", rightText, leftText);
  updateDecisionButtons();
}

function updateDecisionButtons() {
  const report = currentReport();
  const pair = currentPair();
  const d = (report && pair) ? pairDecision(report, pair) : "";
  const ids = ["decision-same", "decision-near-duplicate", "decision-different", "decision-unsure"];
  const values = ["same", "near-duplicate", "different", "unsure"];
  ids.forEach((id, i) => { byId(id).setAttribute("aria-pressed", d === values[i] ? "true" : "false"); });
  const note = (report && pair) ? (state.decisions[decisionKey(report, pair)] || {}).note || "" : "";
  byId("decision-note").value = note;
  byId("decision-status").textContent = d ? "Saved decision: " + d + "." : (report && pair ? "No decision saved for this pair yet." : "");
}

function setDecision(value) {
  const report = currentReport();
  const pair = currentPair();
  if (!report || !pair) return;
  state.reviewer = byId("reviewer-name").value.trim();
  saveReviewer(state.reviewer);
  const key = decisionKey(report, pair);
  state.decisions[key] = { decision: value, note: byId("decision-note").value, reviewer: state.reviewer, left: pair.left, right: pair.right, algorithm: report.run.algorithm, granularity: report.run.granularity, savedAt: new Date().toISOString() };
  saveDecisions();
  updateDecisionButtons();
  renderPairs();
}

function selectReport(index) {
  state.selectedReport = index;
  const report = currentReport();
  state.selectedPair = report && report.pairs.length > 0 ? 0 : -1;
  renderReportSelect();
  renderPairs();
  renderPair();
  if (report) {
    const note = report.note ? " " + report.note : "";
    showNote("Loaded " + report.fileName + ". " + report.pairs.length + " pairs." + note);
  }
}

async function loadSample() {
  showError("");
  try {
    const res = await fetch(SAMPLE_REPORT_URL);
    if (!res.ok) throw new Error("HTTP " + res.status);
    const raw = await res.json();
    const report = normalizeReport(raw, SAMPLE_REPORT_NAME);
    report.note = "Small test dataset bundled with this repository. Not a benchmark result.";
    state.reports.push(report);
    selectReport(state.reports.length - 1);
  } catch (err) { showError("Could not load sample report: " + err.message); }
}

async function loadFiles(fileList) {
  showError("");
  const files = Array.from(fileList || []);
  if (files.length === 0) return;
  let loaded = 0;
  for (const file of files) {
    try {
      const raw = JSON.parse(await file.text());
      const report = normalizeReport(raw, file.name);
      state.reports.push(report);
      loaded += 1;
    } catch (err) { showError("Could not load " + file.name + ": " + err.message); }
  }
  if (loaded > 0) selectReport(state.reports.length - 1);
}

function maybeLoadHandoff() {
  try {
    const raw = sessionStorage.getItem("pairInspector.reportJson");
    const wantedId = sessionStorage.getItem("pairInspector.schemaId");
    if (!raw) return { wantedId };
    sessionStorage.removeItem("pairInspector.reportJson");
    sessionStorage.removeItem("pairInspector.reportName");
    sessionStorage.removeItem("pairInspector.schemaId");
    const report = normalizeReport(JSON.parse(raw), "Report from Explorer");
    state.reports.push(report);
    return { report, wantedId };
  } catch { return { wantedId: null }; }
}

function openInCompare() {
  const report = currentReport(); const pair = currentPair();
  if (!report || !pair) return;
  const left = report.schemaText[pair.left];
  const right = report.schemaText[pair.right];
  if (typeof left !== "string" || typeof right !== "string") { showError("Schema text is missing from the report for this pair."); return; }
  sessionStorage.setItem("compare.left", left);
  sessionStorage.setItem("compare.right", right);
  sessionStorage.setItem("compare.leftName", pair.left);
  sessionStorage.setItem("compare.rightName", pair.right);
  window.location.href = "/";
}

function init() {
  byId("reviewer-name").value = state.reviewer;
  byId("load-sample").addEventListener("click", loadSample);
  byId("report-file").addEventListener("change", (e) => { loadFiles(e.target.files); e.target.value = ""; });
  byId("report-select").addEventListener("change", (e) => { const i = Number(e.target.value); if (!Number.isNaN(i)) selectReport(i); });
  byId("min-score").addEventListener("input", () => { renderPairs(); });
  byId("id-filter").addEventListener("input", () => { renderPairs(); });
  byId("open-compare").addEventListener("click", openInCompare);
  byId("reviewer-name").addEventListener("input", (e) => { state.reviewer = e.target.value.trim(); saveReviewer(state.reviewer); updateDecisionButtons(); });
  byId("decision-same").addEventListener("click", () => setDecision("same"));
  byId("decision-near-duplicate").addEventListener("click", () => setDecision("near-duplicate"));
  byId("decision-different").addEventListener("click", () => setDecision("different"));
  byId("decision-unsure").addEventListener("click", () => setDecision("unsure"));
  byId("decision-note").addEventListener("change", () => {
    const report = currentReport(); const pair = currentPair();
    if (!report || !pair) return;
    const key = decisionKey(report, pair);
    if (state.decisions[key]) { state.decisions[key].note = byId("decision-note").value; saveDecisions(); }
  });

  const handoff = maybeLoadHandoff();
  if (state.reports.length > 0) {
    selectReport(0);
    if (handoff.wantedId) {
      const report = currentReport();
      const idx = report ? report.pairs.findIndex((p) => p.left === handoff.wantedId || p.right === handoff.wantedId) : -1;
      if (idx >= 0) { state.selectedPair = idx; renderPairs(); renderPair(); }
    }
  } else {
    loadSample().then(() => {
      const wantedId = handoff.wantedId;
      if (wantedId) {
        const report = currentReport();
        const idx = report ? report.pairs.findIndex((p) => p.left === wantedId || p.right === wantedId) : -1;
        if (idx >= 0) { state.selectedPair = idx; renderPairs(); renderPair(); }
      }
    });
  }
}

if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", init); else init();
