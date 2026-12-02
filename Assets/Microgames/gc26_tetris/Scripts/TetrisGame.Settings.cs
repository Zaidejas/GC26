using GC26.Tetris.Logic;
using GC26.Tetris.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GC26.Tetris
{
    /// <summary>
    /// Settings (sound, language, debug), the debug menu and on-screen debug data, the "are you sure?" question
    /// before leaving, and the version number shown in the menus.
    /// </summary>
    public sealed partial class TetrisGame
    {
        public const string GameVersion = "1.0.0";
        const string DebugName = "DebugMode";
        static float ScreenButtonWidth { get { return HudLayout.Portrait ? 15f : 14f; } }
        const float ScreenButtonHeight = 1.6f;
        const float ScreenStepY = 2.05f;

        enum SettingsItem { Sound, Language, Debug, Back }
        enum DebugItem { Overlay, Coins, StartLevel, Back }

        static readonly SettingsItem[] SettingsItems = { SettingsItem.Sound, SettingsItem.Language, SettingsItem.Debug, SettingsItem.Back };
        static readonly DebugItem[] DebugItems = { DebugItem.Overlay, DebugItem.Coins, DebugItem.StartLevel, DebugItem.Back };

        bool inSettings;
        bool inDebugMenu;
        int settingsIndex;
        int debugIndex;
        readonly float[] settingsGlow = new float[4];
        readonly float[] debugGlow = new float[4];

        bool debugOverlay;
        bool debugStartLevel5;
        float smoothedFrame = 1f / 60f;

        bool confirmingExit;
        int confirmIndex = 1;
        readonly float[] confirmGlow = new float[2];

        static float ScreenTopY { get { return HudLayout.Portrait ? 6.5f : 4.2f; } }

        void LoadDebugSetting()
        {
            debugOverlay = PlayerPrefs.GetInt(MicrogameSaveKey(DebugName), 0) == 1;
        }

        static string MicrogameSaveKey(string name)
        {
            return RecordsPrefix + name;
        }

        // --- settings -------------------------------------------------------------------------

        void OpenSettings()
        {
            Debug.Log("[BlockDrop] Settings opened");
            inSettings = true;
            settingsIndex = 0;
            gameAudio.Play("hold");
        }

        void UpdateSettings()
        {
            menuClock += Time.deltaTime;
            Glow(settingsGlow, settingsIndex);
            if (Pressed(Key.Escape) || Pressed(Key.Backspace))
            {
                inSettings = false;
                gameAudio.Play("hold", 0.6f);
                return;
            }
            if (!HandleButtons(ref settingsIndex, SettingsItems.Length, ScreenTopY, ScreenStepY, ScreenButtonWidth, ScreenButtonHeight))
                return;
            switch (SettingsItems[settingsIndex])
            {
                case SettingsItem.Sound:
                    gameAudio.ToggleMute();
                    gameAudio.Play("hold");
                    break;
                case SettingsItem.Language:
                    SetLanguage(!english);
                    break;
                case SettingsItem.Debug:
                    inDebugMenu = true;
                    debugIndex = 0;
                    gameAudio.Play("hold");
                    break;
                default:
                    inSettings = false;
                    gameAudio.Play("hold", 0.6f);
                    break;
            }
        }

        string SettingsText(SettingsItem item)
        {
            switch (item)
            {
                case SettingsItem.Sound: return T("Звук: ", "Sound: ") + OnOff(!gameAudio.Muted);
                case SettingsItem.Language: return T("Язык: Русский", "Language: English");
                case SettingsItem.Debug: return T("Меню отладки", "Debug menu");
                default: return T("Назад", "Back");
            }
        }

        void DrawSettings(float unit)
        {
            DrawScreenBackdrop(T("НАСТРОЙКИ", "SETTINGS"), unit);
            for (int i = 0; i < SettingsItems.Length; i++)
                DrawButton(SettingsText(SettingsItems[i]), null, ScreenTopY - i * ScreenStepY, ScreenButtonWidth, ScreenButtonHeight, settingsGlow[i], TitleColors[i], unit);
            Label(T("↑ ↓ выбрать    Enter изменить    Esc назад", "↑ ↓ select    Enter change    Esc back"), 0f, HudLayout.MenuHintY, unit, 0.4f, TextAnchor.MiddleCenter, Muted);
            DrawVersion(unit);
        }

        // --- debug menu -------------------------------------------------------------------------

        void UpdateDebugMenu()
        {
            menuClock += Time.deltaTime;
            Glow(debugGlow, debugIndex);
            if (Pressed(Key.Escape) || Pressed(Key.Backspace))
            {
                inDebugMenu = false;
                gameAudio.Play("hold", 0.6f);
                return;
            }
            if (!HandleButtons(ref debugIndex, DebugItems.Length, ScreenTopY, ScreenStepY, ScreenButtonWidth, ScreenButtonHeight))
                return;
            switch (DebugItems[debugIndex])
            {
                case DebugItem.Overlay:
                    debugOverlay = !debugOverlay;
                    PlayerPrefs.SetInt(MicrogameSaveKey(DebugName), debugOverlay ? 1 : 0);
                    PlayerPrefs.Save();
                    Debug.Log("[BlockDrop] Debug overlay " + debugOverlay);
                    gameAudio.Play("hold");
                    break;
                case DebugItem.Coins:
                    coinsTotal += 100;
                    SaveShop();
                    Debug.Log("[BlockDrop] Debug: +100 coins, total " + coinsTotal);
                    gameAudio.Play("coin");
                    break;
                case DebugItem.StartLevel:
                    debugStartLevel5 = !debugStartLevel5;
                    gameAudio.Play("hold");
                    break;
                default:
                    inDebugMenu = false;
                    gameAudio.Play("hold", 0.6f);
                    break;
            }
        }

        string DebugText(DebugItem item)
        {
            switch (item)
            {
                case DebugItem.Overlay: return T("Данные на экране: ", "On-screen data: ") + OnOff(debugOverlay);
                case DebugItem.Coins: return T("+100 монет (сейчас ", "+100 coins (now ") + coinsTotal.ToString("N0") + ")";
                case DebugItem.StartLevel: return T("Начинать с 5 уровня: ", "Start on level 5: ") + OnOff(debugStartLevel5);
                default: return T("Назад", "Back");
            }
        }

        void DrawDebugMenu(float unit)
        {
            DrawScreenBackdrop(T("ОТЛАДКА", "DEBUG"), unit);
            for (int i = 0; i < DebugItems.Length; i++)
                DrawButton(DebugText(DebugItems[i]), null, ScreenTopY - i * ScreenStepY, ScreenButtonWidth, ScreenButtonHeight, debugGlow[i], TitleColors[i + 3], unit);
            string keys = HudLayout.Portrait
                ? T("в игре с данными на экране:\nF1 уровень  F2 бомба  F3 молния  F4 +100", "in a game with on-screen data:\nF1 level  F2 bomb  F3 lightning  F4 +100")
                : T("в игре с данными на экране:   F1 следующий уровень   F2 бомба   F3 молния   F4 +100 монет",
                    "in a game with on-screen data:   F1 next level   F2 bomb   F3 lightning   F4 +100 coins");
            Label(keys, 0f, ScreenTopY - DebugItems.Length * ScreenStepY + 0.4f, unit, 0.36f, TextAnchor.MiddleCenter, Muted);
            DrawVersion(unit);
        }

        /// <summary>After a game starts: the debug menu's "start on level 5".</summary>
        void ApplyDebugStart()
        {
            if (debugStartLevel5 && !inMenu)
                game.SkipLevels(4);
        }

        /// <summary>Keys that only work while the on-screen debug data is shown.</summary>
        void HandleDebugKeys()
        {
            if (!debugOverlay || game.State != GameState.Playing)
                return;
            if (Pressed(Key.F1))
                game.SkipLevels(1);
            if (Pressed(Key.F2))
                game.ForceCurrentSpecial(SpecialKind.Bomb);
            if (Pressed(Key.F3))
                game.ForceCurrentSpecial(SpecialKind.Lightning);
            if (Pressed(Key.F4))
            {
                coinsTotal += 100;
                SaveShop();
            }
        }

        void DrawDebugOverlay(float unit)
        {
            if (!debugOverlay)
                return;
            smoothedFrame = Mathf.Lerp(smoothedFrame, Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.05f);
            string text = "DEBUG  " + Mathf.RoundToInt(1f / smoothedFrame) + " fps   " + game.Mode +
                          "   lvl " + game.Level + "   fall " + game.GravityInterval.ToString("0.000") + " s   " +
                          Board.Width + "x" + Board.VisibleHeight + "   v" + GameVersion;
            var style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(10, Screen.height / 70), fontStyle = FontStyle.Bold };
            style.normal.textColor = new Color(0.55f, 1f, 0.55f);
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            Rect box = new Rect(ViewLeft + 4f, Screen.height - style.fontSize * 2.2f, ViewWidth - 8f, style.fontSize * 1.8f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(box.x + 6f, box.y, box.width - 12f, box.height), text, style);
        }

        // --- leaving ------------------------------------------------------------------------------

        void AskToExit()
        {
            Debug.Log("[BlockDrop] Exit asked");
            confirmingExit = true;
            confirmIndex = 1;
            gameAudio.Play("hold", 0.6f);
        }

        static float ConfirmTopY { get { return -0.2f; } }

        void UpdateExitQuestion()
        {
            Glow(confirmGlow, confirmIndex);
            if (Pressed(Key.Escape) || Pressed(Key.Backspace))
            {
                confirmingExit = false;
                return;
            }
            if (!HandleButtons(ref confirmIndex, 2, ConfirmTopY, 2f, 10f, 1.5f))
                return;
            confirmingExit = false;
            if (confirmIndex != 0)
            {
                gameAudio.Play("hold", 0.6f);
                return;
            }
            Debug.Log("[BlockDrop] Exit confirmed");
            SaveAchievements();
            SaveStats();
            if (exitToShell != null)
                ExitToMenu(sessionBest);
            else
                Application.Quit();
        }

        void DrawExitQuestion(float unit)
        {
            FillWorld(0f, 0f, 200f, 200f, new Color(0.03f, 0.02f, 0.06f, 0.8f));
            Color accent = view.AccentColor;
            RoundedWorld(0f, 0.2f, 13.4f, 8.4f, new Color(0.09f, 0.075f, 0.14f, 1f), 0.6f, 0f, unit);
            RoundedWorld(0f, 0.2f, 13.4f, 8.4f, new Color(accent.r, accent.g, accent.b, 0.4f), 0.6f, 0.05f, unit);
            string question = exitToShell != null ? T("Вернуться в меню GC26?", "Back to GC26?") : T("Выйти из игры?", "Quit the game?");
            Label(T("Вы уверены?", "Are you sure?"), 0f, 3.2f, unit, 0.85f, TextAnchor.MiddleCenter, accent);
            Label(question, 0f, 2.05f, unit, 0.5f, TextAnchor.MiddleCenter, Bright);
            DrawButton(T("Да, выйти", "Yes, quit"), null, ConfirmTopY, 10f, 1.5f, confirmGlow[0], 5, unit);
            DrawButton(T("Нет, остаться", "No, stay"), null, ConfirmTopY - 2f, 10f, 1.5f, confirmGlow[1], 3, unit);
        }

        // --- shared bits ----------------------------------------------------------------------------

        void Glow(float[] glow, int index)
        {
            for (int i = 0; i < glow.Length; i++)
                glow[i] = Mathf.MoveTowards(glow[i], i == index ? 1f : 0f, Time.deltaTime * 7f);
        }

        void DrawScreenBackdrop(string title, float unit)
        {
            FillWorld(0f, 0f, 200f, 200f, new Color(0.07f, 0.055f, 0.1f, 1f));
            DrawMenuBackground();
            Label(title, 0f, HudLayout.AchievementsTitleY, unit, 1.15f, TextAnchor.MiddleCenter, view.AccentColor);
        }

        void DrawVersion(float unit)
        {
            Vector2 at = HudLayout.VersionLabel;
            Label(T("версия ", "version ") + GameVersion, at.x, at.y, unit, 0.32f, TextAnchor.MiddleCenter, new Color(Muted.r, Muted.g, Muted.b, 0.8f));
        }
    }
}
