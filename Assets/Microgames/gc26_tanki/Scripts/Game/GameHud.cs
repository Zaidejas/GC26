using GC26.Tanki.Rules;
using L = GC26.Tanki.Rules.Loc;
using UnityEngine;

namespace GC26.Tanki.Game
{
    /// <summary>Immediate-mode HUD and menus. Good enough for now and easy to replace later.</summary>
    public sealed class GameHud : MonoBehaviour
    {
        GameRunner game;
        Texture2D disc;
        Texture2D ring;
        Texture2D heart;
        Texture2D arrow;
        Texture2D pixel;
        GUIStyle chosenButton;
        GUIStyle rightLabel;
        GUIStyle label;
        GUIStyle title;
        GUIStyle button;
        GUIStyle small;
        GUIStyle superLabel;
        GUIStyle noteLabel;
        float unit;

        public void Init(GameRunner runner)
        {
            game = runner;
            disc = MakeCircle(128, false);
            ring = MakeCircle(128, true);
            heart = MakeHeart(96);
            arrow = MakeArrow(32);
            pixel = new Texture2D(1, 1);
            pixel.SetPixel(0, 0, Color.white);
            pixel.Apply();
        }

        public static string BonusLine(BonusKind kind)
        {
            switch (kind)
            {
                case BonusKind.Star: return L.T("Звезда: орудие сильнее на ") + (int)Tuning.StarTime + L.T(" секунд");
                case BonusKind.Bomb: return L.T("Граната: все враги уничтожены");
                case BonusKind.Shield: return L.T("Щит на 8 секунд");
                case BonusKind.Fort: return L.T("База укреплена бетоном");
                case BonusKind.Freeze: return L.T("Враги заморожены");
                default: return L.T("Дополнительная жизнь");
            }
        }

        static readonly string[] StatNames = { "Броня", "Пушка", "Скорострельность", "Скорость" };
        static readonly string[] StatNotes =
        {
            "+1 к здоровью танка",
            "Снаряды быстрее, на 3-м уровне двойной урон",
            "Быстрее перезарядка, на 2-м уровне второй снаряд",
            "Танк ездит быстрее"
        };

        public static string UpgradeName(RunUpgrade upgrade)
        {
            switch (upgrade)
            {
                case RunUpgrade.Armor: return L.T("Броня +1");
                case RunUpgrade.Gun: return L.T("Пушка +1");
                case RunUpgrade.FireRate: return L.T("Скорострельность +1");
                case RunUpgrade.Speed: return L.T("Скорость +1");
                case RunUpgrade.Repair: return L.T("Ремонт и жизнь");
                case RunUpgrade.SuperCharge: return L.T("Быстрый заряд удара");
                default: return L.T("Бетон у реактора");
            }
        }

        public static string UpgradeNote(RunUpgrade upgrade)
        {
            switch (upgrade)
            {
                case RunUpgrade.Armor: return L.T("Больше здоровья и +1 сразу");
                case RunUpgrade.Gun: return L.T("Быстрее снаряды, потом больше урона");
                case RunUpgrade.FireRate: return L.T("Перезарядка короче, больше снарядов");
                case RunUpgrade.Speed: return L.T("Танк ездит быстрее");
                case RunUpgrade.Repair: return L.T("Танк и реактор как новые, +1 жизнь");
                case RunUpgrade.SuperCharge: return L.T("Удару нужно на 1 убийство меньше");
                default: return L.T("Реактор под бетоном 30 секунд");
            }
        }

        void OnGUI()
        {
            DrawPages();
            if (game != null && game.ShowFps) DrawFps();
        }

        void DrawPages()
        {
            if (game == null || game.Sim == null) return;
            PrepareStyles();
            PrepareSkin();

            if (game.OnSplash)
            {
                DrawSplash();
                return;
            }

            if (game.AskText != null)
            {
                DrawAsk();
                return;
            }

            switch (game.Page)
            {
                case Page.Menu: DrawTitle(); return;
                case Page.LevelSelect: DrawLevelSelect(); return;
                case Page.Workshop: DrawWorkshop(); return;
                case Page.Settings: DrawSettings(); return;
                case Page.Assault: DrawAssaultSelect(); return;
                case Page.Garage: DrawGarage(); return;
                case Page.Awards: DrawAwards(); return;
                case Page.Debug: DrawDebug(); return;
            }

            DrawTopBar();
            DrawBossBar();
            DrawTutorialHint();
            if (game.Sim.Phase == GamePhase.Playing && !game.Paused)
            {
                DrawControls();
                DrawToast();
            }
            DrawOverlay();
        }

        void PrepareStyles()
        {
            // The height matters too: on a wide PC screen the tall menus must still fit, with Lobby at their bottom.
            unit = Mathf.Max(Mathf.Min(Screen.width / 400f, Screen.height / 700f), 0.5f);
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
                label.normal.textColor = new Color(1f, 0.95f, 0.85f);
                title = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
                small = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Normal, wordWrap = true };
                rightLabel = new GUIStyle(label) { alignment = TextAnchor.MiddleRight };
                superLabel = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
                noteLabel = new GUIStyle(label) { alignment = TextAnchor.UpperLeft, fontStyle = FontStyle.Normal, wordWrap = true };
                button = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
                button.normal.textColor = Color.white;
                button.hover.textColor = Color.white;
                button.active.textColor = Color.white;

                // Flat, with dark text, drawn over a light panel.
                chosenButton = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
                chosenButton.normal.textColor = new Color(0.17f, 0.13f, 0.21f);
                chosenButton.hover.textColor = chosenButton.normal.textColor;
                chosenButton.active.textColor = chosenButton.normal.textColor;
            }
            label.fontSize = Mathf.RoundToInt(15 * unit);
            rightLabel.fontSize = label.fontSize;
            title.fontSize = Mathf.RoundToInt(28 * unit);
            small.fontSize = Mathf.RoundToInt(14 * unit);
            superLabel.fontSize = Mathf.RoundToInt(13 * unit);
            noteLabel.fontSize = Mathf.RoundToInt(12 * unit);
            button.fontSize = Mathf.RoundToInt(17 * unit);
            chosenButton.fontSize = button.fontSize;
        }

        Rect SafeRect()
        {
            Rect safe = Screen.safeArea;
            return new Rect(safe.x, Screen.height - safe.yMax, safe.width, safe.height);
        }

        void DrawSplash()
        {
            WorldView world = game.World;
            float shake = world.SplashTitleShake * 8f * unit;

            GUI.Label(new Rect(0f, Screen.height * 0.1f - shake, Screen.width, 60f * unit), L.T("СТАЛЬНОЙ РУБЕЖ"), title);

            float left = Screen.width * 0.09f;
            float width = Screen.width * 0.82f;
            float barHeight = 14f * unit;
            float barY = Screen.height * 0.87f;
            GUI.Label(new Rect(left, barY - 26f * unit, width, 22f * unit), L.T("Зарядка реактора"), label);
            GUI.Label(new Rect(left, barY - 26f * unit, width, 22f * unit), Mathf.RoundToInt(world.SplashCharge * 100f) + "%", rightLabel);

            Fill(new Rect(left, barY, width, barHeight), new Color(0.08f, 0.06f, 0.11f));
            const int segments = 3;
            float gap = 2f * unit;
            float inner = 2f * unit;
            float segment = (width - inner * 2f - gap * (segments - 1)) / segments;
            for (int i = 0; i < segments; i++)
            {
                float x = left + inner + i * (segment + gap);
                float amount = Mathf.Clamp01((world.SplashCharge - i / (float)segments) * segments);
                Fill(new Rect(x, barY + inner, segment, barHeight - inner * 2f), new Color(0.29f, 0.27f, 0.32f));
                Fill(new Rect(x, barY + inner, segment * amount, barHeight - inner * 2f), new Color(0.21f, 0.95f, 0.82f));
            }

            if (world.SplashFlash > 0f)
                Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(1f, 0.96f, 0.87f, world.SplashFlash));
        }

        void DrawTopBar()
        {
            GameSim sim = game.Sim;
            Rect safe = SafeRect();
            float height = 26f * unit;
            float y = safe.y + 4f * unit;
            float size = height * 1.5f;
            float x = safe.x + size + 14f * unit;

            Fill(new Rect(0f, 0f, Screen.width, y + height * 2f), new Color(0.1f, 0.07f, 0.14f, 0.72f));

            if (sim.Phase == GamePhase.Playing &&
                Button(new Rect(safe.x + 6f * unit, y, size, size), game.Paused ? ">" : "II", button))
            {
                game.TogglePause();
            }

            float heartsLeft = DrawHearts(safe.xMax - 8f * unit, y + height * 0.5f, Mathf.Max(sim.Lives, 0));
            GUI.Label(new Rect(x, y, heartsLeft - x, height), sim.LevelName, label);

            string stats = (sim.Mode == GameMode.Assault ? L.T("Турелей ") + sim.TurretsLeft : L.T("Врагов ") + sim.EnemiesLeft) + L.T("   Очки ") + sim.Score;
            if (sim.StarLevel > 0) stats += L.T("   Звезда ") + sim.StarLevel + " · " + Mathf.CeilToInt(sim.StarTimer) + L.T("с");
            GUI.Label(new Rect(x, y + height, safe.xMax - x, height), stats, label);
        }

        // A wide bar under the top bar: the boss while it is out, otherwise the enemy reactor in an assault.
        void DrawBossBar()
        {
            GameSim sim = game.Sim;
            Tank boss = sim.Boss;
            string caption = L.T("БОСС");
            float share;
            if (boss != null && !boss.Spawning) share = Mathf.Clamp01(boss.Hp / (float)boss.MaxHp);
            else if (sim.Mode == GameMode.Assault && sim.CoreMax > 0)
            {
                caption = L.T("ВРАЖЕСКИЙ РЕАКТОР ") + sim.CoreHp + "/" + sim.CoreMax;
                share = Mathf.Clamp01(sim.CoreHp / (float)sim.CoreMax);
            }
            else if (sim.Mode == GameMode.Survival || sim.Mode == GameMode.Campaign)
            {
                caption = L.T("РЕАКТОР ") + sim.BaseHp + "/" + sim.BaseMax;
                share = Mathf.Clamp01(sim.BaseHp / (float)sim.BaseMax);
            }
            else return;
            Rect safe = SafeRect();
            float top = safe.y + 4f * unit + 26f * unit * 2f + 8f * unit;
            float left = Screen.width * 0.12f;
            float width = Screen.width * 0.76f;
            float height = 12f * unit;
            GUI.Label(new Rect(left, top, width, 20f * unit), caption, small);
            float barY = top + 20f * unit;
            Fill(new Rect(left, barY, width, height), new Color(0.08f, 0.06f, 0.11f, 0.9f));
            Fill(new Rect(left + 2f * unit, barY + 2f * unit, (width - 4f * unit) * share, height - 4f * unit), new Color(1f, 0.33f, 0.28f));
        }

        // The current tutorial step, on a plate under the top bar.
        void DrawTutorialHint()
        {
            string text = game.TutorialText;
            if (text == null || game.Sim.Phase != GamePhase.Playing || game.Paused) return;
            Rect safe = SafeRect();
            float width = Screen.width * 0.86f;
            float textWidth = width - 24f * unit;
            float height = TextHeight(text, plateText, textWidth) + 30f * unit;
            var box = new Rect((Screen.width - width) / 2f, safe.y + 4f * unit + 26f * unit * 2f + 12f * unit, width, height);
            GUI.Box(box, GUIContent.none, choice);
            captionText.normal.textColor = Mark;
            GUI.Label(new Rect(box.x, box.y + 6f * unit, box.width, 14f * unit), L.T("ОБУЧЕНИЕ · ШАГ ") + (game.TutorialStep + 1) + L.T(" ИЗ ") + GameRunner.TutorialSteps, captionText);
            captionText.normal.textColor = Muted;
            GUI.Label(new Rect(box.x + 12f * unit, box.y + 22f * unit, textWidth, height - 26f * unit), text, plateText);
        }

        void DrawSuperButton(Controls controls)
        {
            GameSim sim = game.Sim;
            Vector2 centre = ToGui(controls.SuperCentre);
            float radius = controls.SuperRadius;
            bool ready = sim.SuperReady;
            float pulse = ready ? 1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.06f : 1f;

            Color fill = ready ? new Color(0.21f, 0.95f, 0.82f, 0.95f) : new Color(0.1f, 0.07f, 0.14f, 0.6f);
            DrawCircle(disc, centre, radius * pulse, fill);
            DrawCircle(ring, centre, radius * pulse, new Color(0.21f, 0.95f, 0.82f, ready ? 1f : 0.55f));

            // Charge shown as dots around the edge, lit one per kill.
            int need = Mathf.Max(1, sim.SuperNeed);
            float dot = Mathf.Max(4f * unit, radius * 0.16f);
            for (int i = 0; i < need; i++)
            {
                float angle = -Mathf.PI / 2f + i * Mathf.PI * 2f / need;
                var at = new Vector2(centre.x + Mathf.Cos(angle) * radius * 1.22f, centre.y + Mathf.Sin(angle) * radius * 1.22f);
                bool lit = i < sim.SuperCharge;
                DrawCircle(disc, at, dot / 2f, lit ? new Color(0.21f, 0.95f, 0.82f) : new Color(1f, 1f, 1f, 0.2f));
            }

            superLabel.normal.textColor = ready ? new Color(0.1f, 0.07f, 0.14f) : new Color(1f, 0.95f, 0.85f, 0.75f);
            GUI.Label(new Rect(centre.x - radius, centre.y - radius, radius * 2f, radius * 2f), GameRunner.AbilityLabel(sim.Ability), superLabel);
        }

        // Draws from the right edge inwards and returns the left edge of what it drew.
        float DrawHearts(float right, float centreY, int lives)
        {
            const int maxHearts = 5;
            float size = 21f * unit;
            float step = size + 3f * unit;
            float x = right;

            if (lives > maxHearts)
            {
                float width = 28f * unit;
                x -= width;
                GUI.Label(new Rect(x, centreY - size / 2f, width, size), "+" + (lives - maxHearts), label);
            }

            int slots = Mathf.Max(Tuning.StartLives, Mathf.Min(lives, maxHearts));
            for (int i = slots - 1; i >= 0; i--)
            {
                x -= step;
                Color previous = GUI.color;
                GUI.color = i < lives ? Color.white : new Color(0.32f, 0.27f, 0.38f, 0.6f);
                GUI.DrawTexture(new Rect(x, centreY - size / 2f, size, size), heart);
                GUI.color = previous;
            }
            return x;
        }

        void DrawControls()
        {
            Controls controls = game.Controls;
            float radius = controls.StickRadius;
            Vector2 centre = ToGui(controls.StickCentre);

            DrawCircle(disc, centre, radius, new Color(0.1f, 0.07f, 0.14f, 0.55f));
            DrawCircle(ring, centre, radius, new Color(1f, 0.95f, 0.85f, 0.45f));

            for (int d = 0; d < 4; d++)
            {
                bool on = controls.Direction.HasValue && (int)controls.Direction.Value == d;
                DrawArrow(centre, radius * 0.75f, d * 90f, on);
            }

            Vector2 knob = new Vector2(centre.x + controls.KnobOffset.x, centre.y - controls.KnobOffset.y);
            DrawCircle(disc, knob, radius * 0.42f, new Color(1f, 0.95f, 0.85f, 0.8f));


            DrawSuperButton(controls);
        }

        void DrawArrow(Vector2 centre, float distance, float angle, bool on)
        {
            float size = 13f * unit;
            Matrix4x4 previousMatrix = GUI.matrix;
            Color previous = GUI.color;
            GUIUtility.RotateAroundPivot(angle, centre);
            GUI.color = on ? new Color(0.21f, 0.95f, 0.82f) : new Color(1f, 0.95f, 0.85f, 0.55f);
            GUI.DrawTexture(new Rect(centre.x - size / 2f, centre.y - distance - size / 2f, size, size), arrow);
            GUI.color = previous;
            GUI.matrix = previousMatrix;
        }

        void DrawToast()
        {
            if (game.ToastTimer <= 0f) return;
            var area = new Rect(0f, Screen.height * 0.16f, Screen.width, 30f * unit);
            GUI.Label(area, game.Toast, small);
        }

        // ---------- Menus: a painted picture behind, a dark plate with buttons in front ----------

        enum Art { Menu, Map, Workshop, Arena, Victory, Defeat }
        static readonly string[] ArtNames = { "menu", "map", "workshop", "arena", "victory", "defeat" };
        static readonly Color Paper = new Color(1f, 0.95f, 0.85f);
        static readonly Color Muted = new Color(0.8f, 0.73f, 0.66f);
        static readonly Color Sand = new Color(0.85f, 0.74f, 0.55f);
        static readonly Color Mark = new Color(0.21f, 0.95f, 0.82f);
        static readonly Color Ink = new Color(0.08f, 0.06f, 0.11f);

        Texture2D[] art;
        Texture2D shadeTexture;
        Art shownArt = (Art)(-1);
        float artChangedAt;
        float skinUnit;
        GUIStyle plate, primary, quiet, tile, bossTile, nextTile, lockedTile, chosenTile, row, choice, chip;
        GUIStyle heading, logoTag, logoBig, plateText, plateNote, valueText, captionText;

        void LoadArt()
        {
            art = new Texture2D[ArtNames.Length];
            for (int i = 0; i < ArtNames.Length; i++)
            {
                art[i] = TankiLog.Load<Texture2D>("gc26_tanki/Backgrounds/" + ArtNames[i]);
                if (art[i] != null) art[i].filterMode = FilterMode.Point;
            }

            // Darker at the top and bottom, where the title and the last buttons sit. Row 0 is the bottom.
            shadeTexture = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
            {
                float fromTop = 1f - y / 63f;
                float alpha = fromTop < 0.3f ? Mathf.Lerp(0.5f, 0f, fromTop / 0.3f)
                    : fromTop > 0.62f ? Mathf.Lerp(0f, 0.6f, (fromTop - 0.62f) / 0.38f) : 0f;
                shadeTexture.SetPixel(0, y, new Color(0.055f, 0.04f, 0.08f, alpha));
            }
            shadeTexture.Apply();
        }

        /// <summary>The picture fills the screen, drifting slowly, and fades in when it changes.</summary>
        void DrawArt(Art which)
        {
            var screen = new Rect(0f, 0f, Screen.width, Screen.height);
            if (art == null) LoadArt();
            if (which != shownArt)
            {
                shownArt = which;
                artChangedAt = Time.unscaledTime;
            }

            Fill(screen, new Color(0.086f, 0.063f, 0.11f));
            Texture2D picture = art[(int)which];
            if (picture != null)
            {
                float drift = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 0.13f);
                float aspect = picture.width / (float)picture.height;
                float height = Mathf.Max(Screen.height, Screen.width / aspect) * (1.04f + 0.05f * drift);
                float width = height * aspect;
                float x = (Screen.width - width) / 2f - drift * Screen.width * 0.015f;
                float y = (Screen.height - height) / 2f - drift * Screen.height * 0.012f;
                GUI.DrawTexture(new Rect(x, y, width, height), picture);
            }
            GUI.DrawTexture(screen, shadeTexture);

            float fade = 1f - (Time.unscaledTime - artChangedAt) / 0.35f;
            if (fade > 0f) Fill(screen, new Color(0.086f, 0.063f, 0.11f, fade));
        }

        void PrepareSkin()
        {
            if (plate != null && Mathf.Abs(skinUnit - unit) < 0.01f) return;
            skinUnit = unit;
            int cut = Mathf.Max(4, Mathf.RoundToInt(8f * unit));
            int edge = Mathf.Max(1, Mathf.RoundToInt(1.5f * unit));
            int shadeRows = Mathf.Max(2, Mathf.RoundToInt(3f * unit));
            int size = cut * 4 + 8;

            Texture2D Panel(Color top, Color bottom, Color rim, bool allCorners, float lift = 0f, float shade = 0f) =>
                MakePanel(size, cut, top, bottom, rim, edge, allCorners, lift, shade, shadeRows);
            GUIStyle Style(Texture2D normal, Texture2D hover, Texture2D active, Color text, int fontSize, TextAnchor anchor = TextAnchor.MiddleCenter)
            {
                var style = new GUIStyle
                {
                    border = new RectOffset(cut + 2, cut + 2, cut + 2, cut + 2),
                    alignment = anchor,
                    fontStyle = FontStyle.Bold,
                    fontSize = fontSize,
                    wordWrap = true,
                    padding = new RectOffset(Mathf.RoundToInt(12 * unit), Mathf.RoundToInt(12 * unit), 4, 4)
                };
                style.normal.background = normal;
                style.hover.background = hover ?? normal;
                style.active.background = active ?? normal;
                style.normal.textColor = style.hover.textColor = style.active.textColor = text;
                return style;
            }

            var clear = new Color(0f, 0f, 0f, 0f);
            var brass = new Color(0.85f, 0.74f, 0.55f, 0.35f);
            int buttonFont = Mathf.RoundToInt(18 * unit);
            plate = Style(Panel(new Color(0.12f, 0.086f, 0.15f, 0.86f), new Color(0.07f, 0.05f, 0.094f, 0.92f), brass, true), null, null, Paper, 14);
            primary = Style(Panel(new Color(0.95f, 0.48f, 0.3f), new Color(0.72f, 0.26f, 0.12f), clear, false, 0.35f, 0.5f),
                Panel(new Color(1f, 0.56f, 0.36f), new Color(0.8f, 0.31f, 0.15f), clear, false, 0.35f, 0.5f),
                Panel(new Color(0.8f, 0.36f, 0.2f), new Color(0.6f, 0.2f, 0.08f), clear, false, 0.1f, 0.3f), Color.white, buttonFont);
            quiet = Style(Panel(new Color(0.27f, 0.23f, 0.33f, 0.92f), new Color(0.17f, 0.13f, 0.22f, 0.92f), new Color(0.85f, 0.74f, 0.55f, 0.5f), false, 0.12f),
                Panel(new Color(0.33f, 0.28f, 0.4f, 0.95f), new Color(0.22f, 0.17f, 0.28f, 0.95f), new Color(0.85f, 0.74f, 0.55f, 0.7f), false, 0.12f),
                Panel(new Color(0.2f, 0.16f, 0.25f, 0.95f), new Color(0.14f, 0.1f, 0.18f, 0.95f), new Color(0.85f, 0.74f, 0.55f, 0.7f), false), Paper, buttonFont);
            int tileFont = Mathf.RoundToInt(22 * unit);
            tile = Style(Panel(new Color(0.35f, 0.31f, 0.39f), new Color(0.23f, 0.19f, 0.27f), clear, false, 0.18f, 0.35f), null, null, Paper, tileFont);
            bossTile = Style(Panel(new Color(0.72f, 0.26f, 0.18f), new Color(0.45f, 0.14f, 0.1f), clear, false, 0.2f, 0.35f), null, null, Paper, tileFont);
            nextTile = Style(Panel(new Color(0.18f, 0.83f, 0.74f), new Color(0.09f, 0.55f, 0.5f), Mark, false, 0.4f, 0.3f), null, null, Ink, tileFont);
            lockedTile = Style(Panel(new Color(0.12f, 0.094f, 0.15f, 0.85f), new Color(0.12f, 0.094f, 0.15f, 0.85f), new Color(1f, 0.95f, 0.85f, 0.1f), false), null, null, new Color(1f, 0.95f, 0.85f, 0.3f), Mathf.RoundToInt(12 * unit));
            chosenTile = Style(Panel(Sand, new Color(0.72f, 0.6f, 0.42f), clear, false, 0.3f, 0.3f), null, null, Ink, Mathf.RoundToInt(13 * unit));
            chosenTile.wordWrap = false;
            chosenTile.padding = new RectOffset(2, 2, 2, 2);
            row = Style(Panel(new Color(1f, 0.95f, 0.85f, 0.07f), new Color(1f, 0.95f, 0.85f, 0.05f), new Color(1f, 0.95f, 0.85f, 0.1f), false), null, null, Paper, 14);
            choice = Style(Panel(new Color(0.12f, 0.33f, 0.33f, 0.92f), new Color(0.1f, 0.12f, 0.16f, 0.92f), new Color(0.21f, 0.95f, 0.82f, 0.6f), false),
                Panel(new Color(0.15f, 0.42f, 0.4f, 0.95f), new Color(0.12f, 0.16f, 0.2f, 0.95f), Mark, false),
                Panel(new Color(0.1f, 0.26f, 0.26f, 0.95f), new Color(0.08f, 0.1f, 0.13f, 0.95f), Mark, false), Paper, 14, TextAnchor.UpperLeft);
            chip = Style(Panel(new Color(0.055f, 0.04f, 0.08f, 0.8f), new Color(0.055f, 0.04f, 0.08f, 0.8f), brass, true), null, null, Paper, Mathf.RoundToInt(13 * unit));

            heading = new GUIStyle(title) { fontSize = Mathf.RoundToInt(34 * unit), wordWrap = true };
            logoTag = new GUIStyle(title) { fontSize = Mathf.RoundToInt(13 * unit) };
            logoTag.normal.textColor = Mark;
            logoBig = new GUIStyle(title) { fontSize = Mathf.RoundToInt(60 * unit) };
            plateText = new GUIStyle(small) { fontSize = Mathf.RoundToInt(14 * unit) };
            plateNote = new GUIStyle(noteLabel) { fontSize = Mathf.RoundToInt(12 * unit) };
            plateNote.normal.textColor = Muted;
            valueText = new GUIStyle(title) { fontSize = Mathf.RoundToInt(22 * unit) };
            captionText = new GUIStyle(small) { fontSize = Mathf.RoundToInt(10 * unit) };
            captionText.normal.textColor = Muted;
        }

        /// <summary>Text with a dark drop shadow, so it reads on any picture.</summary>
        void Shadowed(Rect area, string text, GUIStyle style, Color colour)
        {
            Color previous = style.normal.textColor;
            style.normal.textColor = new Color(0.16f, 0.11f, 0.08f, 0.9f);
            GUI.Label(new Rect(area.x, area.y + 3f * unit, area.width, area.height), text, style);
            style.normal.textColor = colour;
            GUI.Label(area, text, style);
            style.normal.textColor = previous;
        }

        void DrawHeading(float y, string text, Color colour)
        {
            Shadowed(new Rect(Screen.width * 0.05f, y, Screen.width * 0.9f, 84f * unit), text.ToUpperInvariant(), heading, colour);
        }

        /// <summary>The logo: gold letters with a lighter top half, like polished metal, and a reactor-coloured line under them.</summary>
        void DrawLogo(float y)
        {
            Shadowed(new Rect(0f, y, Screen.width, 20f * unit), L.T("З А Щ И Т И   Р Е А К Т О Р"), logoTag, Mark);
            float line = 56f * unit;
            string[] words = { L.T("СТАЛЬНОЙ"), L.T("РУБЕЖ") };
            for (int i = 0; i < words.Length; i++)
            {
                var area = new Rect(0f, y + 20f * unit + i * line, Screen.width, line + 8f * unit);
                Shadowed(area, words[i], logoBig, new Color(0.78f, 0.6f, 0.37f));
                GUI.BeginGroup(new Rect(0f, area.y, Screen.width, area.height * 0.5f));
                logoBig.normal.textColor = new Color(1f, 0.95f, 0.86f);
                GUI.Label(new Rect(0f, 0f, Screen.width, area.height), words[i], logoBig);
                GUI.EndGroup();
            }
            float lineY = y + 20f * unit + line * 2f + 12f * unit;
            for (int i = 0; i < 12; i++)
            {
                float share = 1f - Mathf.Abs(i - 5.5f) / 6f;
                float width = Screen.width * 0.6f / 12f;
                Fill(new Rect(Screen.width * 0.2f + i * width, lineY, width + 1f, 3f * unit), new Color(Mark.r, Mark.g, Mark.b, share));
            }
        }

        /// <summary>Small rounded plates with an icon, a number and an optional muted word, like the browser version.</summary>
        void DrawChips(float y, params (string icon, string value, string word)[] items)
        {
            float gap = 8f * unit;
            float height = 28f * unit;
            float size = 16f * unit;
            float inner = 5f * unit;
            float pad = 10f * unit;
            GUIStyle text = BareText(chip, Paper);
            var widths = new float[items.Length];
            float total = -gap;
            for (int i = 0; i < items.Length; i++)
            {
                widths[i] = pad + size + inner + text.CalcSize(new GUIContent(items[i].value)).x + pad;
                if (!string.IsNullOrEmpty(items[i].word)) widths[i] += inner + text.CalcSize(new GUIContent(items[i].word)).x;
                total += widths[i] + gap;
            }
            float x = (Screen.width - total) / 2f;
            for (int i = 0; i < items.Length; i++)
            {
                var box = new Rect(x, y, widths[i], height);
                GUI.Box(box, GUIContent.none, chip);
                float at = box.x + pad;
                DrawIcon(new Rect(at, box.center.y - size / 2f, size, size), items[i].icon, Paper);
                at += size + inner;
                text.normal.textColor = Paper;
                float valueWidth = text.CalcSize(new GUIContent(items[i].value)).x;
                GUI.Label(new Rect(at, box.y, valueWidth + 2f, height), items[i].value, text);
                if (!string.IsNullOrEmpty(items[i].word))
                {
                    at += valueWidth + inner;
                    text.normal.textColor = Muted;
                    GUI.Label(new Rect(at, box.y, widths[i], height), items[i].word, text);
                }
                x += widths[i] + gap;
            }
        }

        // ---------- Icons (drawn by Art~/build_ui_icons.py from the browser version's icons) ----------

        readonly System.Collections.Generic.Dictionary<string, Texture2D> icons = new System.Collections.Generic.Dictionary<string, Texture2D>();
        readonly System.Collections.Generic.Dictionary<GUIStyle, GUIStyle> bareTexts = new System.Collections.Generic.Dictionary<GUIStyle, GUIStyle>();

        Texture2D Icon(string name)
        {
            if (!icons.TryGetValue(name, out Texture2D picture))
            {
                picture = TankiLog.Load<Texture2D>("gc26_tanki/Icons/" + name);
                icons[name] = picture;
            }
            return picture;
        }

        /// <summary>White icons take the given colour; the gold and medal ones keep their own.</summary>
        void DrawIcon(Rect area, string name, Color tint)
        {
            Texture2D picture = Icon(name);
            if (picture == null) return;
            bool coloured = name == "part" || name == "trophy" || name == "medal" || name == "star";
            Color previous = GUI.color;
            if (!coloured) GUI.color = new Color(tint.r, tint.g, tint.b, tint.a * previous.a);
            GUI.DrawTexture(area, picture, ScaleMode.ScaleToFit);
            GUI.color = previous;
        }

        /// <summary>The style's font and size with no background or padding, for text placed by hand.</summary>
        GUIStyle BareText(GUIStyle from, Color colour)
        {
            if (!bareTexts.TryGetValue(from, out GUIStyle bare))
            {
                bare = new GUIStyle { alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Overflow };
                bareTexts[from] = bare;
            }
            bare.font = from.font;
            bare.fontSize = from.fontSize;
            bare.fontStyle = from.fontStyle;
            bare.normal.textColor = colour;
            return bare;
        }

        /// <summary>A button with an icon before its text, both centred together.</summary>
        bool IconButton(Rect rect, string text, string icon, GUIStyle style)
        {
            bool pressed = HudPointer.Button(rect, GUIContent.none, style, text);
            if (Event.current.type != EventType.Repaint) return pressed;
            GUIStyle bare = BareText(style, style.normal.textColor);
            var content = new GUIContent(text);
            float textWidth = bare.CalcSize(content).x;
            float size = style.fontSize * 1.15f;
            float gap = size * 0.45f;
            float x = rect.center.x - (size + gap + textWidth) / 2f;
            DrawIcon(new Rect(x, rect.center.y - size / 2f, size, size), icon, style == primary ? Color.white : Sand);
            GUI.Label(new Rect(x + size + gap, rect.y, textWidth + 2f, rect.height), content, bare);
            return pressed;
        }

        /// <summary>A menu button with the icon its label calls for, or plain text if none fits.</summary>
        bool LabelButton(Rect rect, string text, GUIStyle style)
        {
            string icon = IconFor(text);
            return icon == null ? Button(rect, text, style) : IconButton(rect, text, icon, style);
        }

        static string IconFor(string label)
        {
            switch (L.Ru(label))
            {
                case "НАЗАД": return "back";
                case "Lobby": return "home";
                case "В МЕНЮ": return "back";
                case "ЕЩЁ РАЗ": case "НАЧАТЬ ЗАНОВО": return "retry";
                case "ДАЛЬШЕ": return "next";
                case "ПРОДОЛЖИТЬ": case "КАМПАНИЯ": return "play";
                case "НАСТРОЙКИ": return "gear";
                case "ГАРАЖ": return "tank";
                case "ШТУРМ": return "assault";
                case "ВЫЖИВАНИЕ": return "wave";
            }
            return null;
        }

        bool Button(Rect rect, string text, GUIStyle style) => HudPointer.Button(rect, new GUIContent(text), style);
        bool Button(Rect rect, GUIContent content, GUIStyle style) => HudPointer.Button(rect, content, style);

        float PlateWidth => Mathf.Min(Screen.width - 32f * unit, 390f * unit);
        float PlateLeft => (Screen.width - PlateWidth) / 2f;
        float Pad => 16f * unit;
        float ButtonHeight => 50f * unit;

        Rect DrawPlate(float y, float innerHeight)
        {
            var area = new Rect(PlateLeft, y, PlateWidth, innerHeight + Pad * 2f);
            GUI.Box(area, GUIContent.none, plate);
            return new Rect(area.x + Pad, area.y + Pad, area.width - Pad * 2f, innerHeight);
        }

        /// <summary>Buttons stacked in a column; the first one is the main one.</summary>
        int ButtonColumn(Rect inner, float y, string[] labels, int main = 0)
        {
            float gap = 10f * unit;
            float width = Mathf.Min(inner.width, 300f * unit);
            float x = inner.x + (inner.width - width) / 2f;
            int pressed = -1;
            for (int i = 0; i < labels.Length; i++)
                if (LabelButton(new Rect(x, y + i * (ButtonHeight + gap), width, ButtonHeight), labels[i], i == main ? primary : quiet)) pressed = i;
            return pressed;
        }

        static float ColumnHeight(int count, float buttonHeight, float gap) => count * buttonHeight + (count - 1) * gap;

        /// <summary>Two buttons side by side, the first one the main one.</summary>
        int ButtonRow(Rect inner, float y, string first, string second)
        {
            float gap = 10f * unit;
            float width = (inner.width - gap) / 2f;
            if (LabelButton(new Rect(inner.x, y, width, ButtonHeight), first, primary)) return 0;
            if (LabelButton(new Rect(inner.x + width + gap, y, width, ButtonHeight), second, quiet)) return 1;
            return -1;
        }

        float TextHeight(string text, GUIStyle style, float width) => style.CalcHeight(new GUIContent(text), width);

        void DrawTitle()
        {
            DrawArt(Art.Menu);
            float logo = 20f * unit + 56f * unit * 2f + 22f * unit;
            float buttons = ColumnHeight(5, ButtonHeight, 10f * unit);
            float total = logo + 14f * unit + 28f * unit + 16f * unit + buttons + Pad * 2f;
            float y = Mathf.Max(SafeRect().y + 12f * unit, (Screen.height - total) / 2f - 20f * unit);

            DrawLogo(y);
            y += logo + 14f * unit;
            string parts = game.Save.Parts.ToString();
            string record = game.Save.BestScore.ToString();
            string stars = game.Save.TotalStars.ToString();
            if (game.Save.BestWave > 0)
                DrawChips(y, ("part", parts, L.T("деталей")), ("trophy", record, L.T("рекорд")), ("wave", game.Save.BestWave.ToString(), null), ("star", stars, null));
            else
                DrawChips(y, ("part", parts, L.T("деталей")), ("trophy", record, L.T("рекорд")), ("star", stars, L.T("звёзд")));
            y += 28f * unit + 16f * unit;

            // The campaign fills a whole line, the rest go in pairs. Lobby (Esc does the same) leaves for the GC26 menu.
            Rect inner = DrawPlate(y, buttons);
            float gap = 10f * unit;
            float width = Mathf.Min(inner.width, 320f * unit);
            float x = inner.x + (inner.width - width) / 2f;
            float half = (width - gap) / 2f;
            float rowY = inner.y;
            if (IconButton(new Rect(x, rowY, width, ButtonHeight), L.T("КАМПАНИЯ"), "play", primary)) game.Open(Page.LevelSelect);
            string[] pairs = { L.T("ШТУРМ"), L.T("ВЫЖИВАНИЕ"), L.T("ГАРАЖ"), L.T("МАСТЕРСКАЯ"), L.T("НАГРАДЫ"), L.T("ОБУЧЕНИЕ"), L.T("НАСТРОЙКИ"), "Lobby" };
            string[] pairIcons = { "assault", "wave", "tank", "wrench", "medal", "star", "gear", "home" };
            int font = quiet.fontSize;
            quiet.fontSize = Mathf.RoundToInt(15 * unit);
            for (int i = 0; i < pairs.Length; i++)
            {
                var box = new Rect(x + (i % 2) * (half + gap), rowY + (ButtonHeight + gap) * (1 + i / 2), half, ButtonHeight);
                if (!IconButton(box, pairs[i], pairIcons[i], quiet)) continue;
                switch (i)
                {
                    case 0: game.Open(Page.Assault); break;
                    case 1: game.StartSurvival(); break;
                    case 2: game.Open(Page.Garage); break;
                    case 3: game.Open(Page.Workshop); break;
                    case 4: awardsPage = 0; game.Open(Page.Awards); break;
                    case 5: game.StartTutorial(); break;
                    case 6: game.Open(Page.Settings); break;
                    case 7: game.Lobby(); break;
                }
            }
            quiet.fontSize = font;
            Rect safe = SafeRect();
            GUI.Label(new Rect(safe.x, safe.yMax - 22f * unit, safe.width, 18f * unit), "v" + TankiGame.Version, plateText);
        }

        /// <summary>Three star icons centred in the area: won ones gold, the rest dark, so they still read as stars.</summary>
        void DrawStars(Rect area, int won)
        {
            Texture2D star = Icon("star");
            if (star == null) return;
            float size = Mathf.Min(area.height, area.width / 3.4f);
            float gap = size * 0.12f;
            float x = area.center.x - (size * 3f + gap * 2f) / 2f;
            float y = area.center.y - size / 2f;
            Color previous = GUI.color;
            for (int i = 0; i < 3; i++)
            {
                GUI.color = i < won ? previous : new Color(0.1f, 0.08f, 0.13f, 0.6f * previous.a);
                GUI.DrawTexture(new Rect(x + i * (size + gap), y, size, size), star, ScaleMode.ScaleToFit);
            }
            GUI.color = previous;
        }

        // ---------- Assault, garage, awards ----------

        void DrawAssaultSelect()
        {
            DrawArt(Art.Arena);
            const int columns = 3;
            float gap = 8f * unit;
            float textWidth = PlateWidth - Pad * 2f;
            string help = L.T("Теперь нападаешь ты: пробейся к вражескому реактору и разбей его. Турели бьют по прямой.");
            float helpHeight = TextHeight(help, plateText, textWidth);
            float cellHeight = 74f * unit;
            float grid = 2f * cellHeight + gap;
            float inner = helpHeight + 10f * unit + grid + 10f * unit + 22f * unit + 12f * unit + ButtonHeight;
            float total = 84f * unit + inner + Pad * 2f;
            float y = Mathf.Max(SafeRect().y + 8f * unit, (Screen.height - total) / 2f);

            DrawHeading(y, L.T("Штурм"), Paper);
            Rect area = DrawPlate(y + 84f * unit, inner);
            GUI.Label(new Rect(area.x, area.y, area.width, helpHeight), help, plateText);

            float top = area.y + helpHeight + 10f * unit;
            float cell = (area.width - gap * (columns - 1)) / columns;
            int unlocked = game.Save.AssaultUnlocked;
            int shown = unlocked;
            for (int i = 0; i < Levels.Assault.Length; i++)
            {
                var box = new Rect(area.x + i % columns * (cell + gap), top + i / columns * (cellHeight + gap), cell, cellHeight);
                if (i > unlocked)
                {
                    GUI.Box(box, L.T("закрыта"), lockedTile);
                    continue;
                }
                if (box.Contains(Event.current.mousePosition)) shown = i;
                if (Button(box, (i + 1).ToString(), i == unlocked ? nextTile : bossTile)) game.StartAssault(i);
                DrawStars(new Rect(box.x + 6f * unit, box.yMax - 22f * unit, box.width - 12f * unit, 17f * unit), game.Save.AssaultStars[i]);
            }

            float nameY = top + grid + 10f * unit;
            plateText.normal.textColor = Sand;
            GUI.Label(new Rect(area.x, nameY, area.width, 22f * unit), (shown + 1) + ". " + Levels.Assault[shown].Name, plateText);
            plateText.normal.textColor = Paper;
            if (ButtonColumn(area, nameY + 34f * unit, new[] { L.T("НАЗАД") }) == 0) game.Open(Page.Menu);
        }

        readonly System.Collections.Generic.Dictionary<string, Texture2D> tankPictures = new System.Collections.Generic.Dictionary<string, Texture2D>();

        Texture2D TankPicture(string model)
        {
            if (!tankPictures.TryGetValue(model, out Texture2D picture))
            {
                picture = TankiLog.Load<Texture2D>("gc26_tanki/Tanks/" + model);
                tankPictures[model] = picture;
            }
            return picture;
        }

        void DrawGarage()
        {
            DrawArt(Art.Workshop);
            float rowHeight = 92f * unit;
            float gap = 8f * unit;
            int count = System.Enum.GetValues(typeof(PlayerTank)).Length;
            float inner = 22f * unit + 10f * unit + count * rowHeight + (count - 1) * gap + 14f * unit + ButtonHeight;
            float total = 84f * unit + 28f * unit + 12f * unit + inner + Pad * 2f;
            float y = Mathf.Max(SafeRect().y + 8f * unit, (Screen.height - total) / 2f);

            DrawHeading(y, L.T("Гараж"), Paper);
            y += 84f * unit;
            DrawChips(y, ("part", game.Save.Parts.ToString(), L.T("деталей")));
            y += 28f * unit + 12f * unit;
            Rect area = DrawPlate(y, inner);
            GUI.Label(new Rect(area.x, area.y, area.width, 22f * unit), L.T("У каждого танка своя способность"), plateText);

            float top = area.y + 32f * unit;
            float buyWidth = 92f * unit;
            float picture = 64f * unit;
            for (int i = 0; i < count; i++)
            {
                var tank = (PlayerTank)i;
                TankDef def = TankDef.For(tank);
                bool owned = game.Save.Owns(tank);
                bool chosen = game.Save.ChosenTank == tank;
                var box = new Rect(area.x, top + i * (rowHeight + gap), area.width, rowHeight);
                GUI.Box(box, GUIContent.none, chosen ? choice : row);

                Texture2D art = TankPicture(def.Model);
                if (art != null)
                    GUI.DrawTexture(new Rect(box.x + 4f * unit, box.y + (rowHeight - picture) / 2f - 6f * unit, picture, picture + 12f * unit), art, ScaleMode.ScaleToFit);

                float textLeft = box.x + picture + 10f * unit;
                float textWidth = box.width - picture - buyWidth - 24f * unit;
                GUI.Label(new Rect(textLeft, box.y + 4f * unit, textWidth, 24f * unit), def.Name, label);
                GUI.Label(new Rect(textLeft, box.y + 27f * unit, textWidth, 30f * unit), def.Note, plateNote);
                plateNote.normal.textColor = Mark;
                GUI.Label(new Rect(textLeft, box.y + 56f * unit, textWidth, 32f * unit), def.Power, plateNote);
                plateNote.normal.textColor = Muted;

                var buy = new Rect(box.xMax - buyWidth - 8f * unit, box.y + (rowHeight - 50f * unit) / 2f, buyWidth, 50f * unit);
                if (chosen)
                {
                    GUI.Label(buy, L.T("Выбран"), plateText);
                    continue;
                }
                int font = primary.fontSize;
                if (owned)
                {
                    quiet.fontSize = Mathf.RoundToInt(14 * unit);
                    if (Button(buy, L.T("Выбрать"), quiet)) game.ChooseTank(tank);
                    quiet.fontSize = Mathf.RoundToInt(18 * unit);
                    continue;
                }
                bool affordable = game.Save.Parts >= def.Price;
                GUIStyle buyStyle = affordable ? primary : quiet;
                font = buyStyle.fontSize;
                buyStyle.fontSize = Mathf.RoundToInt(14 * unit);
                GUI.enabled = affordable;
                if (Button(buy, L.T("Купить\n") + def.Price + L.T(" дет."), buyStyle)) game.BuyTank(tank);
                GUI.enabled = true;
                buyStyle.fontSize = font;
            }

            if (ButtonColumn(area, top + count * rowHeight + (count - 1) * gap + 14f * unit, new[] { L.T("НАЗАД") }) == 0) game.Open(Page.Menu);
        }

        int awardsPage;
        const int AwardsPerPage = 6;

        void DrawAwards()
        {
            DrawArt(Art.Victory);
            var all = TankiAwards.All;
            int pages = (all.Length + AwardsPerPage - 1) / AwardsPerPage;
            awardsPage = Mathf.Clamp(awardsPage, 0, pages - 1);
            float rowHeight = 50f * unit;
            float gap = 6f * unit;
            float inner = AwardsPerPage * rowHeight + (AwardsPerPage - 1) * gap + 12f * unit + ButtonHeight + 10f * unit + ButtonHeight;
            float total = 84f * unit + 28f * unit + 12f * unit + inner + Pad * 2f;
            float y = Mathf.Max(SafeRect().y + 8f * unit, (Screen.height - total) / 2f);

            DrawHeading(y, L.T("Награды"), Paper);
            y += 84f * unit;
            DrawChips(y, ("medal", game.Save.Awards.Count + "/" + all.Length, L.T("наград")), ("star", game.Save.TotalStars.ToString(), L.T("звёзд")));
            y += 28f * unit + 12f * unit;
            Rect area = DrawPlate(y, inner);

            for (int i = 0; i < AwardsPerPage; i++)
            {
                int index = awardsPage * AwardsPerPage + i;
                if (index >= all.Length) break;
                TankiAwards.Award award = all[index];
                bool done = game.Save.Awards.Contains(award.Id);
                int value = Mathf.Min(award.Goal, award.Value(game.Save));
                var box = new Rect(area.x, area.y + i * (rowHeight + gap), area.width, rowHeight);
                GUI.Box(box, GUIContent.none, done ? choice : row);
                float rewardWidth = 84f * unit;
                float textWidth = box.width - rewardWidth - 20f * unit;
                GUI.Label(new Rect(box.x + 10f * unit, box.y + 3f * unit, textWidth, 22f * unit), award.Name, label);
                string text = award.Text + (award.Goal > 1 && !done ? " (" + value + "/" + award.Goal + ")" : "");
                GUI.Label(new Rect(box.x + 10f * unit, box.y + 24f * unit, textWidth, 18f * unit), text, plateNote);
                Fill(new Rect(box.x + 10f * unit, box.yMax - 6f * unit, textWidth, 3f * unit), new Color(1f, 1f, 1f, 0.12f));
                Fill(new Rect(box.x + 10f * unit, box.yMax - 6f * unit, textWidth * value / award.Goal, 3f * unit), Mark);
                captionText.normal.textColor = new Color(0.91f, 0.75f, 0.38f);
                captionText.fontSize = Mathf.RoundToInt(12 * unit);
                GUI.Label(new Rect(box.xMax - rewardWidth - 6f * unit, box.y, rewardWidth, rowHeight), done ? L.T("получено") : "+" + award.Reward + L.T(" дет."), captionText);
                captionText.fontSize = Mathf.RoundToInt(10 * unit);
                captionText.normal.textColor = Muted;
            }

            float pagerY = area.y + AwardsPerPage * rowHeight + (AwardsPerPage - 1) * gap + 12f * unit;
            float third = (area.width - 20f * unit) / 3f;
            GUI.enabled = awardsPage > 0;
            if (Button(new Rect(area.x, pagerY, third, ButtonHeight), "<", quiet)) awardsPage--;
            GUI.enabled = true;
            GUI.Label(new Rect(area.x + third + 10f * unit, pagerY, third, ButtonHeight), (awardsPage + 1) + " / " + pages, plateText);
            GUI.enabled = awardsPage < pages - 1;
            if (Button(new Rect(area.x + (third + 10f * unit) * 2f, pagerY, third, ButtonHeight), ">", quiet)) awardsPage++;
            GUI.enabled = true;
            if (ButtonColumn(area, pagerY + ButtonHeight + 10f * unit, new[] { L.T("НАЗАД") }) == 0) game.Open(Page.Menu);
        }

        void DrawLevelSelect()
        {
            DrawArt(Art.Map);
            const int columns = 4;
            float gap = 8f * unit;
            float textHeight = 22f * unit;
            float cellHeight = 60f * unit;
            float rows = Mathf.Ceil(Levels.All.Length / (float)columns);
            float grid = rows * cellHeight + (rows - 1) * gap;
            float inner = textHeight + 10f * unit + grid + 10f * unit + 22f * unit + 12f * unit + ButtonHeight;
            float total = 84f * unit + inner + Pad * 2f;
            float y = Mathf.Max(SafeRect().y + 8f * unit, (Screen.height - total) / 2f);

            DrawHeading(y, L.T("Кампания"), Paper);
            Rect area = DrawPlate(y + 84f * unit, inner);
            GUI.Label(new Rect(area.x, area.y, area.width, textHeight), L.T("Звёзды: победа, без потерь, быстрее нормы"), plateText);

            float top = area.y + textHeight + 10f * unit;
            float cell = (area.width - gap * (columns - 1)) / columns;
            int unlocked = game.Save.UnlockedLevel;
            int shown = unlocked;
            for (int i = 0; i < Levels.All.Length; i++)
            {
                var box = new Rect(area.x + i % columns * (cell + gap), top + i / columns * (cellHeight + gap), cell, cellHeight);
                bool open = i <= unlocked;
                bool boss = (i + 1) % Tuning.BossEvery == 0;
                if (!open)
                {
                    GUI.Box(box, L.T("закрыт"), lockedTile);
                    continue;
                }
                if (box.Contains(Event.current.mousePosition)) shown = i;
                GUIStyle style = i == unlocked ? nextTile : boss ? bossTile : tile;
                if (Button(box, (i + 1).ToString(), style)) game.StartLevel(i);
                DrawStars(new Rect(box.x + 6f * unit, box.yMax - 20f * unit, box.width - 12f * unit, 16f * unit), game.Save.Stars[i]);
                if (boss)
                {
                    captionText.normal.textColor = i == unlocked ? Ink : new Color(1f, 0.82f, 0.78f);
                    GUI.Label(new Rect(box.x, box.y + 3f * unit, box.width, 12f * unit), L.T("БОСС"), captionText);
                    captionText.normal.textColor = Muted;
                }
            }

            float nameY = top + grid + 10f * unit;
            plateText.normal.textColor = Sand;
            GUI.Label(new Rect(area.x, nameY, area.width, 22f * unit), (shown + 1) + ". " + Levels.All[shown].Name, plateText);
            plateText.normal.textColor = Paper;
            if (ButtonColumn(area, nameY + 34f * unit, new[] { L.T("НАЗАД") }) == 0) game.Open(Page.Menu);
        }

        void DrawWorkshop()
        {
            DrawArt(Art.Workshop);
            float rowHeight = 82f * unit;
            float gap = 8f * unit;
            float inner = 22f * unit + 10f * unit + 4f * rowHeight + 3f * gap + 14f * unit + ButtonHeight;
            float total = 84f * unit + 28f * unit + 12f * unit + inner + Pad * 2f;
            float y = Mathf.Max(SafeRect().y + 8f * unit, (Screen.height - total) / 2f);

            DrawHeading(y, L.T("Мастерская"), Paper);
            y += 84f * unit;
            DrawChips(y, ("part", game.Save.Parts.ToString(), L.T("деталей")));
            y += 28f * unit + 12f * unit;
            Rect area = DrawPlate(y, inner);
            GUI.Label(new Rect(area.x, area.y, area.width, 22f * unit), L.T("Детали дают за врагов и пройденные уровни"), plateText);

            float top = area.y + 32f * unit;
            float buyWidth = 96f * unit;
            for (int i = 0; i < 4; i++)
            {
                var stat = (Stat)i;
                var box = new Rect(area.x, top + i * (rowHeight + gap), area.width, rowHeight);
                GUI.Box(box, GUIContent.none, row);
                float textLeft = box.x + 12f * unit;
                float textWidth = box.width - buyWidth - 30f * unit;
                GUI.Label(new Rect(textLeft, box.y + 6f * unit, textWidth, 24f * unit), L.T(StatNames[i]), label);
                GUI.Label(new Rect(textLeft, box.y + 30f * unit, textWidth, 32f * unit), L.T(StatNotes[i]), plateNote);

                int level = game.Save.Upgrades[i];
                float pipWidth = 22f * unit;
                for (int p = 0; p < Tuning.WorkshopMaxLevel; p++)
                    Fill(new Rect(textLeft + p * (pipWidth + 4f * unit), box.yMax - 14f * unit, pipWidth, 6f * unit),
                        p < level ? Mark : new Color(1f, 1f, 1f, 0.16f));

                int cost = game.Save.NextCost(stat);
                var buy = new Rect(box.xMax - buyWidth - 10f * unit, box.y + (rowHeight - 54f * unit) / 2f, buyWidth, 54f * unit);
                if (cost < 0)
                {
                    GUI.Label(buy, L.T("Максимум"), plateText);
                    continue;
                }
                bool affordable = game.Save.Parts >= cost;
                GUIStyle buyStyle = affordable ? primary : quiet;
                int font = buyStyle.fontSize;
                buyStyle.fontSize = Mathf.RoundToInt(14 * unit);
                GUI.enabled = affordable;
                if (Button(buy, L.T("Улучшить\n") + cost + L.T(" дет."), buyStyle)) game.Buy(stat);
                GUI.enabled = true;
                buyStyle.fontSize = font;
            }

            if (ButtonColumn(area, top + 4f * rowHeight + 3f * gap + 14f * unit, new[] { L.T("НАЗАД") }) == 0) game.Open(Page.Menu);
        }

        Art PauseArt => game.Sim.Mode == GameMode.Campaign ? Art.Menu : Art.Arena;

        void DrawSettings()
        {
            DrawArt(game.Paused ? PauseArt : Art.Menu);
            float textWidth = PlateWidth - Pad * 2f;
            string help = L.T("Слева джойстик, справа способность танка. Танк стреляет сам по врагам на линии ствола");
            float helpHeight = TextHeight(help, plateText, textWidth);
            float buttons = ColumnHeight(5, ButtonHeight, 10f * unit);
            float inner = helpHeight + 12f * unit + 22f * unit + 6f * unit + 44f * unit + 16f * unit + buttons;
            float total = 84f * unit + inner + Pad * 2f;
            float y = Mathf.Max(SafeRect().y + 8f * unit, (Screen.height - total) / 2f);

            DrawHeading(y, L.T("Настройки"), Paper);
            Rect area = DrawPlate(y + 84f * unit, inner);
            GUI.Label(new Rect(area.x, area.y, area.width, helpHeight), help, plateText);
            float pickerY = area.y + helpHeight + 12f * unit;
            GUI.Label(new Rect(area.x, pickerY, area.width, 22f * unit), L.T("Сложность (со следующего боя)"), plateText);
            DrawDifficultyPicker(area, pickerY + 28f * unit);

            string[] labels =
            {
                L.T("ЗВУК: ") + (game.Save.SoundOn ? L.T("ВКЛ") : L.T("ВЫКЛ")),
                L.T("ВИБРАЦИЯ: ") + (game.Save.VibrationOn ? L.T("ВКЛ") : L.T("ВЫКЛ")),
                L.T("ЯЗЫК: ") + L.Names[L.Lang],
                L.T("ОТЛАДКА"),
                L.T("НАЗАД")
            };
            switch (ButtonColumn(area, pickerY + 28f * unit + 44f * unit + 16f * unit, labels, 4))
            {
                case 0: game.SetSound(!game.Save.SoundOn); break;
                case 1: game.SetVibration(!game.Save.VibrationOn); break;
                case 2: game.NextLanguage(); break;
                case 3: game.Open(Page.Debug); break;
                case 4: game.CloseSettings(); break;
            }
        }

        /// <summary>For testing and showing the game: opens everything, gives parts, shows the frame rate, wipes the save.</summary>
        void DrawDebug()
        {
            DrawArt(game.Paused ? PauseArt : Art.Menu);
            float buttons = ColumnHeight(5, ButtonHeight, 10f * unit);
            float inner = 22f * unit + 14f * unit + buttons;
            float y = Mathf.Max(SafeRect().y + 8f * unit, (Screen.height - 84f * unit - inner - Pad * 2f) / 2f);

            DrawHeading(y, L.T("ОТЛАДКА"), Paper);
            Rect area = DrawPlate(y + 84f * unit, inner);
            string state = L.T("Уровни ") + (game.Save.UnlockedLevel + 1) + "/" + Levels.All.Length + " · " + game.Save.Parts + L.T(" деталей") + " · v" + TankiGame.Version;
            GUI.Label(new Rect(area.x, area.y, area.width, 22f * unit), state, plateText);
            string[] labels =
            {
                L.T("ОТКРЫТЬ ВСЁ"),
                L.T("+500 ДЕТАЛЕЙ"),
                "FPS: " + (game.ShowFps ? L.T("ВКЛ") : L.T("ВЫКЛ")),
                L.T("СБРОСИТЬ ПРОГРЕСС"),
                L.T("НАЗАД")
            };
            switch (ButtonColumn(area, area.y + 36f * unit, labels, 4))
            {
                case 0: game.DebugUnlock(); break;
                case 1: game.DebugParts(); break;
                case 2: game.ToggleFps(); break;
                case 3: game.AskReset(); break;
                case 4: game.Open(Page.Settings); break;
            }
        }

        void DrawFps()
        {
            Rect safe = SafeRect();
            GUI.Label(new Rect(safe.x + 8f * unit, safe.yMax - 22f * unit, 80f * unit, 18f * unit), Mathf.RoundToInt(1f / Mathf.Max(Time.smoothDeltaTime, 0.001f)) + " FPS", label);
        }

        /// <summary>"Are you sure?" over whatever was on the screen; No is the main button.</summary>
        void DrawAsk()
        {
            DrawArt(game.Page == Page.Game ? PauseArt : Art.Menu);
            string text = L.T(game.AskText);
            float textHeight = TextHeight(text, plateText, PlateWidth - Pad * 2f);
            float inner = textHeight + 16f * unit + ButtonHeight;
            float y = Mathf.Max(SafeRect().y + 8f * unit, (Screen.height - 84f * unit - inner - Pad * 2f) / 2f);
            DrawHeading(y, L.T("Точно?"), Paper);
            Rect area = DrawPlate(y + 84f * unit, inner);
            GUI.Label(new Rect(area.x, area.y, area.width, textHeight), text, plateText);
            switch (ButtonRow(area, area.y + textHeight + 16f * unit, L.T("НЕТ"), L.T("ДА")))
            {
                case 0: game.Answer(false); break;
                case 1: game.Answer(true); break;
            }
        }

        void DrawDifficultyPicker(Rect area, float y)
        {
            string[] names = { L.T("Легко"), L.T("Нормально"), L.T("Тяжело") };
            float gap = 6f * unit;
            float width = (area.width - gap * 2f) / 3f;
            for (int i = 0; i < names.Length; i++)
            {
                bool chosen = (int)game.ChosenDifficulty == i;
                var box = new Rect(area.x + i * (width + gap), y, width, 44f * unit);
                quiet.fontSize = Mathf.RoundToInt(13 * unit);
                if (Button(box, names[i], chosen ? chosenTile : quiet)) game.ChooseDifficulty((Difficulty)i);
                quiet.fontSize = Mathf.RoundToInt(18 * unit);
            }
        }

        void DrawOverlay()
        {
            GameSim sim = game.Sim;
            if (game.Paused)
            {
                DrawPause();
                return;
            }

            bool assault = sim.Mode == GameMode.Assault;
            switch (sim.Phase)
            {
                case GamePhase.LevelCleared:
                    switch (DrawResult(Art.Victory, assault ? L.T("Крепость взята") : L.T("Уровень пройден"), sim.LevelName, new Color(1f, 0.9f, 0.66f), L.T("ДАЛЬШЕ"), L.T("В МЕНЮ"), "Lobby"))
                    {
                        case 0: game.ContinueToNextLevel(); break;
                        case 1: game.ToMenu(); break;
                        case 2: game.Lobby(); break;
                    }
                    break;
                case GamePhase.Victory when sim.Mode == GameMode.Tutorial:
                    string note = game.TutorialFirstWin ? L.T("+10 деталей за первое прохождение") : L.T("Ты всё помнишь. Удачи на рубеже!");
                    switch (DrawResult(Art.Victory, L.T("Обучение пройдено"), note, new Color(1f, 0.9f, 0.66f), L.T("КАМПАНИЯ"), L.T("В МЕНЮ"), "Lobby"))
                    {
                        case 0:
                            game.ToMenu();
                            game.Open(Page.LevelSelect);
                            break;
                        case 1: game.ToMenu(); break;
                        case 2: game.Lobby(); break;
                    }
                    break;
                case GamePhase.Victory:
                    string done = assault ? L.T("Все крепости взяты!") : L.T("Рубеж удержан!");
                    string where = assault ? L.T("Вражеские реакторы погашены") : L.T("Все 20 уровней пройдены");
                    switch (DrawResult(Art.Victory, done, where, new Color(1f, 0.9f, 0.66f), assault ? L.T("ВЫЖИВАНИЕ") : L.T("ШТУРМ"), L.T("В МЕНЮ"), "Lobby"))
                    {
                        case 0:
                            if (assault) game.StartSurvival();
                            else { game.ToMenu(); game.Open(Page.Assault); }
                            break;
                        case 1: game.ToMenu(); break;
                        case 2: game.Lobby(); break;
                    }
                    break;
                case GamePhase.GameOver:
                    string headline = sim.Lives <= 0 ? L.T("Танки закончились") : L.T("Реактор уничтожен");
                    switch (DrawResult(Art.Defeat, headline, sim.LevelName, new Color(1f, 0.54f, 0.47f), L.T("ЕЩЁ РАЗ"), L.T("ГАРАЖ"), L.T("В МЕНЮ"), "Lobby"))
                    {
                        case 0: game.Retry(); break;
                        case 1:
                            game.ToMenu();
                            game.Open(Page.Garage);
                            break;
                        case 2: game.ToMenu(); break;
                        case 3: game.Lobby(); break;
                    }
                    break;
                case GamePhase.WaveCleared:
                    DrawWaveChoice();
                    break;
            }
        }

        void DrawPause()
        {
            DrawArt(PauseArt);
            float textWidth = PlateWidth - Pad * 2f;
            string help = L.T("Слева джойстик, справа способность танка. Танк стреляет сам по врагам на линии ствола");
            float helpHeight = TextHeight(help, plateText, textWidth);
            float buttons = ColumnHeight(5, ButtonHeight, 10f * unit);
            float inner = helpHeight + 14f * unit + buttons;
            float y = Mathf.Max(SafeRect().y + 8f * unit, (Screen.height - 84f * unit - inner - Pad * 2f) / 2f);

            DrawHeading(y, L.T("Пауза"), Paper);
            Rect area = DrawPlate(y + 84f * unit, inner);
            GUI.Label(new Rect(area.x, area.y, area.width, helpHeight), help, plateText);
            switch (ButtonColumn(area, area.y + helpHeight + 14f * unit, new[] { L.T("ПРОДОЛЖИТЬ"), L.T("НАСТРОЙКИ"), L.T("НАЧАТЬ ЗАНОВО"), L.T("В МЕНЮ"), "Lobby" }))
            {
                case 0: game.TogglePause(); break;
                case 1: game.Open(Page.Settings); break;
                case 2: game.Retry(); break;
                case 3: game.ToMenu(); break;
                case 4: game.Lobby(); break;
            }
        }

        /// <summary>A result screen: headline, where it happened, three numbers, then buttons. Returns the pressed button.</summary>
        int DrawResult(Art picture, string headline, string where, Color colour, params string[] buttons)
        {
            DrawArt(picture);
            float tiles = 62f * unit;
            float buttonsHeight = ColumnHeight(buttons.Length, ButtonHeight, 10f * unit);
            bool won = (game.Sim.Phase == GamePhase.LevelCleared || game.Sim.Phase == GamePhase.Victory) && game.Sim.Mode != GameMode.Tutorial;
            float starsHeight = won ? 62f * unit : 0f;
            float inner = 22f * unit + 10f * unit + starsHeight + tiles + 14f * unit + buttonsHeight;
            float headlineHeight = 90f * unit;
            float y = Mathf.Max(SafeRect().y + 8f * unit, (Screen.height - headlineHeight - inner - Pad * 2f) / 2f);

            DrawHeading(y, headline, colour);
            Rect area = DrawPlate(y + headlineHeight, inner);
            GUI.Label(new Rect(area.x, area.y, area.width, 22f * unit), where, plateText);

            float top = area.y + 32f * unit;
            if (won)
            {
                // Stars won, with what each one was for.
                GameSim sim = game.Sim;
                DrawStars(new Rect(area.x, top + 2f * unit, area.width, 32f * unit), sim.StarsWon);
                string why = L.T("Победа") + (sim.LivesLost == 0 ? L.T(" · без потерь") : "")
                    + (sim.Time <= sim.ParTime ? L.T(" · быстрее ") : L.T(" · норма ")) + Mathf.RoundToInt(sim.ParTime) + L.T(" с");
                GUI.Label(new Rect(area.x, top + 36f * unit, area.width, 20f * unit), why, plateNote.alignment == TextAnchor.UpperLeft ? plateText : plateNote);
                top += starsHeight;
            }

            string[] values = { game.Sim.Score.ToString(), game.BestScore.ToString(), "+" + game.LastParts };
            string[] captions = { L.T("ОЧКИ"), L.T("РЕКОРД"), L.T("ДЕТАЛЕЙ") };
            float gap = 8f * unit;
            float width = (area.width - gap * 2f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                var box = new Rect(area.x + i * (width + gap), top, width, tiles);
                GUI.Box(box, GUIContent.none, row);
                GUI.Label(new Rect(box.x, box.y + 8f * unit, box.width, 28f * unit), values[i], valueText);
                GUI.Label(new Rect(box.x, box.y + 38f * unit, box.width, 16f * unit), captions[i], captionText);
            }

            float buttonsY = top + tiles + 14f * unit;
            return ButtonColumn(area, buttonsY, buttons);
        }

        void DrawWaveChoice()
        {
            GameSim sim = game.Sim;
            DrawArt(Art.Arena);
            float height = 70f * unit;
            float gap = 10f * unit;
            float inner = 22f * unit + 10f * unit + sim.Choices.Count * height + (sim.Choices.Count - 1) * gap;
            float y = Mathf.Max(SafeRect().y + 8f * unit, (Screen.height - 84f * unit - inner - Pad * 2f) / 2f);

            DrawHeading(y, L.T("Волна ") + sim.Wave + L.T(" отбита"), new Color(1f, 0.9f, 0.66f));
            Rect area = DrawPlate(y + 84f * unit, inner);
            GUI.Label(new Rect(area.x, area.y, area.width, 22f * unit), "+" + game.LastParts + L.T(" деталей. Выбери улучшение:"), plateText);

            for (int i = 0; i < sim.Choices.Count; i++)
            {
                RunUpgrade upgrade = sim.Choices[i];
                var box = new Rect(area.x, area.y + 32f * unit + i * (height + gap), area.width, height);
                if (Button(box, GUIContent.none, choice))
                {
                    game.ChooseUpgrade(upgrade);
                    return;
                }
                GUI.Label(new Rect(box.x + 14f * unit, box.y + 10f * unit, box.width - 20f * unit, 26f * unit), UpgradeName(upgrade), label);
                GUI.Label(new Rect(box.x + 14f * unit, box.y + 36f * unit, box.width - 24f * unit, 28f * unit), UpgradeNote(upgrade), plateNote);
            }
        }

        /// <summary>
        /// A panel drawing for nine-slice styles: vertical gradient, cut corners (all four or top-left and bottom-right),
        /// a thin rim, a light line along the top and a darker band along the bottom.
        /// </summary>
        static Texture2D MakePanel(int size, int cut, Color top, Color bottom, Color rim, int rimWidth, bool allCorners,
            float lift, float shade, int shadeRows)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            bool Inside(int x, int y, int inset)
            {
                // y counts from the bottom; fy from the top.
                int fy = size - 1 - y;
                if (x < inset || y < inset || x > size - 1 - inset || y > size - 1 - inset) return false;
                int c = cut + inset / 2;
                if (x + fy < c) return false;                         // top left
                if ((size - 1 - x) + y < c) return false;             // bottom right
                if (allCorners && ((size - 1 - x) + fy < c || x + y < c)) return false;
                return true;
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (!Inside(x, y, 0))
                    {
                        texture.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
                        continue;
                    }
                    Color colour = Color.Lerp(bottom, top, y / (size - 1f));
                    int fy = size - 1 - y;
                    if (fy < Mathf.Max(1, shadeRows / 2) + rimWidth && lift > 0f) colour = Color.Lerp(colour, new Color(1f, 0.9f, 0.8f, colour.a), lift);
                    if (y < shadeRows && shade > 0f) colour = Color.Lerp(colour, new Color(0.2f, 0.06f, 0.02f, colour.a), shade);
                    if (rim.a > 0f && !Inside(x, y, rimWidth)) colour = Color.Lerp(colour, new Color(rim.r, rim.g, rim.b, Mathf.Max(colour.a, rim.a)), rim.a > 0.5f ? 1f : 0.85f);
                    texture.SetPixel(x, y, colour);
                }
            }
            texture.Apply();
            return texture;
        }

        void Fill(Rect area, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, pixel);
            GUI.color = previous;
        }

        static void DrawCircle(Texture2D texture, Vector2 centre, float radius, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(centre.x - radius, centre.y - radius, radius * 2f, radius * 2f), texture);
            GUI.color = previous;
        }

        static Vector2 ToGui(Vector2 screen)
        {
            return new Vector2(screen.x, Screen.height - screen.y);
        }

        static Texture2D MakeArrow(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Texture rows start at the bottom, so the point of the arrow is at the top.
                    float rowsFromTop = size - y - 0.5f;
                    float width = rowsFromTop / size * size / 2f;
                    float alpha = Mathf.Clamp01(width - Mathf.Abs(x + 0.5f - size / 2f) + 0.5f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply();
            return texture;
        }

        static Texture2D MakeHeart(int size)
        {
            // The classic heart curve as a polygon; each pixel is coloured by its distance from the edge:
            // a dark rim, red getting lighter towards the top, and a shine on the left lobe.
            const int points = 160;
            var shape = new Vector2[points];
            float scale = size / 35f;
            for (int i = 0; i < points; i++)
            {
                float t = i * Mathf.PI * 2f / points;
                float hx = 16f * Mathf.Pow(Mathf.Sin(t), 3);
                float hy = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
                shape[i] = new Vector2(size / 2f + hx * scale, size / 2f + (hy + 2.5f) * scale);
            }

            var rim = new Color(0.42f, 0.03f, 0.1f);
            var low = new Color(0.72f, 0.07f, 0.17f);
            var high = new Color(1f, 0.33f, 0.42f);
            var shine = new Color(1f, 0.88f, 0.9f);
            float rimWidth = size * 0.045f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    bool inside = false;
                    float nearest = float.MaxValue;
                    for (int i = 0, j = points - 1; i < points; j = i++)
                    {
                        Vector2 a = shape[i], b = shape[j];
                        if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
                        Vector2 ab = b - a;
                        float along = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                        nearest = Mathf.Min(nearest, (a + ab * along - p).sqrMagnitude);
                    }
                    float depth = (inside ? 1f : -1f) * Mathf.Sqrt(nearest);
                    float alpha = Mathf.Clamp01(depth + 0.5f);
                    if (alpha <= 0f)
                    {
                        texture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float v = (float)y / size;
                    Color colour = Color.Lerp(low, high, Mathf.SmoothStep(0.15f, 0.85f, v));
                    float sx = (x - size * 0.33f) / (size * 0.1f);
                    float sy = (y - size * 0.66f) / (size * 0.065f);
                    if (sx * sx + sy * sy < 1f) colour = shine;
                    colour = Color.Lerp(rim, colour, Mathf.Clamp01(depth - rimWidth + 0.5f));
                    colour.a = alpha;
                    texture.SetPixel(x, y, colour);
                }
            }
            texture.Apply();
            return texture;
        }

        static Texture2D MakeCircle(int size, bool hollow)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float centre = (size - 1) / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Mathf.Sqrt((x - centre) * (x - centre) + (y - centre) * (y - centre)) / centre;
                    float alpha = Mathf.Clamp01((1f - distance) * centre);
                    if (hollow) alpha *= Mathf.Clamp01((distance - 0.88f) * centre);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply();
            return texture;
        }
    }
}
