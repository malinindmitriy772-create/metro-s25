# Missing assets, fixes applied, and manual checklist

Pass 2 (after the owner's review). Everything programmatically fixable **without** Unity Editor, real
textures or real audio has been fixed in the project. What genuinely needs the editor or art is at the
bottom as a short numbered checklist.

Legends: ✅ fixed in this pass · 🔧 was already correct in the scene · 🖐 needs a human (checklist §4)

---

## 0. Status of every finding

| # | Finding | Status | Where |
| --- | --- | --- | --- |
| 1 | `visionMask` used for both LOS **and** enemy fire → enemies could never damage the player | ✅ split | `HumanoidEnemy.attackMask` (new field), `EnemyAIBase.visionMask` now geometry-only |
| 2 | Enemies had no colliders → unshootable, un-meleeable | ✅ added | `CapsuleCollider` on `HumanoidEnemy_01` (r 0.38 / h 1.8 / y 0.9), `MutantNosalis_01/02` (r 0.45 / h 1.1 / y 0.55) |
| 3 | Weapon `hitMask` included the Player layer (own collider could block shots) | 🔧 kept, now asserted | both weapons = all layers except Player (includes Enemy) |
| 4 | `ObjectPoolManager.MaxCapacity` was never enforced (unbounded growth) | ✅ fixed | `CanGrow()` + per-type created counters |
| 5 | `DupletShotgun` spawned flash/tracer/casing per **pellet** (14× per double-barrel shot) | ✅ fixed | `PerformHitscanShot(..., spawnVfx)`; only pellet 0 spawns per-shot VFX |
| 6 | `MutantNosalis` flee target could fall outside the NavMesh → mutant froze | ✅ fixed | `ProjectToNavMesh()` via `NavMesh.SamplePosition`, used in both flee paths |
| 7 | On-screen joystick had no code hook (static decoration) | ✅ fixed | `MobileInputRouter.joystickBase/joystickKnob` + `UpdateJoystickVisual()` |
| 8 | `DiegeticHealthSystem` called `AudioMixer.SetFloat` every frame | ✅ fixed | written only when the value moves ≥ 5 Hz, warns once if the param is not exposed |
| 9 | `S25PerformanceManager` auto-collect picked up the player's own lights (double counting in stealth) | ✅ fixed | player-parented lights filtered out when auto-collecting |
| 10 | `CalibrateGyroscope()` never called; single-sample bias | ✅ fixed | bias averaged over 15 frames, `CalibrateGyroscope()` restarts the measurement |
| 11 | `GasMaskSystem` spare-filter pickups / `AddSpareFilter` have no caller | 🖐 gameplay, not a bug | checklist #5 |
| 12 | No diegetic ammo readout (`ReserveAmmo` / `MgrCurrencyReserve` unexposed) | 🖐 feature | checklist #5 |

Mask/collider invariants are now **machine-checked** by `tools/validate_masks.py` (34 assertions,
run as step 4/4 of `tools/verify_all.sh`), so a future edit cannot silently re-break them:

```
visionMask (both enemy types) = 1025  -> Default, Environment        (no Player, no Enemy)
attackMask (humanoid)         = 1281  -> Default, Environment, Player
weapon hitMask                = 4294967039 -> all layers except Player
WeaponManager.enemyMask       = 512   -> Enemy
PlayerLightDetector.occlusion = 1025  -> Default, Environment
```

---

## 1. Missing binary assets → substituted with primitives/placeholders

### 1.1 Audio — all 5 AudioSources are silent

No `.wav`/`.ogg` were in the handoff. The 5 `AudioSource` components exist and are wired, but
`m_audioClip` is empty, so the build is silent.

| Serialized field | Expected content | Current state |
| --- | --- | --- |
| `tunnelAmbientSource` (clip) | looping tunnel room-tone | empty, source wired |
| `waterDripClips[]` | 3–6 drip one-shots | **empty array** → `UpdateWaterDrips()` returns early |
| `maskBreathSource` (clip) | looped mask breathing | empty, source wired |
| `dynamoCrankSource` (clip) | looping crank | empty, source wired |
| `dryFireBoltClickClip` / `maskToggleClip` / `maskWipeClip` / `filterSwapClip` | one-shots | `null` |

Every call site is null-guarded — dropping clips into `Assets/Audio/` and assigning them needs no code
change.

### 1.2 Textures — shader inputs fall back to Unity defaults

| Shader | Property | Fallback | Visual consequence |
| --- | --- | --- | --- |
| `GasMaskGlass` | `_CondensationTex` | `"gray"` | no droplet detail, only the procedural level |
| `GasMaskGlass` | `_CrackTex` | `"black"` | `_CrackLevel` modulates nothing → cracks invisible |
| `VolumetricLightCone` | `_DustNoiseTex` | `"white"` | no dust drift, smooth cone |

### 1.3 Art — everything is Unity primitives

| Object | Substitution |
| --- | --- |
| `BastardSMG` / `DupletShotgun` | scaled boxes |
| `HumanoidEnemy_01` | capsule + `EnemyRag` material (collider is now a proper `CapsuleCollider`, not the mesh) |
| `MutantNosalis_01/02` | capsule + `EnemyFlesh` — **no legs, no animation** |
| Tunnel | 6 boxes + 3 pipes + 6 beams + 4 crates |
| `Flashlight` cone | cylinder + `MetroS25/VolumetricLightCone` |
| `WristWatch` | cylinder case + 2 box hands + sphere LED |
| VFX prefabs | 6 primitives (Bullet, Tracer, MuzzleFlash, ShellCasing, Spark, WallDecal) |

### 1.4 Other

Skybox none (flat dark ambient + fog, correct for a tunnel) · HUD uses built-in `LegacyRuntime.ttf` ·
no HUD sprites/icons · 6 point lamps + 1 dim fill, **not baked** · SGSR 2 absent → STP/DRS path.

---

## 2. What the pass-2 code changes actually do (review notes)

1. **`HumanoidEnemy.cs`** — new `[SerializeField] private LayerMask attackMask = ~0;` and
   `FireShotAtPlayer()` now raycasts with `attackMask`. Default `~0` keeps the original behaviour if the
   field is ever left untouched.
2. **`EnemyAIBase.visionMask`** in the scene = `1025`. It is used only by the LOS `Linecast`, so it must
   not contain the player's own capsule; Enemy is excluded too so one mutant cannot blind another.
3. **`WeaponBase.PerformHitscanShot(float, float, bool, bool spawnVfx = true)`** — the optional 4th
   parameter is source-compatible: existing single-pellet callers (`BastardSMG`) are unchanged.
4. **`ObjectPoolManager`** — when a channel hits `MaxCapacity` the spawn returns `null` instead of
   allocating. All call sites already null-check the result (`WeaponBase.SpawnPooled` does, and
   `if (flash != null)` guards the scale write).
5. **`MobileInputRouter`** — the two new `RectTransform` fields are optional; if they are not assigned
   the visual update is a no-op, so no existing scene breaks.

---

## 3. Additions made by the build engineer (not in the 21-file manifest)

| File | Why |
| --- | --- |
| `Assets/Scripts/UI/S25HudButton.cs` | binds one HUD button to one `MobileInputRouter.On*Button*` via `IPointerDown/Up/Exit` (instead of ~1000 lines of EventTrigger YAML) |
| `Assets/Editor/S25URPSetup.cs` | creates URP Quality60/Perf120 + Forward+ renderer data, assigns quality levels, best-effort AudioMixer |
| `Assets/Editor/S25SceneTools.cs` | injects package components, bakes NavMesh, binds asset references, reports null references |
| `Assets/Editor/S25BuildAndroid.cs` | enforces spec §4.2 via `PlayerSettings`, builds the APK, writes the build report |
| `Assets/Editor/S25AutoInstaller.cs` | runs the bootstrap once on first import |

The scene holds the two enemy archetypes as **direct GameObjects**, not prefab instances: prefab
instances would need per-instance `m_Modifications` blocks to reference scene objects (`playerTarget`,
`patrolPoints`). Prefab assets for enemies are therefore not shipped — use *Prefab → Apply* in the
editor if you want prefab-based spawning.

---

## 4. Manual checklist (Unity Editor / art) — 6 items, ~15 minutes

1. **AudioMixer parameter** — `Assets → Create → Audio → Audio Mixer`, name `TunnelAudioMixer`, save to
   `Assets/Audio/`; on **Master** add *Lowpass*; right-click `cutoffFrequency → Expose to script`,
   rename to `MasterLowPassCutoff`; then run `MetroS25 → 2. Finish Scene` to bind it to
   `DiegeticHealthSystem.masterMixer`. (Until then the log warns once and health audio simply stays
   unfiltered.)
2. **Android toolchain + licence** — Unity Hub → *Add modules → Android Build Support (SDK/NDK/OpenJDK)*,
   then sign in once. Then `./build_apk.sh` (macOS/Linux) or `build_apk.bat` (Windows) — see
   `BUILD_APK_QUICKSTART.md`.
3. **Assign the 9 audio clips** on `GameSystems → AtmosphereAudioController` (table §1.1).
4. **Import the 3 textures** and assign them on `GasMaskGlass.mat` / `VolumetricCone.mat` (table §1.2);
   set ASTC 4x4 for the glass/dust maps (UI/mask) and 6x6 for environment maps.
5. **Gameplay hooks that were never implemented** (not bugs, missing content): a caller for
   `GasMaskSystem.AddSpareFilter()` (filter pickups) and a diegetic ammo readout (`WeaponBase.ReserveAmmo`,
   `BastardSMG.MgrCurrencyReserve`) — e.g. on the wrist watch or the SMG's magazine window.
6. **On device**: confirm frame pacing 60/120, DRS steps 1.00→0.85 / 0.75→0.67, mutant light-flee,
   gyro calibration and Safe Area on the 2340×1080 punch-hole — these cannot be asserted off-device.

Optional: swap the primitive enemy bodies for real rigs (then re-fit the `CapsuleCollider` sizes) and
re-bake the NavMesh (it is rebuilt automatically by `MetroS25 → 0. Run Full Bootstrap`).
