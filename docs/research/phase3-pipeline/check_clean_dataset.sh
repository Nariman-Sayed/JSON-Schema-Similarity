#!/usr/bin/env bash
set -u
export PATH="$HOME/.dotnet:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_PROCESSOR_COUNT=2
REPO=/mnt/c/Users/RTX/jss-phase3-final
DLL=$REPO/src/JsonSchemaSimilarity.Cli/bin/Release/net10.0/JsonSchemaSimilarity.Cli.dll
rm -rf /tmp/dataset-clean
mkdir -p /tmp/dataset-clean
for f in "$REPO"/docs/research/dataset/schemas/*.json; do
  [ -s "$f" ] || continue
  cp "$f" /tmp/dataset-clean/
done
echo "files: $(ls /tmp/dataset-clean | wc -l)"
dotnet "$DLL" --input /tmp/dataset-clean --algorithm compact --threshold 0 \
  --repo-commit 8489757f093b0b9feea40736c534e353152dc3b5 \
  --blaze-commit 4ae44feca874fa8476f52fbbbb07dd787bf17d9f \
  --output /tmp/dataset-clean-whole.json 2>/tmp/dataset-clean-whole.stderr
echo "EXIT=$?"
cat /tmp/dataset-clean-whole.stderr
