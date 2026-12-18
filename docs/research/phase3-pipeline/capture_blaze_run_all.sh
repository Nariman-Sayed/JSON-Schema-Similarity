#!/usr/bin/env bash
set -u
REPO=/mnt/c/Users/RTX/jss-phase3-final
OUT=$REPO/docs/research/phase3-pipeline
BLAZE=$REPO/third_party/blaze/build/contrib/sourcemeta_blaze_contrib_canonicalize
WORK=/tmp/blaze-run-all
rm -rf "$WORK"
mkdir -p "$WORK"
sed 's/\r$//' "$REPO/docs/research/blaze-canonicalization/run_all.sh" > "$WORK/run_all.sh"
ln -s "$REPO/docs/research/blaze-canonicalization/schemas" "$WORK/schemas"
export BLAZE
bash "$WORK/run_all.sh" > "$OUT/blaze-run-all.log" 2>&1
echo "EXIT=$?" >> "$OUT/blaze-run-all.log"
tail -3 "$OUT/blaze-run-all.log"
