#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet run --project tests/Stacking -c Release
bun run scripts/validate-package.ts
