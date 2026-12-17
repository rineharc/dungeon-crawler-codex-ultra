#!/usr/bin/env bash
# Recreate all browser assets and six reference frames in a disposable project.
set -euo pipefail
cd "$(dirname "$0")/../.."
editor=${UNITY_EDITOR:-"$HOME/Unity/Hub/Editor/6000.7.0f1/Editor/Unity"}
if [[ ! -x "$editor" ]]; then
  echo "Set UNITY_EDITOR to the Unity 6000.7.0f1 executable." >&2
  exit 1
fi
if [[ -z "${DISPLAY:-}" ]]; then
  echo "The QA player needs a display. Try xvfb-run -a -s '-screen 0 1920x1080x24' bash three/export/linux.sh" >&2
  exit 1
fi
stage=$(mktemp -d "${TMPDIR:-/tmp}/starfall-court.XXXXXXXX")
stage=$(realpath "$stage")
echo "Export project and logs will remain at $stage"
python3 three/export/stage.py "$stage"
export COURT_OUTPUT="$stage/Builds/ThreeSource"
(
  cd "$stage"
  for method in Starfall.CourtExport.Run Workshop.LinuxQA; do
    "$editor" -batchmode -quit -nographics -noaudio -projectPath "$stage" \
      -executeMethod "$method" -logFile "$stage/$method.log"
    grep 'STARFALL ' "$stage/$method.log"
  done
)
shots="$stage/recordings/comparison"
mkdir -p "$shots"
cp three/views.json "$shots/"
(
  cd "$shots"
  "$stage/Builds/QA/Starfall.x86_64" -mute -noaudio -comparison -force-glcore \
    -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile "$shots/player.log"
  grep 'STARFALL REFERENCE PASS' player.log
)
node three/pack.mjs "$stage" "$shots/captures/reference"
node three/build.mjs
