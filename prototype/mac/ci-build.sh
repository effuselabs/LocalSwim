#!/bin/bash
# Builds everything the trials need on GitHub's Macs.
set -euo pipefail
cd "$(dirname "$0")/.."
mac/ci-permission.sh certificate
SIGN_AS="LocalSwim CI" mac/build.sh
for p in Checker StandIn; do
  dotnet publish src/LocalSwim.$p -c Release -r osx-arm64 --self-contained -o "$(echo $p | tr A-Z a-z)" --nologo -v quiet
done
