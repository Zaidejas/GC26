# Last Bastion — Game Design Document (short)
# Last Bastion — Дизайн-документ игры (краткий)

**Contents / Содержание**
- [English version](#english-version)
- [Русская версия](#русская-версия)

---

<a id="english-version"></a>
# 🇬🇧 English version

## 1. Overview
| | |
|---|---|
| **Working title** | Last Bastion |
| **Genre** | Tower Defense (fixed path, build slots) |
| **Platform** | Android, iOS (landscape) |
| **Engine** | Unity 6 LTS, C#, URP |
| **Audience** | Casual and mid-core players, 10+ |
| **Session length** | 3–6 minutes per level |
| **Business model** | Free; optional rewarded ads, no paywalls |
| **Scope (v1.0)** | 3 worlds × 5 levels, 5 towers, 6 enemy types |

**Pitch:** Monsters march along a winding road toward the last castle in the kingdom. Build and upgrade towers on stone platforms by the road to stop every wave before it breaks through the gates.

## 2. Core Loop
1. **Build:** spend gold on towers at build slots.
2. **Defend:** start the wave; towers fire at enemies automatically.
3. **Earn:** kills and cleared waves give gold.
4. **Improve:** upgrade, sell or reposition towers between waves.
5. Repeat until the last wave is beaten (**win**) or lives reach 0 (**lose**).

**Meta loop:** winning a level unlocks the next level. New towers unlock as you progress.

## 3. Rules
- **Lives:** 20 per level. An enemy that reaches the castle removes lives (1 for most enemies, more for big ones).
- **Waves:** 8–15 per level. Between waves there is a build phase with no time limit.
- **Wave bonus:** every cleared wave gives half of 40 + 5 × wave number gold (the tutorial gives all of it). There is no bonus for an early start: new players forgot about it.
- **Bonus cards:** after wave 1 and then every 3 waves (4, 7) the player picks one of three cards (a hand of cards: one in front, the arrows or a swipe show the others, the yellow button takes it); it works until the level ends and is not offered twice. Cards for towers the level does not have are not offered. Not in the tutorial. Cards: Cannon radius +25%, Archer fire rate +20%, Frost slow +1 s, Tesla +1 target, Sniper +50% damage to strong enemies, +100 gold, upgrades 20% cheaper, up to 3 lost lives back. Only on levels with tunnels: mines +50% damage, mines at half price, Drillers dig 40% slower. Later, if there is time: cards kept between levels.
- **Speed:** 1× / 2×, plus pause.

## 4. Controls (touch)
| Action | Gesture |
|---|---|
| Build | Tap an empty slot to open a radial menu, then tap a tower |
| Upgrade / Sell / Target mode | Tap a tower |
| Move camera | Drag with one finger |
| Zoom | Pinch |
| Start wave | Button in the bottom-right corner |

## 5. Towers
Every tower has 3 levels (base + 2 upgrades). Each upgrade adds about +40% damage and +10% range. Upgrades cost 75% and then 100% of the base price. Selling refunds **50%** of the gold spent (changed from 70%).

| Tower | Cost | Role | Damage | Fire rate | Range | Hits air | Unlock |
|---|---|---|---|---|---|---|---|
| **Archer** | 100 | Cheap single target | 10 | 1.0/s | 3.5 | ✅ | Start |
| **Cannon** | 200 | Splash (radius 1.0; 100% in the center, 90/80/70/60% in the four waves) | 35 | 0.5/s | 3.0 | ❌ | Start |
| **Frost** | 125 | 40% slow for 2 s | 4 | 1.0/s | 3.0 | ✅ | Level 1-3 |
| **Tesla** | 200 | Chains to 3 targets | 15 | 0.8/s | 3.0 | ✅ | Level 2-1 |
| **Sniper** | 250 | Long range, ignores armor, shoots Drillers first | 60 | 0.33/s | 7.0 | ✅ | Level 3-1 |

**Target modes:** First (default), Last, Strongest, Closest.

### 5.1 Mine
The only thing that can be put on a slot **a tunnel went through** (see 6.1). Not on a slot broken by the boss (6.2). It does not shoot and works once.
- **Price:** 60. It arms for 1.5 s, so it is a trap and not a bomb thrown under their feet.
- **Trigger:** the first **ground** enemy that comes to it. Beside the road it reaches as far as the road. The mine heats up for 0.6 s and goes off, whatever happens to that enemy.
- **Explosion:** 90 damage in a radius of 1.5 plus **burning** (10 per second for 3 s, ignores armor) for ground enemies. Flying enemies in the area take the **explosion damage only** and are **thrown back** by 1 tile.
- **After the explosion** another mine can be put there.
- **Role:** turns the enemy's tunnel against them: the short way leads over the mine.

## 6. Enemies
| Enemy | HP | Speed | Special | Gold | Lives lost | First appears |
|---|---|---|---|---|---|---|
| **Grunt** | 50 | 1.0 | — | 5 | 1 | 1-1 |
| **Runner** | 30 | 2.0 | Fast | 6 | 1 | 1-2 |
| **Brute** | 250 | 0.6 | 30% armor | 15 | 2 | 1-4 |
| **Bat** | 40 | 1.4 | Flying, ignores the path | 8 | 1 | 2-1 |
| **Shaman** | 80 | 0.9 | Heals nearby enemies 5 HP/s | 12 | 1 | 2-3 |
| **Warlord** (boss) | 2000 | 0.5 | Shield absorbs the first 300 damage | 100 | 10 | 3-5 (and World 1 & 2 finales with less HP) |

Enemy HP is multiplied by **1 + 0.08 × (wave number − 1)** to scale difficulty within a level.

### 6.1 Driller and tunnels (first version on Level 3)
| Enemy | HP | Speed | Special | Gold | Lives lost | First appears |
|---|---|---|---|---|---|---|
| **Driller** | 100 | 0.5 | Digs tunnels that shorten the road | 10 | 1 | Level 3, one each in waves 3 and 4 |

- **Tunnel spots** are set per level (LevelData): pairs of road points, "entry" and "exit", where two parts of the road come close. Before a wave with a Driller a danger sign blinks over the slots that can be ruined.
- **Digging:** the Driller stops at a free entry and digs for 6 seconds (cracks grow from it along the tunnel, then red flowers open on them; at the end the flowers blow up all at once in many small explosions and leave the tunnel). **Killing it while it digs stops the tunnel** and the cracks draw back. Frost makes it dig slower.
- **Tunnel:** stays until the end of the level. Ground enemies that have not reached the entry yet take the short way; enemies already past it keep the old road. Flying enemies are not affected.
- **Slots on the tunnel's way are ruined for the rest of the level.** A tower standing there is **sold automatically for 50%**. The slot is ruined even if the tower was sold before the Driller arrived. Only a Mine can be built on a ruined slot.
- **Several Drillers in one wave:** each tunnel spot is dug once. A second Driller arriving at a spot that is being dug **helps and makes the digging faster**. If the tunnel is already open, the next Drillers use it and dig the next free spot further along the road. When every spot is dug, Drillers act as slow ordinary enemies.
- **Counterplay:** kill it before or while it digs, plan towers away from tunnel spots, or put a Mine on the way.

### 6.2 The boss breaks slots (Level 3)
Every 12 s the Warlord picks the nearest tower within 1.5 tiles (right beside his road); empty slots are safe. He **stands still** for 3 s while the danger sign blinks over it, then the slot is ruined until the end of the level (no towers, no mines) and its tower sold for 50%. At most 2 towers; killing him in time saves the slot. It shows a broken square overgrown with red roots.

### 6.3 Enemy cards
Before the first wave with a new enemy a card shows its moving picture, its name and what is special about it; the wave waits for OK. Each card is shown once (saved). The boss has a red card, and one more on the level where he breaks towers. The Mine gets such a card when the first tunnel is open. Not in the tutorial.

### 6.4 How to play
Pictures instead of a long text: five sections (Towers, Enemies, Bonuses, Map, Other), a grid of pictures and a card about the picked one with its animation, a few numbers or bars from the game data, and one or two sentences. Enemies the player has not met are dark, "???". Map shows the levels as places: a picture of the whole field, the waves and who comes there. Other explains the base, the road, the squares, crystals, lives and tunnels. Opens from the main menu and from the pause menu (Help).

## 7. Economy
- **Starting gold:** 250 (enough for 2 towers)
- **Income:** gold per kill (see the table) plus a wave-clear bonus of **(40 + 5 × wave number) / 2**
- **Balance target:** a player who builds sensibly ends a level with about 10–15% of their gold unspent
- All values live in ScriptableObjects so they can be tuned without code changes

## 8. World & Level Progression
| World | Theme | New mechanic | Levels |
|---|---|---|---|
| **1. Green Valley** | Meadows and forest | Basics, Grunt, Runner, Brute, Frost tower | 1-1 … 1-5 |
| **2. Scorched Desert** | Dunes and ruins | Flying Bats, healing Shamans, Tesla tower | 2-1 … 2-5 |
| **3. Frozen Peaks** | Snow and ice cliffs | Split paths, Warlord boss, Sniper tower | 3-1 … 3-5 |

- Level 1-1 includes a guided tutorial (build, start wave, upgrade).
- Each world's final level (x-5) has a boss wave.
- Difficulty rises gradually: one new element every 2–3 levels.

## 9. Art & Audio
- **Style:** bright, stylized low-poly 3D seen from an angled top-down camera, with readable silhouettes and strong color coding (blue for frost, yellow for tesla, and so on).
- **Feedback:** damage numbers, coin pop-ups, hit flashes, a range circle when placing a tower, and light screen shake on explosions.
- **Audio:** a calm build-phase music track, a more intense wave track, and short SFX for every shot, hit, kill and UI tap.

## 10. UI Screens
Splash → Main Menu → World/Level Select → Game (HUD) → Victory/Defeat → Settings (music, SFX, language: EN/RU)

**HUD:** gold and lives at the top left, wave counter at the top center, pause and speed at the top right, Start Wave at the bottom right.

## 11. Monetization (optional)
- Rewarded ad after a defeat: **Revive** with +5 lives (once per level)
- Rewarded ad on the victory screen: **double the wave-clear gold** (cosmetic score only, or used in a future meta-currency)
- No forced ads during gameplay

## 12. Out of Scope for v1.0
Endless mode, hero units, global upgrade tree, multiplayer, in-app purchases, level editor. These go to the v1.1 list.

---
---

<a id="русская-версия"></a>
# 🇷🇺 Русская версия

## 1. Общие сведения
| | |
|---|---|
| **Рабочее название** | Last Bastion («Последний бастион») |
| **Жанр** | Tower Defense (фиксированный путь, слоты для строительства) |
| **Платформа** | Android, iOS (горизонтальная ориентация) |
| **Движок** | Unity 6 LTS, C#, URP |
| **Аудитория** | Казуальные и мидкорные игроки, 10+ |
| **Длина сессии** | 3–6 минут на уровень |
| **Модель** | Бесплатная; видео с наградой по желанию, без платных барьеров |
| **Объём (v1.0)** | 3 мира × 5 уровней, 5 башен, 6 типов врагов |

**Описание:** чудовища идут по извилистой дороге к последнему замку королевства. Стройте и улучшайте башни на каменных площадках у дороги, чтобы остановить каждую волну до того, как она прорвётся к воротам.

## 2. Основной игровой цикл
1. **Строительство:** тратьте золото на башни в слотах.
2. **Оборона:** запустите волну; башни стреляют по врагам автоматически.
3. **Доход:** убийства и пройденные волны приносят золото.
4. **Развитие:** между волнами улучшайте, продавайте или переставляйте башни.
5. Повторяйте, пока не будет отбита последняя волна (**победа**) или жизни не закончатся (**поражение**).

**Мета-цикл:** победа на уровне открывает следующий уровень. По мере прохождения открываются новые башни.

## 3. Правила
- **Жизни:** 20 на уровень. Враг, дошедший до замка, отнимает жизни (1 у большинства врагов, больше у крупных).
- **Волны:** 8–15 на уровень. Между волнами идёт фаза строительства без ограничения по времени.
- **Бонус за волну:** каждая отбитая волна даёт половину от 40 + 5 × номер волны золота (в обучении — полностью). Бонуса за ранний запуск нет: новички о нём забывали.
- **Карточки бонусов:** после 1-й волны и дальше каждые 3 волны (4, 7) игрок выбирает одну из трёх карточек (как карты в руке: одна спереди, стрелки или свайп показывают другие, жёлтая кнопка берёт); она действует до конца уровня и второй раз не выпадает. Карточки башен, которых нет на уровне, не предлагаются. В обучении их нет. Карточки: радиус пушки +25%, скорость лучника +20%, замедление мороза +1 с, тесла +1 цель, снайперка +50% урона по сильным врагам, +100 золота, улучшения дешевле на 20%, до 3 потерянных жизней назад. Только на уровнях с туннелями: мины +50% урона, мины за полцены, бурильщики роют на 40% медленнее. Позже, если хватит времени: карточки, которые остаются между уровнями.
- **Скорость:** 1× / 2×, а также пауза.

## 4. Управление (касания)
| Действие | Жест |
|---|---|
| Строительство | Нажать на пустой слот, откроется радиальное меню, затем нажать на башню |
| Улучшение / продажа / режим цели | Нажать на башню |
| Перемещение камеры | Провести одним пальцем |
| Масштаб | Щипок |
| Запуск волны | Кнопка в правом нижнем углу |

## 5. Башни
У каждой башни 3 уровня (базовый + 2 улучшения). Каждое улучшение даёт примерно +40% урона и +10% радиуса. Улучшения стоят 75%, а затем 100% базовой цены. При продаже возвращается **50%** потраченного золота (было 70%).

| Башня | Цена | Роль | Урон | Скорострельность | Радиус | По воздуху | Открывается |
|---|---|---|---|---|---|---|---|
| **Лучник** | 100 | Дешёвый урон по одной цели | 10 | 1,0/с | 3,5 | ✅ | С начала |
| **Пушка** | 200 | Урон по площади (радиус 1,0; 100% в центре, 90/80/70/60% в четырёх волнах) | 35 | 0,5/с | 3,0 | ❌ | С начала |
| **Ледяная** | 125 | Замедление на 40% на 2 с | 4 | 1,0/с | 3,0 | ✅ | Уровень 1-3 |
| **Тесла** | 200 | Цепь на 3 цели | 15 | 0,8/с | 3,0 | ✅ | Уровень 2-1 |
| **Снайпер** | 250 | Большая дальность, игнорирует броню, первым бьёт бурильщика | 60 | 0,33/с | 7,0 | ✅ | Уровень 3-1 |

**Режимы выбора цели:** первый (по умолчанию), последний, сильнейший, ближайший.

### 5.1 Мина
Единственное, что можно поставить на место, **через которое прошёл туннель** (см. 6.1). На место, сломанное боссом (6.2), — нельзя. Сама не стреляет и срабатывает один раз.
- **Цена:** 60. Взводится 1,5 с, поэтому это ловушка, а не бомба под ноги.
- **Срабатывание:** от первого **наземного** врага, который до неё дошёл. Рядом с дорогой она достаёт до дороги. Мина раскаляется 0,6 с и взрывается, что бы ни случилось с этим врагом.
- **Взрыв:** 90 урона в радиусе 1,5 и **горение** (10 в секунду 3 с, мимо брони) для наземных врагов. Летающие в зоне взрыва получают **только урон от взрыва** и **отбрасываются назад** на 1 клетку.
- **После взрыва** туда можно поставить новую мину.
- **Роль:** оборачивает туннель против врагов: короткий путь ведёт через мину.

## 6. Враги
| Враг | Здоровье | Скорость | Особенность | Золото | Отнимает жизней | Появляется |
|---|---|---|---|---|---|---|
| **Гоблин** | 50 | 1,0 | — | 5 | 1 | 1-1 |
| **Бегун** | 30 | 2,0 | Быстрый | 6 | 1 | 1-2 |
| **Громила** | 250 | 0,6 | Броня 30% | 15 | 2 | 1-4 |
| **Летучая мышь** | 40 | 1,4 | Летает, игнорирует путь | 8 | 1 | 2-1 |
| **Шаман** | 80 | 0,9 | Лечит врагов рядом на 5 ед./с | 12 | 1 | 2-3 |
| **Военачальник** (босс) | 2000 | 0,5 | Щит поглощает первые 300 урона | 100 | 10 | 3-5 (и в финалах миров 1 и 2 с меньшим здоровьем) |

Здоровье врагов умножается на **1 + 0,08 × (номер волны − 1)**, чтобы сложность росла внутри уровня.

### 6.1 Бурильщик и туннели (первая версия на уровне 3)
| Враг | Здоровье | Скорость | Особенность | Золото | Отнимает жизней | Появляется |
|---|---|---|---|---|---|---|
| **Бурильщик** | 100 | 0,5 | Роет туннели, которые сокращают дорогу | 10 | 1 | Уровень 3, по одному в волнах 3 и 4 |

- **Места для туннелей** задаются в каждом уровне (LevelData): пары точек дороги «вход» и «выход» там, где две части дороги близко. Перед волной с бурильщиком над местами, которые могут разрушиться, мигает знак опасности.
- **Рытьё:** бурильщик останавливается у свободного входа и роет 6 секунд (от него по пути туннеля растут трещины, потом на них раскрываются красные цветы; в конце цветы разом взрываются множеством мелких взрывов и остаётся туннель). **Если убить его во время рытья, туннеля не будет**, трещины втягиваются обратно. Ледяная башня замедляет рытьё.
- **Туннель:** остаётся до конца уровня. Наземные враги, которые ещё не дошли до входа, идут коротким путём; те, кто уже прошёл вход, идут по старой дороге. Летающих туннель не касается.
- **Места для башен на пути туннеля разрушаются до конца уровня.** Башня на таком месте **автоматически продаётся за 50%**. Место разрушается, даже если башню продали до прихода бурильщика. На разрушенном месте можно построить только мину.
- **Несколько бурильщиков в волне:** каждое место роется один раз. Второй бурильщик, пришедший к месту, где уже роют, **помогает, и рытьё идёт быстрее**. Если туннель уже открыт, следующие бурильщики идут через него и роют следующее свободное место дальше по дороге. Когда все места вырыты, бурильщики ведут себя как обычные медленные враги.
- **Как помешать:** убить его до или во время рытья, ставить башни подальше от мест для туннелей, поставить мину на его пути.

### 6.2 Босс ломает места (уровень 3)
Каждые 12 с военачальник выбирает ближайшую башню не дальше 1,5 клетки (прямо у его дороги); пустые места он не трогает. 3 с он **стоит на месте**, а над этим местом мигает знак опасности, потом оно разрушается, а башня продаётся за 50%. До конца уровня там нельзя построить ничего, даже мину. Не больше 2 башен; если убить его вовремя, место уцелеет.

### 6.3 Карточки врагов
Перед первой волной с новым врагом карточка показывает его движущуюся картинку, имя и чем он особенный; волна ждёт нажатия OK. Каждая карточка показывается один раз (сохраняется). У босса карточка красная, и ещё одна на уровне, где он ломает башни. Такая же карточка есть у мины, когда открыт первый туннель. В обучении их нет.

### 6.4 «Как играть»
Картинки вместо длинного текста: пять разделов (башни, враги, бонусы, карта, другое), сетка картинок и карточка выбранного с анимацией, несколькими цифрами или полосками из данных игры и одной-двумя фразами. Враги, которых игрок ещё не встретил, тёмные, «???». «Карта» показывает уровни как места: картинка всего поля, волны и кто туда приходит. «Другое» объясняет базу, дорогу, площадки, кристаллы, жизни и туннели. Открывается из главного меню и из паузы (Help).

## 7. Экономика
- **Стартовое золото:** 250 (хватает на 2 башни)
- **Доход:** золото за убийство (см. таблицу) плюс бонус за волну **(40 + 5 × номер волны) / 2**
- **Цель баланса:** игрок, который строит разумно, заканчивает уровень с запасом примерно 10–15% золота
- Все значения хранятся в ScriptableObjects, чтобы их можно было настраивать без изменения кода

## 8. Миры и прогрессия уровней
| Мир | Тема | Новая механика | Уровни |
|---|---|---|---|
| **1. Зелёная долина** | Луга и лес | Основы, гоблин, бегун, громила, ледяная башня | 1-1 … 1-5 |
| **2. Выжженная пустыня** | Дюны и руины | Летучие мыши, шаманы-лекари, башня тесла | 2-1 … 2-5 |
| **3. Ледяные пики** | Снег и ледяные скалы | Разветвлённые пути, босс-военачальник, снайперская башня | 3-1 … 3-5 |

- На уровне 1-1 есть пошаговое обучение (строительство, запуск волны, улучшение).
- Последний уровень каждого мира (x-5) содержит волну с боссом.
- Сложность растёт постепенно: новый элемент каждые 2–3 уровня.

## 9. Графика и звук
- **Стиль:** яркое стилизованное low-poly 3D с наклонной камерой сверху, хорошо читаемые силуэты и чёткое цветовое кодирование (синий — лёд, жёлтый — тесла и т. д.).
- **Обратная связь:** цифры урона, вылетающие монеты, вспышки при попадании, круг радиуса при установке башни и лёгкая тряска экрана при взрывах.
- **Звук:** спокойная музыка в фазе строительства, более напряжённая во время волны и короткие звуковые эффекты для каждого выстрела, попадания, убийства и нажатия в интерфейсе.

## 10. Экраны интерфейса
Заставка → главное меню → выбор мира/уровня → игра (HUD) → победа/поражение → настройки (музыка, звуки, язык: EN/RU)

**HUD:** золото и жизни слева вверху, счётчик волн сверху по центру, пауза и скорость справа вверху, «Начать волну» справа внизу.

## 11. Монетизация (по желанию)
- Видео с наградой после поражения: **возрождение** с +5 жизнями (один раз за уровень)
- Видео с наградой на экране победы: **удвоение золота за волны** (только для счёта или для будущей мета-валюты)
- Никакой принудительной рекламы во время игры

## 12. Не входит в v1.0
Бесконечный режим, герои, глобальное дерево улучшений, мультиплеер, внутриигровые покупки, редактор уровней. Всё это — в список для v1.1.
