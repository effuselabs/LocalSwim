#!/bin/bash
# Runs the checker with the stand-in model on GitHub's Macs, then prints what LocalSwim said.
# ci-trial.sh <name> <checker options>
cd "$(dirname "$0")/.."
name=$1; shift
code=0
checker/localswim-checker --agent LocalSwim.app --server standin/standin-model --model standin --out "results/$name" "$@" || code=$?
for f in $(find "results/$name" -name localswim.txt | sort); do echo "== $f"; cat "$f"; done
exit $code
