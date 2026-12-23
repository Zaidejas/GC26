package com.gc26.colours;

import java.util.HashMap;
import java.util.Map;

/** The two languages, as in Lang2048: English (the default) and Russian, chosen in the settings. Texts are written in English. */
final class Lang {
    static boolean russian;

    private static final Map<String, String> RU = new HashMap<>();

    /** The text in the current language; a text with no Russian version stays English. */
    static String t(String en) {
        if (!russian || en == null) return en;
        String ru = RU.get(en);
        return ru != null ? ru : en;
    }

    /** "1 gem", "5 gems" / "1 кристалл", "3 кристалла", "5 кристаллов". */
    static String gems(int n) {
        if (!russian) return n == 1 ? "1 gem" : n + " gems";
        int d = n % 10, dd = n % 100;
        String word = d == 1 && dd != 11 ? "кристалл" : d >= 2 && d <= 4 && (dd < 12 || dd > 14) ? "кристалла" : "кристаллов";
        return n + " " + word;
    }

    static {
        RU.put("New Game", "Новая игра");
        RU.put("Continue", "Продолжить");
        RU.put("Levels", "Уровни");
        RU.put("Tutorial", "Обучение");
        RU.put("Lobby", "Лобби");
        RU.put("Settings", "Настройки");
        RU.put("Sound Effects: On", "Звуки: вкл");
        RU.put("Sound Effects: Off", "Звуки: выкл");
        RU.put("Language: English", "Язык: Русский");
        RU.put("Themes", "Темы");
        RU.put("Debug Menu", "Меню отладки");
        RU.put("Test boards: press Left after choosing one.", "Тестовые поля: выбери одно и нажми «влево».");
        RU.put("Board: One Move to 2048", "Поле: один ход до 2048");
        RU.put("Board: One Move to Game Over", "Поле: один ход до проигрыша");
        RU.put("Reset All Progress", "Сбросить весь прогресс");
        RU.put("Back", "Назад");
        RU.put("SCORE", "СЧЁТ");
        RU.put("BEST", "РЕКОРД");
        RU.put("Make 2048!", "Собери 2048!");
        RU.put("Join tiles until one of them reaches 2048.\nTip: keep your biggest tile in a corner.", "Соединяй плитки, пока одна из них не станет 2048.\nСовет: держи самую большую плитку в углу.");
        RU.put("Let's Go", "Вперёд");
        RU.put("You made {0}!", "Получилось {0}!");
        RU.put("Keep going for a bigger tile?", "Продолжить ради плитки побольше?");
        RU.put("Keep Going", "Играть дальше");
        RU.put("No more moves", "Ходов больше нет");
        RU.put("Score  {0}\nBest  {1}", "Счёт  {0}\nРекорд  {1}");
        RU.put("Try Again", "Ещё раз");
        RU.put("Paused", "Пауза");
        RU.put("Resume", "Вернуться");
        RU.put("Start a new game?", "Начать новую игру?");
        RU.put("The current game will be lost.", "Текущая игра будет потеряна.");
        RU.put("Cancel", "Отмена");
        RU.put("Start the tutorial?", "Начать обучение?");
        RU.put("It starts a new game. The current game will be lost.", "Начнётся новая игра. Текущая игра будет потеряна.");
        RU.put("Start", "Начать");
        RU.put("Not enough gems", "Не хватает кристаллов");
        RU.put("An undo costs {0}. You have {1}.", "Отмена хода стоит {0}. У тебя {1}.");
        RU.put("Undo for {0}?", "Отменить ход за {0}?");
        RU.put("You have {0}.", "У тебя {0}.");
        RU.put("Undo", "Отменить");
        RU.put("OK", "OK");
        RU.put("Quit the game?", "Выйти из игры?");
        RU.put("Leave the game?", "Покинуть игру?");
        RU.put("Are you sure? Your game is saved.", "Точно? Игра сохранена.");
        RU.put("{0} costs {1}. You have {2}.", "{0} стоит {1}. У тебя {2}.");
        RU.put("Buy {0}?", "Купить {0}?");
        RU.put("It costs {0}. You have {1}.", "Стоит {0}. У тебя {1}.");
        RU.put("Buy", "Купить");
        RU.put("Reset all progress?", "Сбросить весь прогресс?");
        RU.put("The saved game, best score and settings will be deleted.", "Сохранённая игра, рекорд и настройки будут удалены.");
        RU.put("Reset", "Сбросить");
        RU.put("Swipe or press the arrow keys: all tiles slide to that side.", "Проведи пальцем или нажми стрелку: все плитки сдвинутся в ту сторону.");
        RU.put("After every move a new 2 or 4 appears. Move again.", "После каждого хода появляется новая 2 или 4. Сделай ещё ход.");
        RU.put("Two equal tiles merge into one. Push two equal tiles together.", "Две одинаковые плитки сливаются в одну. Сдвинь две одинаковые плитки вместе.");
        RU.put("Each merge adds the new tile to your score. Keep going!", "Каждое слияние добавляет новую плитку к счёту. Продолжай!");
        RU.put("Quit", "Выйти");
        RU.put("To Menu", "В меню");
    }
}
