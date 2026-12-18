#!/usr/bin/env bash
set -u
export PATH="$HOME/.dotnet:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_PROCESSOR_COUNT=2
REPO=/mnt/c/Users/RTX/jss-phase3-final
SOURCE=$HOME/schemastore/src/schemas/json
INPUT=$HOME/ss-sample
OUT=$REPO/docs/research/phase3-pipeline
DLL=$REPO/src/JsonSchemaSimilarity.Cli/bin/Release/net10.0/JsonSchemaSimilarity.Cli.dll
BLAZE=$REPO/third_party/blaze/build/contrib/sourcemeta_blaze_contrib_canonicalize
REPO_COMMIT=8489757f093b0b9feea40736c534e353152dc3b5
BLAZE_COMMIT=4ae44feca874fa8476f52fbbbb07dd787bf17d9f

rm -rf "$INPUT"
mkdir -p "$INPUT"
while IFS= read -r id; do
  [ -z "$id" ] && continue
  cp "$SOURCE/$id" "$INPUT/$id"
done < "$OUT/sample-ids.txt"

echo "sample files: $(ls "$INPUT" | wc -l)"

echo "===== sample-whole-embedded ====="
start=$(date +%s)
dotnet "$DLL" --input "$INPUT" --algorithm compact --threshold 80 \
  --repo-commit "$REPO_COMMIT" --blaze-commit "$BLAZE_COMMIT" \
  --output "$OUT/sample-whole-embedded.json"
code=$?
end=$(date +%s)
echo "EXIT=$code SECONDS=$((end - start))"

echo "===== sample-node-embedded ====="
start=$(date +%s)
dotnet "$DLL" --input "$INPUT" --algorithm compact --canonicalize on --blaze-path "$BLAZE" \
  --granularity node --threshold 90 \
  --repo-commit "$REPO_COMMIT" --blaze-commit "$BLAZE_COMMIT" \
  --output "$OUT/sample-node-embedded.json"
code=$?
end=$(date +%s)
echo "EXIT=$code SECONDS=$((end - start))"
