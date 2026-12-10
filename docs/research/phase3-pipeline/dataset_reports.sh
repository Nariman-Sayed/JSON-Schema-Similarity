#!/usr/bin/env bash
set -u
export PATH="$HOME/.dotnet:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_PROCESSOR_COUNT=2
REPO=/mnt/c/Users/RTX/jss-phase3-final
INPUT=$REPO/docs/research/dataset/schemas
OUT=$REPO/docs/research/phase3-pipeline
DLL=$REPO/src/JsonSchemaSimilarity.Cli/bin/Release/net10.0/JsonSchemaSimilarity.Cli.dll
BLAZE=$REPO/third_party/blaze/build/contrib/sourcemeta_blaze_contrib_canonicalize
REPO_COMMIT=8489757f093b0b9feea40736c534e353152dc3b5
BLAZE_COMMIT=4ae44feca874fa8476f52fbbbb07dd787bf17d9f
LOG=$OUT/dataset-reports.log
: > "$LOG"

run() {
  local name=$1; shift
  echo "===== $name =====" | tee -a "$LOG"
  echo "COMMAND: dotnet JsonSchemaSimilarity.Cli.dll $*" >> "$LOG"
  local start=$(date +%s)
  dotnet "$DLL" "$@" >/dev/null 2>"$OUT/$name.stderr.txt"
  local code=$?
  local end=$(date +%s)
  echo "EXIT=$code SECONDS=$((end-start))" | tee -a "$LOG"
  cat "$OUT/$name.stderr.txt" >> "$LOG"
}

COMMON=(--input "$INPUT" --algorithm compact --repo-commit "$REPO_COMMIT" --blaze-commit "$BLAZE_COMMIT")

run dataset-compact-whole --threshold 0 "${COMMON[@]}" --output "$OUT/dataset-compact-whole.json"
run dataset-compact-node --canonicalize on --blaze-path "$BLAZE" --granularity node --threshold 90 "${COMMON[@]}" --output "$OUT/dataset-compact-node.json"
echo "DONE_DATASET_REPORTS" | tee -a "$LOG"
