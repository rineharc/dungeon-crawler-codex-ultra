# Weekly time trials

## Start a local competition

The game works offline. For a local leaderboard, [build the Three.js client](../three/README.md) first. The backend needs Docker with Compose v2, Bash, OpenSSL and curl. Run these commands from the repository root.

```sh
bash deployment/local.sh
npm start --prefix three
```

Open [Starfall](http://127.0.0.1:4173/) and select **Weekly trial**. The deployment script creates a private `.env` with a fresh PostgreSQL password if missing, builds both images, waits for PostgreSQL and the API, prepares **this** week, then downloads the map as a smoke check. The weekly process exits and the API serves the saved bytes. The game server proxies `/v1/` requests to `http://127.0.0.1:8080` by default. If you changed the API port, set `STARFALL_API` to the new address before starting the game server.

To configure manually, copy [the environment template](../.env.example) to `.env`, set a random `POSTGRES_PASSWORD` and optionally set `API_PORT`. Keep that password with the database volume. Changing the file alone won't rotate a password in an existing database.

```sh
docker compose build
docker compose up -d --wait postgres api
docker compose run --rm weekly -current
docker compose run --rm weekly          # prepare the following Monday
docker compose logs api
docker compose down                     # preserves the races volume
```

Use [the cron sample](../deployment/weekly.cron) on the host where Compose runs. Change its project directory and use UTC. It retries Sunday at 18:00 and 22:00. Monitor errors and rerun the job on failure. If Monday has already arrived, use `-current`.

The API and game development server listen only on loopback by default. To play from another device, serve the built `Builds/Starfall/` directory over HTTPS and proxy `/v1/` on the same origin to the API. Forward the Authorization and X-Map-Hash, X-Week and X-Ends-At headers. Preserve response bytes. The client accepts plain HTTP only on loopback. The Compose setup is for local use. For public service, limit guest creation and request volume at the proxy, keep PostgreSQL private, back up its volume, separate database roles and protect secrets.

## Run the services without containers

The API needs Go 1.26.4 or later to build and a PostgreSQL database. It runs without any generator files. These examples assume an existing local database called `starfall` that allows the current user to create tables and functions. Set `DATABASE_URL` for your own database. Use a PostgreSQL password file or `PGPASSWORD` if needed. Both commands apply the [versioned migrations](../server/migrations) transactionally at startup under an advisory lock.

```sh
export DATABASE_URL='host=127.0.0.1 dbname=starfall sslmode=disable'
mkdir -p artifacts/service
(cd server && go build -o ../artifacts/service/ ./cmd/...)
artifacts/service/api
```

In a second terminal from the repository root, prepare the current map. The weekly worker runs [the generator CLI](../generator/generate.mjs) with Node.js 22 or newer. It imports [the same dungeon code](../three/game/dungeon.js) as the browser, with no npm dependencies or separate build.

```sh
export DATABASE_URL='host=127.0.0.1 dbname=starfall sslmode=disable'
artifacts/service/weekly -current
curl -fsS http://127.0.0.1:8080/healthz
npm start --prefix three
```

Omit `-current` to prepare the next week. Use `-seed 42` to reproduce the [fixture](../shared/seed-42.json) in a fresh database. Set `LISTEN_ADDR` to change the native API bind address. The container health probe uses internal port 8080. `/healthz` checks database connectivity. A healthy API can return 404 for an unpublished week.

To verify the generator output without a database, compare the exact bytes from the CLI with the fixture.

```sh
node generator/generate.mjs --seed 42 --rules 1 --catalog shared/catalog.json | cmp - shared/seed-42.json
```

## Publication and timing

- A week starts Monday at 00:00 UTC, including that instant, and ends at the next Monday boundary, excluding that instant. No API restart or write is required for rollover.
- Each job chooses a random signed 32-bit seed unless overridden. A per-week PostgreSQL transaction lock prevents duplicate work. A retry returns the existing hash. A failed transaction leaves earlier weeks intact. The generator receives just the seed, rules, catalog and a minimal process environment. It has a 15 second timeout by default (`-timeout`) and a 1 MiB output limit.
- The JavaScript generator validates geometry and puzzles. The Go job checks UTF-8, [the JSON schema](../shared/map.schema.json), versions, requested seed, indices and objective reachability. PostgreSQL verifies the SHA-256 digest on insert and rejects changes to a published row. The API retrieves the original `bytea` payload. A catalog change must preserve content used by active maps or provide an explicit client update.
- Practice needs only a download. For ranked play the client waits for hero confirmation, loads the course and requests a unique attempt before the countdown. Canceling hero selection leaves the attempt count unchanged. If the week changes during selection, choose **Try again** to download the new map.
- All heroes share the weekly leaderboard. The server records UTC start time and expires the attempt after 30 minutes or at weekly cutoff, whichever comes first. The client starts its monotonic timer when control begins and stops it at the valid exit. Pause or backgrounding converts ranked play to practice. The client submits integer milliseconds and ordered switch, respawn and exit splits.
- Each death adds 5,000 ms to that respawn split, all subsequent splits and the final score. The client chooses the nearest checkpoint by straight-line distance. The server checks that the checkpoint is the start or an open, reachable gate. It resumes travel checks from that point. The trace omits death coordinates, so the server cannot confirm which checkpoint was closest.
- The API subtracts the penalties for the wall-clock check. Active time must be at least one second and no more than 300 ms ahead of elapsed server time. The server allows up to 20 seconds of extra wall time for countdown, network transit and processing. Accepted scores include all penalties. A finish must reach validation before expiry. Retrying an already accepted proof retrieves its original receipt, even if the response was lost near cutoff. A different proof for a finished attempt fails.
- Every switch must appear exactly once before the final exit. Each event must be reachable through previously opened gates. The service checks increasing timestamps, the exact finish split, and an optimistic travel bound of 15 world units per second plus 12 units per segment for burst motion and trigger radii. Distance uses the greater of the straight line and 14 units for each intermediate room on the shortest unlocked route.
- **The leaderboard is provisional.** These checks cannot verify real movement, damage, combat, pauses or unmodified software. A modified client can fabricate a plausible trace. Independent verification would require a server-side replay or authoritative simulation. A guest token grants control of its identity. Browser local storage keeps it for the current origin when available. A lost token cannot be recovered. The server keeps only a digest. Names are public and may repeat.

## HTTP examples

All paths use JSON. In a disposable local environment, fetch the guest, map, attempt and board with curl and jq. Use a directory where the example files can be written.

```sh
base=http://127.0.0.1:8080
token=$(curl -fsS "$base/v1/guests" -H 'Content-Type: application/json' -d '{"name":"Iris"}' | jq -r .token)
auth="Authorization: Bearer $token"
curl -fsS -X PATCH "$base/v1/me" -H "$auth" -H 'Content-Type: application/json' -d '{"name":"Juniper"}'
curl -fsS -D weekly.headers "$base/v1/weekly" -o weekly.json
week=$(awk 'tolower($1)=="x-week:" {print $2}' weekly.headers | tr -d '\r')
hash=$(openssl dgst -sha256 weekly.json | awk '{print $NF}')
grep -i "x-map-hash: $hash" weekly.headers
start=$(jq -nc --arg week "$week" --arg hash "$hash" '{week:$week, hash:$hash, rulesVersion:"1"}')
attempt=$(curl -fsS "$base/v1/attempts" -H "$auth" -H 'Content-Type: application/json' -d "$start" | jq -r .id)
curl -fsS "$base/v1/leaderboard?week=$week&offset=0&limit=20" -H "$auth"
```

The guest response contains `id`, `name` and a one-time `token`. Use 1–24 visible characters without angle brackets for the name. The attempt response contains `id` and `expiresAt`. Use the same guest token to finish the attempt. Here is an example finish for the seed 42 fixture.

```json
{"elapsedMs":215000,"events":[
  {"kind":"switch","id":"27","atMs":60000},
  {"kind":"switch","id":"35","atMs":123000},
  {"kind":"switch","id":"41","atMs":171000},
  {"kind":"exit","id":"exit","atMs":215000}
]}
```

Switch IDs are decimal strings of zero-based marker indices. Use the actual run's events and elapsed time. The two switches for the second gate may appear in either order. A death at 90 seconds with the Sun gate as the closest checkpoint adds `{"kind":"respawn","id":"0","atMs":95000}` after the first switch in this example. Increase each subsequent split and `elapsedMs` by 5,000. Use `"start"` for the starting point or the zero-based gate index as a decimal string. Deploy the updated API before the client so it accepts runs with respawn events. Runs without deaths retain the previous format.

```sh
curl -fsS "$base/v1/attempts/$attempt/finish" -H "$auth" \
  -H 'Content-Type: application/json' --data-binary @finish.json
```

The server acknowledges a finish with `{"accepted":true,"bestMs":215000,"rank":1}`. A slower finish retains the previous best. Only an acknowledgment counts as ranked. To refresh later, query the leaderboard. The response contains `provisional`, `total`, `entries` and an optional `personal` row, even when that row is outside the requested page. Omit Authorization for a public page. Entries have `id`, `name`, `bestMs` and `rank`. Times sort ascending with ties sharing rank (1, 1, 3). The limit range is 1–100, default 20. Offset starts at zero. The optional week is a Monday date, including past weeks.

Errors contain an `error` message. Common responses include 400 malformed request, 401 invalid guest, 404 missing week or attempt, 409 changed challenge or conflicting retry, 410 expired attempt, 422 implausible proof and 503 temporary failure.

## Verify immediately, including rollover

Run unit tests and vet with `(cd server && go test ./... && go vet ./...)`. The PostgreSQL test is opt-in. Use a dedicated test database with schema creation permission. It creates and drops a unique schema, launches real loopback HTTP servers, advances a private clock through Monday and recreates the API and database pool. No production clock override exists.

```sh
export TEST_DATABASE_URL='host=127.0.0.1 dbname=starfall_test sslmode=disable'
export STARFALL_GENERATOR="$PWD/generator/generate.mjs"
(cd server && go test -count=1 -race -v ./...)
```

The race detector needs a supported Go host with a C compiler. On Unix, unset `STARFALL_GENERATOR` to use a whitespace-sensitive fixture worker for the integration test. Set it to the Node module shown above for the full cross-language check. The suite covers schema errors, credential isolation, worker timeouts, failed and concurrent publication, byte preservation, invalid proofs, attempt ownership and expiration, duplicate requests, ties, slower scores, pagination, restart, cutoff and historical standings.
