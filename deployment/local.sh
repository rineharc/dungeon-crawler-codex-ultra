#!/usr/bin/env bash
# Start a local competition from any directory. Keep the DB password across restarts.
set -euo pipefail
cd "$(dirname "$0")/.."
if [[ ! -e .env ]]; then
  password=$(openssl rand -hex 32)
  (umask 077; set -C; sed "s/^POSTGRES_PASSWORD=$/POSTGRES_PASSWORD=$password/" .env.example > .env)
fi
docker compose build
docker compose up -d --wait postgres api
docker compose run --rm weekly -current
url="http://$(docker compose port api 8080)"
curl -fsS -o /dev/null "$url/v1/weekly"
printf 'Weekly competition ready at %s\n' "$url"
