"use strict";

const ALGOS_URL = "/api/similarity/algorithms";
const SAMPLE_REPORT_URL = "/dashboard/sample-report.json";

function byId(id) { return document.getElementById(id); }

async function loadAlgorithms() {
  const defaultEl = byId("live-default");
  const algosEl = byId("live-algorithms");
  const noteEl = byId("live-note");
  const errEl = byId("live-error");
  errEl.hidden = true; errEl.textContent = "";
  try {
    const res = await fetch(ALGOS_URL);
    if (!res.ok) throw new Error("HTTP " + res.status);
    const data = await res.json();
    const def = typeof data.defaultAlgorithm === "string" ? data.defaultAlgorithm : (typeof data.default === "string" ? data.default : "(missing)");
    const list = Array.isArray(data.algorithms) ? data.algorithms.filter((x) => typeof x === "string") : [];
    defaultEl.textContent = def;
    algosEl.textContent = list.length ? list.join(", ") : "(none reported)";
    noteEl.textContent = "Loaded from live API. Default and registered list reflect the running server configuration.";
    markBadges(list, def);
  } catch (err) {
    defaultEl.textContent = "Unavailable";
    algosEl.textContent = "Unavailable";
    errEl.hidden = false;
    errEl.textContent = "Could not load algorithm list from API: " + err.message;
    markBadges([], null);
  }
}

function markBadges(list, def) {
  ["compact", "minhash", "fake"].forEach((name) => {
    const el = byId("badge-" + name);
    if (!el) return;
    const registered = list.includes(name);
    const isDefault = def === name;
    if (!def && list.length === 0) {
      el.textContent = "status unavailable";
      el.className = "p-badge muted";
      return;
    }
    if (registered && isDefault) { el.textContent = "registered (default)"; el.className = "p-badge green"; return; }
    if (registered) { el.textContent = "registered"; el.className = "p-badge green"; return; }
    el.textContent = "not registered";
    el.className = "p-badge muted";
  });
}

async function loadSampleSnapshot() {
  const el = byId("sample-snapshot");
  try {
    const res = await fetch(SAMPLE_REPORT_URL);
    if (!res.ok) throw new Error("HTTP " + res.status);
    const r = await res.json();
    const run = r.run || {};
    const schemas = Array.isArray(r.schemas) ? r.schemas.length : 0;
    const pairs = Array.isArray(r.pairs) ? r.pairs.length : 0;
    const failures = Array.isArray(r.failures) ? r.failures.length : 0;
    el.textContent = schemas + " schemas, " + pairs + " pairs, " + failures + " failure; algorithm=" + (run.algorithm || "?") + ", granularity=" + (run.granularity || "?") + ", canonicalize=" + String(run.canonicalize) + ". Source: docs/research/phase3-pipeline/dataset-compact-whole.json.";
  } catch (err) {
    el.textContent = "Could not load bundled sample report metadata (" + err.message + ").";
  }
}

function init() {
  loadAlgorithms();
  loadSampleSnapshot();
}

if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", init); else init();

