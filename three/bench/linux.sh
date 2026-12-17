#!/usr/bin/env bash
# Run the compiled, benchmark-enabled Linux QA player and Three.js sequentially.
set -euo pipefail
ulimit -c 0
cd "$(dirname "$0")/../.."
: "${UNITY_PLAYER:?Set UNITY_PLAYER to the staged Starfall.x86_64 executable}"
export UNITY_PLAYER=$(realpath "$UNITY_PLAYER")
test -x "$UNITY_PLAYER" && test -f three/.cache/pack.json || exit 1
out=$(mktemp -d "${TMPDIR:-/var/tmp}/starfall-timings.XXXXXXXX")
echo "Benchmark files at $out"
export XDG_RUNTIME_DIR="$out/runtime" XDG_CACHE_HOME="$out/cache" XDG_CONFIG_HOME="$out/config" XDG_DATA_HOME="$out/data" TMPDIR="$out/tmp"
mkdir -m 700 "$XDG_RUNTIME_DIR" "$XDG_CACHE_HOME" "$XDG_CONFIG_HOME" "$XDG_DATA_HOME" "$TMPDIR"
unset DISPLAY WAYLAND_DISPLAY
batches=(1080 1440 paced-1440)
if [[ ${1:-} == --paced-only ]]; then batches=(paced-1440); fi
for batch in "${batches[@]}"; do
  h=${batch#paced-}
  target=0
  refresh=1000
  if [[ $batch == paced-* ]]; then target=60; refresh=60; fi
  w=$((h*16/9))
  # Leave room for the browser's window decoration. Both clients validate
  # their physical drawing dimensions and use the entire WxH test area.
  display_h=$((h+56))
  log="$out/$batch.log"
  status=0
  timeout 600 gamescope --backend headless -w "$w" -h "$display_h" -W "$w" -H "$display_h" -r "$refresh" \
    -- node "$PWD/three/bench/runs.mjs" "$out" "$w" "$h" "$target" > "$log" 2>&1 || status=$?
  if [[ ! -f "$out/$batch.complete" ]]; then
    tail -30 "$log" >&2
    exit 1
  fi
  if ((status)); then echo "Display exited with status $status after the completed $batch batch. See $log." >&2; fi
  grep "^$batch-" "$out/progress.log"
done
if [[ -f "$out/1080.complete" ]]; then node three/bench/report.mjs "$out" "$out/index.html"; fi
