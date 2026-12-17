#!/usr/bin/env bash
# Optional bake for changes to rigs, clips, architecture or prop placement.
# A normal browser build reads the portable library and skips this step.
set -euo pipefail
cd "$(dirname "$0")/../.."
editor=${UNITY_EDITOR:-"$HOME/Unity/Hub/Editor/6000.7.0f1/Editor/Unity"}
if [[ ! -x "$editor" ]]; then
  echo "Set UNITY_EDITOR to the Unity 6000.7.0f1 executable." >&2
  exit 1
fi
work=$(mktemp -d "${TMPDIR:-/tmp}/starfall-library.XXXXXXXX")
work=$(realpath "$work")
echo "Export project and log will remain at $work"
python3 three/export/stage.py "$work/project"
export COURT_OUTPUT="$work/source"
(
  cd "$work/project"
  "$editor" -batchmode -quit -nographics -noaudio -projectPath "$PWD" \
    -executeMethod Starfall.CourtExport.Game -logFile "$work/export.log"
)
grep 'STARFALL GAME EXPORTED' "$work/export.log"
node three/export/library.mjs "$COURT_OUTPUT"
