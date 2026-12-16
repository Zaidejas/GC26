using System.Collections.Generic;
using GC26.Tetris.Logic;
using GC26.Tetris.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GC26.Tetris
{
    /// <summary>Looks of the main menu: tile title, falling pieces, soft buttons and result panels.</summary>
    public sealed partial class TetrisGame
    {
        const int TitleRows = 5;
        const int TitleColumns = 45;
        const int BackgroundPieces = 16;

        // "BLOCK DROP" as tile letters, 4 columns by 5 rows each.
        static readonly string[][] TitleLetters =
        {
            new[] { "### ", "#  #", "### ", "#  #", "### " }, // B
            new[] { "#   ", "#   ", "#   ", "#   ", "####" }, // L
            new[] { " ## ", "#  #", "#  #", "#  #", " ## " }, // O
            new[] { " ###", "#   ", "#   ", "#   ", " ###" }, // C
            new[] { "#  #", "# # ", "##  ", "# # ", "#  #" }, // K
            new[] { "### ", "#  #", "#  #", "#  #", "### " }, // D
            new[] { "### ", "#  #", "### ", "# # ", "#  #" }, // R
            new[] { " ## ", "#  #", "#  #", "#  #", " ## " }, // O
            new[] { "### ", "#  #", "### ", "#   ", "#   " }, // P
        };

        static readonly int[] TitleColors = { 2, 6, 3, 0, 1, 4, 5, 2, 6 };

        sealed class FallingPiece
        {
            public PieceType Type;
            public int Rotation;
            public float X, Y, Speed, Cell, Alpha;
        }

        readonly List<FallingPiece> menuPieces = new List<FallingPiece>();
        readonly float[] menuGlow = new float[AllMenuItems.Length];
        readonly System.Random menuRandom = new System.Random(2026);
        float menuClock;

        void UpdateMenuLooks(float deltaTime)
        {
            menuClock += deltaTime;
            for (int i = 0; i < menuGlow.Length; i++)
                menuGlow[i] = Mathf.MoveTowards(menuGlow[i], i == menuIndex ? 1f : 0f, deltaTime * 7f);

            while (menuPieces.Count < BackgroundPieces)
            {
                var piece = new FallingPiece();
                RespawnPiece(piece);
                // Spread the first ones over the whole screen so the menu never opens empty.
                piece.Y = MenuRange(-mainCamera.orthographicSize, mainCamera.orthographicSize + 2f);
                menuPieces.Add(piece);
            }

            foreach (FallingPiece piece in menuPieces)
            {
                piece.Y -= piece.Speed * deltaTime;
                if (piece.Y < -mainCamera.orthographicSize - 3f)
                    RespawnPiece(piece);
            }
        }

        void RespawnPiece(FallingPiece piece)
        {
            piece.Type = (PieceType)menuRandom.Next(PieceShapes.PieceCount);
            piece.Rotation = menuRandom.Next(PieceShapes.RotationCount);
            float halfWidth = mainCamera.orthographicSize * ViewWidth / Mathf.Max(1, Screen.height) + 1f;
            piece.X = MenuRange(-halfWidth, halfWidth);
            piece.Y = MenuRange(mainCamera.orthographicSize + 2f, mainCamera.orthographicSize + 7f);
            // Nearer pieces are larger, brighter and faster, which gives the background some depth.
            float depth = (float)menuRandom.NextDouble();
            piece.Cell = Mathf.Lerp(0.55f, 1.1f, depth);
            piece.Speed = Mathf.Lerp(0.5f, 1.5f, depth);
            piece.Alpha = Mathf.Lerp(0.07f, 0.2f, depth);
        }

        float MenuRange(float min, float max)
        {
            return min + (max - min) * (float)menuRandom.NextDouble();
        }

        void DrawMenu(float unit)
        {
            FillWorld(0f, 0f, 200f, 200f, new Color(0.07f, 0.055f, 0.1f, 1f));
            DrawMenuBackground();
            DrawMenuTitle(unit);

            for (int i = 0; i < MenuItems.Length; i++)
                DrawMenuButton(i, unit);

            DrawTablePanel(T("Марафон: лучшие очки", "Marathon: best scores"), HudLayout.MenuTable(0), marathonTable, unit);
            DrawTablePanel(T("Хардкор: лучшие очки", "Hardcore: best scores"), HudLayout.MenuTable(1), hardcoreTable, unit);
            string menuHint = IsPhone ? TouchHint()
                : T("↑ ↓ выбрать    Enter подтвердить    или мышью    L — English", "↑ ↓ select    Enter confirm    or use the mouse    L — русский");
            Label(menuHint, 0f, HudLayout.MenuHintY, unit, IsPhone ? 0.36f : 0.42f, TextAnchor.MiddleCenter, Muted);
            Vector2 coins = HudLayout.MenuCoins;
            DrawLanguageButton(unit);
            DrawVersion(unit);
            Label(T("Монеты: ", "Coins: ") + coinsTotal.ToString("N0"), coins.x, coins.y, unit, 0.42f, TextAnchor.MiddleCenter, new Color(1f, 0.8f, 0.25f));
        }

        void DrawMenuBackground()
        {
            foreach (FallingPiece piece in menuPieces)
            {
                Color color = view.PieceColor((int)piece.Type);
                color.a = piece.Alpha;
                foreach (Cell cell in PieceShapes.Get(piece.Type, piece.Rotation))
                    DrawTile(piece.X + cell.X * piece.Cell, piece.Y + cell.Y * piece.Cell, piece.Cell * 0.94f, color);
            }
        }

        void DrawMenuTitle(float unit)
        {
            float visibleWidth = 2f * mainCamera.orthographicSize * ViewWidth / Mathf.Max(1, Screen.height);
            float cell = Mathf.Min(0.5f, visibleWidth * 0.92f / TitleColumns);
            float left = -TitleColumns * cell / 2f + cell / 2f;
            float CenterY = HudLayout.MenuTitleY;

            int column = 0;
            for (int letter = 0; letter < TitleLetters.Length; letter++)
            {
                // Each letter bobs a little, one after another, like a slow wave.
                float bob = Mathf.Sin(menuClock * 1.6f + letter * 0.55f) * 0.09f;
                Color color = view.PieceColor(TitleColors[letter]);
                string[] rows = TitleLetters[letter];
                for (int row = 0; row < TitleRows; row++)
                {
                    for (int x = 0; x < rows[row].Length; x++)
                    {
                        if (rows[row][x] != '#')
                            continue;
                        float worldX = left + (column + x) * cell;
                        float worldY = CenterY + bob + (TitleRows / 2 - row) * cell;
                        DrawTile(worldX + 0.07f, worldY - 0.09f, cell * 0.94f, new Color(0f, 0f, 0f, 0.45f));
                        DrawTile(worldX, worldY, cell * 0.94f, color);
                    }
                }
                // One column between letters, one more between the two words.
                column += 5 + (letter == 4 ? 1 : 0);
            }
        }

        void DrawMenuButton(int index, float unit)
        {
            MenuItem item = MenuItems[index];
            DrawButton(MenuText(item), MenuHint(item), MenuItemY(index), MenuItemWidth, MenuItemHeight, menuGlow[index], TitleColors[index], unit);
        }

        void DrawButton(string text, string hint, float y, float baseWidth, float height, float rawGlow, int tileColor, float unit)
        {
            float glow = Mathf.SmoothStep(0f, 1f, rawGlow);
            float width = baseWidth + glow * 0.5f;
            Color accent = view.AccentColor;

            RoundedWorld(0f, y - 0.1f, width, height, new Color(0f, 0f, 0f, 0.4f), 0.4f, 0f, unit);
            RoundedWorld(0f, y, width, height, Color.Lerp(new Color(0.13f, 0.11f, 0.2f, 1f), new Color(0.25f, 0.2f, 0.38f, 1f), glow), 0.4f, 0f, unit);
            if (glow > 0.01f)
                RoundedWorld(0f, y, width, height, new Color(accent.r, accent.g, accent.b, glow), 0.4f, 0.07f, unit);

            // A small tile on the left, the same colours the pieces use.
            Color tile = view.PieceColor(tileColor);
            tile.a = Mathf.Lerp(0.35f, 1f, glow);
            float pulse = 1f + glow * 0.08f * Mathf.Sin(menuClock * 5f);
            DrawTile(-width / 2f + 0.95f, y, 0.72f * pulse, tile);

            Color textColor = Color.Lerp(Muted, Bright, glow);
            if (hint == null)
            {
                Label(text, 0f, y, unit, 0.78f + glow * 0.06f, TextAnchor.MiddleCenter, textColor);
            }
            else
            {
                Label(text, 0f, y + 0.2f, unit, 0.68f + glow * 0.05f, TextAnchor.MiddleCenter, textColor);
                Label(hint, 0f, y - 0.43f, unit, 0.34f, TextAnchor.MiddleCenter, Muted);
            }
        }

        // Moves the selection by keys and pointer. Returns true when the selected button was pressed.
        bool HandleButtons(ref int index, int count, float topY, float stepY, float width, float height)
        {
            if (Pressed(Key.UpArrow) || Pressed(Key.W))
            {
                index = (index + count - 1) % count;
                gameAudio.Play("move", 0.6f);
            }
            if (Pressed(Key.DownArrow) || Pressed(Key.S))
            {
                index = (index + 1) % count;
                gameAudio.Play("move", 0.6f);
            }

            // Any pointer: the mouse, or a finger on a phone.
            Pointer pointer = Pointer.current;
            if (pointer != null)
            {
                // The pointer only takes over when it moves, so it never fights the arrow keys.
                Vector2 position = pointer.position.ReadValue();
                int hovered = ButtonAt(position, count, topY, stepY, width, height);
                if (hovered >= 0 && position != lastMousePosition && hovered != index)
                {
                    index = hovered;
                    gameAudio.Play("move", 0.6f);
                }
                lastMousePosition = position;
                if (hovered >= 0 && pointer.press.wasPressedThisFrame)
                {
                    index = hovered;
                    return true;
                }
            }

            return Pressed(Key.Enter) || Pressed(Key.NumpadEnter) || Pressed(Key.Space);
        }

        int ButtonAt(Vector2 screenPosition, int count, float topY, float stepY, float width, float height)
        {
            Vector3 world = mainCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, 10f));
            if (Mathf.Abs(world.x) > width / 2f)
                return -1;
            for (int i = 0; i < count; i++)
            {
                if (Mathf.Abs(world.y - (topY - i * stepY)) <= height / 2f)
                    return i;
            }
            return -1;
        }

        // --- pause ----------------------------------------------------------------------------

        enum PauseItem { Resume, Restart, Sound, Menu, Lobby }

        static readonly PauseItem[] StandalonePauseItems = { PauseItem.Resume, PauseItem.Restart, PauseItem.Sound, PauseItem.Menu };
        static readonly PauseItem[] ShellPauseItems = { PauseItem.Resume, PauseItem.Restart, PauseItem.Sound, PauseItem.Menu, PauseItem.Lobby };

        /// <summary>Inside the GC26 shell the pause also has Lobby, the way back to the shell's menu.</summary>
        PauseItem[] PauseItems { get { return exitToShell != null ? ShellPauseItems : StandalonePauseItems; } }

        const float PauseTopY = 2.6f;

        static float PauseCenterY { get { return HudLayout.GameCameraY; } }
        // Five buttons sit a little closer than four, so the panel stays the same size.
        float PauseStepY { get { return PauseItems.Length > 4 ? 1.95f : 2.2f; } }
        const float PauseItemWidth = 11f;
        const float PauseItemHeight = 1.85f;

        readonly float[] pauseGlow = new float[ShellPauseItems.Length];
        int pauseIndex;
        bool pauseInputUsed;

        void OpenPauseMenu()
        {
            Debug.Log("[BlockDrop] Pause opened");
            pauseIndex = 0;
            for (int i = 0; i < pauseGlow.Length; i++)
                pauseGlow[i] = i == 0 ? 1f : 0f;
            gameAudio.Play("hold", 0.5f);
        }

        void UpdatePauseMenu()
        {
            menuClock += Time.deltaTime;
            for (int i = 0; i < pauseGlow.Length; i++)
                pauseGlow[i] = Mathf.MoveTowards(pauseGlow[i], i == pauseIndex ? 1f : 0f, Time.deltaTime * 7f);

            if (HandleButtons(ref pauseIndex, PauseItems.Length, PauseTopY + PauseCenterY, PauseStepY, PauseItemWidth, PauseItemHeight))
                ActivatePauseItem();
        }

        void ActivatePauseItem()
        {
            pauseInputUsed = true;
            PauseItem item = PauseItems[pauseIndex];
            Debug.Log("[BlockDrop] Pause: " + item);
            switch (item)
            {
                case PauseItem.Resume:
                    game.TogglePause();
                    break;
                case PauseItem.Restart:
                    AskInGame(GameQuestion.Restart);
                    break;
                case PauseItem.Sound:
                    gameAudio.ToggleMute();
                    gameAudio.Play("hold");
                    break;
                case PauseItem.Menu:
                    AskInGame(GameQuestion.Menu);
                    break;
                case PauseItem.Lobby:
                    AskInGame(GameQuestion.Lobby);
                    break;
            }
        }

        void DrawPauseMenu(float unit)
        {
            FillWorld(0f, 0f, 200f, 200f, new Color(0.03f, 0.02f, 0.06f, 0.8f));

            // Centred on the screen, which in the tall layout is above the middle of the well.
            float cy = PauseCenterY;
            Color accent = view.AccentColor;
            RoundedWorld(0f, cy - 0.35f, 14.6f, 16.9f, new Color(0f, 0f, 0f, 0.45f), 0.6f, 0f, unit);
            RoundedWorld(0f, cy - 0.2f, 14.6f, 16.9f, new Color(0.09f, 0.075f, 0.14f, 1f), 0.6f, 0f, unit);
            RoundedWorld(0f, cy - 0.2f, 14.6f, 16.9f, new Color(accent.r, accent.g, accent.b, 0.35f), 0.6f, 0.05f, unit);

            Label(T("ПАУЗА", "PAUSED"), 0f, cy + 6.65f, unit, 1.25f, TextAnchor.MiddleCenter, accent);
            Label(PauseStats(), 0f, cy + 4.75f, unit, HudLayout.Portrait ? 0.42f : 0.5f, TextAnchor.MiddleCenter, Muted);

            for (int i = 0; i < PauseItems.Length; i++)
                DrawButton(PauseText(PauseItems[i]), null, cy + PauseTopY - i * PauseStepY, PauseItemWidth, PauseItemHeight, pauseGlow[i], TitleColors[i], unit);

            if (!HudLayout.Portrait)
                Label(T("P продолжить   R заново   Backspace в меню", "P resume   R restart   Backspace menu"), 0f, cy - 7.65f, unit, 0.4f, TextAnchor.MiddleCenter, Muted);
        }

        string PauseText(PauseItem item)
        {
            switch (item)
            {
                case PauseItem.Resume: return T("Продолжить", "Resume");
                case PauseItem.Restart: return T("Начать заново", "Restart");
                case PauseItem.Sound: return T("Звук: ", "Sound: ") + OnOff(!gameAudio.Muted);
                case PauseItem.Lobby: return LobbyText;
                default: return T("В главное меню", "Main menu");
            }
        }

        string PauseStats()
        {
            if (game.Mode == GameMode.Battle)
                return T("Бой     счёт ", "Battle     score ") + game.Score.ToString("N0") + T("     бот ", "     bot ") + battle.Level + T("     монет +", "     coins +") + battle.CoinsEarned;
            string modeName = game.Mode == GameMode.Hardcore ? T("Хардкор", "Hardcore") : T("Марафон", "Marathon");
            return modeName + T("    счёт ", "    score ") + game.Score.ToString("N0") + T("     линий ", "     lines ") + game.Lines + T("     уровень ", "     level ") + game.Level;
        }

        string MenuHint(MenuItem item)
        {
            switch (item)
            {
                case MenuItem.Marathon: return T("играй, пока хватит места", "play for as long as there is room");
                case MenuItem.Battle: return T("линии бьют бота, комбо сильнее, падают монетки", "lines hit the bot, combos hit harder, coins drop");
                case MenuItem.Hardcore: return T("быстро с первого уровня, линии дают монеты", "fast from level one, lines pay coins");
                case MenuItem.Settings: return T("звук, язык, отладка", "sound, language, debug");
                case MenuItem.Help: return T("управление, режимы и бонусы", "controls, modes and specials");
                case MenuItem.Shop: return T("бусты для хардкора и скины блоков за монеты", "hardcore boosters and block skins for coins");
                case MenuItem.Achievements: return T("цели с наградой в монетах", "goals that pay coins");
                case MenuItem.Stats: return T("сколько сыграно, линий, монет и времени", "games, lines, coins and time, all counted");
                default: return null;
            }
        }

        void DrawTablePanel(string title, Vector2 center, Leaderboard table, float unit)
        {
            float x = center.x;
            RoundedWorld(x, center.y, 8.7f, 4.7f, new Color(0.11f, 0.09f, 0.16f, 0.92f), 0.35f, 0f, unit);
            Label(title, x, center.y + 1.82f, unit, 0.5f, TextAnchor.MiddleCenter, view.AccentColor);
            for (int i = 0; i < Leaderboard.Size; i++)
            {
                bool filled = i < table.Entries.Count;
                string value = filled ? ((long)table.Entries[i]).ToString("N0") : "—";
                Color color = !filled ? new Color(Muted.r, Muted.g, Muted.b, 0.4f) : i == 0 ? Bright : Muted;
                float rowY = center.y + 1.08f - i * 0.68f;
                Label((i + 1).ToString(), x - 2.6f, rowY, unit, 0.46f, TextAnchor.MiddleCenter, color);
                Label(value, x + 0.5f, rowY, unit, 0.5f, TextAnchor.MiddleCenter, color);
            }
        }

        void DrawTile(float centerX, float centerY, float size, Color color)
        {
            Vector2 min = WorldToGui(centerX - size / 2f, centerY - size / 2f);
            Vector2 max = WorldToGui(centerX + size / 2f, centerY + size / 2f);
            GUI.color = color;
            GUI.DrawTexture(new Rect(min.x, max.y, max.x - min.x, min.y - max.y), view.TileTexture, ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
        }

        // border 0 fills the shape; otherwise only an outline of that thickness is drawn.
        void RoundedWorld(float centerX, float centerY, float width, float height, Color color, float radius, float border, float unit)
        {
            Vector2 min = WorldToGui(centerX - width / 2f, centerY - height / 2f);
            Vector2 max = WorldToGui(centerX + width / 2f, centerY + height / 2f);
            var rect = new Rect(min.x, max.y, max.x - min.x, min.y - max.y);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, border * unit, radius * unit);
        }
    }
}
