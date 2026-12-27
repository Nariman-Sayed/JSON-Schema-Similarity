"use strict";

const SAMPLE_REPORT_URL = "/dashboard/sample-report.json";
const SAMPLE_REPORT_NAME = "sample-report.json (small test dataset)";
const SCORE_BUCKETS = [
  { label: "0-19", min: 0, max: 20 },
  { label: "20-39", min: 20, max: 40 },
  { label: "40-59", min: 40, max: 60 },
  { label: "60-79", min: 60, max: 80 },
  { label: "80-100", min: 80, max: 101 }
];

const state = { reports: [], selectedReport: -1, selectedSchema: null };

function byId(id) { return document.getElementById(id); }
function showError(msg) { const el = byId("error-output"); el.textContent = msg; el.hidden = !msg; }
function showNote(msg) { byId("report-note").textContent = msg; }

function detectDialect(schemaText) {
  try {
    const obj = JSON.parse(schemaText);
    const uri = typeof obj.$schema === "string" ? obj.$schema : "";
    if (!uri) return { label: "No $schema", uri: "(not declared)" };
    if (uri.includes("2020-12")) return { label: "2020-12", uri };
    if (uri.includes("2019-09")) return { label: "2019-09", uri };
    if (uri.includes("draft-07")) return { label: "draft-07", uri };
    if (uri.includes("draft-06")) return { label: "draft-06", uri };
    if (uri.includes("draft-04")) return { label: "draft-04", uri };
    return { label: "Other", uri };
  } catch {
    return { label: "Invalid JSON", uri: "(unavailable)" };
  }
}

function normalizeReport(raw, fileName) {
  if (!raw || typeof raw !== "object" || Array.isArray(raw)) throw new Error("report root must be a JSON object.");
  if (raw.formatVersion !== 1) throw new Error("expected formatVersion 1.");
  if (!raw.run || typeof raw.run !== "object") throw new Error("missing run metadata.");
  if (!Array.isArray(raw.schemas) || !Array.isArray(raw.pairs) || !Array.isArray(raw.failures)) throw new Error("missing schemas/pairs/failures arrays.");
  if (!raw.schemaText || typeof raw.schemaText !== "object" || Array.isArray(raw.schemaText)) throw new Error("missing schemaText map.");
  const schemas = raw.schemas.map((s, i) => {
    if (!s || typeof s !== "object" || typeof s.id !== "string") throw new Error("schema at index " + i + " is missing id.");
    const text = typeof raw.schemaText[s.id] === "string" ? raw.schemaText[s.id] : null;
    const dialect = text ? detectDialect(text) : { label: "Missing text", uri: "(schema text not present in report)" };
    return { id: s.id, fingerprintLength: Number.isFinite(s.fingerprintLength) ? s.fingerprintLength : null, text, dialect };
  });
  return { fileName, note: typeof raw.note === "string" ? raw.note : "", run: raw.run, schemas, pairs: raw.pairs, failures: raw.failures, schemaText: raw.schemaText };
}

function currentReport() { return state.reports[state.selectedReport] || null; }

function renderReportSelect() {
  const select = byId("report-select");
  select.replaceChildren();
  if (state.reports.length === 0) {
    const opt = document.createElement("option");
    opt.value = ""; opt.textContent = "No reports loaded.";
    select.appendChild(opt); return;
  }
  state.reports.forEach((r, i) => {
    const opt = document.createElement("option");
    opt.value = String(i);
    opt.textContent = r.fileName + " (" + r.schemas.length + " schemas, " + r.pairs.length + " pairs)";
    select.appendChild(opt);
  });
  select.value = String(state.selectedReport);
}

function populateDialectFilter(report) {
  const select = byId("dialect-filter");
  const current = select.value;
  select.replaceChildren();
  const all = document.createElement("option");
  all.value = ""; all.textContent = "All detected dialects";
  select.appendChild(all);
  if (!report) return;
  const seen = new Set();
  for (const s of report.schemas) seen.add(s.dialect.label);
  [...seen].sort().forEach((label) => {
    const opt = document.createElement("option");
    opt.value = label; opt.textContent = label;
    select.appendChild(opt);
  });
  if ([...select.options].some((o) => o.value === current)) select.value = current;
}

function filteredSchemas(report) {
  if (!report) return [];
  const q = byId("schema-filter").value.trim().toLowerCase();
  const dialect = byId("dialect-filter").value;
  return report.schemas.filter((s) => {
    if (q && !s.id.toLowerCase().includes(q)) return false;
    if (dialect && s.dialect.label !== dialect) return false;
    return true;
  });
}

function renderList() {
  const report = currentReport();
  const list = byId("schema-list");
  list.replaceChildren();
  if (!report) {
    const li = document.createElement("li");
    li.innerHTML = '<div class="p-note">Load a report to see schemas.</div>';
    list.appendChild(li);
    byId("schema-count").textContent = "0 schemas";
    return;
  }
  const items = filteredSchemas(report);
  for (const schema of items) {
    const li = document.createElement("li");
    const btn = document.createElement("button");
    btn.type = "button";
    btn.className = "schema-item";
    btn.dataset.id = schema.id;
    btn.setAttribute("aria-selected", schema.id === state.selectedSchema ? "true" : "false");
    const name = document.createElement("span");
    name.className = "name"; name.textContent = schema.id;
    const meta = document.createElement("span");
    meta.className = "meta";
    meta.textContent = schema.fingerprintLength != null ? "Fingerprint length: " + schema.fingerprintLength : "Fingerprint length: unavailable";
    const badges = document.createElement("span");
    badges.className = "badges";
    const b = document.createElement("span");
    b.className = "p-badge " + (schema.dialect.label === "No $schema" ? "amber" : (schema.dialect.label === "Invalid JSON" || schema.dialect.label === "Missing text") ? "red" : "blue");
    b.textContent = schema.dialect.label;
    badges.appendChild(b);
    btn.append(name, meta, badges);
    btn.addEventListener("click", () => { state.selectedSchema = schema.id; renderList(); renderPreview(); });
    li.appendChild(btn);
    list.appendChild(li);
  }
  byId("schema-count").textContent = items.length + " of " + report.schemas.length + " schema" + (report.schemas.length === 1 ? "" : "s");
}

function escapeHtml(s) {
  return s.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;").replace(/"/g, "&quot;");
}
function syntaxHighlight(line) {
  const escaped = escapeHtml(line);
  return escaped
    .replace(/^(\s*)(&quot;[^&]*?&quot;)(\s*:)/, function(_, sp, key, colon) { return sp + '<span class="tok-key">' + key + '</span><span class="tok-pun">' + colon + '</span>'; })
    .replace(/(:\s*)(&quot;(?:[^&]|&amp;|&lt;|&gt;|&quot;)*&quot;)/g, function(_, lead, str) { return lead + '<span class="tok-str">' + str + '</span>'; })
    .replace(/(:\s*)(-?\d+(?:\.\d+)?(?:[eE][+\-]?\d+)?)/g, function(_, lead, num) { return lead + '<span class="tok-num">' + num + '</span>'; })
    .replace(/(:\s*)(true|false|null)\b/g, function(_, lead, lit) { return lead + '<span class="tok-lit">' + lit + '</span>'; })
    .replace(/([{}\[\],])/g, '<span class="tok-pun">$1</span>');
}

function renderCode(text) {
  const container = byId("schema-code");
  container.replaceChildren();
  const lines = text.replace(/\r\n/g, "\n").split("\n");
  const frag = document.createDocumentFragment();
  lines.forEach((line, idx) => {
    const row = document.createElement("div");
    row.className = "code-line";
    const ln = document.createElement("span"); ln.className = "code-ln"; ln.textContent = String(idx + 1);
    const tx = document.createElement("span"); tx.className = "code-tx";
    tx.innerHTML = syntaxHighlight(line) || " ";
    row.append(ln, tx);
    frag.appendChild(row);
  });
  container.appendChild(frag);
}

function renderPreview() {
  const report = currentReport();
  const schema = report && report.schemas.find((s) => s.id === state.selectedSchema);
  const action = byId("action-status");
  action.textContent = "";
  if (!report || !schema) {
    byId("preview-subtitle").textContent = "Select a schema to view its real JSON text from the report.";
    byId("preview-dialect").textContent = "No schema selected";
    byId("preview-dialect").className = "p-badge muted";
    renderCode("// Load a report and select a schema.");
    byId("detail-id").textContent = "-";
    byId("detail-schema-uri").textContent = "-";
    byId("detail-fingerprint").textContent = "-";
    byId("detail-source").textContent = report ? report.fileName : "-";
    return;
  }
  byId("preview-subtitle").textContent = schema.id;
  const badge = byId("preview-dialect");
  badge.textContent = schema.dialect.label;
  badge.className = "p-badge " + (schema.dialect.label === "No $schema" ? "amber" : (schema.dialect.label === "Invalid JSON" || schema.dialect.label === "Missing text") ? "red" : "blue");
  renderCode(schema.text || "// Schema text is not present in this report.");
  byId("detail-id").textContent = schema.id;
  byId("detail-schema-uri").textContent = schema.dialect.uri;
  byId("detail-fingerprint").textContent = schema.fingerprintLength != null ? schema.fingerprintLength + " chars (report value)" : "Unavailable";
  byId("detail-source").textContent = report.fileName;
}

function renderStats() {
  const report = currentReport();
  byId("stat-schemas").textContent = report ? String(report.schemas.length) : "-";
  byId("stat-pairs").textContent = report ? String(report.pairs.length) : "-";
  byId("stat-failures").textContent = report ? String(report.failures.length) : "-";
  byId("stat-algorithm").textContent = report && report.run && report.run.algorithm ? String(report.run.algorithm) : "-";
}

function renderSummary() {
  const report = currentReport();
  const schemasValue = byId("summary-schemas");
  const schemasMeta = byId("summary-schemas-meta");
  const pairsValue = byId("summary-pairs");
  const pairsMeta = byId("summary-pairs-meta");
  const failuresValue = byId("summary-failures");
  const failuresMeta = byId("summary-failures-meta");
  const sampleLabel = byId("sample-data-label");

  if (!report) {
    schemasValue.textContent = "-";
    schemasMeta.textContent = "No report loaded.";
    pairsValue.textContent = "-";
    pairsMeta.textContent = "No report loaded.";
    failuresValue.textContent = "-";
    failuresMeta.textContent = "No report loaded.";
    sampleLabel.hidden = true;
    return;
  }

  schemasValue.textContent = String(report.schemas.length);
  const fpCount = typeof report.run.fingerprintedCount === "number" ? report.run.fingerprintedCount : report.schemas.length;
  schemasMeta.textContent = fpCount + " fingerprinted in report";

  pairsValue.textContent = String(report.pairs.length);
  const compared = typeof report.run.comparedPairs === "number" ? report.run.comparedPairs : report.pairs.length;
  pairsMeta.textContent = compared + " compared pair(s)";

  const failedCount = typeof report.run.failedCount === "number" ? report.run.failedCount : report.failures.length;
  failuresValue.textContent = String(failedCount);
  failuresMeta.textContent = failedCount === 0 ? "No processing failures" : (report.failures.length + " " + (report.failures.length === 1 ? "failure detail" : "failure details") + " listed");

  sampleLabel.hidden = !report.isSample;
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
  totalLabel.textContent = scoredCount + " scored pair(s) from report";

  for (const item of counts) {
    const row = document.createElement("div");
    row.className = "dist-row";

    const label = document.createElement("div");
    label.className = "dist-label";
    label.textContent = item.label;

    const track = document.createElement("div");
    track.className = "dist-track";
    track.setAttribute("role", "img");
    track.setAttribute("aria-label", item.label + ": " + item.count + " pairs");

    const bar = document.createElement("div");
    bar.className = "dist-bar";
    const width = item.count === 0 ? 0 : (item.count / maxCount) * 100;
    bar.style.width = width + "%";
    track.appendChild(bar);

    const count = document.createElement("div");
    count.className = "dist-count";
    count.textContent = String(item.count);

    row.append(label, track, count);
    container.appendChild(row);
  }
}

function selectReport(index) {
  state.selectedReport = index;
  const report = currentReport();
  state.selectedSchema = report && report.schemas.length > 0 ? report.schemas[0].id : null;
  renderReportSelect();
  populateDialectFilter(report);
  renderList();
  renderPreview();
  renderStats();
  renderSummary();
  renderDistribution();
  if (report) {
    const note = report.note ? " " + report.note : "";
    const failureLabel = report.failures.length === 1 ? "failure" : "failures"; showNote("Loaded " + report.fileName + ". " + report.schemas.length + " schemas, " + report.pairs.length + " pairs, " + report.failures.length + " " + failureLabel + "." + note);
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
    report.isSample = true;
    state.reports.push(report);
    selectReport(state.reports.length - 1);
  } catch (err) {
    showError("Could not load sample report: " + err.message);
  }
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
    } catch (err) {
      showError("Could not load " + file.name + ": " + err.message);
    }
  }
  if (loaded > 0) selectReport(state.reports.length - 1);
}

function openInCompare() {
  const report = currentReport();
  const schema = report && report.schemas.find((s) => s.id === state.selectedSchema);
  const action = byId("action-status");
  if (!schema || !schema.text) { action.textContent = "Select a schema with available text first."; return; }
  sessionStorage.setItem("compare.left", schema.text);
  sessionStorage.setItem("compare.right", schema.text);
  sessionStorage.setItem("compare.leftName", schema.id);
  sessionStorage.setItem("compare.rightName", schema.id + " (copy)");
  window.location.href = "/";
}

function openInPairInspector() {
  const report = currentReport();
  const schema = report && report.schemas.find((s) => s.id === state.selectedSchema);
  if (report) sessionStorage.setItem("pairInspector.reportName", report.fileName);
  if (schema) sessionStorage.setItem("pairInspector.schemaId", schema.id);
  if (report) {
    try {
      sessionStorage.setItem("pairInspector.reportJson", JSON.stringify({
        formatVersion: 1,
        note: report.note || undefined,
        run: report.run,
        failures: report.failures,
        schemas: report.schemas.map((s) => ({ id: s.id, fingerprintLength: s.fingerprintLength })),
        pairs: report.pairs,
        schemaText: report.schemaText
      }));
    } catch { /* storage may be unavailable */ }
  }
  window.location.href = "/pair/";
}

async function copySchema() {
  const report = currentReport();
  const schema = report && report.schemas.find((s) => s.id === state.selectedSchema);
  const action = byId("action-status");
  if (!schema || !schema.text) { action.textContent = "No schema text to copy."; return; }
  try {
    await navigator.clipboard.writeText(schema.text);
    action.textContent = "Schema JSON copied to clipboard.";
  } catch {
    action.textContent = "Clipboard copy failed. You can still select and copy the text manually.";
  }
}

function init() {
  byId("load-sample").addEventListener("click", loadSample);
  byId("report-file").addEventListener("change", (e) => { loadFiles(e.target.files); e.target.value = ""; });
  byId("report-select").addEventListener("change", (e) => { const i = Number(e.target.value); if (!Number.isNaN(i)) selectReport(i); });
  byId("schema-filter").addEventListener("input", () => { renderList(); });
  byId("dialect-filter").addEventListener("change", () => { renderList(); });
  byId("copy-schema").addEventListener("click", copySchema);
  byId("open-compare").addEventListener("click", openInCompare);
  byId("open-pair").addEventListener("click", openInPairInspector);
  loadSample();
}

if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", init); else init();


