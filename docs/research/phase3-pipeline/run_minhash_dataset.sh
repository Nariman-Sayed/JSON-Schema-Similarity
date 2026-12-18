#!/usr/bin/env bash
set -u
export PATH="$HOME/.dotnet:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_PROCESSOR_COUNT=2
REPO=/mnt/c/Users/RTX/jss-phase3-final
DLL=$REPO/src/JsonSchemaSimilarity.Cli/bin/Release/net10.0/JsonSchemaSimilarity.Cli.dll
dotnet "$DLL" --input "$REPO/docs/research/dataset/schemas" --algorithm minhash --threshold 0 --output /tmp/dataset-minhash.json 2>/tmp/dataset-minhash.stderr
echo "EXIT=$?"
tail -2 /tmp/dataset-minhash.stderr
