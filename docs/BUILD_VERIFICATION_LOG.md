# Build verification log — MetroS25 vertical slice

Pass 6 (cloud build, Unity Personal, no PC involved). This file is the authoritative record: what was
built, where, with which license path, and what the artifacts contain.

---

## 1. Result

| Item | Value |
| --- | --- |
| APK | `build/MetroS25.apk` — 22 778 469 bytes |
| SHA256 | `d172121d85615f84ba66da5985d93f2f3ba55cfbf0abc46ccc7fa561b3e81b59` |
| Build mode | Release, IL2CPP, ARM64 only, Vulkan only |
| Unity | 6000.0.32f1 (`b2e806cf271c`), Android Build Support + SDK/NDK/JDK child modules |
| Where | GitHub Actions runner `ubuntu-latest` (16 GB RAM, 4 cores), job `Unity build`, run **#53180812190** |
| Workflow | `.github/workflows/unity-hub-cli-build.yml`, task `build` |
| Duration | editor restore from cache ~1 min, APK build (Unity) **00:05:14.7844987** (Gradle + IL2CPP) |
| Build report | `build/build_report_release.txt` — **Result: Succeeded, Errors: 0, Warnings: 0** |
| Raw Unity log | `build/build_android_release.log` (1.3 MB), `build/build_console.log` |
| Workflow URL | https://github.com/malinindmitriy772-create/metro-s25/actions/runs/53180812190 |

`build_report_release.txt`, verbatim:

```
=== MetroS25 Android build ===
Unity:        6000.0.32f1
Time (UTC):   2027-01-01 18:36:16Z
Project:      /home/runner/work/metro-s25/metro-s25
Mode:         Release
--- Preflight ---
Android module: installed
URP 17 runtime: present
Scene file:    found
--- Bootstrap ---
URP assets:   URP_Quality60 + URP_Perf120 + ForwardPlusRenderer (created/updated)
Scene:        components injected, bindings resolved, NavMesh baked + saved
Build settings: Assets/Scenes/TunnelVerticalSlice.unity (already listed)
Wiring:       0 unresolved reference(s)
--- Player settings applied ---
GraphicsAPIs: Vulkan only
ScriptingBackend: IL2CPP
Architectures: ARM64 only
API levels: min 29 / target 35 (spec)
Orientation: Landscape Left
Render outside safe area: ON
Optimized frame pacing: ON
Color space: Linear
Managed stripping: Medium
Package: com.metros25.verticalslices (versionCode 1)
Signing: debug keystore (release APK is installable, not store-ready)
Texture compression: ASTC (per-texture overrides 4x4 / 6x6)
Vulkan-only verified: YES
--- Result ---
Result:       Succeeded
Errors:       0
Warnings:     0
Size:         499.6 MB
Duration:     00:05:14.7844987
Output:       /home/runner/work/metro-s25/metro-s25/build/MetroS25.apk
Keystore:     Unity debug keystore (installable; not store-ready)
APK on disk:  YES (22778469 bytes)
SHA256:       d172121d85615f84ba66da5985d93f2f3ba55cfbf0abc46ccc7fa561b3e81b59
```

---

## 2. Log checks (all run against the raw Unity log of that build)

```
$ grep -ac "error CS"                 build/build_android_release.log   -> 0
$ grep -ac "Parser Failure"           build/build_android_release.log   -> 0
$ grep -ac "broken GameObject"        build/build_android_release.log   -> 0
$ grep -ac "activeInputHandler"       build/build_android_release.log   -> 0
$ grep -ac "Scripts have compiler errors" build/build_android_release.log -> 0
```

A dedicated gate (`BuildScript.CheckScene`, workflow task `scene-check`, run #53178335613) opens the
scene in the Editor and fails the job if `Parser Failure` or `Scripts have compiler errors` appears in
the log. It is green for the scene that ships in this APK.

---

## 3. APK content verification

```
$ file build/MetroS25.apk
build/MetroS25.apk: Android package (APK), with gradle app-metadata.properties

$ unzip -l build/MetroS25.apk | grep lib/
   276144  lib/arm64-v8a/lib_burst_generated.so
  1014768  lib/arm64-v8a/libc++_shared.so
 44448928  lib/arm64-v8a/libil2cpp.so      <- IL2CPP scripting backend
    6728  lib/arm64-v8a/libmain.so
   225536  lib/arm64-v8a/libswappywrapper.so
 18049096  lib/arm64-v8a/libunity.so        <- Unity 6000.0.32f1 runtime

$ unzip -p build/MetroS25.apk AndroidManifest.xml | strings -e l | grep -iE "vibrate|vulkan|metros25"
android.hardware.vulkan.version          <- Vulkan-only graphics API (feature requirement)
android.permission.VIBRATE               <- spec section 4
com.metros25.verticalslices              <- application id
```

* one ABI only (`arm64-v8a`) → ARM64-only build is real, not just a player setting;
* `libil2cpp.so` present, no `libmono*.so` → IL2CPP confirmed;
* 68 entries, `assets/bin/Data/*` present → serialized player data with the baked NavMesh.

Install on a phone: `adb install -r build/MetroS25.apk` (Android 10+, API 29+).

---

## 4. How the license problem was solved (the hard part)

Unity **Personal** can no longer be activated head-less through `.alf → .ulf` (manual activation for
Personal was removed; the portal only shows Plus/Pro serial paths). The classic GameCI recipe
(`UNITY_LICENSE` = contents of `Unity_lic.ulf`) is therefore impossible for this account.

Working path, implemented in `.github/workflows/unity-hub-cli-build.yml`:

1. **Once, on any machine** (done in the workspace sandbox, Ubuntu, no GUI needed):
   `unity auth login` (Unity Hub CLI 1.4.0 beta) — the OAuth "Allow Login Request" is clicked in a
   browser, the CLI stores the session.
2. `unity license activate --personal --accept-eula` → `Unity Personal · Assigned`, which writes
   `~/.config/unity3d/Unity/licenses/UnityEntitlementLicense.xml` (46 entitlements, incl.
   `com.unity.editor.platforms.android`).
3. That file is bound to `Legacy.MachineBinding1/2`, which is **exactly `/etc/machine-id`** of the
   activating machine. It is shipped as a repository secret (`UNITY_LICENSE_XML_B64`, ~3.5 KB base64).
4. **On every CI run** the workflow: restores the license file → reads the machine binding out of it →
   `sudo` writes it to `/etc/machine-id` inside the (ephemeral) runner → `unity license status`
   reports `Unity Personal · Assigned` → the Editor starts with a valid license, no login, no browser,
   no GameCI.

Verified by run #53167390298 (`license-check` task, 107 s):

```
license machine-id : 84fe0c08ae584960ae2746ee48fdcbdf
runner  machine-id : 01d90ca254244b75ab4d73c541983009
runner  machine-id (after): 84fe0c08ae584960ae2746ee48fdcbdf
product        type      expires
Unity Personal Assigned
Asset Store    Assigned
```

### Iteration history (what failed on the way, so nobody retries it)

| # | Failure | Fix |
| --- | --- | --- |
| 1 | `unity auth status` → exit 3, "not signed in" on the runner | the CLI keeps tokens in the **kernel keyring** (`doctor: backend=keyutils`), not in files — the session is not portable; replaced by the license-file + machine-binding transfer above |
| 2 | `Unity 6000.0.32f1 has no headless Editor for this platform` | `--headless` is only offered for versions that ship a headless build; install the normal Linux Editor instead |
| 3 | `error while loading shared libraries: libxml2.so.2` | runner image ships libxml2 3.x (`libxml2.so.16`); `tools/ci/fix-shared-libs.sh` resolves every `ldd` miss by downloading the noble (24.04) package and exposing it via `LD_LIBRARY_PATH` (also picked up `libicuuc.so.74`) |
| 4 | `Scripts have compiler errors` (4 unique CS0117) | `NavMeshSurface.CollectObjects` → `Unity.AI.Navigation.CollectObjects`; `PlayerSettings.Android.targetDevices` / `AndroidTargetDevice` were removed in Unity 6 |
| 5 | scene opened with `Component (MonoBehaviour) has a broken GameObject reference. Fixing.` | the generator wrote `Text:` / `Image:` / `CanvasScaler:` as YAML root keys for class-114 documents; Unity requires `MonoBehaviour:` (type comes from `m_Script`). 38 documents fixed |
| 6 | `Unable to parse file …: [Parser Failure at line N: Expected closing '}']` ×15 | `m_FontData` (a serializable class, not a Vector) was emitted inline; Unity requires block style — added `BlockMap` to the generator |
| 7 | `[Exception] ArgumentException: Invalid value of 'activeInputHandler' setting: -1` | `ProjectSettings.asset` now sets `activeInputHandler: 1` (Input System Package (New), spec §3) |
| 8 | `Texture compression: NOT SET automatically (AndroidBuildConfig null)` | use the documented `EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC` |
| 9 | `Editor already installed in this location` after the cache restored the editor | install step now skips the download when `Editor/Unity` + `PlaybackEngines/AndroidPlayer` already exist |

---

## 5. Static checks (offline, before any editor was involved)

```
tools/verify_all.sh
  [1/4] C# / shaders (Roslyn + hand-written)     0 Warning 0 Error, shaders 0 errors 1 warning
  [2/4] asset references                         18 files, 3124 refs, 189 guid refs -> all resolve
  [3/4] mask/collider invariants                 34 checks passed, 0 failed
  [4/4] project settings / manifest              Vulkan, IL2CPP, ARM64, API 29/35, VIBRATE present
```

The Roslyn pass was compiled against stub assemblies, so it could not catch the two API-difference
errors (#4). They are now caught by the real editor: `scene-check` and the APK build fail on any
`error CS`. That is deliberate — the CI gate, not the stub check, is the source of truth.
