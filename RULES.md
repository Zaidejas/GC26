# GC26 Microgames — правила репозитория (Unity · C# · Git)

Один Unity-проект, 15 полноценных игр, у каждой своя ветка и команда. Игры запускаются из общего меню (оболочки).
В конце всё сливается в `main` без конфликтов, если каждая команда работает **только в своей папке**,
со **своим asmdef и неймспейсом**, и называет глобальные вещи **своим ID**.

## Игры

| ID | Ветка | Папка | Неймспейс / asmdef |
| --- | --- | --- | --- |
| `gc26_spinv` | `game/gc26_spinv` | `Assets/Microgames/gc26_spinv/` | `GC26.Spinv` |
| `gc26_minesweeper` | `game/gc26_minesweeper` | `Assets/Microgames/gc26_minesweeper/` | `GC26.Minesweeper` |
| `gc26_subwaysurfers` | `game/gc26_subwaysurfers` | `Assets/Microgames/gc26_subwaysurfers/` | `GC26.Subwaysurfers` |
| `gc26_tetris` | `game/gc26_tetris` | `Assets/Microgames/gc26_tetris/` | `GC26.Tetris` |
| `gc26_aliceescape` | `game/gc26_aliceescape` | `Assets/Microgames/gc26_aliceescape/` | `GC26.Aliceescape` |
| `gc26_findepair` | `game/gc26_findepair` | `Assets/Microgames/gc26_findepair/` | `GC26.Findepair` |
| `gc26_towerdefence` | `game/gc26_towerdefence` | `Assets/Microgames/gc26_towerdefence/` | `GC26.Towerdefence` |
| `gc26_lines` | `game/gc26_lines` | `Assets/Microgames/gc26_lines/` | `GC26.Lines` |
| `gc26_science_snake` | `game/gc26_science_snake` | `Assets/Microgames/gc26_science_snake/` | `GC26.ScienceSnake` |
| `gc26_2048` | `game/gc26_2048` | `Assets/Microgames/gc26_2048/` | `GC26._2048` |
| `gc26_flpdrgn` | `game/gc26_flpdrgn` | `Assets/Microgames/gc26_flpdrgn/` | `GC26.Flpdrgn` |
| `gc26_bomber` | `game/gc26_bomber` | `Assets/Microgames/gc26_bomber/` | `GC26.Bomber` |
| `gc26_2048_classic` | `game/gc26_2048_classic` | `Assets/Microgames/gc26_2048_classic/` | `GC26._2048Classic` |
| `gc26_timetraveler` | `game/gc26_timetraveler` | `Assets/Microgames/gc26_timetraveler/` | `GC26.Timetraveler` |
| `gc26_soaringplane` | `game/gc26_soaringplane` | `Assets/Microgames/gc26_soaringplane/` | `GC26.Soaringplane` |

ID — `gc26_` + строчные латинские буквы, цифры и `_`. Список ID — в `tools/games.txt`, меняет только организатор.
Неймспейс получается из ID автоматически: части после `gc26_` с заглавной буквы (`science_snake` → `ScienceSnake`);
если начинается с цифры — с `_` впереди (`2048` → `_2048`).

## Структура проекта

```
Assets/
    Core/                      общие скрипты: меню, загрузка игр, место для сохранений. Только через main.
        MicrogameAPI/          IMicrogame, MicrogameManifest, MicrogameRunner, MicrogameSave
        Editor/                GC26 → Sync Microgames (Build Settings + реестр)
    Shared/                    общие ассеты и утилиты. Только через main.
    Microgames/
        gc26_tetris/
            microgame.json     паспорт игры (обязательно)
            GC26.Tetris.asmdef своя сборка (обязательно)
            README.md
            Resources/gc26_tetris/gc26_tetris_icon.png   иконка в меню, PNG 256×256
            Scenes/gc26_tetris_Main.unity
            Scripts/  Prefabs/  Art/  Audio/
ProjectSettings/  Packages/    только через main
tools/                         скрипты проверки
```

## 10 правил

1. **Только своя папка.** Ветка `game/<id>` меняет только `Assets/Microgames/<id>/` и `Assets/Microgames/<id>.meta`.
   Всё остальное — отдельный PR в `main`.
2. **Свой asmdef и неймспейс.** `GC26.<Name>.asmdef` в корне папки игры, весь код в `namespace GC26.<Name>`.
   Ссылаться можно только на `GC26.Core` и пакеты из `main`, не на чужие игры.
3. **Сцены — с префиксом ID.** `gc26_tetris_Main.unity`, `gc26_tetris_Test.unity`. Имя сцены в Unity глобально.
4. **Resources — только в подпапке ID.** `Resources/gc26_tetris/...` и `Resources.Load("gc26_tetris/Block")`.
   Имена Addressables, input actions — тоже с префиксом `gc26_tetris_`.
   **Сохранения** — как угодно внутри игры, но только в `MicrogameSave.Folder(Id)` (это `persistentDataPath/gc26_tetris/`),
   а ключи `PlayerPrefs` — с префиксом `gc26_tetris_` (или `MicrogameSave.Key(Id, "best")`).
5. **Не трогать проект целиком.** `ProjectSettings/*` (теги, слои, физика, input, качество), `Packages/manifest.json`,
   Build Settings, `Assets/Core`, `Assets/Shared`. Нужен слой, тег или пакет — просьба организатору, он добавит в `main`.
   Слои и теги для своих объектов лучше не заводить вовсе: используйте ссылки и компоненты.
6. **Без глобального состояния.** Никаких `DontDestroyOnLoad`, статических синглтонов на сессию, изменений
   `Time.timeScale` / `Physics.gravity` без возврата обратно в `OnDisable`.
7. **Раз в неделю — `main` в свою ветку.** `git fetch && git merge origin/main`. Конфликты маленькие и по одному.
8. **Перед пушем — проверка.** Хук `pre-push` и CI запускают `tools/check_scope.py` и `tools/check_names.py`.
9. **Кнопка Lobby в каждой игре.** На стартовом экране игры, в паузе и на экране game over — кнопка `Lobby`,
   которая возвращает в главное меню GC26 через `exit(score)`. Никаких `Application.Quit()`. Подробно — «Кнопка Lobby».
10. **Основной язык игры — английский (ENG).** Весь текст в игре есть на английском, и игра запускается на нём.
    Русский можно добавить вторым языком: тогда в игре два языка и есть переключатель. Только русский — нельзя.

Не копируйте ассеты из чужой ветки вместе с `.meta` — получите два файла с одним GUID и сломанные ссылки.
Нужен чужой ассет — дублируйте его в Unity (Ctrl+D), чтобы появился новый GUID.

## Паспорт игры: `microgame.json`

Оболочка находит игры сама по `Assets/Microgames/*/microgame.json`. Общего списка, который все правят, нет.

```json
{
  "id": "gc26_tetris",
  "title": "Tetris",
  "description": "Классический тетрис с уровнями",
  "entry_scene": "gc26_tetris_Main",
  "authors": ["Имя Фамилия"]
}
```

| Поле | Что это |
| --- | --- |
| `id` | Совпадает с именем папки |
| `title` | Название в меню |
| `description` | Одна строка под названием в меню |
| `entry_scene` | Имя стартовой сцены в `Scenes/`, начинается с ID |
| `authors` | Имена для титров |

## Иконка игры в меню

Главное меню (`Assets/Core/Scenes/GC26_Menu.unity`) — рабочий стол EhuOS: иконка и `title` из паспорта.
Двойной клик открывает игру в окне, после `exit` окно закрывается. Подробно и как добавить игру — [EHUOS.md](EHUOS.md).

- **Куда:** папка `Assets/Microgames/<id>/Resources/<id>/` (создайте её, если нет).
- **Имя файла:** `<id>_icon.png` — ID игры + `_icon`. Строчными буквами, ровно так.
- **Формат:** PNG, ровно **256×256 px**, квадрат. Прозрачный фон можно.
- Тип импорта в Unity — любой (`Default` или `Sprite`), меню загружает её как `Resources.Load("<id>/<id>_icon")`.

| Игра | Путь к иконке |
| --- | --- |
| `gc26_tetris` | `Assets/Microgames/gc26_tetris/Resources/gc26_tetris/gc26_tetris_icon.png` |
| `gc26_2048` | `Assets/Microgames/gc26_2048/Resources/gc26_2048/gc26_2048_icon.png` |
| `gc26_science_snake` | `Assets/Microgames/gc26_science_snake/Resources/gc26_science_snake/gc26_science_snake_icon.png` |

- Нет иконки — в меню цветная плитка с инициалами названия (`check_names.py` выдаёт WARN).
  Неверный размер или не PNG — ошибка `check_names.py`.

## Общие скрипты (`Assets/Core`)

Лежат в `main`, все игры используют их через ссылку на сборку `GC26.Core`. Команды их **не меняют** —
нужна правка, PR организатору.

| Скрипт | Для чего |
| --- | --- |
| `IMicrogame` | Интерфейс, который реализует игра — единственная точка связи с меню |
| `MicrogameRunner` | Меню-оболочка: загружает сцену игры, ждёт выхода, выгружает |
| `MicrogameSave` | Где хранить сохранения: `Folder(Id)` и `Key(Id, "...")`. Формат и логика — свои у каждой игры |
| `MicrogameManifest` | Чтение `microgame.json` и реестра игр |
| `Editor/MicrogameSync` | Меню **GC26 → Sync Microgames**: Build Settings + реестр |
| `Menu/MicrogameMenu` | Главное меню: заголовок и плитки игр, строится из реестра при запуске |
| `Editor/MicrogameMenuSetup` | Меню **GC26 → Create Menu Scene**: пересоздаёт сцену меню и запускает Sync |

## Контракт с оболочкой

Стартовая сцена игры содержит ровно один компонент, реализующий `GC26.Core.IMicrogame`:

```csharp
public interface IMicrogame
{
    // exit: вызвать один раз, когда игрок выходит в меню; score — итоговый счёт (0, если счёта нет)
    void Begin(Action<int> exit);
}
```

- Оболочка грузит сцену аддитивно, находит `IMicrogame`, вызывает `Begin`. Сколько длится игра — решает игра.
- Пауза и кнопка **Lobby** — в каждой игре свои. По кнопке игра сохраняется и вызывает `exit(score)`
  (подробно — раздел «Кнопка Lobby» ниже).
- После `exit` оболочка выгружает сцену и возвращает `Time.timeScale = 1`. Всё, что игра создала, должно быть в
  этой сцене.
- Для отладки сцену можно запустить отдельно: игра стартует сама, если оболочки нет (это уже есть в шаблоне).

## Кнопка Lobby — возврат в меню GC26

Каждая игра обязана иметь кнопку **Lobby**, которая возвращает игрока в главное меню GC26 (экран **GAMES**).

**Как выглядит**

- Надпись — ровно **`Lobby`** (по-английски, на всех языках игры одинаково). Рядом можно иконку домика.
- Кнопка заметная, размер для пальца — не меньше 120×120 px при эталонном разрешении 1080×1920.
- Кнопка внутри безопасной зоны экрана (`Screen.safeArea`), не под вырезом и не у самого края.

**Где должна быть**

| Экран игры | Кнопка Lobby |
| --- | --- |
| Стартовый экран / меню самой игры | обязательно |
| Пауза | обязательно |
| Экран победы / проигрыша (game over) | обязательно |
| Во время игры | через паузу: не больше 2 нажатий до выхода |

- **Esc** (на ПК) и **Back** (на Android) во время игры открывают паузу, где есть Lobby.
  На стартовом экране игры Esc/Back работают как Lobby.
- Если выход посреди партии теряет прогресс — можно спросить подтверждение («Leave the game?» — Yes / No).

**Что делает**

1. Сохраняет то, что нужно сохранить (рекорд, прогресс), — через `MicrogameSave`.
2. Возвращает всё, что игра меняла глобально (`Time.timeScale`, `Physics.gravity`, звук), — правило 6.
3. Вызывает `exit(score)` **один раз** — в шаблоне это метод `ExitToMenu(score)` вашего компонента `IMicrogame`.
   Счёта нет — `exit(0)`.

После этого оболочка сама выгрузит сцену игры и покажет меню.

**Запрещено**

- `Application.Quit()` — закроет всё приложение, а не игру. Если нужен выход при запуске сцены отдельно,
  только под проверкой `if (!MicrogameRunner.IsRunning)`.
- `SceneManager.LoadScene(...)` для «возврата в меню» — меню не ваша сцена, вы его не грузите.
- Своя кнопка `Exit` / `Quit`, которая закрывает приложение, вместо Lobby.

**Пример** (компонент из шаблона `new_microgame.py`):

```csharp
// повесить на OnClick кнопки Lobby
public void OnLobbyClicked()
{
    SaveProgress();          // своё сохранение в MicrogameSave.Folder(Id) / MicrogameSave.Key(Id, "...")
    Time.timeScale = 1f;     // если игра ставила паузу через timeScale
    ExitToMenu(score);       // вызывает exit(score) оболочки ровно один раз
}
```

При запуске сцены отдельно (без меню) кнопка Lobby просто пишет в Console `exit, score = …` — это нормально,
прятать её не нужно.

## Скрипты (`tools/`, Python 3.8+, без библиотек)

Подробно, с примерами ошибок и как их чинить — [tools/README.md](tools/README.md).

| Команда | Что делает |
| --- | --- |
| `python tools/new_microgame.py gc26_tetris` | Создаёт папку игры: паспорт, asmdef, README, стартовый скрипт |
| `python tools/check_scope.py` | Ветка `game/<id>` меняет только свою папку |
| `python tools/check_names.py` | ID, паспорта, asmdef, неймспейсы, имена сцен, Resources, ключи PlayerPrefs, общие имена, иконка 256×256 |
| `git config core.hooksPath tools/hooks` | Включает проверку перед каждым `git push` (один раз на клон) |

На GitHub то же запускает `.github/workflows/microgames.yml` на каждый PR в `main`.

## Поток работы

```bash
git clone <repo> && cd <repo>
git config core.hooksPath tools/hooks
git switch -c game/gc26_tetris origin/main
python tools/new_microgame.py gc26_tetris
# открыть Unity, переименовать сцену/скрипт при желании, работать
git fetch && git merge origin/main
git push -u origin game/gc26_tetris
```

Сцену создайте в Unity: `Scenes/gc26_tetris_Main.unity`, повесьте на объект компонент из `Scripts/`.
Нужно что-то в `Core`, `Shared` или настройках — ветка `core/<что>` от `main`, маленький PR организатору.

## Как проверить свою игру в главном меню

Перед пушем убедитесь, что игра запускается из меню и возвращается в него.

1. Подтяните свежий `main` в свою ветку: `git fetch && git merge origin/main`.
   Так у вас появится сцена меню `Assets/Core/Scenes/GC26_Menu.unity`.
2. В Unity: **GC26 → Sync Microgames**. Ваша стартовая сцена попадёт в Build Settings, игра — в реестр меню.
3. Откройте `Assets/Core/Scenes/GC26_Menu.unity` и нажмите **Play**.
4. Проверьте:
   - плитка вашей игры есть, на ней ваша иконка `<id>_icon.png` и `title` из `microgame.json`
     (вместо иконки цветной квадрат с буквами — значит, иконка не на месте или имя файла неверное);
   - нажатие на плитку запускает игру;
   - кнопка **Lobby** есть на стартовом экране игры, в паузе и на экране game over,
     и каждая возвращает в меню, без ошибок в Console;
   - Esc / Back во время игры открывает паузу;
   - после возврата в Hierarchy не осталось объектов вашей игры, игра запускается повторно.
5. **Не коммитьте то, что изменил Sync**, — эти файлы вне вашей папки, `check_scope.py` и CI их не пропустят.
   Верните их перед коммитом:

   ```bash
   git checkout -- ProjectSettings/EditorBuildSettings.asset Assets/Core/Resources/gc26_registry.json
   ```

   Если Unity изменил и другие файлы вне вашей папки (`ProjectSettings/*`, `Assets/Settings/*`, `*.slnx`),
   верните их так же.
6. `python tools/check_names.py <id>` — проверит паспорт, имена и иконку (PNG 256×256).

Для быстрой отладки без меню можно открыть свою сцену `Scenes/<id>_Main.unity` и нажать **Play** —
игра стартует сама, если оболочки нет.

## Настройка репозитория (один раз, организатор)

1. Unity: Project Settings → Editor → Asset Serialization **Force Text**, Version Control **Visible Meta Files**.
2. Положить в корень `.gitattributes` и Unity-шный `.gitignore` (есть в этом наборе) и включить Smart Merge:

   ```bash
   git config merge.unityyamlmerge.name "Unity SmartMerge"
   git config merge.unityyamlmerge.driver "'<путь к Unity>/Editor/Data/Tools/UnityYAMLMerge.exe' merge -p %O %B %A %A"
   ```

3. Закоммитить в `main`: `Assets/Core`, `Assets/Shared`, пустую `Assets/Microgames/` с её `.meta`, `tools/`.
   Только после этого создавать ветки игр.
4. Защитить `main` (merge только через PR) и, если GitHub, включить `CODEOWNERS`.

## Финальное слияние

1. Все ветки подтягивают свежий `main` и проходят обе проверки.
2. Организатор мержит по одной ветке в `main`.
3. В Unity: **GC26 → Sync Microgames** — добавляет меню и все стартовые сцены в Build Settings и пишет реестр игр.
   Эти изменения организатор коммитит в `main`.
4. Запуск из меню, проверка игры и выхода в меню, следующая ветка.
