using System;
using System.IO;
using GC26.Core;
using UnityEngine;

namespace GC26._2048
{
    [Serializable]
    public class CheeseSaveData
    {
        public int[] cells;
        public int score;
        public int moves;
        /// <summary>Cheese on the field when saved (for reading the file; the game counts it from the cells).</summary>
        public int cheeses;
        public bool cheeseShown;
        public int bestLevel;
        /// <summary>Move limit the game started with; 0 in saves made before it was stored.</summary>
        public int limit;
        /// <summary>Mouse: 0 none yet, 1 coming, 2 on the field (<see cref="MouseState"/>); 0 in older saves.</summary>
        /// <summary>Cell of the stone + 1 (0 = no stone, as in saves made before stones).</summary>
        public int stone;
        public int mouse;
        public int mouseCountdown;
        public int mouseRow;
        public int mouseCol;
        /// <summary>The cat was called this level, and the moves it still keeps the mouse away (0 in older saves).</summary>
        public bool catUsed;
        public int catMoves;
        /// <summary>Level on the map; 0 in saves made before there were levels (played as level 1).</summary>
        public int level;

        /// <summary>The only limit there was before saves kept it.</summary>
        public const int LegacyMoveLimit = 150;

        public int MoveLimit => limit > 0 ? limit : LegacyMoveLimit;

        public int Level => CheeseLevels.Clamp(level);
    }

    /// <summary>
    /// Record, best item, levels complete, each level's best result and sound in PlayerPrefs (keys gc26_2048_*), the current game as JSON
    /// in MicrogameSave.Folder(gc26_2048) — as RULES.md asks.
    /// </summary>
    public class CheeseStorage
    {
        readonly string gameId;

        public CheeseStorage(string gameId)
        {
            this.gameId = gameId;
        }

        string GamePath => Path.Combine(MicrogameSave.Folder(gameId), "game.json");

        public int Best
        {
            get => PlayerPrefs.GetInt(MicrogameSave.Key(gameId, "best"), 0);
            set { PlayerPrefs.SetInt(MicrogameSave.Key(gameId, "best"), value); PlayerPrefs.Save(); }
        }

        public int BestLevel
        {
            get => PlayerPrefs.GetInt(MicrogameSave.Key(gameId, "best_level"), 0);
            set { PlayerPrefs.SetInt(MicrogameSave.Key(gameId, "best_level"), value); PlayerPrefs.Save(); }
        }

        /// <summary>Levels complete in a row from level 1; the next one is open on the map.</summary>
        public int LevelsDone
        {
            get => CheeseLevels.ClampDone(PlayerPrefs.GetInt(MicrogameSave.Key(gameId, "levels_done"), 0));
            set { PlayerPrefs.SetInt(MicrogameSave.Key(gameId, "levels_done"), CheeseLevels.ClampDone(value)); PlayerPrefs.Save(); }
        }

        /// <summary>Best score a level was completed with (0 = not complete yet); a replay can beat it.</summary>
        public int LevelBest(int level) => PlayerPrefs.GetInt(MicrogameSave.Key(gameId, $"level_best_{level}"), 0);

        public void SetLevelBest(int level, int score)
        {
            PlayerPrefs.SetInt(MicrogameSave.Key(gameId, $"level_best_{level}"), score);
            PlayerPrefs.Save();
        }

        /// <summary>The hint about the stone was shown: it pops up only the first time the player meets a stone.</summary>
        public bool StoneHintShown
        {
            get => PlayerPrefs.GetInt(MicrogameSave.Key(gameId, "stone_hint"), 0) == 1;
            set { PlayerPrefs.SetInt(MicrogameSave.Key(gameId, "stone_hint"), value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>The three hints about the mouse and the cat were closed with "Got it": they show only once.</summary>
        public bool MouseIntroShown
        {
            get => PlayerPrefs.GetInt(MicrogameSave.Key(gameId, "mouse_intro"), 0) == 1;
            set { PlayerPrefs.SetInt(MicrogameSave.Key(gameId, "mouse_intro"), value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>
        /// Cheat "Reset all progress": as if the player has just installed the game — only level 1 is open, no level
        /// results, no record or best item, no saved game, and the stone and mouse hints show again.
        /// Sound and language stay as they are.
        /// </summary>
        public void ResetAllProgress()
        {
            for (int level = 1; level <= CheeseLevels.Count; level++)
                PlayerPrefs.DeleteKey(MicrogameSave.Key(gameId, $"level_best_{level}"));
            PlayerPrefs.DeleteKey(MicrogameSave.Key(gameId, "levels_done"));
            PlayerPrefs.DeleteKey(MicrogameSave.Key(gameId, "best"));
            PlayerPrefs.DeleteKey(MicrogameSave.Key(gameId, "best_level"));
            PlayerPrefs.DeleteKey(MicrogameSave.Key(gameId, "stone_hint"));
            PlayerPrefs.DeleteKey(MicrogameSave.Key(gameId, "mouse_intro"));
            PlayerPrefs.Save();
            DeleteGame();
        }

        /// <summary>
        /// Cheat "Reset the last level": the last open level (the one after the complete ones; level 5 when all are
        /// complete) becomes just opened — not complete, no best result, no saved game of it, and its hints show again
        /// at its start. Lower levels keep their progress. Returns the reset level.
        /// </summary>
        public int ResetLastLevel()
        {
            int level = LastOpenLevel;
            if (LevelsDone >= level) LevelsDone = level - 1;
            MakeJustOpened(level);
            return level;
        }

        /// <summary>
        /// Cheat "Close the last level": the last open level is locked again and the one before it becomes the last
        /// open level, just opened (as <see cref="ResetLastLevel"/>). Returns the closed level, or 0 when only level 1
        /// is open (it cannot be closed).
        /// </summary>
        public int CloseLastLevel()
        {
            int level = LastOpenLevel;
            if (level <= 1) return 0;
            LevelsDone = level - 2;
            MakeJustOpened(level); // locked now; when it opens again, it is new again
            MakeJustOpened(level - 1);
            return level;
        }

        /// <summary>
        /// Cheat "Open a new level": the last open level counts as complete (no best result is made up), so the next
        /// one opens, just opened. Returns the opened level, or 0 when every level is already open.
        /// </summary>
        public int OpenNextLevel()
        {
            int done = LevelsDone;
            int level = done + 2;
            if (level > CheeseLevels.Count) return 0;
            LevelsDone = done + 1;
            MakeJustOpened(level);
            return level;
        }

        /// <summary>The level after the complete ones; level <see cref="CheeseLevels.Count"/> when all are complete.</summary>
        public int LastOpenLevel => Math.Min(LevelsDone + 1, CheeseLevels.Count);

        /// <summary>A level as just opened: no best result, no saved game of it, its hints show at its start.</summary>
        void MakeJustOpened(int level)
        {
            PlayerPrefs.DeleteKey(MicrogameSave.Key(gameId, $"level_best_{level}"));
            if (CheeseLevels.HasStone(level)) PlayerPrefs.DeleteKey(MicrogameSave.Key(gameId, "stone_hint"));
            if (CheeseLevels.HasMouse(level)) PlayerPrefs.DeleteKey(MicrogameSave.Key(gameId, "mouse_intro"));
            PlayerPrefs.Save();
            var saved = LoadGame();
            if (saved != null && saved.Level == level) DeleteGame();
        }

        public bool Sound
        {
            get => PlayerPrefs.GetInt(MicrogameSave.Key(gameId, "sound"), 1) == 1;
            set { PlayerPrefs.SetInt(MicrogameSave.Key(gameId, "sound"), value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>English unless the player picked Russian in Settings.</summary>
        public CheeseLanguage Language
        {
            get => PlayerPrefs.GetInt(MicrogameSave.Key(gameId, "language"), (int)CheeseLanguage.English) == (int)CheeseLanguage.Russian
                ? CheeseLanguage.Russian
                : CheeseLanguage.English;
            set { PlayerPrefs.SetInt(MicrogameSave.Key(gameId, "language"), (int)value); PlayerPrefs.Save(); }
        }

        public CheeseSaveData LoadGame()
        {
            try
            {
                if (!File.Exists(GamePath)) return null;
                var data = JsonUtility.FromJson<CheeseSaveData>(File.ReadAllText(GamePath));
                bool valid = data != null && data.cells != null &&
                             data.cells.Length == CheeseRules.Size * CheeseRules.Size && data.moves > 0;
                return valid ? data : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[{gameId}] could not read the saved game: {e.Message}");
                return null;
            }
        }

        public bool HasGame => LoadGame() != null;

        public void SaveGame(CheeseSession s)
        {
            if (s.IsOver)
            {
                DeleteGame();
                return;
            }
            var data = new CheeseSaveData
            {
                cells = s.Board.ToArray(),
                score = s.Score,
                moves = s.MovesLeft,
                cheeses = s.Cheeses,
                cheeseShown = s.CheeseShown,
                bestLevel = s.BestLevel,
                limit = s.MoveLimit,
                stone = s.Board.Stone + 1,
                mouse = (int)s.Mouse.State,
                mouseCountdown = s.Mouse.Countdown,
                mouseRow = s.Mouse.Row,
                mouseCol = s.Mouse.Col,
                level = s.Level,
                catUsed = s.CatUsed,
                catMoves = s.CatMovesLeft
            };
            try
            {
                File.WriteAllText(GamePath, JsonUtility.ToJson(data));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[{gameId}] could not save the game: {e.Message}");
            }
        }

        public void DeleteGame()
        {
            try
            {
                if (File.Exists(GamePath)) File.Delete(GamePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[{gameId}] could not delete the saved game: {e.Message}");
            }
        }
    }
}
