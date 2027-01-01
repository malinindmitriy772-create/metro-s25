# MetroS25 — Build Verification Log

**Target:** Samsung Galaxy S25 (Snapdragon 8 Elite / Adreno 830, Vulkan 1.3, 2340×1080 @ 60/120 Hz)
**Spec:** `MetroS25_Build_Handoff_Spec.md` (sections 1–8)
**Engine:** Unity 6 (`6000.0.x`), URP 17, Forward+
**Run date:** 2027-01-01 · **Environment:** Linux sandbox, no Unity editor installed
**Pass:** 2 (AI mask split, enemy colliders, 8 bug fixes — see §2.2) 

---

## 0. TL;DR — status

| Deliverable | Status |
| --- | --- |
| `Assets/` restored (19 C# + 2 shaders, byte-exact) | ✅ done, hashes in `docs/RESTORED_FILES_SHA256.txt` |
| Unity 6 project (URP 17, Forward+, packages) | ✅ project on disk, opens directly |
| URP Quality60 / Performance120 assets | ⚙️ **generated on first import** by the editor bootstrap (see §4) |
| Scene `TunnelVerticalSlice.unity` with full hierarchy | ✅ 113 GameObjects, 9 233 lines, 250 104 B, all references resolved |
| AudioMixer with `MasterLowPassCutoff` | ⚠️ **not auto-creatable** — 30-second manual step, see §6 |
| NavMesh baked | ⚙️ **baked on first import** (`MetroS25 → 0. Run Full Bootstrap`) |
| C# compile: 0 errors | ✅ verified with Roslyn against Unity API stubs (§2) |
| Shader errors: 0 | ✅ verified by ShaderLab/HLSL lint + shader↔script property cross-check (§3) |
| AI vision/attack masks split, enemy colliders | ✅ 34 machine-checked invariants decoded from the scene (§3.3) |
| 8 code findings from pass 1 | ✅ fixed (§2.2) |
| **Android APK built** | ❌ **NOT BUILT** — no Unity editor, license or Android SDK in this sandbox (§1) |

The APK could not be produced here: producing it requires the Unity 6 editor (licence activation),
the Android SDK/NDK + OpenJDK toolchain, and ~15 GB of downloads. **None of that is available in this
environment, and it cannot be faked** — a hand-crafted `.apk` would not be a working build. Everything
that *can* be verified or produced deterministically without the editor **is** produced and verified
below, and the project is wired so that a single command produces the APK on a machine with Unity.

---

## 1. What was actually produced / run here

```
MetroS25/
├── Assets/
│   ├── Scripts/           19 original C# (spec §8) + UI/S25HudButton.cs (added glue)
│   ├── Shaders/           2 original shaders
│   ├── Scenes/            TunnelVerticalSlice.unity  (generated, 113 GameObjects)
│   ├── Prefabs/           6 pooled VFX prefabs (Bullet, Tracer, MuzzleFlash, ShellCasing, Spark, WallDecal)
│   ├── Materials/         11 materials (URP/Lit + 2 custom shaders)
│   ├── Editor/            4 build/automation scripts (bootstrap, scene tools, build, auto-installer)
│   └── Plugins/Android/   AndroidManifest.xml  (with android.permission.VIBRATE)
├── Packages/manifest.json (URP 17.0.3, Input System 1.11.2, AI Navigation 2.0.5, UGUI 2.0.0)
├── ProjectSettings/       ProjectVersion, ProjectSettings, GraphicsSettings, QualitySettings,
│                          TagManager, AudioManager, DynamicsManager, TimeManager,
│                          NavMeshAreas, EditorBuildSettings
├── build_apk.sh / .bat    one-command Unity batchmode build (release/dev/bootstrap)
├── tools/                 generators + 4 independent validators + verify_all.sh
├── build/                 all logs referenced in this document
└── docs/                  this log, missing-asset list, compliance matrix, hierarchy, hashes
```

Reproduce every number below with:

```bash
tools/verify_all.sh          # 4 checks, logs into build/
```

---

## 2. Check 1/4 — C# compilation (real Roslyn, Unity API stubbed)

Unity is not installed, so the scripts were compiled with the .NET 8 SDK **against a hand-written
API-surface stub** of the Unity types the scripts use (`tools/csharp_check/UnityEngineStubs.cs`,
`EditorAndAndroidStubs.cs`, ~900 lines). This is not a substitute for Unity, but it does prove:
syntax, name resolution, member names, argument types, `using` correctness, generic constraints and
the `UNITY_ANDROID` / `UNITY_EDITOR` pre-processor branches.

**Compiled inputs:** all 19 runtime scripts + `S25HudButton.cs` + 4 editor scripts, with
`LangVersion 9.0` (Unity 6's C# level) and `UNITY_ANDROID; UNITY_EDITOR` defined.

```
Build succeeded.
    0 Warning(s)
    0 Error(s)
```
Full log: `build/csharp_compile.log`.

### 2.1 Defects this harness caught (and fixed) in the tooling I wrote

| # | Defect | Fix |
| --- | --- | --- |
| 1 | `surface.collectObjects = CollectObjects.Children` — `CollectObjects` is a **nested** enum of `NavMeshSurface`; would not compile in Unity | `NavMeshSurface.CollectObjects.Children` |
| 2 | `S25SceneTools.cs` used `AtmosphereAudioController` without `using MetroS25.Audio;` | added using |
| 3 | `S25URPSetup.cs` had a `SetDirty(data]` typo and a dead helper parameter | fixed |
| 4 | `S25AutoInstaller.cs` `GetEnvironmentVariable(...).Equals("1")` → `NullReferenceException` in batch mode | `!= "1"` |

These are exactly the class of error that would have surfaced as "0 errors" claims that are false —
which is why the compile step is reported honestly rather than asserted.

### 2.2 Defects fixed in the delivered scripts (pass 2)

Requested fixes, all compiled and re-verified. Full before/after hashes in
`docs/FIXED_FILES_SHA256.txt` (baseline stays in `docs/RESTORED_FILES_SHA256.txt`).

| File | Change |
| --- | --- |
| `AI/HumanoidEnemy.cs` | new `[SerializeField] LayerMask attackMask = ~0`; `FireShotAtPlayer()` raycasts `attackMask` instead of `visionMask` |
| `AI/MutantNosalis.cs` | `ProjectToNavMesh()` (`NavMesh.SamplePosition`) used for both flee targets — no more frozen mutants behind a wall |
| `Weapons/WeaponBase.cs` | `PerformHitscanShot(..., bool spawnVfx = true)`; muzzle flash / tracer / casing / `OnFired` are per-shot, not per-pellet |
| `Weapons/DupletShotgun.cs` | passes `spawnVfx: i == 0` → 1 flash per trigger pull instead of up to 14 |
| `Core/ObjectPoolManager.cs` | `MaxCapacity` enforced (`CanGrow` + per-type created counters); returns `null` at cap instead of growing |
| `Survival/DiegeticHealthSystem.cs` | mixer cutoff pushed only on ≥5 Hz change; warns once if `MasterLowPassCutoff` is not exposed |
| `Performance/S25PerformanceManager.cs` | auto-collected tunnel lights now exclude the player's flashlight/lighter |
| `Player/MobileInputRouter.cs` | joystick knob driven from `_touchMove`; gyro bias averaged over 15 frames; `CalibrateGyroscope()` restarts the measurement |
| `Scenes/TunnelVerticalSlice.unity` | vision→geometry only (1025), `attackMask` = 1281, `CapsuleCollider` on all 3 enemies, joystick RectTransforms wired |

---

## 3. Checks 2/4, 3/4 and 4/4 — assets, shaders, project settings, masks

### 3.1 Unity asset graph (`build/asset_validation.log`)

```
{"files_parsed": 18, "refs_checked": 3124, "fields_checked": 254, "guid_refs": 189}
All YAML files parsed, all references resolved, all serialized field names match the C# sources.
```

What this proves:

* **18** YAML assets (scene, 6 prefabs, 11 materials) parse as valid Unity YAML.
* **3 124** internal `{fileID: …}` references resolve to an object in the same file — no dangling
  component/transform links.
* **189** `{guid: …}` references resolve: either to a project asset `.meta` or to a verified
  package GUID. Package GUIDs were **extracted from the real package tarballs**
  (UGUI `Image fe87c0e1…`, `Text 5f7201a1…`, `CanvasScaler 0cd44c10…`, EventSystem `76c392e4…`,
  Input System `InputSystemUIInputModule 01614664…`, AI Navigation `NavMeshSurface 7a5ac11c…`,
  URP `Lit 933532a4…`, `UniversalAdditionalCameraData a79441f3…`) — not guessed.
* **254** serialized field names in the scene are cross-checked against the actual
  `[SerializeField]`/public fields of the matching C# class, **including inherited protected fields**
  (`WeaponBase` → `BastardSMG`, `EnemyAIBase` → `HumanoidEnemy`). Unity silently drops unknown keys,
  so this check is what prevents "the inspector looks empty" bugs.
* No duplicate GUIDs.

### 3.2 Shaders (`build/shader_project_validation.log`)

```
MetroS25/GasMaskGlass           braces OK · 1 HLSLPROGRAM/ENDHLSL · UniversalPipeline · vertex+fragment · Core.hlsl · 10 props
MetroS25/VolumetricLightCone    braces OK · 1 HLSLPROGRAM/ENDHLSL · UniversalPipeline · vertex+fragment · Core.hlsl + DeclareDepthTexture.hlsl · 8 props
```
plus shader↔script property cross-check — every `Shader.PropertyToID`/`SetFloat` in C# resolves to a
declared property:

| Property | Written by | Declared in |
| --- | --- | --- |
| `_MaskOpacity`, `_Condensation`, `_CrackLevel`, `_WipeProgress`, `_BreathFog` | `GasMaskSystem.cs` | `GasMaskGlass.shader` |
| `_EmissionColor` | `WristWatchController.cs` | URP/Lit (LED renderer) |

`0 errors, 1 warning` (the warning is expected: URP assets are assigned at import, see §4).

### 3.3 Mask & collider semantics (`build/mask_validation.log`)

New in pass 2 — the masks are decoded straight out of the scene and asserted, so the split cannot
silently regress. **34 checks passed, 0 failed.**

```
HumanoidEnemy_01.visionMask = 1025 -> Default, Environment        (Player and Enemy excluded, by design)
MutantNosalis_01/02.visionMask = 1025 -> Default, Environment
HumanoidEnemy_01.attackMask = 1281 -> Default, Environment, Player (Enemy excluded: no self-hits)
BastardSMG/DupletShotgun.hitMask = 4294967039 -> every layer except Player
WeaponManager.enemyMask = 512 -> Enemy
PlayerLightDetector.occlusionMask = 1025 -> Default, Environment
CapsuleCollider: Humanoid r0.38 h1.8 y0.9 · Nosalis r0.45 h1.1 y0.55 · all on layer 9 (Enemy)
```

### 3.4 Project settings vs spec §4 (`build/shader_project_validation.log`)

| Spec requirement | Verified value |
| --- | --- |
| Graphics API = Vulkan only, automatic **off** | `m_APIs: 15000000` (LE int 21 = Vulkan), `m_Automatic: 0` |
| Scripting backend = IL2CPP | `scriptingBackend.Android: 1` |
| Architectures = ARM64 only | `AndroidTargetArchitectures: 2` |
| Min API 29 / Target API 35 | `29` / `35` |
| Default orientation = Landscape Left | `defaultScreenOrientation: 3` |
| Render Outside Safe Area = ON | `androidRenderOutsideSafeArea: 1` |
| Optimized Frame Pacing (Swappy) = ON | `androidUseSwappy: 1` |
| Color space = Linear | `m_ActiveColorSpace: 1` |
| Managed stripping = Medium | `managedStrippingLevel.Android: 2` |
| Texture compression = ASTC | `m_BuildTargetDefaultTextureCompressionFormat: 3` |
| Active Input Handling = new Input System | `m_ActiveInputHandler: 1` |
| Custom main manifest in use | `useCustomMainManifest: 1` |
| `android.permission.VIBRATE` | present in `AndroidManifest.xml` (valid XML, UnityPlayerActivity) |
| Quality levels | `[0] Quality60`, `[1] Performance120` |
| Packages | URP 17.0.3 · Input System 1.11.2 · AI Navigation 2.0.5 · UGUI 2.0.0 |

---

## 4. Why URP assets are generated, not committed

`URP_Quality60.asset` / `URP_Perf120.asset` / `ForwardPlusRenderer.asset` must contain the
`UniversalRenderPipelineAsset` and `UniversalRendererData` script GUIDs **of the URP build shipped with
the installed editor**. URP 17 is editor-bundled (it is not on the public package registry), so writing
those YAML files by hand would produce either a broken asset or one that silently misses fields when
the user runs a different 17.x patch. Committing guessed YAML here would be the classic "works on the
author's machine" bug.

Instead `Assets/Editor/S25URPSetup.cs` creates them through the URP API and then sets the doc's values
by serialized-field **name with existence checks**, logging anything the running version does not
expose (`m_RenderingMode = 2` Forward+, depth ON, opaque OFF, MSAA 1 = off, HDR ON, SRP Batcher ON,
Soft/Hard shadows, 2048/1024 vs 1024/512, shadow distance 32/18, render scale 1.0/0.75, motion vectors
ON for SGSR 2 / STP). `S25SceneTools.cs` then injects the package components that cannot be
hand-authored safely (`NavMeshSurface`, `InputSystemUIInputModule`, `UniversalAdditionalCameraData`),
bakes the NavMesh, and binds the URP asset + glass material into the scene. This runs automatically
once on first import (`S25AutoInstaller`, marker `ProjectSettings/S25BootstrapDone.txt`) and again
before every build.

Consequence, stated plainly: on the very first open you will see the URP assets appear in
`Assets/Settings/` and the NavMesh bake — that is expected, not a failure.

---

## 5. Scene content (spec §5) — extracted from the generated YAML

Full tree: `docs/SCENE_HIERARCHY.txt` (113 GameObjects). Abridged:

```
Player                             CharacterController, FirstPersonController, MobileInputRouter,
│                                  DiegeticHealthSystem, GasMaskSystem, PlayerLightDetector
├── CameraPivot → Main Camera       Camera (post-FX ON, AA OFF, depth ON, opaque OFF set by bootstrap)
├── WeaponRig                      WeaponManager
│   ├── BastardSMG                 BastardSMG + Body + muzzlePoint + shellEjectPoint
│   └── DupletShotgun              DupletShotgun + Body + muzzlePoint + shellEjectPoint
├── Flashlight                     FlashlightAndDynamo
│   ├── Spot Light                 Light (Spot, 18 cd, 24 m, 44°)
│   └── VolumetricLightCone        mesh + MetroS25/VolumetricLightCone material
├── Lighter                        LighterController + FlameLight + FlameVisual
└── WristWatch                     WristWatchController + minuteHand + secondHand + StealthLed
HUD                                Canvas(overlay) + CanvasScaler(2340×1080) + GraphicRaycaster
└── SafeAreaRoot                   ← MobileInputRouter.hudSafeAreaRoot
    ├── GasMaskGlass               Image + GasMaskGlass material ← GasMaskSystem.gasMaskGlassMaterial
    ├── DamageVignette             Image ← DiegeticHealthSystem.damageVignetteImage
    ├── JoystickBase / Knob        knob driven by MobileInputRouter.UpdateJoystickVisual()
    └── Buttons/                   15 buttons → MobileInputRouter.On*Button* via S25HudButton
GameSystems                        ObjectPoolManager(6 prefab pools) + S25PerformanceManager
│                                  + AtmosphereAudioController + 5 AudioSources
Tunnel                             NavMeshSurface(Children) + floor/ceiling/2 walls/2 ends,
│                                  3 pipes, 6 beams, 4 crates, 6 lamp point-lights, 1 dim fill light
Enemies                            HumanoidEnemy_01 (burst fire, muzzlePoint, 4 patrol points,
│                                     CapsuleCollider r0.38 h1.8)
                                   MutantNosalis_01/02 (flee-from-light, 4 patrol points,
                                      CapsuleCollider r0.45 h1.1) — all on layer 9 (Enemy)
EventSystem                        EventSystem (InputSystemUIInputModule added by bootstrap)
```

All enemies carry a real `CapsuleCollider` on layer **9 (Enemy)**, so weapon hitscan
(`hitMask` = everything but Player) and `WeaponManager.enemyMask = 512` both reach them; see §3.3.

All 6 `ObjectPoolManager` channels are wired: `Bullet, Tracer, MuzzleFlash, ShellCasing, Spark, WallDecal`
with capacities 16–48 initial / 64–160 max.
Tunnel lamps are wired into **both** `S25PerformanceManager.tunnelLights` (distant-light culling) **and**
`PlayerLightDetector.sceneLights` (stealth illumination) — the spec's "lights are picked up automatically".

---

## 6. Manual items — full numbered checklist

The complete 6-item checklist (audio mixer, Android toolchain, audio clips, textures, unimplemented
gameplay hooks, on-device verification) lives in
**[`docs/MISSING_ASSETS_AND_FINDINGS.md` §4](MISSING_ASSETS_AND_FINDINGS.md)**. Summary of the two that
block specific features:

| # | Item | Why it is not automated | Exact step |
| --- | --- | --- | --- |
| 1 | **AudioMixer `MasterLowPassCutoff`** | `AudioMixerController` is an internal editor type; the exposed-parameter GUID is a Unity-internal hash that cannot be reproduced by hand. Bootstrap attempts creation via reflection and degrades loudly. | `Assets → Create → Audio → Audio Mixer` → name `TunnelAudioMixer`, save to `Assets/Audio/` → select **Master** → *Add Effect → Lowpass* → right-click **cutoffFrequency → Expose to script**, rename to `MasterLowPassCutoff` → run `MetroS25 → 2. Finish Scene` to bind it. `DiegeticHealthSystem` null-checks the mixer, so the game runs without it (only the muffled-low-health effect is lost). |
| 2 | **Unity licence** | Activation needs your Unity ID. | `unity-editor -projectPath MetroS25` once, sign in. |
| 3 | **Android SDK/NDK + OpenJDK** | ~6 GB toolchain. | Unity Hub → *Add modules → Android Build Support (SDK/NDK/OpenJDK)*. |
| 4 | **SGSR 2 URP Render Feature** | Qualcomm package, not in public registry → spec's own fallback applies. | URP asset → *Upscaling Filter = STP* (bootstrap already enables motion vectors + DRS range). Attach SGSR 2 later the same way if you get the package. |

---

## 7. How to build the APK (one command, on a machine with Unity)

Two wrapper scripts sit in the project root and do everything (auto-detect the editor, run batchmode,
keep the log). Both call the same editor entry point, `BuildScript.BuildAndroidApk`.

```bash
# macOS / Linux
./build_apk.sh                      # release  -> build/MetroS25.apk
./build_apk.sh dev                  # development -> build/MetroS25_dev.apk
./build_apk.sh --unity "/Applications/Unity/Hub/Editor/6000.0.32f1/Unity.app/Contents/MacOS/Unity"
./build_apk.sh --bootstrap          # URP assets + scene + NavMesh only
```

```bat
rem Windows
build_apk.bat                       rem release
build_apk.bat dev                   rem development
build_apk.bat --unity "C:\Program Files\Unity\Hub\Editor\6000.0.32f1\Editor\Unity.exe"
build_apk.bat --bootstrap
```

What the wrapper runs (also usable verbatim, as in spec §7):

```bash
Unity -batchmode -nographics -quit \
  -projectPath "$(pwd)" -buildTarget Android -accept-apiupdate \
  -executeMethod BuildScript.BuildAndroidApk \
  -logFile build/build_android_release.log
```

`BuildScript` (`Assets/Editor/BuildScript.cs`, global namespace) exposes:

| Method | Result |
| --- | --- |
| `BuildScript.BuildAndroidApk` | full pipeline → `build/MetroS25.apk`, exit code 0/1 |
| `BuildScript.BuildAndroidApkDevelopment` | full pipeline → `build/MetroS25_dev.apk` |
| `BuildScript.Bootstrap` | URP assets + scene components + NavMesh with no APK (fast warm-up) |

`S25BuildAndroid.BuildApk()` runs, in this order, and re-applies **every** §4.2 constraint through the
`PlayerSettings` API at build time (the YAML in `ProjectSettings/` is only the baseline):

1. **Preflight** — Android module present? URP 17 runtime present? scene file present? A missing piece
   is written into the report as a readable sentence instead of an editor stack trace.
2. **URP** — `S25URPSetup.SetupAll()` creates/refreshes `URP_Quality60`, `URP_Perf120`,
   `ForwardPlusRenderer` (Forward+, Depth Texture ON, Opaque Texture OFF, HDR ON, MSAA OFF,
   SRP Batcher ON, shadows 2048/1024 vs 1024/512, distance 32/18, render scale 1.0/0.75).
3. **Scene** — `S25SceneTools.FinishScene()` injects `NavMeshSurface` / `InputSystemUIInputModule` /
   `UniversalAdditionalCameraData`, binds the URP asset + glass material, **bakes and saves the
   NavMesh** into `Assets/Scenes/TunnelNavMesh.asset`, saves the scene, then reports null references.
4. **Build settings** — the scene is inserted into `EditorBuildSettings` if it is not there yet.
5. **Player Settings** — Vulkan only, IL2CPP, ARM64, min 29 / target 35, ASTC, Landscape Left,
   Render Outside Safe Area, Optimized Frame Pacing, Linear, stripping Medium,
   `com.metros25.verticalslices`, debug-keystore signing (installable, not store-ready).
6. **Build** — `BuildPipeline.BuildPlayer` into `build/`, then it verifies the APK exists and hashes it.

Artefacts written by a run:

* `build/MetroS25.apk` (or `MetroS25_dev.apk`) — expected path **`MetroS25/build/MetroS25.apk`**
* `build/build_android_release.log` — full Unity log (requested name; `dev` builds write
  `build/build_android_dev.log`, bootstrap writes `build/build_bootstrap.log`)
* `build/build_report_release.txt` — mode, preflight results, applied settings, result, error/warning
  counts, size, duration, absolute APK path, byte size, **SHA256**, plus per-step errors on failure

Exit codes: `0` APK ready · `1` build failed (wrapper prints the report and the last 40 log lines) ·
`2` bad usage / Unity not found.

Troubleshooting:

| Symptom | Cause / fix |
| --- | --- |
| `Preflight: Android module: MISSING` | Unity Hub → Installs → *Add modules* → Android Build Support (+ SDK/NDK/OpenJDK) |
| Build stops at IL2CPP with "UnityEditor is not activated" | sign in to the Unity Hub once |
| Gradle/Java error on first run | the bundled OpenJDK is missing — same module install as above |
| NavMesh bake logs a warning in `-nographics` mode | run `S25_NOGRAPHICS=0 ./build_apk.sh` (Windows: `set S25_NOGRAPHICS=0`) |
| APK builds but the scene is empty in the build | the scene must be in Build Settings — the pipeline adds it; check the report line `Build settings:` |

### 7.1 Cloud build (GitHub Actions + GameCI) — no local machine needed

`.github/workflows/build-android.yml` runs the same `BuildScript.BuildAndroidApk` on a free
`ubuntu-latest` runner inside the GameCI editor container:

* `game-ci/unity-builder@v4` with `unityVersion: 6000.0.32f1`, `targetPlatform: Android`,
  `androidExportType: androidPackage` (APK), `buildMethod: BuildScript.BuildAndroidApk`
  (`…BuildAndroidApkDevelopment` when the `mode` input is `dev`), `allowDirtyBuild: true`
  (the build legitimately rewrites `Assets/Settings`, `Assets/Scenes` and `ProjectSettings`).
* Disk: a "free disk space" step removes the runner's unused Android SDK (~9 GB), .NET, GHC,
  CodeQL, boost and prunes docker — Unity + Android module + IL2CPP need ~30 GB.
  `/opt/hostedtoolcache` is deliberately kept because `checkout`/`upload-artifact` need its Node.
* Speed: `actions/cache@v4` on `Library` (key = hash of `Assets/Packages/ProjectSettings`) and on
  `~/.cache/unity3d` (Bee/IL2CPP).
* Artifacts (`retention-days: 14`, `if: always()`): `build/MetroS25.apk`,
  `build/build_report_release.txt`, `build/build_android_release.log` (+ the `_dev` variants).
* Exit codes: GameCI treats a custom `buildMethod` as successful only on Unity exit `0`;
  `BuildScript` calls `EditorApplication.Exit(0/1)`, so a failed build fails the job.
* The build log file is produced by the editor script itself (`Application.logMessageReceived`
  mirrored into `build/build_android_<mode>.log`), because in CI Unity is launched by GameCI and
  never receives our `-logFile` argument.
* Licence: `.github/workflows/activation.yml` requests the manual `.alf` (the only route that needs
  no desktop Unity Hub); the resulting `.ulf` goes into the `UNITY_LICENSE` secret, plus
  `UNITY_EMAIL` / `UNITY_PASSWORD`. Phone checklist: `CLOUD_BUILD_FROM_PHONE.md`.

YAML structural validation (parsed, triggers/jobs/steps/`uses` pins/`retention-days` checked):
**3/3 files valid** — `.github/workflows/build-android.yml`, `.github/workflows/activation.yml` and the
one-paste phone bootstrap `tools/github/00-setup.yml`. The bootstrap's unpack step was additionally
executed for real against a local bare git remote: 150 files committed, `MetroS25.zip` removed, the
bootstrap file self-deleted, `build-android.yml` + `activation.yml` present after the run.

---

## 8. Verdict against the spec's Definition of Done (§7)

| DoD criterion | Verdict |
| --- | --- |
| Compiles with 0 C# errors, 0 shader errors | ✅ static proof above; Unity-side re-check happens on first import |
| Enemies damageable **and** dangerous (mask split + colliders) | ✅ configuration proven by §3.3; damage exchange still needs a device run |
| APK builds (ARM64/IL2CPP/Vulkan/API 35) | ⛔ not run — configuration verified, build blocked by missing toolchain (§1) |
| All 6 subsystems present | ✅ all components present and wired in the scene; runtime behaviour unverified (needs a device) |
| Safe Area keeps HUD off the 2340×1080 cutout | ⚙️ `SafeAreaRoot` bound to `MobileInputRouter.hudSafeAreaRoot`, `Render Outside Safe Area` ON, CanvasScaler 2340×1080 — needs one on-device look |

Runtime/visual validation (frame pacing, DRS stepping, mutant light-flee behaviour, gyro calibration)
genuinely requires the S25 and cannot be asserted from this environment; the report deliberately does
not claim it.
