using System.Collections.Generic;

namespace GC26._2048
{
    public enum CheeseLanguage
    {
        English = 0,
        Russian = 1
    }

    /// <summary>
    /// All player-facing text in English and Russian. English is the default.
    /// Plain C# (no Unity Localization package: RULES.md forbids adding packages).
    /// </summary>
    public class CheeseLocale
    {
        // key → { English, Russian }
        static readonly Dictionary<string, string[]> Texts = new Dictionary<string, string[]>
        {
            ["title"] = new[] { "Mousey's Cheese", "Мышкин сыр" },
            ["eyebrow"] = new[] { "FARM · PUZZLE", "ФЕРМА · ГОЛОВОЛОМКА" },
            ["best_caps"] = new[] { "BEST", "РЕКОРД" },
            ["best_item_caps"] = new[] { "BEST ITEM", "ЛУЧШИЙ ПРЕДМЕТ" },
            ["continue"] = new[] { "Continue", "Продолжить" },
            ["play"] = new[] { "Play", "Играть" },
            ["new_game"] = new[] { "New game", "Новая игра" },
            ["rules"] = new[] { "Rules", "Правила" },
            ["settings"] = new[] { "Settings", "Настройки" },
            // RULES.md, rule 9: the button back to the GC26 menu says exactly "Lobby" in every language
            ["lobby"] = new[] { "Lobby", "Lobby" },
            ["facts"] = new[] { "5 levels · 4×4 field · 180 moves", "5 уровней · поле 4×4 · 180 ходов" },
            ["menu"] = new[] { "Menu", "Меню" },
            ["score_caps"] = new[] { "SCORE", "ОЧКИ" },
            ["moves_caps"] = new[] { "MOVES", "ХОДЫ" },
            ["cheese_caps"] = new[] { "CHEESE", "СЫР" },
            ["restart"] = new[] { "Restart", "Заново" },
            ["resume"] = new[] { "Resume", "Продолжить" },
            ["main_menu"] = new[] { "Main menu", "Главное меню" },
            ["sound"] = new[] { "Sound", "Звук" },
            ["on"] = new[] { "On", "Вкл" },
            ["off"] = new[] { "Off", "Выкл" },
            ["language"] = new[] { "Language", "Язык" },
            ["language_name"] = new[] { "EN", "RU" },
            ["version"] = new[] { "Version", "Версия" },
            ["close"] = new[] { "Close", "Закрыть" },
            ["got_it"] = new[] { "Got it", "Понятно" },
            // page 1 of the rules (with the swipe picture under it): moves, merges, new items, the end of the game
            ["rules_text"] = new[]
            {
                "1. Swipe up, down, right or left to slide the items on the field.\n" +
                "2. Two identical items merge into the next one.\n" +
                "3. After every move a new item appears on the field.\n" +
                "4. The number of moves is limited.\n" +
                "5. The game ends when the moves run out, or when the field is full and nothing can merge.",
                "1. Проведите пальцем вверх, вниз, вправо или влево, чтобы сдвинуть предметы на поле.\n" +
                "2. Два одинаковых предмета объединятся в следующий.\n" +
                "3. После каждого хода на поле появляется новый предмет.\n" +
                "4. Количество ходов ограничено.\n" +
                "5. Игра заканчивается, когда истекают ходы или заполняется поле и объединение невозможно."
            },
            // page 2 of the rules (with the item chain under it): points, cheese, levels
            ["rules_text_2"] = new[]
            {
                "6. Every merge scores points. The more valuable the item, the more points you get.\n" +
                "7. Cheese is the last item. It stays on the field and does not merge any further.\n" +
                "8. To complete a level, keep at least 1 cheese on the field until the moves run out.\n" +
                "9. Completing a level opens the next one.",
                "6. За каждое объединение вы получаете очки. Чем ценнее предмет, тем больше очков вы получите.\n" +
                "7. Сыр — последний предмет. Он остаётся на поле и дальше не объединяется.\n" +
                "8. Для успешного прохождения уровня сохраните хотя бы 1 сыр на поле до конца ходов.\n" +
                "9. Успешное прохождение уровня открывает следующий."
            },
            // page 3 of the rules (under the stone)
            ["rules_text_3"] = new[]
            {
                "10. A stone may lie on the field. It never moves: items stop in front of it and merge only with items " +
                "on their side of the stone.",
                "10. На поле может лежать камень. Он не двигается: предметы останавливаются перед ним и объединяются " +
                "только с предметами по свою сторону от камня."
            },
            // page 4 of the rules (under the mouse and the cat): the mouse hole and the cat
            ["rules_text_4"] = new[]
            {
                "11. When there is cheese on the field, a mouse hole may appear: a darker framed cell at the edge of the field. " +
                "A mouse runs out of it across the row or column and eats every cheese on its way. " +
                "If it got cheese, the hole is gone until the next cheese; if not, the hole moves to another cell.\n" +
                "12. The cat scares the mouse away for a while. Tap the cat when its bar is full; calling it costs points. " +
                "Once per level, only while there is a mouse hole.",
                "11. Когда на поле есть сыр, может появиться мышиная норка — тёмная клетка в рамке с краю поля. " +
                "Из неё выбегает мышь, перебегает ряд или столбец и съедает весь сыр на пути. " +
                "Если мышь забрала сыр, норка исчезает до следующего сыра; если нет — переезжает в другую клетку.\n" +
                "12. Кот на время прогоняет мышь. Нажмите на кота, когда заполнится шкала; призыв кота стоит очков. " +
                "Один раз за уровень, только когда есть мышиная норка."
            },
            ["rules_next"] = new[] { "Next", "Далее" },
            ["rules_back"] = new[] { "Back", "Назад" },
            ["chain_first"] = new[] { "appears on the field", "появляется на поле" },
            ["chain_last"] = new[] { " · the last item", " · последний предмет" },
            ["confirm_title"] = new[] { "Start over?", "Начать заново?" },
            ["confirm_text"] = new[]
            {
                "Your current game will be lost.\nAll points scored in this game will be lost.",
                "Текущая партия будет потеряна.\nВсе набранные в партии очки будут потеряны."
            },
            ["confirm_yes"] = new[] { "Start a new game", "Начать новую партию" },
            ["cancel"] = new[] { "Cancel", "Отмена" },
            ["quit_title"] = new[] { "Do you want to leave the game?", "Хотите выйти из игры?" },
            ["yes"] = new[] { "Yes", "Да" },
            ["no"] = new[] { "No", "Нет" },
            ["new_record"] = new[] { "New record!", "Новый рекорд!" },
            ["cheese_ready"] = new[] { "Cheese is ready!\nIt will soon lure the mouse!", "Сыр готов!\nОн скоро привлечёт мышь!" },
            // hints at the start of the first level with the mouse, one per page
            ["mouse_intro_1"] = new[] { "Cheese on the field will lure the mouse.", "Появление на поле сыра приманит мышь." },
            ["mouse_intro_2"] = new[] { "To scare the mouse away, you can call the cat.", "Чтобы спугнуть мышь, можно позвать кота." },
            ["mouse_intro_3"] = new[] { "You can call the cat once its bar is full.", "Позвать кота можно будет, когда заполнится шкала." },
            ["stone_hint"] = new[] { "The stone keeps\nthe items from sliding", "Камень мешает\nпредметам сдвинуться" },
            ["cheese_ready_safe"] = new[] { "Cheese is ready!\nKeep it until the last move!", "Сыр готов!\nСохраните его до конца ходов!" },
            ["hole_opened"] = new[] { "The mouse came for the cheese!\nProtect it!", "Мышка пришла за сыром!\nЗащити его!" },
            ["debug"] = new[] { "Debug", "Отладка" },
            ["debug_title"] = new[] { "Cheats", "Читы" },
            ["cheat_cheese"] = new[] { "Add 1 cheese", "Добавить 1 сыр" },
            ["levels"] = new[] { "Levels", "Уровни" },
            ["level_n"] = new[] { "Level {0}", "Уровень {0}" },
            ["goal"] = new[] { "Goal: keep 1 cheese on the field until the last move", "Цель: сохранить 1 сыр на поле до последнего хода" },
            ["level_won"] = new[] { "Level {0} complete!", "Уровень {0} пройден!" },
            ["level_lost"] = new[] { "Level {0} not complete", "Уровень {0} не пройден" },
            ["won_reason"] = new[] { "You kept the cheese until the last move", "Вы сохранили сыр до последнего хода" },
            ["lost_no_cheese"] = new[] { "No cheese was left on the field", "На поле не осталось сыра" },
            ["lost_field_full"] = new[] { "The field filled up before the moves ran out", "Поле заполнилось раньше конца ходов" },
            ["win_title"] = new[] { "Congratulations!", "Поздравляем!" },
            ["win_points"] = new[] { "Points: {0}", "Очки: {0}" },
            ["level_opened"] = new[] { "Level {0} is open!\nPlay on", "Открыт уровень {0}!\nИграйте дальше" },
            ["to_menu"] = new[] { "Menu", "Меню" },
            ["all_levels_done"] = new[] { "All levels complete!", "Все уровни пройдены!" },
            ["level_locked"] = new[] { "Complete level {0} first", "Сначала пройдите уровень {0}" },
            ["replay_text"] = new[] { "Level complete. Want to play it again?", "Уровень пройден. Хотите сыграть ещё раз?" },
            ["play_again"] = new[] { "Play again", "Играть снова" },
            ["level_best"] = new[] { "Best result: {0}", "Лучший результат: {0}" },
            ["new_level_best"] = new[] { "New best for this level: {0}", "Новый лучший результат уровня: {0}" },
            ["cheat_last_move"] = new[] { "Leave 1 move", "Оставить 1 ход" },
            ["cheat_points"] = new[] { "+3000 points", "+3000 очков" },
            ["cheat_fill_cat"] = new[] { "Fill the cat bar", "Заполнить шкалу кота" },
            ["cheat_empty_cat"] = new[] { "Empty the cat bar", "Опустошить шкалу кота" },
            ["cheat_level_hints"] = new[] { "Level hints", "Подсказки уровня" },
            ["no_level_hints"] = new[] { "This level has no hints", "На этом уровне нет подсказок" },
            ["cheat_reset_all"] = new[] { "Reset all progress", "Обнулить весь прогресс" },
            ["cheat_open_next"] = new[] { "Open a new level", "Открыть новый уровень" },
            ["cheat_close_last"] = new[] { "Close the last level", "Закрыть последний уровень" },
            ["level_opened"] = new[] { "Level {0} is open", "Уровень {0} открыт" },
            ["level_closed"] = new[] { "Level {0} is closed", "Уровень {0} закрыт" },
            ["all_levels_open"] = new[] { "All levels are already open", "Все уровни уже открыты" },
            ["first_level_stays"] = new[] { "Level 1 cannot be closed", "Первый уровень закрыть нельзя" },
            ["cheat_reset_last"] = new[] { "Reset the last level", "Обнулить последний уровень" },
            ["progress_reset"] = new[] { "All progress is reset", "Весь прогресс обнулён" },
            ["level_reset"] = new[] { "Level {0} is reset", "Уровень {0} обнулён" },
            ["cat_guard"] = new[] { "The cat guards the cheese", "Кот охраняет сыр" },
            ["cat_sleeping"] = new[] { "The cat is fast asleep", "Кот крепко спит" },
            ["cat_called"] = new[] { "The cat is watching over the cheese", "Сыр под присмотром кота" },
            ["cat_guarding"] = new[] { "The cat guards the cheese:\n{0} more moves", "Кот охраняет сыр:\nещё {0} ходов" },
            ["cat_need_points"] = new[] { "You need {0} points\nto call the cat", "Нужно {0} очков,\nчтобы позвать кота" },
            ["cat_no_mouse"] = new[] { "No mouse hole —\nthe cat is not needed yet", "Мышиной норки нет —\nкот пока не нужен" },
            ["mouse_returns"] = new[] { "The mouse will soon be back for the cheese", "Мышь скоро вернётся за сыром" },
            ["cheat_no_room"] = new[] { "No free cell", "Нет свободной клетки" },
        };

        // One name per item, the same on tiles, in the rules and on the results screen.
        // index = item level, then { English, Russian }
        static readonly string[][] ItemNames =
        {
            new[] { "", "" },
            new[] { "Grass", "Трава" },
            new[] { "Hay", "Сено" },
            new[] { "Cow", "Корова" },
            new[] { "Milk can", "Бидон" },
            new[] { "Bottle", "Бутылка" },
            new[] { "Sour cream", "Сметана" },
            new[] { "Curd", "Творог" },
            new[] { "Cheese", "Сыр" },
        };

        public CheeseLanguage Language { get; private set; }

        public CheeseLocale(CheeseLanguage language = CheeseLanguage.English)
        {
            Language = language;
        }

        public void Set(CheeseLanguage language) => Language = language;

        public CheeseLanguage Next => Language == CheeseLanguage.English ? CheeseLanguage.Russian : CheeseLanguage.English;

        public string this[string key] => Get(key, Language);

        public string ItemName(int level) => ItemName(level, Language);

        public static IEnumerable<string> Keys => Texts.Keys;

        public static string Get(string key, CheeseLanguage language) =>
            Texts.TryGetValue(key, out var v) ? v[(int)language] : key;

        public static string ItemName(int level, CheeseLanguage language) =>
            level > 0 && level < ItemNames.Length ? ItemNames[level][(int)language] : "";
    }
}
