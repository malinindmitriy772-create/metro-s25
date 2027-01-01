#!/usr/bin/env bash
# Runs every static check that does not require the Unity editor.
# Usage: tools/verify_all.sh   (writes logs to build/)
set -u
cd "$(dirname "$0")/.."
mkdir -p build
FAIL=0

echo "== 1/4 C# compilation (Roslyn against Unity API stubs) =="
DOTNET_CLI_HOME="${DOTNET_CLI_HOME:-$HOME/.cache/dotnethome}" \
  "${DOTNET:-$HOME/.cache/dotnet/dotnet}" build tools/csharp_check/Check.csproj \
  --nologo -v q > build/csharp_compile.log 2>&1 || FAIL=1
tail -5 build/csharp_compile.log

echo "== 2/4 Unity asset graph (YAML, GUIDs, serialized fields) =="
python3 tools/validate_assets.py > build/asset_validation.log 2>&1 || FAIL=1
tail -3 build/asset_validation.log

echo "== 3/4 Shaders + project settings (spec section 4) =="
python3 tools/validate_project.py > build/shader_project_validation.log 2>&1 || FAIL=1
grep -E "errors,|ERROR" build/shader_project_validation.log | tail -5

echo "== 4/4 AI masks + enemy colliders (decoded from the scene) =="
python3 tools/validate_masks.py > build/mask_validation.log 2>&1 || FAIL=1
tail -2 build/mask_validation.log

if [ $FAIL -eq 0 ]; then echo "ALL STATIC CHECKS PASSED"; else echo "STATIC CHECKS FAILED - see build/*.log"; fi
exit $FAIL
