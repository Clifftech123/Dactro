#!/usr/bin/env bash
# Builds the solution and runs every test. The integration tests share one AWS Emulator, started here once for the
# whole run and stopped at the end. Any "dotnet test" option can be added.
#
#   ./scripts/test.sh
#   ./scripts/test.sh -c Release
#   ./scripts/test.sh tests/UnitTests/Dactro.S3.UnitTests
set -euo pipefail
cd "$(dirname "$0")/.."
trap './scripts/emulator.sh stop' EXIT
./scripts/emulator.sh start
dotnet test "$@"
