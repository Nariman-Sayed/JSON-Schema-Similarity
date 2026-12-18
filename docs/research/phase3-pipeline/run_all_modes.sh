#!/usr/bin/env bash
set -u
ulimit -c 0
export PATH="$HOME/.dotnet:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_PROCESSOR_COUNT=2
REPO=/mnt/c/Users/RTX/jss-phase3-final
INPUT=$HOME/schemastore/src/schemas/json
OUT=$REPO/docs/research/phase3-pipeline
DLL=$REPO/src/JsonSchemaSimilarity.Cli/bin/Release/net10.0/JsonSchemaSimilarity.Cli.dll
BLAZE=$REPO/third_party/blaze/build/contrib/sourcemeta_blaze_contrib_canonicalize
REPO_COMMIT=8489757f093b0b9feea40736c534e353152dc3b5
BLAZE_COMMIT=4ae44feca874fa8476f52fbbbb07dd787bf17d9f
LOG=$OUT/run.log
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

COMMON=(--input "$INPUT" --no-embed-schemas --repo-commit "$REPO_COMMIT" --blaze-commit "$BLAZE_COMMIT")

run whole-off-compact --algorithm compact --threshold 80 "${COMMON[@]}" --output "$OUT/whole-off-compact.json"
run whole-off-minhash --algorithm minhash --threshold 80 "${COMMON[@]}" --output "$OUT/whole-off-minhash.json"
run whole-on-compact --algorithm compact --canonicalize on --blaze-path "$BLAZE" --threshold 80 "${COMMON[@]}" --output "$OUT/whole-on-compact.json"
run whole-on-minhash --algorithm minhash --canonicalize on --blaze-path "$BLAZE" --threshold 80 "${COMMON[@]}" --output "$OUT/whole-on-minhash.json"
echo "DONE_ALL_WHOLE" | tee -a "$LOG"
