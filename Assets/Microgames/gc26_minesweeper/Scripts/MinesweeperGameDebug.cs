using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GC26.Minesweeper
{
    // Debug mode (GDD 6.8). Only in the Unity Editor and development builds (Debug.isDebugBuild);
    // a normal build has no debug pop-up, no F1, no version taps and no extra log lines.
    // Open: F1 on a computer, or 5 quick taps on the version number at the bottom of the screen.
    public partial class MinesweeperGame
    {
        static bool DebugAllowed => Debug.isDebugBuild;

        const int VersionTapsToOpen = 5;
        const float VersionTapWindow = 2f;      // seconds for all the taps

        GameObject debugOverlay;
        Text debugInfo, debugShowMinesLabel;
        InputField debugSeedField;
        readonly List<Button> debugGameButtons = new List<Button>();   // only work during a game
        string debugStatus = "";
        int versionTaps;
        float versionFirstTap;
        int? nextSeed;                           // "Play board": the number the next board uses

        /// <summary>Debug: hidden cells with a red flag show it faintly (MinesweeperCellView.Show).</summary>
        public bool DebugShowMines { get; private set; }

        // Debug: Intermediate / Expert use the older guessing rule (4% of whole boards need a guess, any
        // number of guesses) instead of "at least one guess, at most 4% of the moves". Beginner stays logic only.
        // Not saved: every start uses the normal rule. Applies to the next board.
        bool DebugOldGuessRule { get; set; }
        Text debugGuessRuleLabel;

        void DebugToggleGuessRule()
        {
            DebugOldGuessRule = !DebugOldGuessRule;
            debugStatus = "Guessing rule changed: starts with the next board";
            DebugLog($"guessing rule: {(DebugOldGuessRule ? "old (4% of boards)" : "per move (1 guess or more, at most 4% of moves)")}");
        }

        // The number for a new board: the one asked for with "Play board", else a random 6-digit one.
        int TakeNextSeed()
        {
            int seed = nextSeed ?? random.Next(100000, 1000000);
            nextSeed = null;
            return seed;
        }

        void DebugLog(string message)
        {
            if (DebugAllowed) Debug.Log($"[{Id}] {message}");
        }

        // Every frame (from Update): F1 opens / closes, and the open pop-up's info stays current.
        void UpdateDebug()
        {
            if (debugOverlay == null) return;
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            {
                if (debugOverlay.activeSelf) HideDebug(); else ShowDebug();
            }
            if (debugOverlay.activeSelf) RefreshDebug();
        }

        void OnVersionTapped()
        {
            if (Time.unscaledTime - versionFirstTap > VersionTapWindow) { versionTaps = 0; versionFirstTap = Time.unscaledTime; }
            if (++versionTaps < VersionTapsToOpen) return;
            versionTaps = 0;
            ShowDebug();
        }

        void ShowDebug()
        {
            if (debugOverlay == null || OverlayOpen) return;
            CancelPress();
            HideHint();
            debugStatus = "";
            debugSeedField.text = InGame && board != null ? boardSeed.ToString() : "";
            debugOverlay.SetActive(true);
            RefreshDebug();
        }

        void HideDebug()
        {
            if (debugOverlay != null) debugOverlay.SetActive(false);
        }

        void RefreshDebug()
        {
            bool game = InGame && board != null;
            foreach (var b in debugGameButtons) b.interactable = game;
            debugShowMinesLabel.text = $"Show red flags: {(DebugShowMines ? "On" : "Off")}";
            debugGuessRuleLabel.text = $"Guessing: {(DebugOldGuessRule ? "4% of boards (old)" : "≤4% of moves")}";

            string input = Pointer.current is Touchscreen ? "touch" : "mouse";
            string info;
            if (!game) info = $"Level screen · input: {input}";
            else
            {
                string tap = firstTap.HasValue ? $"{firstTap.Value.x},{firstTap.Value.y}" : "not yet";
                info = $"Board {boardSeed} · {level.Name} {board.Width}×{board.Height} · first tap {tap}\n" +
                       $"Cells {grid.cellSize.x:F0} units · zoom {zoom:F2}× · input: {input}";
                if (!board.MinesPlaced) info += "\nRed flags are placed on the first tap";
            }
            if (debugStatus.Length > 0) info += "\n" + debugStatus;
            debugInfo.text = info;
        }

        // ---- actions

        void DebugToggleShowMines()
        {
            DebugShowMines = !DebugShowMines;
            DebugLog($"show red flags {(DebugShowMines ? "on" : "off")}");
            if (board != null && !IsOver) RefreshAll(false, null);
            HideDebug();
        }

        // Win / lose need red flags on the board: before the first tap, tap the middle cell first.
        void DebugEnsureMines()
        {
            if (!board.MinesPlaced) OnTap(board.Width / 2, board.Height / 2);
        }

        void DebugWinNow()
        {
            HideDebug();
            if (IsOver) return;
            DebugEnsureMines();
            if (IsOver) return;
            EndTutorial();
            DebugLog("debug: win now");
            var changed = new List<Vector2Int>();
            for (int x = 0; x < board.Width; x++)
                for (int y = 0; y < board.Height; y++)
                {
                    MinesweeperCell c = board.GetCell(x, y);
                    if (c.IsMine || c.IsRevealed) continue;
                    if (c.IsFlagged) board.ToggleFlag(x, y);          // a wrong yellow flag would block it
                    changed.AddRange(board.Reveal(x, y));
                }
            AfterOpen(changed);
        }

        void DebugLoseNow()
        {
            HideDebug();
            if (IsOver) return;
            DebugEnsureMines();
            if (IsOver) return;
            EndTutorial();
            DebugLog("debug: lose now");
            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++)
                {
                    MinesweeperCell c = board.GetCell(x, y);
                    if (!c.IsMine || c.IsRevealed) continue;
                    if (c.IsFlagged) board.ToggleFlag(x, y);
                    AfterOpen(board.Reveal(x, y));
                    return;
                }
        }

        // Opens one safe cell, preferably one next to an opened cell (where the player would look next).
        void DebugNextSafeCell()
        {
            HideDebug();
            if (IsOver) return;
            if (!board.MinesPlaced) { OnTap(board.Width / 2, board.Height / 2); return; }
            Vector2Int? any = null;
            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++)
                {
                    MinesweeperCell c = board.GetCell(x, y);
                    if (c.IsMine || c.IsRevealed || c.IsFlagged) continue;
                    any ??= new Vector2Int(x, y);
                    foreach (var n in board.Neighbours(x, y))
                        if (board.GetCell(n.x, n.y).IsRevealed)
                        {
                            DebugLog($"debug: next safe cell {x},{y}");
                            OnTap(x, y);
                            return;
                        }
                }
            if (any.HasValue) { DebugLog($"debug: next safe cell {any.Value.x},{any.Value.y}"); OnTap(any.Value.x, any.Value.y); }
        }

        // Starts a new board with the typed number. With the same board shape and the same first tap
        // it is exactly the same board (how to replay a board from a bug report).
        void DebugPlayBoard()
        {
            if (!int.TryParse(debugSeedField.text, out int seed)) { debugStatus = "Type a board number first"; return; }
            nextSeed = seed;
            HideDebug();
            NewRound();
        }

        void DebugResetSavedData()
        {
            foreach (var lv in MinesweeperDifficulty.All) PlayerPrefs.DeleteKey(BestKey(lv));
            PlayerPrefs.DeleteKey(ZoomHintKey);
            PlayerPrefs.Save();
            tutorialSeen = false;
            flagTapHintShown = false;
            RefreshLevelLabels();
            debugStatus = "Saved data cleared: best times, tutorial, zoom hint";
            DebugLog("debug: saved data cleared");
        }

        // ---- the pop-up

        void BuildDebug(RectTransform app)
        {
            RectTransform dialog = MakeOverlay(app, "Debug", out debugOverlay, closeOnTap: false);
            AddText(NewRect("Title", dialog), "Debug", 64, TextColor, FontStyle.Bold);

            RectTransform infoRt = NewRect("Info", dialog);
            debugInfo = AddText(infoRt, "", 34, new Color(TextColor.r, TextColor.g, TextColor.b, 0.8f), FontStyle.Normal);
            Layout(infoRt, h: 150);

            Button show = MakeButton(dialog, "ShowRedFlags", "", 46, ButtonColor, TextColor, DebugToggleShowMines, out debugShowMinesLabel);
            Layout(show, h: 110);
            debugGameButtons.Add(show);

            RectTransform row = DebugRow(dialog, "WinLose");
            debugGameButtons.Add(MakeButton(row, "WinNow", "Win now", 46, YellowColor, DarkText, DebugWinNow, out _));
            debugGameButtons.Add(MakeButton(row, "LoseNow", "Lose now", 46, RedColor, Color.white, DebugLoseNow, out _));

            Button next = MakeButton(dialog, "NextSafeCell", "Next safe cell", 46, ButtonColor, TextColor, DebugNextSafeCell, out _);
            Layout(next, h: 110);
            debugGameButtons.Add(next);

            RectTransform seedRow = DebugRow(dialog, "Board");
            debugSeedField = MakeNumberField(seedRow, "BoardNumber", "board number");
            debugGameButtons.Add(MakeButton(seedRow, "PlayBoard", "Play board", 46, ButtonColor, TextColor, DebugPlayBoard, out _));

            Layout(MakeButton(dialog, "GuessRule", "", 46, ButtonColor, TextColor, DebugToggleGuessRule, out debugGuessRuleLabel), h: 110);
            Layout(MakeButton(dialog, "ResetSaved", "Reset saved data", 46, ButtonColor, TextColor, DebugResetSavedData, out _), h: 110);
            AddCloseButton(dialog, HideDebug);
            debugOverlay.SetActive(false);
        }

        RectTransform DebugRow(RectTransform parent, string name)
        {
            RectTransform row = NewRect(name, parent);
            Layout(row, h: 110);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 24;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = h.childForceExpandHeight = true;
            return row;
        }

        InputField MakeNumberField(RectTransform parent, string name, string placeholder)
        {
            RectTransform rt = NewRect(name, parent);
            Image bg = AddImage(rt, Color.white, sprites.Rounded);
            var field = rt.gameObject.AddComponent<InputField>();
            field.targetGraphic = bg;

            RectTransform textRt = NewRect("Text", rt);
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(24, 0);
            textRt.offsetMax = new Vector2(-24, 0);
            Text text = AddText(textRt, "", 44, DarkText, FontStyle.Bold);
            text.supportRichText = false;
            text.alignment = TextAnchor.MiddleLeft;

            RectTransform phRt = NewRect("Placeholder", rt);
            phRt.anchorMin = Vector2.zero;
            phRt.anchorMax = Vector2.one;
            phRt.offsetMin = new Vector2(24, 0);
            phRt.offsetMax = new Vector2(-24, 0);
            Text ph = AddText(phRt, placeholder, 40, new Color(0f, 0f, 0f, 0.4f), FontStyle.Italic);
            ph.alignment = TextAnchor.MiddleLeft;

            field.textComponent = text;
            field.placeholder = ph;
            field.contentType = InputField.ContentType.IntegerNumber;
            field.characterLimit = 9;
            return field;
        }
    }
}
