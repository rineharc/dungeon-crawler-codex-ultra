#!/usr/bin/env bash
# Run one renderer under a private Xwayland display, with no live desktop window.
set -euo pipefail
root=$(cd "$(dirname "$0")/../.." && pwd)
engine=$1
width=$2
height=$3
export __GL_SYNC_TO_VBLANK=0
unset WAYLAND_DISPLAY
case "$engine" in
  unity)
    exec "$UNITY_PLAYER" -comparison -courtBench -mute -noaudio \
      -screen-fullscreen 0 -screen-width "$width" -screen-height "$height" -logFile "$PWD/player.log"
    ;;
  three) exec node "$root/three/bench/web.mjs" ;;
  *) exit 2 ;;
esac
