using System.Collections.Generic;

namespace GC26._2048Classic
{
    /// <summary>
    /// The two languages of the game (RULES.md rule 10): English, the default, and Russian, chosen in the settings.
    /// Every text is written in English in the code and the scene; <see cref="T"/> gives its Russian version.
    /// </summary>
    public static class Lang2048
    {
        public static bool Russian { get; set; }

        /// <summary>The text in the current language; a text with no Russian version stays English.</summary>
        public static string T(string en) => Russian && en != null && Ru.TryGetValue(en, out var ru) ? ru : en;

        /// <summary>A label as it reads in the other language back in English, or null if it is not a known text.</summary>
        public static string English(string text)
        {
            if (text == null) return null;
            if (Ru.ContainsKey(text)) return text;
            return En.TryGetValue(text, out var en) ? en : null;
        }

        /// <summary>"1 gem", "5 gems" / "1 кристалл", "3 кристалла", "5 кристаллов".</summary>
        public static string Gems(int n)
        {
            if (!Russian) return n == 1 ? "1 gem" : n + " gems";
            int d = n % 10, dd = n % 100;
            string word = d == 1 && dd != 11 ? "кристалл"
                : d >= 2 && d <= 4 && (dd < 12 || dd > 14) ? "кристалла" : "кристаллов";
            return n + " " + word;
        }

        static readonly Dictionary<string, string> Ru = new Dictionary<string, string>
        {
            // Start menu, settings, other screens
            ["New Game"] = "Новая игра",
            ["Continue"] = "Продолжить",
            ["Levels"] = "Уровни",
            ["Tutorial"] = "Обучение",
            // "Lobby" is not here on purpose: RULES.md rule 9 wants the same word in every language.
            ["Menu"] = "Меню",
            ["Settings"] = "Настройки",
            ["Sound Effects: On"] = "Звуки: вкл",
            ["Sound Effects: Off"] = "Звуки: выкл",
            ["Language: English"] = "Язык: Русский",
            ["Themes"] = "Темы",
            ["Debug Menu"] = "Меню отладки",
            ["Test boards: press Left after choosing one."] = "Тестовые поля: выбери одно и нажми «влево».",
            ["Board: One Move to 2048"] = "Поле: один ход до 2048",
            ["Board: One Move to Game Over"] = "Поле: один ход до проигрыша",
            ["Reset All Progress"] = "Сбросить весь прогресс",
            ["Back"] = "Назад",
            ["SCORE"] = "СЧЁТ",
            ["BEST"] = "РЕКОРД",

            // Windows
            ["Make 2048!"] = "Собери 2048!",
            ["Join tiles until one of them reaches 2048.\nTip: keep your biggest tile in a corner."] =
                "Соединяй плитки, пока одна из них не станет 2048.\nСовет: держи самую большую плитку в углу.",
            ["Let's Go"] = "Вперёд",
            ["You made {0}!"] = "Получилось {0}!",
            ["Keep going for a bigger tile?"] = "Продолжить ради плитки побольше?",
            ["Keep Going"] = "Играть дальше",
            ["No more moves"] = "Ходов больше нет",
            ["Score  {0}\nBest  {1}"] = "Счёт  {0}\nРекорд  {1}",
            ["Try Again"] = "Ещё раз",
            ["Paused"] = "Пауза",
            ["Resume"] = "Вернуться",

            // "Are you sure?" dialogs
            ["Start a new game?"] = "Начать новую игру?",
            ["The current game will be lost."] = "Текущая игра будет потеряна.",
            ["Cancel"] = "Отмена",
            ["Start the tutorial?"] = "Начать обучение?",
            ["It starts a new game. The current game will be lost."] = "Начнётся новая игра. Текущая игра будет потеряна.",
            ["Start"] = "Начать",
            ["Not enough gems"] = "Не хватает кристаллов",
            ["An undo costs {0}. You have {1}."] = "Отмена хода стоит {0}. У тебя {1}.",
            ["Undo for {0}?"] = "Отменить ход за {0}?",
            ["You have {0}."] = "У тебя {0}.",
            ["Undo"] = "Отменить",
            ["OK"] = "OK",
            ["Quit the game?"] = "Выйти из игры?",
            ["Leave the game?"] = "Покинуть игру?",
            ["Are you sure? Your game is saved."] = "Точно? Игра сохранена.",
            ["{0} costs {1}. You have {2}."] = "{0} стоит {1}. У тебя {2}.",
            ["Buy {0}?"] = "Купить {0}?",
            ["It costs {0}. You have {1}."] = "Стоит {0}. У тебя {1}.",
            ["Buy"] = "Купить",
            ["Reset all progress?"] = "Сбросить весь прогресс?",
            ["The saved game, best score and settings will be deleted."] = "Сохранённая игра, рекорд и настройки будут удалены.",
            ["Reset"] = "Сбросить",

            // Tutorial (Tutorial2048)
            ["Swipe or press the arrow keys: all tiles slide to that side."] =
                "Проведи пальцем или нажми стрелку: все плитки сдвинутся в ту сторону.",
            ["After every move a new 2 or 4 appears. Move again."] = "После каждого хода появляется новая 2 или 4. Сделай ещё ход.",
            ["Two equal tiles merge into one. Push two equal tiles together."] =
                "Две одинаковые плитки сливаются в одну. Сдвинь две одинаковые плитки вместе.",
            ["Each merge adds the new tile to your score. Keep going!"] = "Каждое слияние добавляет новую плитку к счёту. Продолжай!",
        };

        static readonly Dictionary<string, string> En = Reverse(Ru);

        static Dictionary<string, string> Reverse(Dictionary<string, string> map)
        {
            var result = new Dictionary<string, string>();
            foreach (var pair in map) result.TryAdd(pair.Value, pair.Key);
            return result;
        }
    }
}
