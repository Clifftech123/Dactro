#!/usr/bin/env bash
# Builds the solution and runs every test. Any "dotnet test" option can be added.
#
#   ./scripts/test.sh
#   ./scripts/test.sh -c Release
#   ./scripts/test.sh tests/Dactro.S3.Tests
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet test "$@"
