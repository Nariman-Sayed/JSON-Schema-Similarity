#!/usr/bin/env bash
# Re-runs Blaze canonicalize on every schema in ./schemas and compares the
# result with the saved *.canonical.json next to it.
#
# Usage:
#   export BLAZE=/path/to/blaze/build/contrib/sourcemeta_blaze_contrib_canonicalize
#   bash run_all.sh
#
# If BLAZE is not set, the default below is used.

BLAZE="${BLAZE:-$HOME/blaze/build/contrib/sourcemeta_blaze_contrib_canonicalize}"

if [[ ! -x $BLAZE ]]; then
  echo "Blaze canonicalize binary not found: $BLAZE"
  echo "Set the BLAZE environment variable to its path."
  exit 1
fi

cd "$(dirname "$0")/schemas" || exit 1

same=0
diffs=0
for f in *.json; do
  [[ $f == *.canonical.json ]] && continue
  expected="${f%.json}.canonical.json"
  if [[ ! -f $expected ]]; then
    echo "MISSING  $f"
    continue
  fi
  if "$BLAZE" "$f" 2>/dev/null | cmp -s - "$expected"; then
    echo "SAME     $f"
    same=$((same + 1))
  else
    echo "DIFF     $f"
    diffs=$((diffs + 1))
  fi
done
echo "SAME=$same DIFF=$diffs"
