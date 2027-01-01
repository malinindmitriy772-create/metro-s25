# Какие токены/секреты нужны для сборки MetroS25 в GitHub — подробно

Инструкция для телефона (браузер, без ПК). Три части: **A** — один токен GitHub для меня,
**B** — три секрета репозитория (это НЕ токены, которые ты создаёшь), **C** — чего создавать НЕ надо.

---

## Карта: что нужно всего

| Что | Сколько | Кто создаёт | Куда попадает |
| --- | --- | --- | --- |
| **Fine-grained personal access token** | 1 | ты, за 2 минуты по §A | в чат с агентом (потом отзываешь) |
| `UNITY_LICENSE` | 1 | Unity (файл `.ulf`) | секреты репозитория |
| `UNITY_EMAIL` | 1 | твой Unity-аккаунт | секреты репозитория |
| `UNITY_PASSWORD` | 1 | твой Unity-аккаунт | секреты репозитория |
| `GITHUB_TOKEN` | — | GitHub выдаёт сам на каждый запуск | ничего делать не нужно |
| Unity serial / keystore / Play Console | — | — | **не нужны** (Personal-лицензия + debug-подпись APK) |

---

## A. Fine-grained personal access token (1 штука, для агента)

### A0. Предусловие
Ты залогинен в GitHub под **`malinindmitriy772-create`** (проверь аватар в правом верхнем углу).

### A1. Открой страницу создания
Прямая ссылка: **https://github.com/settings/personal-access-tokens/new**

Через меню: *аватар* → **Settings** → слева внизу **Developer settings** →
**Personal access tokens** → **Fine-grained tokens** → **Generate new token**.

> Если видишь только «Tokens (classic)» — это не та вкладка. Нужна **Fine-grained**.

### A2. Заполни поля сверху вниз

| Поле | Что вписать |
| --- | --- |
| **Token name** | `metro-s25-ci` |
| **Description** | `MetroS25 cloud build` (можно пусто) |
| **Resource owner** | `malinindmitriy772-create` — **твой аккаунт**, не организация |
| **Expiration** | `Custom…` → **завтрашняя дата** (минимум ~1 день). Хочешь с запасом — `7 days`. Максимум не ставь: токен одноразовый по смыслу |
| **Repository access** | выбрать **`Only select repositories`** → в выпадающем списке отметить **только `metro-s25`** |

Не выбирай:
* `All repositories` — даст доступ ко всем твоим репозиториям;
* `Public repositories (read-only)` — **не даёт записи**, сборка начнётся, а запушить я ничего не смогу.

### A3. Permissions → **Repository permissions** (главный экран)

Раскрой раздел. Ставится **ровно пять строк**, остальные оставь `No access`:

| Permission (как написано в UI) | Значение | Зачем именно это |
| --- | --- | --- |
| **Actions** | **Read and write** | запускать workflow (`.alf`, сборка), смотреть статусы, скачивать артефакты (`.alf`, APK) |
| **Contents** | **Read and write** | залить проект в репозиторий (150 файлов), править файлы после падений |
| **Metadata** | **Read-only** | обязательная строка, GitHub ставит её сам — не трогай |
| **Workflows** | **Read and write** | создавать/менять файлы в `.github/workflows/` (без этого push workflow-файла = 404) |
| **Secrets** | **Read and write** | *по желанию*: чтобы я сам залил 3 секрета через API. Не хочешь — оставь `No access` и добавь секреты сам (§B) |

Остальные строки (Administration, Issues, Packages, Pages, Pull requests, Webhooks, Variables,
Environments, Deployments и т. д.) — **No access**.

### A4. Permissions → **Account permissions**
Не трогай вообще: всё `No access` (email, gists, followers... не нужны).

### A5. Сгенерируй и скопируй
Нажми **Generate token**. GitHub покажет строку вида:

```
github_pat_11ABC...длинная_строка...XYZ
```

* она показывается **один раз** — сразу нажми «копировать»;
* сохрани в заметки на телефоне;
* **не восстанавливается**: потерял — удали токен и создай новый.

### A6. Проверка, что токен рабочий
Могу проверить я (просто пришли его в чат). Если хочешь сам — в браузере телефона:
`https://api.github.com/repos/malinindmitriy772-create/metro-s25` → должен быть JSON с `"full_name"`.
Для проверки прав удобнее дать токен агенту: он сразу скажет, чего не хватает.

### A7. Что токен НЕ даёт (специально)
Другие репозитории, настройки аккаунта, удаление репозитория, биллинг, добавление коллабораторов,
организации. Только `metro-s25` и только то, что в таблице §A3.

---

## B. Три секрета репозитория (это не токены!)

Куда: **https://github.com/malinindmitriy772-create/metro-s25/settings/secrets/actions/new**
(или *Settings* → *Secrets and variables* → *Actions* → *New repository secret*).
Имена — строго такие, иначе `build-android.yml` их не найдёт:

### B1. `UNITY_LICENSE`
Содержимое файла **`Unity_lic.ulf`** — целиком, как есть:

```
<?xml version="1.0" encoding="UTF-8"?>
<root> ... </root>
```

* начинается с `<?xml`, заканчивается `</root>`, **без** кавычек, без ```-блоков, без лишних пробелов;
* где взять: `.alf` → **https://license.unity3d.com/manual** → *Unity Personal / free* → скачать `.ulf`;
* как скопировать текст на телефоне — три способа:
  1. **проще всего:** прикрепи `.ulf` файлом в чат — я прочитаю и залью секрет сам (нужно `Secrets: write`), файл потом удалю;
  2. Google Drive: загрузи `.ulf` → «Открыть с помощью Google Документов» (XML откроется как текст) → выделить всё → копировать;
  3. текстовый редактор (QuickEdit / Acode / встроенный «Мои файлы» → открыть как текст).

### B2. `UNITY_EMAIL`
Адрес почты Unity-аккаунта, обычный текст: `you@example.com`.

### B3. `UNITY_PASSWORD`
Пароль Unity-аккаунта. **Только буквы и цифры** — со спецсимволами активация в CI регулярно падает
(известная проблема GameCI). Если пароль со спецсимволами: смени его на alphanumeric или используй
отдельный аккаунт.

> Все три значения после сохранения **прочитать нельзя** (только перезаписать) — это нормально.
> Никогда не вписывай их в файлы репозитория.

---

## C. Что создавать НЕ надо (частая путаница)

| Не нужно | Почему |
| --- | --- |
| **Personal access token (classic)** | даёт доступ ко **всем** твоим репозиториям (scopes `repo`, `workflow`). Fine-grained безопаснее и достаточно |
| **OAuth App / GitHub App** | нужны для интеграций, не для одноразовой выдачи агенту |
| **Deploy key (SSH)** | умеет только `git push`: ни запустить Actions, ни скачать артефакты, ни поставить секреты. Только если хочешь минимум прав |
| **Unity serial / seat-файл** | нужен только для Plus/Pro. Personal активируется через `.ulf` |
| **Keystore (.keystore + пароли)** | для тестового APK хватает debug-подписи; keystore понадобится только для Play Store |
| **`GITHUB_TOKEN` в секреты** | выдаётся автоматически на каждый запуск |
| **Токен GitHub в файлах репозитория** | никогда: публичный репозиторий = токен утёк |

---

## D. Что присылать агенту, а что нет

| Данные | Как передавать |
| --- | --- |
| `github_pat_…` | в чат; агент не пишет его в файлы/логи/коммиты |
| `.ulf` | файлом в чат **или** текстом (если `Secrets: write` включён — зальёт сам) |
| `UNITY_EMAIL` / `UNITY_PASSWORD` | **лучше сам** через §B (тогда они не появляются в чате вообще) |
| Пароль от GitHub | **не нужен никогда** |

---

## E. Отзыв токена (после сборки, 1 минута)

1. **https://github.com/settings/personal-access-tokens**
2. строка `metro-s25-ci` → **Delete** (или открой и нажми *Revoke*).
3. Там же видно `Last used` — убедись, что токен использовался только сейчас.

Токен нужен только на время сборки. После отзыва доступ агента прекращается полностью.

---

## F. Чеклист (можно вести по галочкам)

- [ ] Залогинен под `malinindmitriy772-create`
- [ ] Открыл https://github.com/settings/personal-access-tokens/new (вкладка **Fine-grained**)
- [ ] Name `metro-s25-ci`, Expiration: завтрашняя дата / 7 days
- [ ] Repository access = **Only select repositories** → `metro-s25`
- [ ] Repository permissions: Actions `R/W`, Contents `R/W`, Metadata `Read`, Workflows `R/W`, Secrets `R/W` (опционально)
- [ ] Account permissions: всё `No access`
- [ ] **Generate token** → скопировал `github_pat_…`
- [ ] Прислал токен в чат
- [ ] Проверил, что *Settings → Actions* = «Allow all actions and reusable workflows» (https://github.com/malinindmitriy772-create/metro-s25/settings/actions)
- [ ] Позже: получил `.ulf`, добавил 3 секрета (§B) — или отдал `.ulf` агенту
- [ ] После сборки: отозвал токен (§E)

---

## G. Если что-то не так

| Симптом | Причина / решение |
| --- | --- |
| В настройках нет раздела **Secrets** в Repository permissions | старый интерфейс/кэш: обнови страницу, попробуй в режиме инкогнито. Если так и нет — оставь `No access`, секреты добавишь сам (§B) |
| Токен создан, но `push` → **403** | не отмечен `Contents: Read and write` или репозиторий не добавлен в *Only select repositories* |
| `Resource not accessible by personal access token` при пуше `.github/workflows/…` | не отмечен `Workflows: Read and write` |
| `401 Bad credentials` | токен скопирован не целиком (обрезался в буфер обмена) — создай новый |
| `404` на репозиторий, хотя он есть | `Resource owner` выбран неверно (организация вместо аккаунта) или репозиторий не выбран |
| Сборка падает: `License is not activated` | не заполнен `UNITY_LICENSE` (или `.ulf` истёк — повтори `.alf` → `.ulf`) |
| Сборка падает: `Failed to activate with the specified license` | `UNITY_PASSWORD` со спецсимволами или неверный `UNITY_EMAIL` |
| Токен «исчез» из списка | истёк срок (Expiration) — создай новый по этой же инструкции |
