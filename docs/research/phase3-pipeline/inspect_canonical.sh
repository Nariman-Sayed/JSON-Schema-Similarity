#!/usr/bin/env bash
set -u
B=/mnt/c/Users/RTX/jss-phase3-final/third_party/blaze/build/contrib/sourcemeta_blaze_contrib_canonicalize
F="$HOME/schemastore/src/schemas/json/abc-clinical-demand-forecast-1.0.0.json"
echo "--- first 600 bytes"
"$B" "$F" | head -c 600
echo
echo "--- first character"
"$B" "$F" | head -c 1
echo
