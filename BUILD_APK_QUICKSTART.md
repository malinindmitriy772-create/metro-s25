# Сборка APK на своём компьютере — MetroS25

**Короткая версия (6 шагов):**

1. Распакуй папку `MetroS25` целиком (в ней `Assets/`, `ProjectSettings/`, `Packages/`, `build_apk.*`) в путь без пробелов и кириллицы — например `C:\Dev\MetroS25` или `~/Dev/MetroS25`.
2. Unity Hub → установи **Unity 6000.0.32f1** и в *Add modules* отметь **Android Build Support** + *Android SDK & NDK Tools* + *OpenJDK*; один раз войди в аккаунт Unity (без лицензии IL2CPP не соберётся).
3. Запусти из папки проекта: Windows — двойной клик `build_apk.bat`; macOS/Linux — `chmod +x build_apk.sh && ./build_apk.sh` (нужен `dev` для отладочного APK).
4. Дождись окончания (первый запуск 5–15 мин: импорт, создание `URP_Quality60`/`URP_Perf120`/`ForwardPlusRenderer`, запекание NavMesh, Player Settings, сборка).
5. Забери `build/MetroS25.apk`, лог `build/build_android_release.log`, отчёт `build/build_report_release.txt` (там SHA256 и все применённые настройки); ставь `adb install -r build/MetroS25.apk`.
6. На Galaxy S25 проверь: в `adb logcat | findstr GfxDevice` (или `grep`) устройство **Vulkan**, HUD не обрезан «дыркой» камеры (Render Outside Safe Area), мушка/джойстик/кнопки работают на ощупь, враги получают урон и стреляют в ответ, мутанты убегают от фонарика, при низком HP звук глушится (если создан AudioMixer), 60/120 fps в `adb shell dumpsys gfxinfo com.metros25.verticalslices`.

---

## Что делает скрипт за тебя

| Шаг | Кто делает | Куда смотреть |
| --- | --- | --- |
| Создание URP-ассетов (Forward+, Depth ON, Opaque OFF, HDR ON, MSAA OFF, SRP Batcher ON) | `S25URPSetup.SetupAll()` | `Assets/Settings/`, отчёт |
| NavMesh на `Tunnel` + компоненты Input System / URP в сцене | `S25SceneTools.FinishScene()` | `Assets/Scenes/TunnelNavMesh.asset` |
| Player Settings под S25 (Vulkan only, IL2CPP, ARM64, API 35, ASTC, Landscape Left, Render Outside Safe Area, Optimized Frame Pacing) | `S25BuildAndroid.ApplyPlayerSettings()` | строки `--- Player settings applied ---` в отчёте |
| Сборка APK | `BuildPipeline.BuildPlayer` | `build/MetroS25.apk` |
| Всё это одной командой в batchmode | `build_apk.sh` / `build_apk.bat` → `BuildScript.BuildAndroidApk` | `build/build_android_release.log` |

Порядок шагов жёсткий: **preflight → URP → сцена+NavMesh → Build Settings → Player Settings → build**,
поэтому отдельно «сначала бутстрап, потом сборка» делать не нужно, но можно:
`./build_apk.sh --bootstrap` (или `build_apk.bat --bootstrap`) — прогреет проект без сборки APK.

## Аргументы скриптов

```
./build_apk.sh                    release APK -> build/MetroS25.apk
./build_apk.sh dev                development APK -> build/MetroS25_dev.apk
./build_apk.sh --unity /path/to/Unity    явный путь к редактору (иначе UNITY_PATH или автопоиск в Unity Hub)
./build_apk.sh --bootstrap        только URP + сцена + NavMesh
S25_NOGRAPHICS=0 ./build_apk.sh   без -nographics (если запекание NavMesh капризничает)
```

Windows: те же флаги у `build_apk.bat` (`build_apk.bat dev`, `build_apk.bat --unity "C:\...\Unity.exe"`).

## Exit codes (для CI)

`0` — APK создан · `1` — сборка упала (скрипт печатает отчёт и последние 40 строк лога) ·
`2` — неверные аргументы или Unity не найден.

## Если что-то не так

| Симптом | Что делать |
| --- | --- |
| `Unity 6 editor not found` | указать `--unity "<полный путь к Unity.exe / Unity>"` |
| `Preflight: Android module: MISSING` | Unity Hub → Installs → *Add modules* → Android Build Support (+ SDK/NDK/OpenJDK) |
| `UnityEditor is not activated` / IL2CPP падает | войти в Unity Hub (лицензия Personal подходит) |
| `Gradle`/`Java` ошибка на первом билде | не установлен OpenJDK — тот же модуль Android Build Support |
| APK собрался, но сцена пустая | отчёт, строка `Build settings:` — сцена должна быть в Build Settings (скрипт добавляет её сам) |
| Хочется проверить проект без Unity | `tools/verify_all.sh` — 4 статических проверки, 0 ошибок |

## Что всё ещё нужно руками (не блокирует сборку APK)

1. `Assets/Audio/TunnelAudioMixer.mixer` + Lowpass на Master + exposed-параметр `MasterLowPassCutoff` — иначе при низком HP звук не глушится (лог предупредит один раз).
2. Аудио-клипы (9 штук), текстуры стекла/пыли — проект соберётся и без них, но будет тихим и «чистым».
3. SGSR 2 (Qualcomm) — если не ставить, работает штатный fallback STP/DRS.

Подробности и полный список — `docs/MISSING_ASSETS_AND_FINDINGS.md`.
