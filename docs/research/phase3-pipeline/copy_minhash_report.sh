#!/usr/bin/env bash
set -u
OUT=/mnt/c/Users/RTX/jss-phase3-final/docs/research/phase3-pipeline
cp /tmp/dataset-minhash.json "$OUT/dataset-minhash.json"
cp /tmp/dataset-minhash.stderr "$OUT/dataset-minhash.stderr.txt"
ls -l "$OUT/dataset-minhash.json" "$OUT/dataset-minhash.stderr.txt"
