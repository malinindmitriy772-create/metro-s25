#!/usr/bin/env bash
# ============================================================================
#  MetroS25 - one-command Android APK build (macOS / Linux)
#
#    ./build_apk.sh                        # release APK, Unity auto-detected
#    ./build_apk.sh dev                    # development APK (debuggable)
#    ./build_apk.sh --unity /path/to/Unity release
#    UNITY_PATH=/path/to/Unity ./build_apk.sh
#    ./build_apk.sh --bootstrap            # URP assets + scene + NavMesh only
#
#  Runs Unity 6 in batchmode. The editor script does the rest in this order:
#    1) create URP_Quality60 / URP_Perf120 / ForwardPlusRenderer (Forward+, depth ON,
#       opaque OFF, HDR ON, MSAA OFF, SRP Batcher ON)
#    2) inject package components + bake the NavMesh into TunnelVerticalSlice.unity
#    3) apply Player Settings for Galaxy S25 (Vulkan only, IL2CPP, ARM64, API 35, ASTC,
#       Landscape Left, Render Outside Safe Area, Optimized Frame Pacing)
#    4) build build/MetroS25.apk
#
#  Output:
#    build/MetroS25.apk                  the APK
#    build/build_android_release.log     full Unity log (as requested)
#    build/build_report_release.txt      machine-readable report incl. SHA256
#
#  Exit code: 0 = APK exists, 1 = build failed, 2 = bad usage / Unity not found.
# ============================================================================
set -uo pipefail
cd "$(dirname "$0")" || exit 2
PROJECT_DIR="$(pwd)"

MODE="release"
TASK="build"
UNITY="${UNITY_PATH:-}"

usage() {
  cat <<'USAGE'
Usage: ./build_apk.sh [dev|release] [--unity /path/to/Unity] [--bootstrap]

  (no args)        release APK -> build/MetroS25.apk
  dev              development APK -> build/MetroS25_dev.apk
  --unity PATH     explicit Unity 6 binary (else UNITY_PATH, else auto-detect)
  --bootstrap      URP assets + scene + NavMesh only, no APK
USAGE
}

while [ $# -gt 0 ]; do
  case "$1" in
    dev|development) MODE="dev"; shift ;;
    release|rel)     MODE="release"; shift ;;
    --bootstrap)     TASK="bootstrap"; shift ;;
    --unity|-u)      UNITY="${2:-}"; shift 2 ;;
    -h|--help)       usage; exit 0 ;;
    *) echo "unknown argument: $1" >&2; usage >&2; exit 2 ;;
  esac
done

# ---------------------------------------------------------------- find Unity
# Resolution order: --unity / UNITY_PATH -> the exact version pinned in
# ProjectSettings/ProjectVersion.txt -> newest install under the Unity Hub folder.
find_unity() {
  if [ -n "${UNITY:-}" ] && [ -x "$UNITY" ]; then echo "$UNITY"; return; fi

  local want
  want="$(grep -oE 'm_EditorVersion:.*' ProjectSettings/ProjectVersion.txt 2>/dev/null | awk '{print $2}')"

  local exact
  for exact in \
      "/Applications/Unity/Hub/Editor/$want/Unity.app/Contents/MacOS/Unity" \
      "$HOME/Unity/Hub/Editor/$want/Editor/Unity" \
      "/opt/unity/$want/Editor/Unity"; do
    if [ -n "$want" ] && [ -x "$exact" ]; then echo "$exact"; return; fi
  done

  local candidates="" d
  for d in /Applications/Unity/Hub/Editor/*/Unity.app/Contents/MacOS/Unity \
           "$HOME"/Unity/Hub/Editor/*/Editor/Unity \
           /opt/unity/Editor/Unity /opt/Unity/Editor/Unity; do
    [ -x "$d" ] && candidates="$candidates$d\n"
  done

  [ -z "$candidates" ] && return
  # Reverse sort is a portable "newest version first" for Hub paths (6000.0.32f1 > 6000.0.30f1).
  printf '%b' "$candidates" | sort -r | head -n 1
}

UNITY="$(find_unity)"
if [ -z "${UNITY:-}" ] || [ ! -x "$UNITY" ]; then
  cat >&2 <<EOF
Unity 6 editor not found.
  Pass it explicitly:  ./build_apk.sh --unity "/Applications/Unity/Hub/Editor/6000.0.32f1/Unity.app/Contents/MacOS/Unity"
  or export UNITY_PATH=/path/to/Unity
  Install Unity 6000.0.32f1 + Android Build Support (SDK/NDK/OpenJDK) from Unity Hub first.
EOF
  exit 2
fi

# ------------------------------------------------------- method + log paths
case "$TASK:$MODE" in
  bootstrap:*)  METHOD="BuildScript.Bootstrap";                LOG="build/build_bootstrap.log" ;;
  build:dev)    METHOD="BuildScript.BuildAndroidApkDevelopment"; LOG="build/build_android_dev.log" ;;
  *)            METHOD="BuildScript.BuildAndroidApk";            LOG="build/build_android_release.log" ;;
esac
# The user asked for build/build_android_release.log; dev builds keep their own log next to it.

REPORT="build/build_report_release.txt"
[ "$MODE" = "dev" ] && REPORT="build/build_report_dev.txt"

mkdir -p build
GRAPHICS_FLAG="-nographics"
[ "${S25_NOGRAPHICS:-1}" = "0" ] && GRAPHICS_FLAG=""

echo "=============================================================="
echo " MetroS25 build"
echo "   project : $PROJECT_DIR"
echo "   unity   : $UNITY"
echo "   task    : $TASK ($MODE)"
echo "   method  : $METHOD"
echo "   log     : $LOG"
echo " First run imports the project (~5-15 min) and bakes the NavMesh."
echo "=============================================================="

# shellcheck disable=SC2086
"$UNITY" -batchmode $GRAPHICS_FLAG -quit \
  -projectPath "$PROJECT_DIR" \
  -buildTarget Android \
  -accept-apiupdate \
  -executeMethod "$METHOD" \
  -logFile "$LOG"
STATUS=$?

echo
if [ -f "$REPORT" ]; then
  echo "--------------- $REPORT ---------------"
  cat "$REPORT"
fi

if [ "$TASK" = "bootstrap" ]; then
  [ $STATUS -eq 0 ] && echo "Bootstrap OK (URP assets + scene + NavMesh)." \
                    || { echo "Bootstrap FAILED - see $LOG" >&2; exit 1; }
  exit 0
fi

APK="build/MetroS25.apk"
[ "$MODE" = "dev" ] && APK="build/MetroS25_dev.apk"

if [ -f "$APK" ]; then
  echo "--------------- APK ready ---------------"
  ls -lh "$APK"
  echo "Install:  adb install -r \"$APK\""
  echo "Logcat :  adb logcat -s Unity"
  exit 0
fi

echo "BUILD FAILED - no $APK produced." >&2
echo "Last 40 log lines ($LOG):" >&2
tail -n 40 "$LOG" 2>/dev/null >&2
echo >&2
echo "Most common causes: Android Build Support not installed, Unity licence not activated," >&2
echo "or the project is still importing (run ./build_apk.sh --bootstrap once first)." >&2
exit 1
