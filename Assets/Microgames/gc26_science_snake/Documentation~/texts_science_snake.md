# Science Snake — все тексты игры (RU / EN)

> Для правки. Меняйте только колонки **RU** и **EN**; колонку «Ключ» не трогайте — по ней текст находится в коде. `{0}`, `{1}` — места, куда игра подставляет числа: их нужно оставить. После правки пришлите файл — я перенесу тексты в прототип и в Unity (оттуда они берутся автоматически).

Версия игры 2.1 · список сделан из `Scripts/Texts.cs` и Unity-дополнений в `ScienceSnakeGame.cs`.


## 1. Главное меню

_экран, который открывается при запуске_

| Ключ | RU | EN |
| --- | --- | --- |
| `tagline` | Игра о голоде | A game about hunger |
| `story` | История | Story |
| `storySub` | Сюжет, выбор и концовки | Plot, choices and endings |
| `cont` | Продолжить историю | Continue story |
| `simple` | Простая змейка | Simple snake |
| `simpleSub` | Классика без сюжета | Classic, no story |
| `tutorial` | Туториал | Tutorial |
| `settings` | Настройки | Settings |
| `about` | Об игре | About |
| `exit` | Выйти из игры | Quit game |
| `stats` | Рекорд: {0} · Концовки: {1}/4 | Best: {0} · Endings: {1}/4 |
| `version` | Версия {0} | Version {0} |

## 2. Экран игры: верхняя панель и поле

_счёт, задача фазы, отсчёт, подсказка, полоса текста над полем_

| Ключ | RU | EN |
| --- | --- | --- |
| `hudScore` | Счёт {0} | Score {0} |
| `hudBest` | Рекорд {0} | Best {0} |
| `hudTut` | Яблоки {0}/{1} | Apples {0}/{1} |
| `starveWarn` | Змея голодает… {0} с | The snake is starving… {0} s |
| `hudEaten` | Съедено {0} | Eaten {0} |
| `hudWalk` | Пройдено {0}/{1} | Crawled {0}/{1} |
| `hudGreed` | Очки {0}/{1} | Points {0}/{1} |
| `hudGreedSub` | котёнок +5 · фермер +10 | kitten +5 · farmer +10 |
| `hudEvil` | Алчность | Greed |
| `ready` | Готов? | Ready? |
| `hint` | Свайп, стрелки или клик · края открыты | Swipe, arrows or click · edges wrap |
| `lifeLost` | Ой! Осталось жизней: {0} | Ouch! Lives left: {0} |
| `factKick` | О голоде · {0}/{1} | On hunger · {0}/{1} |
| `factsWait` | Съешь 5 яблок, чтобы начать историю. | Eat 5 apples to begin the story. |
| `topicH` | О голоде | On hunger |
| `topicC` | Голод и капитализм | Hunger and capitalism |
| `factN` | {0} · {1}/{2} | {0} · {1}/{2} |

## 3. Пауза и перезапуск

_окно по кнопке паузы (будущей шестерёнке)_

| Ключ | RU | EN |
| --- | --- | --- |
| `pause` | Пауза | Paused |
| `resume` | Продолжить | Resume |
| `restart` | Начать заново | Restart |
| `restartCp` | С чекпоинта | From checkpoint |
| `toMenu` | В меню | Menu |
| `restartQ` | Начать заново? | Restart? |
| `restartLose` | Текущий счёт ({0}) не сохранится. | Your current score ({0}) won't be saved. |
| `restartLoseBest` | Твой счёт {0} — новый рекорд, но он не сохранится! | Your score {0} is a new record, but it won't be saved! |
| `storyRestartQ` | Начать историю заново? Сохранённый прогресс истории будет потерян. | Restart the story? Your saved story progress will be lost. |

## 4. Настройки

_окно «Настройки» и сброс прогресса_

| Ключ | RU | EN |
| --- | --- | --- |
| `speed` | Скорость | Speed |
| `slow` | Медленно | Slow |
| `normal` | Нормально | Normal |
| `fast` | Быстро | Fast |
| `pad` | Экранные стрелки | On-screen arrows |
| `padSub` | Клавиатура и свайпы работают всегда | Keyboard and swipes always work |
| `sound` | Звук | Sound |
| `vibe` | Вибрация | Vibration |
| `shake` | Тряска экрана | Screen shake |
| `shakeSub` | Выключи, если укачивает | Turn off if it makes you dizzy |
| `lang` | Язык | Language |
| `reset` | Сбросить прогресс | Reset progress |
| `resetQ` | Удалить рекорд, концовки и сохранённую историю? | Delete your best score, endings and saved story? |
| `resetDone` | Прогресс сброшен | Progress reset |
| `yes` | Да | Yes |
| `cancel` | Отмена | Cancel |
| `done` | Готово | Done |

## 5. Туториал (общие кнопки)

_окно туториала; сами шаги — в отдельной таблице ниже_

| Ключ | RU | EN |
| --- | --- | --- |
| `stepOf` | Шаг {0} из {1} | Step {0} of {1} |
| `next` | Далее | Next |
| `skip` | Пропустить | Skip |
| `play` | Играть | Play |

## 6. История: реплики змеи и подсказки

_окна и всплывающие строки во время истории_

| Ключ | RU | EN |
| --- | --- | --- |
| `tutGoal` | Съешь 5 яблок | Eat 5 apples |
| `enough` | Мне хватит. | That's enough for me. |
| `ok` | ОК | OK |
| `walkLine` | Я бы хотел просто прогуляться… То есть давай просто поползаем. | I'd just like to take a walk… I mean, let's just crawl around. |
| `letsSee` | Ну ладно. Посмотрим, как далеко ты готов зайти. | Well, okay. Let's see how far you want to go with this. |
| `greedHint` | Появились котята (+5) и фермеры (+10) | Kittens (+5) and farmers (+10) have appeared |
| `evilToast` | Змее мало. Ей всегда мало. | It's never enough for the snake. |

## 7. Игра окончена

_окно после потери всех жизней_

| Ключ | RU | EN |
| --- | --- | --- |
| `over` | Игра окончена | Game over |
| `score` | Счёт: {0} | Score: {0} |
| `best` | Рекорд: {0} | Best: {0} |
| `newBest` | Новый рекорд! | New best! |
| `again` | Ещё раз | Play again |

## 8. Концовки

_окна четырёх концовок истории_

| Ключ | RU | EN |
| --- | --- | --- |
| `e1Kick` | Концовка 1 | Ending 1 |
| `e1Title` | Спасибо | Thank you |
| `e1Text` | Спасибо. Я хорошо провёл с тобой время. Это любимая концовка Марка — он тоже будет рад. | Thank you. I had a good time with you. This is Marc's favourite ending — he'll be glad too. |
| `e2Kick` | Концовка 2 | Ending 2 |
| `e2Title` | Усидеть на двух стульях | Having it both ways |
| `e2Text` | Есть или не есть — вот в чём вопрос… | To eat or not to eat — that is the question… |
| `e3Kick` | Концовка 3 | Ending 3 |
| `e3Title` | Невежество | Ignorance |
| `e3Text` | Жадность поглотила мир. | Greed consumed the world. |
| `e4Kick` | Концовка 4 | Ending 4 |
| `e4Title` | Заботься и о себе | Take care of yourself too |
| `e4Text` | Если совсем не заботиться о себе, то тебе не хватит сил помочь другим. К счастью, я всего лишь концепция змеи, и ты можешь начать заново. | If you don't take care of yourself at all, you won't have the strength to help others. Luckily, I'm only the concept of a snake, and you can start over. |
| `mainMenu` | Главное меню | Main menu |
| `playAgain` | Играть снова | Play again |
| `newRoute` | Попробовать другой путь | Try another path |
| `routeHint` | Попробуй больше не есть — просто ползи | Try not to eat any more — just crawl |

## 9. Об игре

_окно «Об игре»_

| Ключ | RU | EN |
| --- | --- | --- |
| `aboutTitle` | Об игре | About |
| `aboutBody` | Знакомая змейка с короткой историей-аллегорией: еда всегда под рукой, а решение «есть или не есть» становится выбором. Игра для Android и ПК по GDD «Science Snake». | The familiar snake with a short allegorical story: food is always within reach, and "eat or don't eat" becomes a choice. A game for Android and PC based on the "Science Snake" GDD. |
| `aboutSrc` | Источники: ФАО и др., SOFI 2025; ФАО, Food Balance Sheets 2023; ЮНЕП, Food Waste Index 2024; UNICEF/ВОЗ/Всемирный банк, JME 2025; A. Sen, Poverty and Famines, 1981; Cassidy и др., Environ. Res. Lett. 2013; ОЭСР/ФАО, Agricultural Outlook 2025; J. Clapp, Canadian Food Studies 2015; ЮНКТАД, Trade and Development Report 2023 и A World of Debt 2024; Lowder и др., World Development 2021; Проект тысячелетия ООН, Halving Hunger 2005; EU Tax Observatory 2024; Ceres2030, 2020. | Sources: FAO et al., SOFI 2025; FAO, Food Balance Sheets 2023; UNEP, Food Waste Index 2024; UNICEF/WHO/World Bank, JME 2025; A. Sen, Poverty and Famines, 1981; Cassidy et al., Environ. Res. Lett. 2013; OECD/FAO, Agricultural Outlook 2025; J. Clapp, Canadian Food Studies 2015; UNCTAD, Trade and Development Report 2023 and A World of Debt 2024; Lowder et al., World Development 2021; UN Millennium Project, Halving Hunger 2005; EU Tax Observatory 2024; Ceres2030, 2020. |
| `close` | Закрыть | Close |

## 10. Выход и Lobby

_кнопка выхода в меню игры и вопрос «Вы уверены?»_

| Ключ | RU | EN |
| --- | --- | --- |
| `exitQ` | Вы уверены? | Are you sure? |
| `exitText` | Игра закроется. Прогресс истории и рекорд сохранятся. | The game will close. Story progress and your best score are saved. |
| `exitYes` | Выйти | Quit |
| `exitShellText` | Вы вернётесь в общее меню GC26. Прогресс истории и рекорд сохранятся. | You will return to the GC26 menu. Story progress and your best score are saved. |

## 11. Дебаг-меню

_скрытое меню для проверки (5 нажатий на версию или F1)_

| Ключ | RU | EN |
| --- | --- | --- |
| `debug` | Режим отладки | Debug mode |
| `dbgTest` | Тестовые пороги | Test thresholds |
| `dbgTestSub` | меньше яблок и времени до концовок | fewer apples and less time to the endings |
| `dbgFps` | Показывать FPS | Show FPS |
| `dbgWalk` | Начать: прогулка | Start: walk |
| `dbgGreed` | Начать: жадность | Start: greed |
| `dbgEvil` | Концовка 3 (злая змея) | Ending 3 (evil snake) |
| `dbgShot` | Скриншот | Screenshot |
| `dbgShotDone` | Скриншот сохранён: {0} | Screenshot saved: {0} |
| `dbgOpen` | Режим отладки: ещё {0} | Debug mode: {0} more |

## 12. Названия фаз и подписи при съедении

_название фазы в верхней панели; строка, которая всплывает, когда змея съедает котёнка или фермера_

| Ключ | RU | EN |
| --- | --- | --- |
| `phase.tutorial` | Начало | Start |
| `phase.walk` | Прогулка | Walk |
| `phase.greed` | Жадность | Greed |
| `phase.evil` | Злая змея | Evil snake |
| `phase.simple` | Простая | Simple |
| `touch.kitten` | +5 · Это был котёнок. Он тоже хотел есть. | +5 · That was a kitten. It was hungry too. |
| `touch.farmer` | +10 · Фермер вырастил еду, которую сам не может купить. | +10 · The farmer grew food they can't afford. |

## 13. Шаги туториала

| Шаг | RU: заголовок | RU: текст | EN: заголовок | EN: текст |
| --- | --- | --- | --- | --- |
| 1 | Движение | Змейка ползёт сама. Поворачивай стрелками — на экране или на клавиатуре, — свайпами или кликом мыши по полю: змейка повернёт к месту клика. Развернуться назад нельзя. | Move | The snake never stops. Turn with the arrow keys (on screen or on your keyboard), by swiping, or by clicking the field — the snake turns towards the click. You can't turn straight back. |
| 2 | Края открыты | Стен нет: уполз за край — появился с другой стороны. Опасно только собственное тело. | Open edges | No walls: leave one edge and you come back from the opposite one. Only your own body is dangerous. |
| 3 | Яблоки | Каждое яблоко удлиняет змейку. Позже вокруг яблок появится кольцо: оно показывает, сколько им осталось лежать. Для начала съешь 5 яблок. | Apples | Every apple makes the snake longer. Later, a ring around each apple shows how long it stays. To begin, eat 5 apples. |

## 14. Факты о голоде (история)

_полоса над полем в истории, по одному каждые 15 секунд_

| № | RU | EN |
| --- | --- | --- |
| `hunger.1` | В 2024 году от хронического голода страдали около 673 миллионов человек — примерно каждый двенадцатый на Земле. | In 2024 about 673 million people lived with chronic hunger — roughly one in twelve people on Earth. |
| `hunger.2` | А в 2022 году люди выбросили 1,05 миллиарда тонн еды — почти пятую часть всего, что было в магазинах, кафе и дома. | And in 2022 people threw away 1.05 billion tonnes of food — almost a fifth of all the food in shops, cafés and homes. |
| `hunger.3` | Одни только семьи выбрасывают больше миллиарда порций в день — больше, чем по порции на каждого голодающего. | Households alone throw away more than a billion meals a day — more than one meal for every hungry person. |
| `hunger.4` | Здоровое питание не по карману 2,6 миллиарда человек. Еды хватает — не хватает доступа к ней. | A healthy diet is out of reach for 2.6 billion people. There is enough food — what's missing is access to it. |
| `hunger.5` | Голод зависит не от того, сколько выросло яблок, а от того, кому они достались. Давай попробуем не брать лишнего. | Hunger isn't about how many apples grew, but about who got them. Let's try not to take more than we need. |

## 15. Текст «Голод и капитализм» (простая змейка)

_полоса над полем в простой змейке, по одной фразе каждые 10 секунд_

| № | RU | EN |
| --- | --- | --- |
| `simple.1` | Голод в мире возникает не из-за нехватки еды. | World hunger is not caused by a lack of food. |
| `simple.2` | В мире производится почти 3000 килокалорий на человека в день — больше, чем нужно в среднем. | The world produces almost 3,000 kilocalories per person a day — more than the average person needs. |
| `simple.3` | И всё же в 2024 году от хронического голода страдали около 673 миллионов человек. | Yet in 2024 about 673 million people lived with chronic hunger. |
| `simple.4` | Здоровое питание не по карману 2,6 миллиарда человек — почти каждому третьему. | A healthy diet is out of reach for 2.6 billion people — almost one in three. |
| `simple.5` | Объяснение простое: еда — не только то, что нужно для жизни, но и товар. | The explanation is simple: food is not only something we need to live, but also a commodity. |
| `simple.6` | А товар достаётся не тому, кому он нужен, а тому, кто может заплатить. | And a commodity goes not to those who need it, but to those who can pay. |
| `simple.7` | Экономист Амартья Сен изучил голод 1943 года в Бенгалии: еды было почти столько же, сколько обычно, но бедным стало не на что её купить. | Economist Amartya Sen studied the 1943 Bengal famine: there was almost as much food as usual, but the poor could no longer afford it. |
| `simple.8` | Люди голодают не потому, что еды нет, а потому, что теряют к ней доступ. | People go hungry not because there is no food, but because they lose access to it. |
| `simple.9` | Как это работает? Во-первых, производство ориентируется на прибыль, а не на нужды людей. | How does it work? First, production follows profit, not people's needs. |
| `simple.10` | Около трети калорий урожая (36%) уходит на корм скоту, и лишь 12% из них возвращаются людям в виде мяса, молока и яиц. | About a third of crop calories (36%) go to animal feed, and only 12% of them return to people as meat, milk and eggs. |
| `simple.11` | Кукуруза — главное сырьё для биотоплива: зерно уходит в бензобак, если так выгоднее. | Maize is the main feedstock for biofuel: grain goes into the fuel tank when that pays better. |
| `simple.12` | Во-вторых, рынок в руках немногих компаний. | Second, the market is in the hands of a few companies. |
| `simple.13` | Всего четыре компании ведут около 70% мировой торговли зерном. | Just four firms handle about 70% of the world's grain trade. |
| `simple.14` | В 2021–2022 годах еда дорожала, голодающих становилось больше — а прибыли крупнейших зернотрейдеров резко выросли. | In 2021–2022 food got more expensive and more people went hungry — while the largest grain traders' profits soared. |
| `simple.15` | В-третьих, за всё это платят самые бедные. | Third, the poorest pay for all of this. |
| `simple.16` | Мелкие фермы выращивают около трети мировой еды всего на 12% сельхозугодий. | Small farms grow about a third of the world's food on just 12% of farmland. |
| `simple.17` | При этом около половины голодающих — семьи мелких фермеров. | Yet about half of the world's hungry are small farming families. |
| `simple.18` | Две пятых человечества — 3,3 миллиарда человек — живут в странах, которые тратят на проценты по долгам больше, чем на медицину или образование. | Two-fifths of humanity — 3.3 billion people — live in countries that spend more on debt interest than on health or education. |
| `simple.19` | Выходит, голод — дело не столько природы, сколько распределения. | So hunger is less a matter of nature than of distribution. |
| `simple.20` | И средства, чтобы его победить, есть. | And the means to end it exist. |
| `simple.21` | Налог в 2% на состояния менее чем трёх тысяч миллиардеров давал бы около 250 млрд долларов в год. | A 2% tax on the wealth of fewer than 3,000 billionaires would raise about $250 billion a year. |
| `simple.22` | Это более чем в семь раз больше 33 млрд в год, которые, по оценкам, нужны, чтобы покончить с голодом. | That is more than seven times the $33 billion a year estimated to be needed to end hunger. |
| `simple.23` | Поэтому вопрос этой игры — «сколько тебе достаточно?» — не только личный, но и политический. | That is why this game's question — how much is enough? — is not only personal but political. |

## 16. Реплики жадной змеи

_всплывают в фазе «Жадность» после каждых 5 очков за яблоки_

| № | RU | EN |
| --- | --- | --- |
| `greed.1` | Ещё одно. Просто чтобы было. | One more. Just to have it. |
| `greed.2` | Яблок на поле много. Значит, они мои? | There are lots of apples here. So they're mine? |
| `greed.3` | Я уже не голоден. Но остановиться почему-то трудно. | I'm not hungry any more. But stopping is strangely hard. |
| `greed.4` | Если не съем я — съест кто-то другой. Так ведь? | If I don't eat it, someone else will. Right? |
| `greed.5` | Поле большое. Его хватит на всех… а мне всё мало. | The field is big. Enough for everyone… yet never enough for me. |
| `greed.6` | Я длиннее всех. Почему мне всё ещё мало? | I'm the longest one here. Why is it still not enough? |
| `greed.7` | Кажется, я ем уже не яблоки, а место, где они росли. | I think I'm no longer eating apples, but the place where they grew. |
| `greed.8` | Ещё чуть-чуть — и останусь только я. | Just a little more, and only I will be left. |

## 17. Тексты прямо в коде (не переводятся)

| Где | Текст |
| --- | --- |
| Название игры в меню | Science Snake |
| Кнопка возврата в общее меню GC26 (правило 9), переводится | Лобби (RU) · Lobby (EN) |
| Заголовок дебаг-меню (метка над названием) | DEBUG |
| Всплывающие очки | +1, +5, +10 |

## Есть только в HTML-прототипе (в Unity не показываются)

| Ключ | RU | EN |
| --- | --- | --- |
| `go` | Поехали | Let's go |
| `introTitle` | Как играть | How to play |
