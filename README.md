# MetroS25 — Vertical Slice (Unity 6 / URP 17 / Galaxy S25)

Playable tunnel vertical slice, wired from `MetroS25_Build_Handoff_Spec.md`.
**Read first: [`docs/BUILD_VERIFICATION_LOG.md`](docs/BUILD_VERIFICATION_LOG.md)** — it states exactly
what was verified, what was generated at import, and what still needs a human.

## Quick start (machine with Unity 6 + Android Build Support)

1. Open this folder with Unity **6000.0.x** (`-projectPath` or Unity Hub). Android Build Support
   (SDK/NDK/OpenJDK) is required for the APK, not for editing.
2. First import runs the one-shot bootstrap automatically: it creates `Assets/Settings/URP_Quality60.asset`,
   `URP_Perf120.asset`, `ForwardPlusRenderer.asset`, assigns quality levels, adds the package
   components to the scene, bakes the NavMesh and binds asset references.
   Marker: `ProjectSettings/S25BootstrapDone.txt` — delete it to bootstrap again.
   Menu: `MetroS25 → 0. Run Full Bootstrap`.
3. Open `Assets/Scenes/TunnelVerticalSlice.unity` and press Play (desktop fallback input: WASD +
   mouse; left/right click fire/aim).
4. Build (Unity is auto-detected; pass `--unity <path>` if it is not in the Hub folder):
   ```bash
   ./build_apk.sh            # macOS/Linux, release  -> build/MetroS25.apk
   ./build_apk.sh dev        # development APK (debuggable)
   ```
   ```bat
   build_apk.bat             rem Windows, release
   build_apk.bat dev
   ```
   → `build/MetroS25.apk` + `build/build_report_release.txt` (incl. SHA256) +
   `build/build_android_release.log`. Install: `adb install -r build/MetroS25.apk`.
   Short version of the whole procedure: [`BUILD_APK_QUICKSTART.md`](BUILD_APK_QUICKSTART.md).

**No computer?** Build in the cloud from a phone:
[`CLOUD_BUILD_FROM_PHONE.md`](CLOUD_BUILD_FROM_PHONE.md) + `.github/workflows/build-android.yml`
(GameCI `unity-builder@v4`, Unity 6000.0.32f1, artifacts kept 14 days).

## Verify without Unity

```bash
tools/verify_all.sh
```
Runs four independent checks (logs in `build/`):
1. Roslyn compile of all C# against Unity API stubs — 0 errors / 0 warnings
2. Unity asset graph: YAML parse, 3 124 fileID refs, 189 GUID refs, 254 serialized field names
   cross-checked against the C# sources
3. ShaderLab/HLSL lint + shader↔script property cross-check + spec §4 project-settings audit
4. AI vision/attack masks + enemy colliders decoded from the scene (`tools/validate_masks.py`,
   34 assertions — vision is geometry-only, attack includes the Player layer, enemies hittable)

## Layout

| Path | Contents |
| --- | --- |
| `Assets/Scripts/` | 19 delivered C# files + `UI/S25HudButton.cs` (HUD glue) |
| `Assets/Shaders/` | `GasMaskGlass`, `VolumetricLightCone` |
| `Assets/Scenes/TunnelVerticalSlice.unity` | 113 GameObjects, full §5 hierarchy |
| `Assets/Prefabs/`, `Assets/Materials/` | 6 pooled VFX prefabs, 11 materials |
| `Assets/Editor/` | bootstrap, scene tools, Android build, auto-installer |
| `Assets/Plugins/Android/AndroidManifest.xml` | custom main manifest (+VIBRATE) |
| `build_apk.sh`, `build_apk.bat` | one-command Unity batchmode APK build (macOS/Linux · Windows) |
| `.github/workflows/` | cloud build: `activation.yml` (Unity Personal `.alf`) + `build-android.yml` (GameCI, manual release/dev) |
| `CLOUD_BUILD_FROM_PHONE.md` | 8-step phone checklist for GitHub Actions + GameCI |
| `tools/` | asset generator, 4 validators, verify + legacy build wrappers |
| `docs/` | verification log, missing assets & code findings (+ numbered manual checklist), compliance matrix, scene hierarchy, baseline & post-fix hashes |

## Manual steps that remain

The full numbered checklist (6 items, ~15 min) is
[`docs/MISSING_ASSETS_AND_FINDINGS.md` §4](docs/MISSING_ASSETS_AND_FINDINGS.md). The two that change
behaviour:

* Create `Assets/Audio/TunnelAudioMixer.mixer` with a **Lowpass** effect on Master and expose
  `cutoffFrequency` as `MasterLowPassCutoff` (Unity-internal GUIDs cannot be authored by hand).
* Audio clips, glass/dust textures and enemy rigs are missing from the handoff — see the substitution
  tables in the same document.
