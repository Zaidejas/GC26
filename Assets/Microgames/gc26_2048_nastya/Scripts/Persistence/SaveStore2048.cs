using System;
using System.IO;
using GC26.Core;
using UnityEngine;

namespace GC26._2048Nastya
{
    /// <summary>Contents of game.json (TDD 8.2). Tile Ids are not saved; they are re-created on load.</summary>
    [Serializable]
    public sealed class SaveData2048
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int size;
        public int[] cells;   // row by row from the top-left, 0 = empty
        public int score;
        public int moves;
        public bool wonShown;
        public bool newBest;
        public int undos;     // undos used in this game: the first is free, later ones cost a gem
        public int runeParts; // runes (Rune2048): steps of the schedule done (on 4x4 one part each), moves since the last step
        public int runeTimer;
        public bool runeDone;    // the rune of completion is whole
        public bool rune2Done;   // rune II (6x6, 8x8) is whole
        public bool rune3Done;   // rune III (8x8) is whole
        public bool runeApplied; // the rune of completion plays the game
    }

    /// <summary>
    /// Saves (TDD 8): the game in progress in game.json inside <see cref="MicrogameSave.Folder"/>,
    /// the best score and the small flags in PlayerPrefs with the game prefix.
    /// Never throws: a missing or broken save just means "start a new game" (with a warning in the log).
    /// </summary>
    public sealed class SaveStore2048
    {
        public const string FileName = "game.json";

        readonly string _folder;
        readonly string _bestKey, _tutorialKey, _soundKey, _themeKey, _levelKey, _gemsKey, _ownedKey, _unlockedKey;

        /// <param name="folder">Where game.json lives.</param>
        /// <param name="keyPrefix">PlayerPrefs prefix, for example "gc26_2048_nastya_" (tests use their own).</param>
        public SaveStore2048(string folder, string keyPrefix)
        {
            _folder = folder;
            _bestKey = keyPrefix + "best";
            _tutorialKey = keyPrefix + "tutorial";
            _soundKey = keyPrefix + "sound";
            _themeKey = keyPrefix + "theme";
            _levelKey = keyPrefix + "level";
            _gemsKey = keyPrefix + "gems";
            _ownedKey = keyPrefix + "owned_";
            _unlockedKey = keyPrefix + "unlocked";
        }

        /// <summary>The real save location of this game.</summary>
        public static SaveStore2048 ForGame() =>
            new SaveStore2048(MicrogameSave.Folder(Game2048Nastya.Id), MicrogameSave.Key(Game2048Nastya.Id, ""));

        public string GamePath => Path.Combine(_folder, FileName);
        string TempPath => GamePath + ".tmp";

        // ---------- game in progress ----------

        /// <summary>Writes the game in progress. A finished game is not resumable, so it removes the save instead.</summary>
        public void SaveGame(GameState2048 state)
        {
            if (state == null) return;
            SaveBest(state.Best, state.Board.Size);
            if (state.IsOver)
            {
                ClearGame();
                return;
            }

            var data = new SaveData2048
            {
                size = state.Board.Size,
                // the whole runes leave the board anyway
                cells = Array.ConvertAll(state.Board.ToValues(), v => v == Rune2048.Full || v == Rune2048.Rune2Full || v == Rune2048.Rune3Full ? 0 : v),
                score = state.Score,
                moves = state.Moves,
                wonShown = state.WonShown,
                undos = state.Undos,
                newBest = state.NewBest,
                runeParts = state.RuneStep,
                runeTimer = state.RuneTimer,
                runeDone = state.RuneDone,
                rune2Done = state.Rune2Done,
                rune3Done = state.Rune3Done,
                runeApplied = state.RuneApplied,
            };
            try
            {
                Directory.CreateDirectory(_folder);
                // Safe write: a crash in the middle leaves the old game.json untouched.
                File.WriteAllText(TempPath, JsonUtility.ToJson(data));
                if (File.Exists(GamePath)) File.Replace(TempPath, GamePath, null);
                else File.Move(TempPath, GamePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[{Game2048Nastya.Id}] could not save the game: {e.Message}");
            }
        }

        /// <summary>
        /// The saved game, or null when there is none or it is broken (then a new game should start).
        /// Its best score is the larger of <paramref name="best"/> and the stored best for its board size.
        /// </summary>
        public GameState2048 LoadGame(int best)
        {
            string json;
            try
            {
                if (!File.Exists(GamePath)) return null;
                json = File.ReadAllText(GamePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[{Game2048Nastya.Id}] could not read the save: {e.Message}");
                return null;
            }

            if (!TryParse(json, out var data, out string problem))
            {
                Debug.LogWarning($"[{Game2048Nastya.Id}] ignoring the saved game: {problem}");
                return null;
            }

            var state = new GameState2048(Board2048.FromValues(data.size, data.cells),
                data.score, Math.Max(best, LoadBest(data.size)), data.moves, data.wonShown)
            {
                Undos = data.undos, NewBest = data.newBest,
                RuneStep = data.runeParts, RuneTimer = data.runeTimer, RuneDone = data.runeDone, Rune2Done = data.rune2Done, Rune3Done = data.rune3Done,
                // saves from before runeApplied: on level 1 a whole rune always worked at once
                RuneApplied = data.runeApplied || (data.runeDone && Rune2048.Count(data.size) == 1),
            };
            return state.IsOver ? null : state; // a finished game is never resumed
        }

        public void ClearGame()
        {
            try
            {
                if (File.Exists(GamePath)) File.Delete(GamePath);
                if (File.Exists(TempPath)) File.Delete(TempPath);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[{Game2048Nastya.Id}] could not delete the save: {e.Message}");
            }
        }

        public bool HasGame => File.Exists(GamePath);

        /// <summary>Validation on load (TDD 8.2): version, size, cell count, powers of two, no negative numbers.</summary>
        public static bool TryParse(string json, out SaveData2048 data, out string problem)
        {
            data = null;
            problem = null;
            if (string.IsNullOrWhiteSpace(json)) { problem = "empty file"; return false; }
            try
            {
                data = JsonUtility.FromJson<SaveData2048>(json);
            }
            catch (Exception e)
            {
                problem = "not valid JSON: " + e.Message;
                return false;
            }

            if (data == null) problem = "not valid JSON";
            else if (data.version != SaveData2048.CurrentVersion) problem = $"version {data.version}";
            else if (data.size < Board2048.MinSize || data.size > Board2048.MaxSize) problem = $"size {data.size}";
            else if (data.cells == null || data.cells.Length != data.size * data.size)
                problem = $"{data.cells?.Length ?? 0} cells for size {data.size}";
            else if (data.score < 0 || data.moves < 0) problem = "negative score or moves";
            else if (data.runeParts < 0 || data.runeParts > 6 || data.runeTimer < 0) problem = "bad rune state";
            else
            {
                foreach (int v in data.cells)
                {
                    if (v != 0 && !Board2048.IsPowerOfTwo(v) && !Rune2048.IsRune(v)) { problem = $"bad tile value {v}"; break; }
                }
            }

            if (problem == null) return true;
            data = null;
            return false;
        }

        // ---------- small values in PlayerPrefs ----------

        /// <summary>Each level keeps its own best score; 4×4 keeps the old key, so earlier saves still count.</summary>
        string BestKey(int size) => size == Board2048.DefaultSize ? _bestKey : _bestKey + size;

        public int LoadBest(int size = Board2048.DefaultSize) => Math.Max(0, PlayerPrefs.GetInt(BestKey(size), 0));

        /// <summary>Keeps the larger of the stored and the given best score.</summary>
        public void SaveBest(int best, int size = Board2048.DefaultSize)
        {
            if (best > PlayerPrefs.GetInt(BestKey(size), 0)) PlayerPrefs.SetInt(BestKey(size), best);
        }

        /// <summary>Board size of the chosen level (Levels screen); new games use it. 4 until the player picks one.</summary>
        public int Level
        {
            get
            {
                int size = PlayerPrefs.GetInt(_levelKey, Board2048.DefaultSize);
                return Array.IndexOf(Levels2048.Sizes, size) >= 0 ? size : Board2048.DefaultSize;
            }
            set => PlayerPrefs.SetInt(_levelKey, value);
        }

        /// <summary>How many levels are open, from the first (<see cref="Levels2048.Sizes"/>): passing one opens the next.</summary>
        public int UnlockedLevels
        {
            get => Math.Max(1, Math.Min(Levels2048.Sizes.Length, PlayerPrefs.GetInt(_unlockedKey, 1)));
            set { PlayerPrefs.SetInt(_unlockedKey, value); PlayerPrefs.Save(); }
        }

        public bool IsUnlocked(int size)
        {
            int i = Array.IndexOf(Levels2048.Sizes, size);
            return i >= 0 && i < UnlockedLevels;
        }

        /// <summary>The level of this board size was passed: the next one opens. True if that opened a new level.</summary>
        public bool UnlockAfter(int size)
        {
            int next = Array.IndexOf(Levels2048.Sizes, size) + 2;
            if (next <= UnlockedLevels || next > Levels2048.Sizes.Length) return false;
            UnlockedLevels = next;
            return true;
        }

        /// <summary>The first-launch tutorial was finished or skipped; later launches open the start menu.</summary>
        public bool TutorialDone
        {
            get => PlayerPrefs.GetInt(_tutorialKey, 0) != 0;
            set { PlayerPrefs.SetInt(_tutorialKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Sound setting for the pause menu (M5). On by default.</summary>
        public bool SoundOn
        {
            get => PlayerPrefs.GetInt(_soundKey, 1) != 0;
            set { PlayerPrefs.SetInt(_soundKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>The theme chosen in the Themes screen, by its name; empty until the player picks one.</summary>
        public string ThemeName
        {
            get => PlayerPrefs.GetString(_themeKey, "");
            set { PlayerPrefs.SetString(_themeKey, value ?? ""); PlayerPrefs.Save(); }
        }

        /// <summary>The rune theme chosen in the Themes screen, by its name; empty until the player picks one.</summary>
        public string RuneThemeName
        {
            get => PlayerPrefs.GetString(_themeKey + "_runes", "");
            set { PlayerPrefs.SetString(_themeKey + "_runes", value ?? ""); PlayerPrefs.Save(); }
        }

        /// <summary>Gems: earned by winning and by a new best score, spent on themes and undos.</summary>
        public int Gems
        {
            get => Math.Max(0, PlayerPrefs.GetInt(_gemsKey, 0));
            set { PlayerPrefs.SetInt(_gemsKey, Math.Max(0, value)); PlayerPrefs.Save(); }
        }

        /// <summary>A paid theme was bought (by its name).</summary>
        public bool OwnsTheme(string name) => PlayerPrefs.GetInt(_ownedKey + name, 0) != 0;

        public void SetOwnsTheme(string name)
        {
            PlayerPrefs.SetInt(_ownedKey + name, 1);
            PlayerPrefs.Save();
        }

        /// <summary>Writes PlayerPrefs to disk now (on exit and when the app goes to the background).</summary>
        public void Flush() => PlayerPrefs.Save();

        /// <summary>Removes everything this store wrote (tests and a future "reset" button).</summary>
        public void DeleteAll()
        {
            ClearGame();
            foreach (int size in Levels2048.Sizes) PlayerPrefs.DeleteKey(BestKey(size));
            PlayerPrefs.DeleteKey(_levelKey);
            PlayerPrefs.DeleteKey(_unlockedKey);
            PlayerPrefs.DeleteKey(_tutorialKey);
            PlayerPrefs.DeleteKey(_soundKey);
            PlayerPrefs.DeleteKey(_themeKey);
            PlayerPrefs.DeleteKey(_themeKey + "_runes");
            PlayerPrefs.DeleteKey(_gemsKey);
            foreach (string name in Gems2048.PaidThemes) PlayerPrefs.DeleteKey(_ownedKey + name);
        }
    }
}
