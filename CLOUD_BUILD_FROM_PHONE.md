# Сборка APK с телефона — рабочая инструкция (Unity Personal, без ПК)

Проверено: APK собран 2027-01-01 на GitHub Actions, `Errors: 0 / Warnings: 0`
(run #53180812190). Ни .ulf, ни GameCI, ни docker — только Unity Hub CLI + перенос лицензии.

---

## 0. Что уже настроено (ничего делать не нужно)

| Что | Где |
| --- | --- |
| Workflow сборки | `.github/workflows/unity-hub-cli-build.yml` |
| Секрет с лицензией | `UNITY_LICENSE_XML_B64` (≈3.5 КБ base64, `UnityEntitlementLicense.xml`) |
| Резолвер системных библиотек | `tools/ci/fix-shared-libs.sh` |
| Кеш редактора | `actions/cache` на `~/Unity/Hub/Editor` (первый прогон качает ~5 ГБ, дальше ~1 мин) |

Запуск: **Actions → «Build Android APK — Unity Hub CLI» → Run workflow**, выбрать задачу:

| Задача | Что делает | Время |
| --- | --- | --- |
| `license-check` | только лицензия: восстановить → machine-id → `unity license status` | ~1.5 мин |
| `scene-check` | открыть сцену в редакторе и упасть, если есть `Parser Failure` / `error CS` | ~6 мин |
| `build` | полная release-сборка → `build/MetroS25.apk` в артефактах | ~10–15 мин |
| `build-dev` | то же, но development APK (Profilers, `MetroS25_dev.apk`) | ~10–15 мин |

Артефакт скачивается с телефона: **Actions → нужный run → Artifacts → `MetroS25-build-apk`**.
Внутри: `MetroS25.apk`, `build_report_release.txt`, `build_android_release.log`, `apk.sha256`.

---

## 1. Почему не GameCI и не `.ulf`

Unity больше не выдаёт `.ulf` для **Personal**: в портале ручной активации
(https://license.unity3d.com/manual) остались только Plus/Pro с серийником. Поэтому
`game-ci/unity-builder` с секретом `UNITY_LICENSE` для Personal неработоспособен — файл взять негде.
Рабочий файл `activation.yml` оставлен в репозитории только как исторический артефакт.

Официальный headless-путь для Personal — **Unity Hub CLI 1.4.0 (beta)**:

```bash
unity auth login                                   # один раз, в браузере жмём Allow Login Request
unity license activate --personal --accept-eula    # без браузера, сразу выдаёт файл лицензии
```

Активация создаёт `~/.config/unity3d/Unity/licenses/UnityEntitlementLicense.xml`, привязанный к
`Legacy.MachineBinding1/2`, который **равен `/etc/machine-id`** машины активации. Workflow подставляет
этот machine-id внутри эфемерного раннера (`sudo`), и редактор стартует с валидной лицензией:

```
product        type      expires
Unity Personal Assigned
Asset Store    Assigned
```

---

## 2. Когда лицензия «протухнет» и как обновить секрет

`UnityEntitlementLicense.xml` имеет срок (в нашем случае `UpdateDate 2027-01-31`) и привязан к одной
машине. Симптом: задача `license-check` краснеет с сообщением «Unity Personal не активна».
Тогда нужно один раз пере-активировать лицензию и заменить секрет.

**Вариант А (в песочнице агента, если сессия CLI ещё жива):**

```bash
export PATH=$HOME/.local/bin:$PATH HOME=$HOME/uhome
unity license status                                # если «Assigned» — сессия жива
unity license activate --personal --accept-eula      # обновить файл
cd $HOME/.config/unity3d/Unity && tar -czf /tmp/unity_license.tar.gz licenses
base64 -w0 /tmp/unity_license.tar.gz                # это значение → в секрет UNITY_LICENSE_XML_B64
```

**Вариант Б (сессия CLI истекла)** — `unity auth login` снова печатает одноразовую ссылку
(живёт ~5 минут), её надо открыть в браузере и нажать **Allow Login Request**, затем повторить
`unity license activate --personal --accept-eula`.

Секрет меняется без кода: **Settings → Secrets and variables → Actions →
`UNITY_LICENSE_XML_B64` → Update**. Никакие файлы в репозиторий класть не нужно — токен/лицензия
никогда не должны попадать в коммиты.

---

## 3. Если сборка покраснела — где смотреть

1. **`license-check`** — проблема с лицензией (см. §2).
2. **`scene-check`** — сцена не парсится или есть `error CS`. В артефакте `scene-check-log-*`
   ищите `Parser Failure`, `broken GameObject`, `error CS`. Типичные причины: правка YAML руками
   (корневой ключ класса 114 обязан быть `MonoBehaviour:`, сериализуемые классы — блоками, а не
   `{...}`) или использование API, удалённого в Unity 6.
3. **`build`** — в артефакте `build_android_release.log` ищите `error CS` (компиляция),
   `not found` (системная библиотека — добавьте пакет в `tools/ci/fix-shared-libs.sh`),
   `Gradle`/`IL2CPP` — обычно нехватка места, шаг `Free disk space` уже чистит образ.
4. **`Editor already installed in this location`** — кеш восстановил редактор, а шаг установки
   попытался качать заново; это уже обработано, но если повторится — смените ключ кеша
   (`...-linux-android-v1` → `v2`).

---

## 4. Локальная сборка (если когда-нибудь появится ПК)

```bash
# Linux / macOS
./build_apk.sh
# Windows
build_apk.bat
```

Оба скрипта делают то же, что CI: bootstrap (URP-ассеты, Player Settings, NavMesh, сцена) →
`-executeMethod BuildScript.BuildAndroidApk`. Результат — `build/MetroS25.apk`.

Требования: Unity Hub, Unity **6000.0.32f1** с модулем **Android Build Support** (SDK/NDK/JDK),
активированный Personal (в Hub достаточно войти в аккаунт).
