#!/usr/bin/env bash
# Resolve shared libraries that the Unity Linux Editor needs but the runner image lacks.
#
# GitHub's ubuntu-latest image ships newer sonames than the ones Unity 6000.0.32f1 was
# linked against (e.g. libxml2.so.16 instead of libxml2.so.2, ICU 76 instead of ICU 74).
# Package names in that image are also newer, so plain `apt-get install libxml2` fails with
# "not available". This script:
#
#   1. adds the noble (24.04) archive as an extra apt source,
#   2. repeatedly runs ldd on the Editor binary,
#   3. for every "not found" soname, downloads the providing noble package with
#      `apt-get download` (download only - nothing is installed over the system libs),
#   4. extracts it into a private compat directory and puts that directory on
#      LD_LIBRARY_PATH (persisted to $GITHUB_ENV when running in Actions).
#
# Usage: fix-shared-libs.sh /path/to/Editor/Unity
set -uo pipefail

BIN="${1:-}"
if [ -z "$BIN" ] || [ ! -x "$BIN" ]; then
  echo "::error::fix-shared-libs.sh: editor binary not found (arg: '$BIN')"
  exit 1
fi

COMPAT="${COMPAT_DIR:-$HOME/compat}"
DL="/tmp/compat-debs"
mkdir -p "$COMPAT" "$DL"

# --- extra apt source (download-only usage) -------------------------------------------------
if ! grep -rqs "archive.ubuntu.com/ubuntu noble" /etc/apt/sources.list.d /etc/apt/sources.list 2>/dev/null; then
  echo "deb http://archive.ubuntu.com/ubuntu noble main universe" |
    sudo tee /etc/apt/sources.list.d/noble-compat.list >/dev/null
fi
sudo apt-get update -qq || echo "apt-get update had warnings (continuing)"

pkg_for() {
  case "$1" in
    libxml2.so.2)                 echo "libxml2" ;;
    libicuuc.so.*|libicui18n.so.*|libicudata.so.*|libicuio.so.*) echo "libicu74" ;;
    libssl.so.3|libcrypto.so.3)   echo "libssl3" ;;
    libtinfo.so.6)                echo "libtinfo6" ;;
    libncurses.so.6|libncursesw.so.6) echo "libncurses6" ;;
    libasound.so.2)               echo "libasound2" ;;
    libglib-2.0.so.0)             echo "libglib2.0-0" ;;
    libgtk-3.so.0)                echo "libgtk-3-0" ;;
    libgobject-2.0.so.0)          echo "libglib2.0-0" ;;
    *)                            echo "" ;;
  esac
}

ld_paths=""
for round in 1 2 3 4; do
  missing="$(LD_LIBRARY_PATH="$ld_paths${ld_paths:+:}${LD_LIBRARY_PATH:-}" \
             ldd "$BIN" 2>/dev/null | grep -i "not found" | awk '{print $1}' | sort -u)"
  if [ -z "$missing" ]; then
    echo "=== all shared libraries resolved (round $round) ==="
    break
  fi
  echo "=== round $round: unresolved: $(echo "$missing" | tr '\n' ' ') ==="
  progress=0
  for so in $missing; do
    pkg="$(pkg_for "$so")"
    if [ -z "$pkg" ]; then
      echo "  no mapping for $so - needs manual attention"
      continue
    fi
    if ls "$COMPAT/$pkg"/usr/lib/x86_64-linux-gnu/"$so" >/dev/null 2>&1; then
      echo "  $so already extracted from $pkg"
    else
      ( cd "$DL" && apt-get download "$pkg" >/dev/null 2>&1 ) ||
        { echo "  apt-get download $pkg failed"; continue; }
      deb="$(ls -1t "$DL/${pkg}"_*.deb 2>/dev/null | head -1)"
      [ -n "$deb" ] || { echo "  no .deb for $pkg"; continue; }
      dpkg-deb -x "$deb" "$COMPAT/$pkg" || { echo "  extract failed for $deb"; continue; }
      echo "  extracted $pkg -> $COMPAT/$pkg"
      progress=1
    fi
    dir="$COMPAT/$pkg/usr/lib/x86_64-linux-gnu"
    case ":$ld_paths:" in *":$dir:"*) ;; *) ld_paths="$dir${ld_paths:+:$ld_paths}" ;; esac
  done
  if [ "$progress" -eq 0 ]; then
    echo "=== no progress in round $round, stopping ==="
    break
  fi
done

echo "=== final unresolved check ==="
if LD_LIBRARY_PATH="$ld_paths${ld_paths:+:}${LD_LIBRARY_PATH:-}" ldd "$BIN" | grep -i "not found"; then
  echo "::warning::some libraries are still unresolved (see above)"
else
  echo "all resolved"
fi

if [ -n "$ld_paths" ]; then
  echo "LD_LIBRARY_PATH=$ld_paths" >> "${GITHUB_ENV:-/dev/null}"
  echo "LD_LIBRARY_PATH=$ld_paths"
fi
