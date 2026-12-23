# Colours — нативная Android-версия (без Unity)

Отдельное Java-приложение, которое повторяет механики Windows-билда v1.0.15: поля 4×4 / 6×6 / 8×8 (Levels: цель 2048 / 4096 / 8192, у каждого свой рекорд), спавн 2/4 (10%),
undo на один ход, буфер ввода, анимации (slide 0.10, pop 0.12, spawn 0.12, bump 0.08), свечение высоких плиток,
сплэш, стартовое меню, туториал с комментариями, Settings (звук, язык) / Themes (4 темы) / Debug Menu, окна победы,
проигрыша и паузы, диалоги «Are you sure?», сохранение игры, рекорда, звука, темы и языка.
Как в Unity 1.0.29: плашка с фактом под полем (текст заполняет её по размеру), два языка, кристаллы.

Папка `Android~` с тильдой: Unity её не импортирует.

## Сборка

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

Результат: `build/Colours.apk`. Нужен только установленный Unity Android Build Support: скрипт берёт оттуда
SDK (aapt2, d8, apksigner) и OpenJDK. Gradle не нужен. Звуки и иконки берутся из `../Audio` и `../Art`.
Ключ подписи `colours-debug.keystore` создаётся при первой сборке (в git не попадает).

## Код

- `Model.java` — правила (порт Board2048, GameState2048, TileSpawner2048, Tutorial2048)
- `GameView.java` — игровой цикл, отрисовка, ввод, экраны (порт Game2048Classic, BoardView2048, Hud2048, Overlays2048)
- `Lang.java`, `Facts.java` — английский (по умолчанию) и русский, факты под полем и факт про «Аполлон» (порт Lang2048, Facts2048)
- `Theme.java`, `Store.java`, `Sfx.java` — темы, сохранения, звук
