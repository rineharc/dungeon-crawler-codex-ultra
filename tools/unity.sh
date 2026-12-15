#!/usr/bin/env bash
# UNITY_EDITOR should point to the actual Unity binary.
set -euo pipefail
cd "$(dirname "$0")/.."
editor=${UNITY_EDITOR:-"$HOME/Unity/Hub/Editor/6000.7.0f1/Editor/Unity"}
case "${1:-check}" in
  check) method=Checks ;;
  play) method=Play ;;
  prepare) method=Prepare ;;
  linux) method=Linux ;;
  warrior) method=WarriorLinux ;;
  windows) method=Windows ;;
  mac) method=Mac ;;
  ios) method=IOS ;;
  android) method=Android ;;
  qa) method=LinuxQA ;;
  *) echo 'Usage: bash tools/unity.sh check|play|prepare|linux|warrior|windows|mac|ios|android|qa' >&2; exit 2 ;;
esac
mkdir -p Logs
log="$PWD/Logs/$method.log"
quit=(-quit)
if [[ $method = Play ]]; then quit=(); fi
if ! "$editor" -batchmode -nographics -noaudio "${quit[@]}" -projectPath "$PWD" -executeMethod "Workshop.$method" -logFile "$log"; then
  tail -60 "$log" >&2
  exit 1
fi
grep 'STARFALL ' "$log"
