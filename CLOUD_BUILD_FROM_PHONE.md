# Сборка APK с телефона — GitHub Actions + GameCI (без ПК)

Ты получаешь готовый APK из облака: GitHub бесплатно даёт раннер `ubuntu-latest`, `game-ci/unity-builder@v4`
поднимает Unity 6 + Android-модуль в докере, наш `BuildScript.BuildAndroidApk` создаёт URP-ассеты,
запекает NavMesh, применяет Player Settings и собирает `build/MetroS25.apk`.

Файлы в репозитории:

| Файл | Что делает |
| --- | --- |
| `.github/workflows/activation.yml` | выдаёт `.alf` для одноразовой активации Unity Personal |
| `.github/workflows/build-android.yml` | собственно сборка APK (ручной запуск, выбор release/dev), артефакты 14 дней |
| `tools/github/00-setup.yml` | исходник того самого одноразового файла, который ты вставляешь на шаге 4 |

---

## Чеклист: 7 шагов, всё в браузере телефона

1. **Скачай `MetroS25.zip`** из рабочей папки на телефон (Загрузки).
2. **Репозиторий уже создан** (`malinindmitriy772-create/metro-s25`, Public). Если начнёшь с нуля: `github.com/new` → Public → *Create repository*.
3. **Загрузи архив**: репозиторий → *Add file* → *Upload files* → `MetroS25.zip` → *Commit changes*. (Папку с телефона загрузить нельзя, один zip — можно.)
4. **Вставь один файл** — *Add file* → *Create new file* → имя ровно `.github/workflows/00-setup.yml` → вставь код из блока **«Код для шага 4»** ниже → *Commit changes*. Затем *Actions* → **00 setup (unpack + .alf)** → *Run workflow* (5–10 мин). Этот один запуск и распаковывает проект в репозиторий (150 файлов), и сразу запрашивает `.alf`.
5. **Скачай `.alf`** из артефакта **unity-activation-file-alf** этого же запуска → распакуй «Мои файлы» → открой `license.unity3d.com/manual` → загрузи `.alf` → **Unity Personal / free** → скачай `Unity_v6000.x.ulf`.
6. **Положи лицензию и логин в секреты**: *Settings* → *Secrets and variables* → *Actions* → *New repository secret* три раза: `UNITY_LICENSE` (весь текст `.ulf`; открыть как текст удобно через Google Drive → Google Документы), `UNITY_EMAIL`, `UNITY_PASSWORD` (буквы+цифры, спецсимволы ломают активацию).
7. **Собери APK**: *Actions* → **Build Android APK** → *Run workflow* → `release` → через 15–20 мин в артефакте **MetroS25-release-apk** лежит `build/MetroS25.apk`; размер и **SHA256** видны прямо на странице запуска в блоке *Summary*.

---

### Код для шага 4 (вставь целиком, 32 строки)

```yaml
name: 00 setup (unpack + .alf)
# Единственный файл, который нужно вставить руками (телефон): .github/workflows/00-setup.yml
# Делает сразу две вещи за один запуск:
#   1) распаковывает загруженный MetroS25.zip в корень репозитория и коммитит его;
#   2) сразу запрашивает файл активации Unity (.alf) и кладёт его в артефакты.
# После запуска этот файл удаляет сам себя - дальше живут build-android.yml и activation.yml.
on: workflow_dispatch
permissions:
  contents: write
jobs:
  setup:
    runs-on: ubuntu-latest
    timeout-minutes: 60
    steps:
      - uses: actions/checkout@v4
      - name: Free disk space
        run: |
          sudo rm -rf /usr/local/lib/android /usr/share/dotnet /opt/ghc /usr/local/.ghcup /opt/hostedtoolcache/CodeQL || true
          sudo apt-get clean; docker system prune -af --volumes || true; df -h /
      - name: Unpack MetroS25.zip
        run: |
          set -e
          z=$(ls *.zip | head -1); mkdir -p /tmp/u; unzip -q -o "$z" -d /tmp/u
          [ -d /tmp/u/Assets ] && s=/tmp/u || s=$(dirname $(find /tmp/u -maxdepth 3 -name Assets -type d | head -1))
          cp -a "$s"/. . ; rm -f "$z" .github/workflows/00-setup.yml
          git config user.name ci ; git config user.email ci@users.noreply.github.com
          git add -A ; git commit -m "unpack MetroS25" || true ; git push
      - name: Request Unity activation file
        id: alf
        uses: game-ci/unity-request-activation-file@v2
        with:
          unityVersion: 6000.0.32f1
      - uses: actions/upload-artifact@v4
        with:
          name: unity-activation-file-alf
          path: ${{ steps.alf.outputs.filePath }}
          retention-days: 14
          if-no-files-found: error
```

Этот шаг сам себя удаляет из репозитория после успешного запуска; в репозитории остаются
`build-android.yml` и `activation.yml`. Если второй шаг внутри него (запрос `.alf`) почему-то упадёт —
проект уже распакован и закоммичен, тогда просто запусти **Actions → Unity license activation (.alf)**
отдельно, результат тот же.

## Кто что делает (важно)

Всё, что требует **входа в аккаунт**, может сделать только ты — у агента нет ни твоей сессии GitHub, ни
доступа к Unity-аккаунту, и пароли в чат он не спрашивает. Поэтому разделение такое:

| Шаг | Кто | Комментарий |
| --- | --- | --- |
| 1–4 (репозиторий, zip, вставка `00-unpack.yml`, запуск) | **ты** | 4 клика; сниппет уже протестирован в реальном git-репозитории |
| 5 (`.alf`) | **ты** запускаешь, агент смотрит статус | страница запуска публичного репо читается без входа |
| 6 (`license.unity3d.com`, `.ulf`) | **ты** | вход в Unity-аккаунт |
| 7 (секреты) | **ты** | значения секретов не должны попадать в чат/логи |
| 8 (Build Android APK) | **ты** запускаешь → **агент** следит | пришли ссылку вида `github.com/<ты>/metro-s25/actions/runs/<id>` — агент прочитает статус, шаг и аннотации с ошибкой |
| 9 (скачать артефакт) | **ты** | артефакты GitHub отдаёт только после входа |

Если сборка упала — пришли ссылку на запуск (и/или текст из блока **Summary**): агент по аннотациям и
шагам скажет причину и пришлёт исправленный файл, который ты просто перезагрузишь через
*Add file → Upload files* (или *Edit → вставить*).

## Что делает `build-android.yml` (по шагам)

| Шаг | Зачем |
| --- | --- |
| checkout | клонирует репозиторий |
| **free disk space** | удаляет ненужные раннеру SDK: `/usr/local/lib/android` (~9 ГБ), `/usr/share/dotnet`, `/opt/ghc`, CodeQL, boost, `docker system prune`; печатает `df -h` до/после — Unity + IL2CPP нужно ~30 ГБ |
| cache `Library` | кэш импорта по хэшу `Assets/Packages/ProjectSettings` — экономит ~50% времени |
| cache `~/.cache/unity3d` | кэш инкрементальной сборки IL2CPP (Bee) |
| `game-ci/unity-builder@v4` | `unityVersion: 6000.0.32f1`, `targetPlatform: Android`, `androidExportType: androidPackage`, `buildMethod` = `BuildScript.BuildAndroidApk` (или `…Development` для dev), `allowDirtyBuild: true`, `customParameters: -accept-apiupdate` |
| verify artifacts | `ls -lh build/`, `sha256sum` APK, печать `build_report_*.txt` |
| **publish run summary** | пишет в `$GITHUB_STEP_SUMMARY` отчёт, размер и **SHA256** APK и последние 80 строк лога — всё видно на странице запуска с телефона, без скачивания артефактов |
| upload-artifact | `build/MetroS25.apk`, `build/build_report_release.txt`, `build/build_android_release.log` (+ dev-варианты), `retention-days: 14`, `if: always()` — лог доступен даже при падении |

Почему `allowDirtyBuild: true`: сборка **законно** пишет в проект — создаёт `Assets/Settings/URP_*.asset`,
`Assets/Scenes/TunnelNavMesh.asset`, сохраняет сцену и маркер бутстрапа. Без этого флага GameCI валит джоб
на «dirty repository».

Почему нашему `buildMethod` хватает одной строки: GameCI не запускает свой build-скрипт, он считает сборку
успешной, если Unity вернул `0`. `BuildScript.BuildAndroidApk` сам вызывает `EditorApplication.Exit(0/1)`,
поэтому падение сборки честно валит workflow (а не «зелёный» джоб с пустым artifacts).

Лог `build/build_android_release.log` создаёт сам Editor-скрипт (зеркалит сообщения редактора в файл),
потому что в CI Unity запускает GameCI, а не наши `build_apk.sh`/`build_apk.bat`.

---

## Стоимость времени

* Публичный репозиторий — Actions бесплатны и без лимита минут (лимит на приватные: 2000 мин/мес).
* Один release-билд: ~15–20 мин первый, ~7–10 мин с кэшем `Library`.
* Параллельные запуски отменяются (`concurrency: cancel-in-progress`), чтобы не жечь минуты.

## Если что-то не так

| Симптом | Причина / что делать |
| --- | --- |
| `No such file or directory: Assets` | шаг 4 не выполнен (архив ещё не распакован) |
| `License is not activated` / `No valid Unity license` | секрет `UNITY_LICENSE` пустой/битый, либо истёк `.ulf` → повтори шаги 5–6 |
| `Failed to activate with the specified license` | в `UNITY_PASSWORD` спецсимволы → смени пароль на буквы+цифры или обнови секрет |
| `Preflight: Android module: MISSING` в `build_report` | образ без Android-модуля (опечатка в `unityVersion`) — версия должна быть ровно `6000.0.32f1` |
| `No space left on device` | шаг free-disk-space не отработал (форк/кастомный раннер) → включи его или используй `jlumbroso/free-disk-space@main` |
| джоб зелёный, но APK нет | смотри `build_report_*.txt` в артефактах: там `Result`, `BUILD-ERROR:` строки и причина preflight |
| `dirty` ошибка | должен стоять `allowDirtyBuild: true` (уже стоит) |
| сборка падает через 2–3 месяца | истёк Personal-`.ulf` → повтори шаги 5–6 |
| `failed to find target with hash string 'android-35'` | в образе Unity 6000.0.32f1 нет SDK-платформы 35 → добавь в `build-android.yml` в `with:` строку `customParameters: -accept-apiupdate -s25TargetSdk 34` (сборка пойдёт на API 34, минимальный останется 29) |

## Альтернатива шагу 4 (если удобнее git на телефоне)

Termux (F-Droid) → `pkg install git unzip` → распакуй `MetroS25.zip` → `git init`, `git remote add origin …`,
`git push` (нужен Personal Access Token из `github.com/settings/tokens`). Тогда шаг 4 не нужен вообще,
а одноразовый файл из шага 4 вставлять не нужно вовсе.
