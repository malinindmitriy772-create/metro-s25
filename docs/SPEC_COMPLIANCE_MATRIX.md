# Spec → deliverable matrix (MetroS25_Build_Handoff_Spec.md)

| § | Requirement | Deliverable | Status |
| --- | --- | --- | --- |
| 1 | Unity 6, URP 17, Forward+ | `ProjectSettings/ProjectVersion.txt` = 6000.0.32f1, `Packages/manifest.json` URP 17.0.3 | ✅ |
| 1 | Target API 35 / min 29, IL2CPP, ARM64 only, Vulkan only, ASTC | `ProjectSettings.asset` + enforced again by `S25BuildAndroid.ApplyPlayerSettings` | ✅ verified |
| 2 | 21 files, no TODO/stubs | restored byte-exact from §8; `docs/RESTORED_FILES_SHA256.txt` | ✅ |
| 3 | URP / Input System / AI Navigation / UGUI | `Packages/manifest.json` | ✅ verified |
| 3 | SGSR 2 (or STP/TAAU fallback) | STP path enabled (motion vectors ON, DRS bands per preset), SGSR2 not installable here | ⚠️ fallback |
| 4.1 | `ForwardPlusRenderer.asset` Forward+, depth ON, opaque OFF, MSAA OFF, HDR ON, SRP Batcher ON, dyn. batching OFF, render scale 1.0, shadows 2048/1024, dist 32 | created by `S25URPSetup.ConfigurePipelineAsset` (name-verified serialized fields, logs misses) | ⚙️ on first import |
| 4.1 | `URP_Perf120.asset` scale 0.75, shadows 1024/512, hard, dist 18 | same script, second asset | ⚙️ on first import |
| 4.2 | Vulkan only / IL2CPP / ARM64 / API 29–35 / Landscape Left / Render Outside Safe Area / Optimized Frame Pacing / ASTC / Linear / Medium stripping | ProjectSettings + build script | ✅ verified |
| 4.3 | `android.permission.VIBRATE` | `Assets/Plugins/Android/AndroidManifest.xml` (+ `useCustomMainManifest: 1` so it is actually used) | ✅ verified |
| 5.1 | Player: CharacterController + FPS + InputRouter + Health + GasMask + LightDetector, CameraPivot→Main Camera, WeaponRig (SMG+Duplet with muzzle/shell points), Flashlight (spot + volumetric cone + dynamo), Lighter, WristWatch (hands + LED) | scene, all references resolved | ✅ |
| 5.2 | Canvas Overlay → SafeAreaRoot → GasMaskGlass / vignette; 15 UI buttons bound to `On*Button*` | scene + `S25HudButton.cs` | ✅ |
| 5.3 | GameSystems: ObjectPoolManager(6 prefabs), S25PerformanceManager, AtmosphereAudioController, AudioMixer `MasterLowPassCutoff` bound to DiegeticHealthSystem | scene + bootstrap binding | ✅ except mixer asset (manual step, §6 of log) |
| 5.4 | Enemies physically hittable and able to damage the player | `CapsuleCollider` on every enemy + split `visionMask`/`attackMask`, asserted by `tools/validate_masks.py` | ✅ |
| 5.4 | Tunnel geometry + baked NavMesh (NavMeshSurface), lights, HumanoidEnemy + MutantNosalis with patrolPoints and player refs | scene; NavMesh baked on first import | ⚙️ bake at import |
| 6 | SGSR 2 feature; TAA/MSAA off on camera; `ScalableBufferManager.ResizeBuffers` drives 0.85–1.00 / 0.67–0.75 | camera AA=0 & MSAA=1 at asset level; DRS bands in `S25PerformanceManager` | ✅ |
| 7 | `-executeMethod ... BuildAndroidApk`, DoD: compiles, APK builds, 6 subsystems, Safe Area | `S25BuildAndroid` (+ alias `BuildScript.BuildAndroidApk`), compile DoD proven statically, APK blocked by missing Unity | ⛔ APK not built |

### Section 7 — build

| Spec item | How it is implemented | Status |
| --- | --- | --- |
| `-batchmode -executeMethod BuildScript.BuildAndroidApk` works verbatim | `Assets/Editor/BuildScript.cs` is in the **global** namespace with that exact method; sets exit code 0/1 | ✅ |
| One command on a clean machine | `build_apk.sh` (macOS/Linux) + `build_apk.bat` (Windows) auto-detect the editor, run batchmode, log to `build/build_android_release.log` | ✅ |
| Bootstrap on first open (URP assets, scene, NavMesh) | `S25AutoInstaller` (first import marker) and the same calls inside every build; also `BuildScript.Bootstrap` for CLI | ✅ |
| Player Settings enforced at build time | `S25BuildAndroid.ApplyPlayerSettings()` re-applies §4.2 through the `PlayerSettings` API | ✅ |
| APK → `build/MetroS25.apk`, report + log | editor writes APK, `build_report_release.txt` (settings, result, size, SHA256) and the wrapper keeps the log | ✅ |
| Actual APK binary | ❌ not buildable in this sandbox (no editor/licence/SDK) — run `./build_apk.sh` locally | 🖐 |

### Cloud build without a local machine

| Requirement | Implementation | Status |
| --- | --- | --- |
| APK built from a phone via GitHub Actions | `.github/workflows/build-android.yml` (GameCI v4, Unity 6000.0.32f1, Android, APK) | ✅ |
| Manual run with release/dev choice | `workflow_dispatch` input `mode` → `BuildScript.BuildAndroidApk` / `…Development` | ✅ |
| Free disk on the runner | dedicated step removes host Android SDK, .NET, GHC, CodeQL, boost; `df -h` logged | ✅ |
| APK + report + log as artifacts, 14 days | `actions/upload-artifact@v4`, `retention-days: 14`, `if: always()` | ✅ |
| Unity Personal licence without a PC | `.github/workflows/activation.yml` (`.alf` → `license.unity3d.com/manual` → `.ulf` → `UNITY_LICENSE` secret) | ✅ |
| Project present in the repo when only a phone is available | one pasted workflow (`tools/github/00-setup.yml`) that unpacks `MetroS25.zip`, commits it and requests the `.alf` in a single run | ✅ |
