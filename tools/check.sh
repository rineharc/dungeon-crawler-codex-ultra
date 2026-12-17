#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
npm test --prefix three
export STARFALL_GENERATOR="${STARFALL_GENERATOR:-$PWD/generator/generate.mjs}"
generator=("$STARFALL_GENERATOR")
if [[ $STARFALL_GENERATOR == *.mjs ]]; then
  generator=(node -- "$STARFALL_GENERATOR")
fi
"${generator[@]}" --seed 42 --rules 1 --catalog shared/catalog.json | cmp - shared/seed-42.json
if [[ -z ${TEST_DATABASE_URL:-} ]]; then
  echo 'Skipping DB integration tests. Set TEST_DATABASE_URL to a disposable PostgreSQL database to include them.'
fi
(cd server && go vet ./... && go test -race -count=1 ./...)
python3 tools/audio/compose.py --check
