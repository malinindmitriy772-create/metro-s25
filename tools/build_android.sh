#!/usr/bin/env bash
# Backwards-compatible wrapper kept from pass 1. The real implementation is ./build_apk.sh
# in the project root (same pipeline, same log file). This script just forwards arguments.
#
#   tools/build_android.sh /path/to/Unity [dev|release]
#   tools/build_android.sh                (auto-detect Unity)
set -uo pipefail
cd "$(dirname "$0")/.." || exit 2

UNITY="${1:-}"
MODE="${2:-release}"
if [ -n "$UNITY" ] && [ -x "$UNITY" ]; then
  exec ./build_apk.sh --unity "$UNITY" "$MODE"
fi
exec ./build_apk.sh "$MODE"
