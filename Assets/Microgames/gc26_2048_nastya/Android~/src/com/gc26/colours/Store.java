package com.gc26.colours;

import android.content.Context;
import android.content.SharedPreferences;
import android.util.Log;

import org.json.JSONArray;
import org.json.JSONObject;

/**
 * Saves, as in SaveStore2048: the game in progress as JSON (version, size, cells, score, moves, wonShown),
 * the best score and the small flags. Never throws: a missing or broken save just means "start a new game".
 */
final class Store {
    private static final String TAG = "Colours";
    private static final int VERSION = 1;
    private final SharedPreferences prefs;

    Store(Context context) { prefs = context.getSharedPreferences("gc26_2048_nastya", Context.MODE_PRIVATE); }

    /** Writes the game in progress. A finished game is not resumable, so it removes the save instead. */
    void saveGame(Model.GameState s) {
        if (s == null) return;
        saveBest(s.best, s.board.size);
        if (s.isOver) { clearGame(); return; }
        try {
            JSONObject o = new JSONObject();
            o.put("version", VERSION);
            o.put("size", s.board.size);
            JSONArray cells = new JSONArray();
            // A whole rune is used up at once; it never waits on a saved board.
            for (int v : s.board.toValues())
                cells.put(v == Model.Rune.FULL || v == Model.Rune.R2_FULL || v == Model.Rune.R3_FULL ? 0 : v);
            o.put("cells", cells);
            o.put("score", s.score);
            o.put("moves", s.moves);
            o.put("wonShown", s.wonShown);
            o.put("undos", s.undos);
            o.put("newBest", s.newBest);
            o.put("runeStep", s.runeStep);
            o.put("runeTimer", s.runeTimer);
            o.put("runeDone", s.runeDone);
            o.put("rune2Done", s.rune2Done);
            o.put("rune3Done", s.rune3Done);
            o.put("runeApplied", s.runeApplied);
            prefs.edit().putString("game", o.toString()).apply();
        } catch (Exception e) {
            Log.w(TAG, "could not save the game: " + e.getMessage());
        }
    }

    /** The saved game, or null when there is none, it is broken or it had ended. Best: its own level's. */
    Model.GameState loadGame(int best) {
        String json = prefs.getString("game", null);
        if (json == null || json.trim().isEmpty()) return null;
        try {
            JSONObject o = new JSONObject(json);
            int version = o.getInt("version"), size = o.getInt("size"), score = o.getInt("score"), moves = o.getInt("moves");
            if (version != VERSION) throw new IllegalArgumentException("version " + version);
            if (size < Model.Board.MIN_SIZE || size > Model.Board.MAX_SIZE) throw new IllegalArgumentException("size " + size);
            JSONArray a = o.getJSONArray("cells");
            if (a.length() != size * size) throw new IllegalArgumentException(a.length() + " cells");
            if (score < 0 || moves < 0) throw new IllegalArgumentException("negative score or moves");
            int[] cells = new int[a.length()];
            for (int i = 0; i < cells.length; i++) {
                cells[i] = a.getInt(i);
                if (cells[i] != 0 && !Model.isPowerOfTwo(cells[i]) && !Model.Rune.isRune(cells[i])) throw new IllegalArgumentException("bad tile " + cells[i]);
            }
            Model.GameState s = new Model.GameState(Model.Board.fromValues(size, cells), score, Math.max(best, loadBest(size)), moves,
                    o.optBoolean("wonShown", false));
            s.undos = o.optInt("undos", 0);
            s.newBest = o.optBoolean("newBest", false);
            s.runeStep = Math.max(0, Math.min(Model.Rune.steps(size), o.optInt("runeStep", 0)));
            s.runeTimer = Math.max(0, o.optInt("runeTimer", 0));
            s.runeDone = o.optBoolean("runeDone", false);
            s.rune2Done = o.optBoolean("rune2Done", false);
            s.rune3Done = o.optBoolean("rune3Done", false);
            s.runeApplied = o.optBoolean("runeApplied", false);
            return s.isOver ? null : s;
        } catch (Exception e) {
            Log.w(TAG, "ignoring the saved game: " + e.getMessage());
            return null;
        }
    }

    void clearGame() { prefs.edit().remove("game").apply(); }

    /** Each level keeps its own best score; 4x4 keeps the old key. */
    private static String bestKey(int size) { return size == Model.Board.DEFAULT_SIZE ? "best" : "best" + size; }

    int loadBest(int size) { return Math.max(0, prefs.getInt(bestKey(size), 0)); }

    void saveBest(int best, int size) {
        if (best > prefs.getInt(bestKey(size), 0)) prefs.edit().putInt(bestKey(size), best).apply();
    }

    /** Board size of the chosen level; new games use it. 4 until the player picks one. */
    int level() {
        int size = prefs.getInt("level", Model.Board.DEFAULT_SIZE);
        for (int l : Model.LEVELS) if (l == size) return size;
        return Model.Board.DEFAULT_SIZE;
    }

    void setLevel(int size) { prefs.edit().putInt("level", size).apply(); }

    /** Levels open one by one: 1 = only 4x4. Passing a level opens the next. */
    int unlockedLevels() { return Math.max(1, Math.min(Model.LEVELS.length, prefs.getInt("unlocked", 1))); }
    void setUnlockedLevels(int n) { prefs.edit().putInt("unlocked", n).apply(); }

    boolean isUnlocked(int size) {
        for (int i = 0; i < Model.LEVELS.length; i++) if (Model.LEVELS[i] == size) return i < unlockedLevels();
        return false;
    }

    /** The level of this size was passed: the next one opens. */
    void unlockAfter(int size) {
        for (int i = 0; i < Model.LEVELS.length; i++)
            if (Model.LEVELS[i] == size && i + 2 > unlockedLevels() && i + 2 <= Model.LEVELS.length) setUnlockedLevels(i + 2);
    }

    boolean tutorialDone() { return prefs.getBoolean("tutorial", false); }
    void setTutorialDone(boolean v) { prefs.edit().putBoolean("tutorial", v).apply(); }

    boolean soundOn() { return prefs.getBoolean("sound", true); }
    void setSoundOn(boolean v) { prefs.edit().putBoolean("sound", v).apply(); }

    String themeName() { return prefs.getString("theme", ""); }
    void setThemeName(String v) { prefs.edit().putString("theme", v == null ? "" : v).apply(); }

    String runeThemeName() { return prefs.getString("theme_runes", ""); }
    void setRuneThemeName(String v) { prefs.edit().putString("theme_runes", v == null ? "" : v).apply(); }

    /** Gems: earned by winning and by a new best score, spent on themes and undos. */
    int gems() { return Math.max(0, prefs.getInt("gems", 0)); }
    void setGems(int v) { prefs.edit().putInt("gems", Math.max(0, v)).apply(); }

    boolean ownsTheme(String name) { return prefs.getBoolean("owned_" + name, false); }
    void setOwnsTheme(String name) { prefs.edit().putBoolean("owned_" + name, true).apply(); }

    void deleteAll() { prefs.edit().clear().apply(); }
}
