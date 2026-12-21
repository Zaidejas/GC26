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
| **Platform** | Android, iOS, Windows; the screen works both sideways and upright |
| **Engine** | Unity 6 LTS, C#, URP |
| **Audience** | Casual and mid-core players, 10+ |
| **Session length** | 3–6 minutes per level |
| **Business model** | Free |
| **Scope (v1.0)** | Tutorial + 3 levels, 5 towers and the Mine, 7 enemy types with the boss, 11 bonus cards |

**Pitch:** Monsters march along a winding road toward the last bastion. Build and upgrade towers on stone platforms by the road to stop every wave before it gets into the base.

## 2. Core Loop
1. **Build:** spend crystals on towers at build slots.
2. **Defend:** start the wave; towers fire at enemies automatically.
3. **Earn:** kills and cleared waves give crystals.
4. **Improve:** upgrade towers, sell them or change who they shoot first.
5. Repeat until the last wave is beaten (**win**) or lives reach 0 (**lose**).

**Progress:** some things are open at once, others the player gets on the way; see section 8.

## 3. Rules
- **Lives:** 20 per level. An enemy that reaches the base removes lives (1 for most enemies, more for big ones).
- **Waves:** 10 per level, 5 in the tutorial. Between waves there is a build phase with no time limit.
- **Wave bonus:** every cleared wave gives half of 40 + 5 × wave number crystals (the tutorial gives all of it). There is no bonus for an early start: new players forgot about it.
- **Bonus cards:** after wave 1 and then every 3 waves (4, 7) the player picks one of three cards (a hand of cards: one in front, the arrows or a swipe show the others, the yellow button takes it); it works until the level ends and is not offered twice. Cards for towers the level does not have are not offered. Not in the tutorial. Cards: Cannon radius +25%, Archer fire rate +20%, Frost slow +1 s, Tesla +1 target, Sniper +50% damage to strong enemies, +100 crystals, upgrades 20% cheaper, up to 3 lost lives back. Only on levels with tunnels: mines +50% damage, mines at half price, Drillers dig 40% slower.
- **Speed:** 1× / 2×, plus pause.

## 4. Controls (touch)
| Action | Gesture |
|---|---|
| Build | Tap an empty slot to open a radial menu, then tap a tower |
| Upgrade / Sell / Target mode | Tap a tower |
| Read the cards | Swipe or the arrows (bonus cards) |
| Pause | Button in the top-right corner |
| Start wave | Button in the bottom-right corner |

## 5. Towers
Every tower has 3 levels (base + 2 upgrades). Each upgrade adds about +40% damage and +10% range. Upgrades cost 75% and then 100% of the base price. Selling refunds **50%** of the crystals spent.

| Tower | Cost | Role | Damage | Fire rate | Range | Hits air |
|---|---|---|---|---|---|---|
| **Archer** | 100 | Cheap single target | 10 | 1.0/s | 3.5 | ✅ |
| **Cannon** | 200 | Splash (radius 1.0; 100% in the center, 90/80/70/60% in the four waves) | 35 | 0.5/s | 3.0 | ❌ |
| **Frost** | 125 | 40% slow for 2 s | 4 | 1.0/s | 3.0 | ✅ |
| **Tesla** | 200 | Chains to 3 targets | 15 | 0.8/s | 3.0 | ✅ |
| **Sniper** | 250 | Long range, ignores armor, shoots Drillers first | 60 | 0.33/s | 7.0 | ✅ |

**Target modes:** First (default), Last, Strongest, Closest.

### 5.1 Mine
The only thing that can be put on a slot **a tunnel went through** (see 6.1). Not on a slot broken by the boss (6.2). It does not shoot and works once.
- **Price:** 60. It arms for 1.5 s, so it is a trap and not a bomb thrown under their feet.
- **Trigger:** the first **ground** enemy that comes to it. Beside the road it reaches as far as the road. The mine heats up for 0.6 s and goes off, whatever happens to that enemy.
- **Explosion:** 90 damage in a radius of 1.5 plus **burning** (10 per second for 3 s, ignores armor) for ground enemies. Flying enemies in the area take the **explosion damage only** and are **thrown back** by 1 tile.
- **After the explosion** another mine can be put there.
- **Role:** turns the enemy's tunnel against them: the short way leads over the mine.

## 6. Enemies
| Enemy | HP | Speed | Special | Crystals | Lives lost | First appears |
|---|---|---|---|---|---|---|
| **Grunt** | 50 | 1.0 | — | 5 | 1 | Wave 1 |
| **Runner** | 30 | 2.0 | Fast | 6 | 1 | Wave 3 |
| **Brute** | 250 | 0.6 | 30% armor | 15 | 2 | Wave 5 |
| **Bat** | 40 | 1.4 | Flying, ignores the path | 8 | 1 | Wave 6 |
| **Shaman** | 80 | 0.9 | Heals nearby enemies 5 HP/s | 12 | 1 | Wave 7 |
| **Warlord** (boss) | 2000 | 0.5 | Shield absorbs the first 300 damage | 100 | 10 | Wave 10, the last one |
| **Task** (tutorial only) | 50 | 1.0 | A training cube | 15 | 1 | Tutorial, wave 1 |
| **Big Task** (tutorial only) | 120 | 0.7 | A stronger cube, to try the target modes | 30 | 1 | Tutorial, wave 4 |

Enemy HP is multiplied by **1 + 0.08 × (wave number − 1)** to scale difficulty within a level. The boss first gets a share of his 2000 HP: 35% on Levels 1 and 2, 25% on Level 3, so in wave 10 he has about 1200 and 860.

### 6.1 Driller and tunnels (Level 3)
| Enemy | HP | Speed | Special | Crystals | Lives lost | First appears |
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
It opens on the rules: one page of text with the goal, the steps, the towers, the enemies and the buttons. Then pictures: five sections (Towers, Enemies, Bonuses, Map, Other), a grid of pictures and a card about the picked one with its animation, a few numbers or bars from the game data, and one or two sentences. Enemies the player has not met are dark, "???". Map shows the levels as places: a picture of the whole field, the waves and who comes there. Other explains the base, the road, the squares, crystals, lives and tunnels. Opens from the main menu and from the pause menu (Help).

## 7. Economy
- **Starting crystals:** 250 (enough for 2 towers); 175 in the tutorial
- **Income:** crystals per kill (see the table) plus a wave-clear bonus of **(40 + 5 × wave number) / 2**
- **Balance target:** a player who builds sensibly ends a level with about 10–15% of their crystals unspent
- All values live in ScriptableObjects so they can be tuned without code changes

## 8. Levels and Progress
| Level | Place | What is special |
|---|---|---|
| **Tutorial** | A simulation in the empty space, with cubes instead of monsters | Teaches step by step: build, start a wave, upgrade, choose a tower for the job, change the target, sell |
| **Level 1** | A road through the forest | Many turns: a tower near a turn shoots longer |
| **Level 2** | The same forest | Long straight parts: good for towers with a big range |
| **Level 3** | An old stone road to the church | Drillers dig tunnels, the boss breaks towers |

**Open at once:** all the levels and all five towers. The player chooses where to start and which towers to use.

**What the player gets on the way:**
- **Bonus cards** for cleared waves: one of three, until the level ends.
- **The Mine**, when the first tunnel is open.
- **Tower upgrades**, for the crystals earned in the level.
- **Enemy pages in How to play:** dark "???" until the player meets the enemy; then a picture, numbers and advice.

Difficulty rises inside a level: a new enemy every one or two waves, more health with every wave, the boss at the end.

## 9. Art & Audio
- **Style:** 2D pixel art seen from above, one tile is 32 pixels. Every tower has its own color (blue for Frost, yellow for Tesla, and so on). Most of it is drawn by the team; six of the enemies (all but the Driller) and a part of the ground are from free CC0 packs, listed in CREDITS.md.
- **Feedback:** numbers for damage and crystals, hit effects of its own for every tower, smoke after a mine, a range circle when placing a tower, and light screen shake (it can be switched off).
- **Audio:** 8-bit music and sounds (free CC0 packs, see CREDITS.md). Calm music in the menu and while building, a quick track in a wave, another one with the boss, its own track in the tutorial. Every tower has its own shot; there are sounds for explosions, lost lives, cards, the end of a wave and of a level, and buttons. Music and sounds are switched off separately in the settings.

## 10. UI Screens
Splash → Main Menu → Level Select → Game (HUD) → Victory/Defeat

**Settings** (screen direction, music, sounds, camera shake, floating numbers) and **How to play** open from the main menu and from the pause menu. Leaving a level asks "Are you sure?". **Lobby** goes back to all the games.

**HUD:** crystals and lives at the top left, wave counter at the top center, pause and speed at the top right, Start Wave at the bottom right.

## 11. Not in This Version (ideas for later)
- A special level: only mines against Drillers, no road and no towers
- New places (desert, snow) with their own enemies
- Bonus cards kept between levels
- Endless mode, heroes, multiplayer, level editor

---
---

<a id="русская-версия"></a>
# 🇷🇺 Русская версия

## 1. Общие сведения
| | |
|---|---|
| **Рабочее название** | Last Bastion («Последний бастион») |
| **Жанр** | Tower Defense (фиксированный путь, слоты для строительства) |
| **Платформа** | Android, iOS, Windows; экран работает и горизонтально, и вертикально |
| **Движок** | Unity 6 LTS, C#, URP |
| **Аудитория** | Казуальные и мидкорные игроки, 10+ |
| **Длина сессии** | 3–6 минут на уровень |
| **Модель** | Бесплатная |
| **Объём (v1.0)** | Обучение + 3 уровня, 5 башен и мина, 7 типов врагов вместе с боссом, 11 карточек бонусов |

**Описание:** чудовища идут по извилистой дороге к последнему бастиону. Стройте и улучшайте башни на каменных площадках у дороги, чтобы остановить каждую волну до того, как она прорвётся на базу.

## 2. Основной игровой цикл
1. **Строительство:** тратьте кристаллы на башни в слотах.
2. **Оборона:** запустите волну; башни стреляют по врагам автоматически.
3. **Доход:** убийства и пройденные волны приносят кристаллы.
4. **Развитие:** улучшайте башни, продавайте их или меняйте, в кого они стреляют первым.
5. Повторяйте, пока не будет отбита последняя волна (**победа**) или жизни не закончатся (**поражение**).

**Продвижение:** что-то открыто сразу, а что-то игрок получает по ходу игры, см. раздел 8.

## 3. Правила
- **Жизни:** 20 на уровень. Враг, дошедший до базы, отнимает жизни (1 у большинства врагов, больше у крупных).
- **Волны:** 10 на уровень, 5 в обучении. Между волнами идёт фаза строительства без ограничения по времени.
- **Бонус за волну:** каждая отбитая волна даёт половину от 40 + 5 × номер волны кристаллов (в обучении — полностью). Бонуса за ранний запуск нет: новички о нём забывали.
- **Карточки бонусов:** после 1-й волны и дальше каждые 3 волны (4, 7) игрок выбирает одну из трёх карточек (как карты в руке: одна спереди, стрелки или свайп показывают другие, жёлтая кнопка берёт); она действует до конца уровня и второй раз не выпадает. Карточки башен, которых нет на уровне, не предлагаются. В обучении их нет. Карточки: радиус пушки +25%, скорость лучника +20%, замедление мороза +1 с, тесла +1 цель, снайперка +50% урона по сильным врагам, +100 кристаллов, улучшения дешевле на 20%, до 3 потерянных жизней назад. Только на уровнях с туннелями: мины +50% урона, мины за полцены, бурильщики роют на 40% медленнее.
- **Скорость:** 1× / 2×, а также пауза.

## 4. Управление (касания)
| Действие | Жест |
|---|---|
| Строительство | Нажать на пустой слот, откроется радиальное меню, затем нажать на башню |
| Улучшение / продажа / режим цели | Нажать на башню |
| Посмотреть карточки бонусов | Свайп или стрелки |
| Пауза | Кнопка в правом верхнем углу |
| Запуск волны | Кнопка в правом нижнем углу |

## 5. Башни
У каждой башни 3 уровня (базовый + 2 улучшения). Каждое улучшение даёт примерно +40% урона и +10% радиуса. Улучшения стоят 75%, а затем 100% базовой цены. При продаже возвращается **50%** потраченных кристаллов.

| Башня | Цена | Роль | Урон | Скорострельность | Радиус | По воздуху |
|---|---|---|---|---|---|---|
| **Лучник** | 100 | Дешёвый урон по одной цели | 10 | 1,0/с | 3,5 | ✅ |
| **Пушка** | 200 | Урон по площади (радиус 1,0; 100% в центре, 90/80/70/60% в четырёх волнах) | 35 | 0,5/с | 3,0 | ❌ |
| **Ледяная** | 125 | Замедление на 40% на 2 с | 4 | 1,0/с | 3,0 | ✅ |
| **Тесла** | 200 | Цепь на 3 цели | 15 | 0,8/с | 3,0 | ✅ |
| **Снайпер** | 250 | Большая дальность, игнорирует броню, первым бьёт бурильщика | 60 | 0,33/с | 7,0 | ✅ |

**Режимы выбора цели:** первый (по умолчанию), последний, сильнейший, ближайший.

### 5.1 Мина
Единственное, что можно поставить на место, **через которое прошёл туннель** (см. 6.1). На место, сломанное боссом (6.2), — нельзя. Сама не стреляет и срабатывает один раз.
- **Цена:** 60. Взводится 1,5 с, поэтому это ловушка, а не бомба под ноги.
- **Срабатывание:** от первого **наземного** врага, который до неё дошёл. Рядом с дорогой она достаёт до дороги. Мина раскаляется 0,6 с и взрывается, что бы ни случилось с этим врагом.
- **Взрыв:** 90 урона в радиусе 1,5 и **горение** (10 в секунду 3 с, мимо брони) для наземных врагов. Летающие в зоне взрыва получают **только урон от взрыва** и **отбрасываются назад** на 1 клетку.
- **После взрыва** туда можно поставить новую мину.
- **Роль:** оборачивает туннель против врагов: короткий путь ведёт через мину.

## 6. Враги
| Враг | Здоровье | Скорость | Особенность | Кристаллы | Отнимает жизней | Появляется |
|---|---|---|---|---|---|---|
| **Рядовой** | 50 | 1,0 | — | 5 | 1 | Волна 1 |
| **Бегун** | 30 | 2,0 | Быстрый | 6 | 1 | Волна 3 |
| **Громила** | 250 | 0,6 | Броня 30% | 15 | 2 | Волна 5 |
| **Летучая мышь** | 40 | 1,4 | Летает, игнорирует путь | 8 | 1 | Волна 6 |
| **Шаман** | 80 | 0,9 | Лечит врагов рядом на 5 ед./с | 12 | 1 | Волна 7 |
| **Военачальник** (босс) | 2000 | 0,5 | Щит поглощает первые 300 урона | 100 | 10 | Волна 10, последняя |
| **Задача** (только обучение) | 50 | 1,0 | Учебный куб | 15 | 1 | Обучение, волна 1 |
| **Большая задача** (только обучение) | 120 | 0,7 | Куб покрепче, чтобы попробовать выбор цели | 30 | 1 | Обучение, волна 4 |

Здоровье врагов умножается на **1 + 0,08 × (номер волны − 1)**, чтобы сложность росла внутри уровня. Босс сначала получает часть от своих 2000: 35% на уровнях 1 и 2, 25% на уровне 3, поэтому в волне 10 у него около 1200 и 860.

### 6.1 Бурильщик и туннели (уровень 3)
| Враг | Здоровье | Скорость | Особенность | Кристаллы | Отнимает жизней | Появляется |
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
Сначала открываются правила: одна страница текста с целью, шагами, башнями, врагами и кнопками. Дальше картинки: пять разделов (башни, враги, бонусы, карта, другое), сетка картинок и карточка выбранного с анимацией, несколькими цифрами или полосками из данных игры и одной-двумя фразами. Враги, которых игрок ещё не встретил, тёмные, «???». «Карта» показывает уровни как места: картинка всего поля, волны и кто туда приходит. «Другое» объясняет базу, дорогу, площадки, кристаллы, жизни и туннели. Открывается из главного меню и из паузы (Help).

## 7. Экономика
- **Кристаллы на старте:** 250 (хватает на 2 башни), в обучении 175
- **Доход:** кристаллы за убийство (см. таблицу) плюс бонус за волну **(40 + 5 × номер волны) / 2**
- **Цель баланса:** игрок, который строит разумно, заканчивает уровень с запасом примерно 10–15% кристаллов
- Все значения хранятся в ScriptableObjects, чтобы их можно было настраивать без изменения кода

## 8. Уровни и продвижение
| Уровень | Место | Что особенного |
|---|---|---|
| **Обучение** | Симуляция в пустоте, вместо чудовищ кубы | Учит по шагам: построить башню, начать волну, улучшить, подобрать башню под задачу, сменить цель, продать |
| **Уровень 1** | Дорога через лес | Много поворотов: у поворота башня стреляет дольше |
| **Уровень 2** | Тот же лес | Длинные прямые участки: хорошо для дальнобойных башен |
| **Уровень 3** | Старая каменная дорога к церкви | Бурильщики роют туннели, босс ломает башни |

**Открыто сразу:** все уровни и все пять башен. Игрок сам решает, с чего начать и какие башни ставить.

**Что игрок получает при продвижении:**
- **Карточки бонусов** за пройденные волны: одна из трёх, до конца уровня.
- **Мину**, когда открыт первый туннель.
- **Улучшения башен** за кристаллы, заработанные на уровне.
- **Страницы врагов в «Как играть»:** пока враг не встречен, он тёмный и «???»; потом появляются картинка, цифры и совет.

Сложность растёт внутри уровня: новый враг каждые одну-две волны, с каждой волной больше здоровья, в конце босс.

## 9. Графика и звук
- **Стиль:** 2D пиксель-арт, вид сверху, одна клетка — 32 пикселя. У каждой башни свой цвет (синий — мороз, жёлтый — тесла и т. д.). Большую часть нарисовала команда; шесть врагов (все, кроме бурильщика) и часть земли — из бесплатных наборов CC0, они перечислены в CREDITS.md.
- **Обратная связь:** числа урона и кристаллов, у каждой башни свой эффект попадания, дым после мины, круг радиуса при установке башни и лёгкая тряска экрана (её можно выключить).
- **Звук:** 8-битная музыка и звуки (бесплатные наборы CC0, см. CREDITS.md). Спокойная музыка в меню и во время строительства, быстрая во время волны, другая с боссом, своя мелодия в обучении. У каждой башни свой выстрел; есть звуки взрывов, потери жизней, карточек, конца волны и уровня, кнопок. Музыка и звуки выключаются в настройках отдельно.

## 10. Экраны интерфейса
Заставка → главное меню → выбор уровня → игра (HUD) → победа/поражение

**Настройки** (направление экрана, музыка, звуки, тряска камеры, числа) и **«Как играть»** открываются из главного меню и из паузы. При выходе из уровня игра спрашивает «Are you sure?». **Lobby** возвращает ко всем играм.

**HUD:** кристаллы и жизни слева вверху, счётчик волн сверху по центру, пауза и скорость справа вверху, «Начать волну» справа внизу.

## 11. Чего нет в этой версии (идеи на потом)
- Особый уровень: только мины против бурильщиков, без дороги и башен
- Новые места (пустыня, снег) со своими врагами
- Карточки бонусов, которые остаются между уровнями
- Бесконечный режим, герои, мультиплеер, редактор уровней
