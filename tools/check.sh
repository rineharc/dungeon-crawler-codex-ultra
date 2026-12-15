#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet run --project generator/tests/Tests.csproj -c Release
if [[ -n ${TEST_DATABASE_URL:-} && -z ${STARFALL_GENERATOR:-} ]]; then
  dotnet publish generator/Generator.csproj -c Release -r "${STARFALL_RID:-linux-x64}" --self-contained -o artifacts/generator
  export STARFALL_GENERATOR="$PWD/artifacts/generator/Generator"
fi
if [[ -n ${STARFALL_GENERATOR:-} ]]; then
  "$STARFALL_GENERATOR" --seed 42 --rules 1 --catalog Assets/Resources/Catalog.json | cmp - shared/seed-42.json
fi
if [[ -z ${TEST_DATABASE_URL:-} ]]; then
  echo 'Skipping DB integration tests. Set TEST_DATABASE_URL to a disposable PostgreSQL database to include them.'
fi
(cd server && go vet ./... && go test -race -count=1 ./...)
python3 tools/audio/compose.py --check
