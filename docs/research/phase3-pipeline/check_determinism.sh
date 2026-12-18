#!/usr/bin/env bash
set -u
export PATH="$HOME/.dotnet:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_PROCESSOR_COUNT=2
REPO=/mnt/c/Users/RTX/jss-phase3-final
OUT=$REPO/docs/research/phase3-pipeline
DLL=$REPO/src/JsonSchemaSimilarity.Cli/bin/Release/net10.0/JsonSchemaSimilarity.Cli.dll
dotnet "$DLL" --input "$REPO/docs/research/dataset/schemas" --algorithm compact --threshold 0 \
  --repo-commit 8489757f093b0b9feea40736c534e353152dc3b5 \
  --blaze-commit 4ae44feca874fa8476f52fbbbb07dd787bf17d9f \
  --output /tmp/dataset-compact-whole-rerun.json 2>/tmp/dataset-rerun.stderr
code=$?
echo "EXIT=$code"
if cmp -s /tmp/dataset-compact-whole-rerun.json "$OUT/dataset-compact-whole.json"; then
  echo "BYTE_IDENTICAL=yes"
else
  echo "BYTE_IDENTICAL=no"
fi
cat /tmp/dataset-rerun.stderr
