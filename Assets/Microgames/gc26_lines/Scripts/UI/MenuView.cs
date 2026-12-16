using System;
using System.Collections.Generic;
using GC26.Lines.Core;
using GC26.Lines.View;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GC26.Lines.UI
{
    /// <summary>
    /// The start screen (GDD → Main menu; prototype's menu): 5 gently bobbing pieces, the "Glowcaps" title,
    /// "Line up five of a kind", and the buttons Continue (with the saved game's score), New game,
    /// How to play and Leaderboard, and a gear (Settings) in the top-right corner. Texts come from
    /// <see cref="Texts"/>. Sizes follow the prototype, in units of 1 % of the content width.
    /// </summary>
    public sealed class MenuView : MonoBehaviour
    {
        // Prototype sizes (cqw).
        const float PieceSize = 11f, PieceGap = 2f, DecoHeight = 13f, DecoMargin = 4f;
        const float VersionSize = 3f, VersionBottom = 2f; // the prototype's 3cqw text, 3cqw from the bottom
        const float LogoSize = 18f, LogoSizeRussian = 17f, TagSize = 4.2f, TagMargin = 2.5f; // "Грибочки" is a little wider
        const float ButtonHeight = 13.5f, ButtonGap = 3f, BrandToButtons = 12f, SidePadding = 10f;
        // L09: the Classic | Timed badges right above Continue (prototype: 12cqw discs, 3.6cqw names, 5cqw to Continue).
        const float BadgeDisc = 12f, BadgeText = 3.6f, BadgeGap = 8f, BadgesToButtons = 5f;
        static float BadgesHeight => BadgeDisc + 1.2f + BadgeText * 1.3f;
        const float FloatHeight = 0.14f, FloatHalfPeriod = 1.4f, FloatStagger = 0.17f;

        Canvas canvas;
        RectTransform root;
        readonly List<Image> deco = new List<Image>();
        TextMeshProUGUI logo, tagline, version;
        Image logoGlow;
        PillButton continueButton, newGame, howTo, leaderboard, settings, lobby;
        int? savedScore;
        float? savedTimeLeft;
        ModeBadges modes;
        BoardLayout layout;
        PieceSet pieces = PieceSet.Balls();

        public event Action ContinueClicked, NewGameClicked, HowToPlayClicked, LeaderboardClicked, SettingsClicked, LobbyClicked;
        /// <summary>5 quick taps on the version: open the Debug panel.</summary>
        public event Action DebugRequested;
        public const int DebugTaps = 5;
        public const float DebugTapGap = 1.5f; // seconds allowed between taps
        int versionTaps;
        float lastVersionTap = -10f;

        /// <summary>One tap on the version (tests too); the 5th quick one in a row asks for the Debug panel.</summary>
        public void TapVersion()
        {
            float now = Time.unscaledTime;
            versionTaps = now - lastVersionTap < DebugTapGap ? versionTaps + 1 : 1;
            lastVersionTap = now;
            if (versionTaps < DebugTaps) return;
            versionTaps = 0;
            DebugRequested?.Invoke();
        }
        /// <summary>L09: a mode badge was tapped (true: Timed).</summary>
        public event Action<bool> ModeChosen;
        public ModeBadges Modes => modes;

        public PillButton ContinueButton => continueButton;
        public PillButton NewGameButton => newGame;
        public PillButton HowToPlayButton => howTo;
        public PillButton LeaderboardButton => leaderboard;
        public PillButton SettingsButton => settings;
        public PillButton LobbyButton => lobby;
        public string Tagline => tagline.text;
        public bool IsShowing => gameObject.activeSelf;

        /// <summary>The title and the version at the bottom, as shown (tests).</summary>
        public string TitleText => logo.text;
        public string VersionText => version.text;
        public RectTransform VersionRect => version.rectTransform;

        public static MenuView Create(Camera camera)
        {
            var go = new GameObject("Menu");
            var menu = go.AddComponent<MenuView>();
            menu.Build(camera);
            return menu;
        }

        void Build(Camera camera)
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 5f;
            canvas.sortingOrder = 20;
            gameObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            gameObject.AddComponent<GraphicRaycaster>();
            root = (RectTransform)transform;

            for (int i = 0; i < 5; i++)
            {
                var img = NewRect("Piece " + i).gameObject.AddComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
                deco.Add(img);
            }
            logo = NewText("Title", "", Palette.Text);
            tagline = NewText("Tagline", "", Palette.SoftText);
            // The game's version, small and quiet at the very bottom (like the prototype's).
            version = NewText("Version", Game.LinesVersion.Label, new Color(Palette.SoftText.r, Palette.SoftText.g, Palette.SoftText.b, 0.6f));
            version.fontStyle = FontStyles.Normal;
            // 5 quick taps on the version open the hidden Debug panel (GDD → Debug panel).
            version.raycastTarget = true;
            var versionButton = version.gameObject.AddComponent<Button>();
            versionButton.transition = Selectable.Transition.None;
            versionButton.targetGraphic = version;
            versionButton.onClick.AddListener(TapVersion);
            UiFonts.UseDisplay(logo);
            UiFonts.UseBold(tagline); // the line under the title is read: Nunito, like the prototype (only the title is the magic font)
            logo.color = Color.white;
            logo.enableVertexGradient = true;
            logo.colorGradient = new VertexGradient(Palette.TitleTop, Palette.TitleTop, Palette.TitleBottom, Palette.TitleBottom);
            // A soft warm light behind the title (the prototype's glow), drawn before the letters.
            logoGlow = NewRect("Title glow").gameObject.AddComponent<Image>();
            logoGlow.sprite = SpriteFactory.SoftDisc();
            logoGlow.color = Palette.TitleGlow;
            logoGlow.raycastTarget = false;
            logoGlow.transform.SetSiblingIndex(logo.transform.GetSiblingIndex());

            modes = ModeBadges.Create(root, sideLabels: false);
            modes.Chosen += timed => ModeChosen?.Invoke(timed);
            continueButton = PillButton.Create(root, "", primary: true);
            newGame = PillButton.Create(root, "");
            howTo = PillButton.Create(root, "");
            leaderboard = PillButton.Create(root, "");
            settings = PillButton.CreateIcon(root, SpriteFactory.GearIcon(), "Settings");
            settings.MakeNav(PillButton.GearIconSize); // just the blue-grey gear, like the house on the game screen
            settings.Clicked += () => SettingsClicked?.Invoke();
            lobby = PillButton.CreateLobby(root);
            lobby.TextUnits = LobbyText;
            lobby.Clicked += () => LobbyClicked?.Invoke();
            RefreshTexts();
            continueButton.Clicked += () => ContinueClicked?.Invoke();
            newGame.Clicked += () => NewGameClicked?.Invoke();
            howTo.Clicked += () => HowToPlayClicked?.Invoke();
            leaderboard.Clicked += () => LeaderboardClicked?.Invoke();
        }

        // Lobby: top left, opposite the gear, 12 units tall (team rule 9: at least 120 px on 1080), 4-unit letters.
        const float LobbyText = 4f, LobbyPad = 4f, LobbyIconAndGap = 4.6f + 1.6f;

        void PlaceLobby()
        {
            float u = layout.Unit;
            var corner = layout.BackButton; // the house's place on the game screen: same top and side margins
            float width = lobby.WidthForText(u, LobbyPad) + LobbyIconAndGap * u;
            lobby.Place(new Rect(corner.x, corner.y, width, corner.height), u);
        }

        /// <summary>Places everything for the screen, centred in the safe area as one block.</summary>
        public void ApplyLayout(BoardLayout screen)
        {
            layout = screen;
            float u = screen.Unit;
            var safe = screen.SafeArea;
            float contentLeft = safe.x + (safe.width - 100f * u) / 2f;
            float left = contentLeft + SidePadding * u, width = (100f - 2f * SidePadding) * u;

            float brandH = DecoHeight + DecoMargin + LogoSize * 0.95f + TagMargin + TagSize * 1.3f;
            var buttons = MenuButtons();
            float buttonsH = BadgesHeight + BadgesToButtons + buttons.Count * ButtonHeight + (buttons.Count - 1) * ButtonGap;
            float total = (brandH + BrandToButtons + buttonsH) * u;
            float top = safe.center.y + total / 2f;

            // Pieces, bottom-aligned in their row and centred.
            float rowWidth = 5f * PieceSize * u + 4f * PieceGap * u;
            float pieceY = top - DecoHeight * u;
            restPositions.Clear();
            for (int i = 0; i < deco.Count; i++)
            {
                Place(deco[i].rectTransform, safe.center.x - rowWidth / 2f + i * (PieceSize + PieceGap) * u, pieceY, PieceSize * u, PieceSize * u);
                restPositions.Add(deco[i].rectTransform.anchoredPosition);
            }

            float logoTop = top - (DecoHeight + DecoMargin) * u;
            logo.fontSize = LogoFontSize() * u;
            Place(logo.rectTransform, left, logoTop - LogoSize * 0.95f * u, width, LogoSize * 0.95f * u);
            float glowWidth = 70f * u, glowHeight = LogoSize * 1.6f * u;
            Place(logoGlow.rectTransform, safe.center.x - glowWidth / 2f, logoTop - LogoSize * 0.95f * u / 2f - glowHeight / 2f, glowWidth, glowHeight);
            tagline.fontSize = TagSize * u;
            float tagTop = logoTop - (LogoSize * 0.95f + TagMargin) * u;
            Place(tagline.rectTransform, left, tagTop - TagSize * 1.3f * u, width, TagSize * 1.3f * u);
            version.fontSize = VersionSize * u;
            // A small tap area around the text (not the whole bottom row), a little taller than the letters.
            Place(version.rectTransform, safe.center.x - 15f * u, safe.y + (VersionBottom - 1.5f) * u, 30f * u, (VersionSize * 1.3f + 3f) * u);

            float y = top - (brandH + BrandToButtons) * u;
            modes.Place(new Vector2(safe.center.x, y - BadgesHeight * u / 2f), u, BadgeDisc, BadgeText, BadgeGap);
            y -= (BadgesHeight + BadgesToButtons) * u;
            foreach (var b in buttons)
            {
                y -= ButtonHeight * u;
                b.Place(new Rect(left, y, width, ButtonHeight * u), u);
                y -= ButtonGap * u;
            }
            settings.Place(screen.SettingsButton, u);
            PlaceLobby();
            moveProgress = 1f; // a new layout ends any slide: the buttons are where they belong
            clockPlaced = false; // Continue's stopwatch follows the new text size
            if (IsShowing) AdvanceFloating(0f);
        }

        // The menu's buttons. With no game to go back to, Continue moves under Leaderboard, invisible: the buttons
        // below it move up into its place and the empty slot is at the bottom, so the title and the mode badges
        // never move when Classic has a game and Timed doesn't (GDD → Main menu, Dec 16, 2026).
        readonly System.Collections.Generic.List<PillButton> shownButtons = new System.Collections.Generic.List<PillButton>();
        System.Collections.Generic.List<PillButton> MenuButtons()
        {
            shownButtons.Clear();
            if (ContinueShown) shownButtons.Add(continueButton);
            shownButtons.Add(newGame);
            shownButtons.Add(howTo);
            shownButtons.Add(leaderboard);
            if (!ContinueShown) shownButtons.Add(continueButton); // the invisible empty slot
            return shownButtons;
        }

        // When the mode changes on the menu (prototype: 0.25 s, ease-out), New game, How to play and Leaderboard
        // slide to their new places and a returning Continue fades in from 96 % size; it goes at once. Arriving at
        // the menu shows everything as it is.
        const float ButtonsMoveSeconds = 0.25f, ContinueHiddenScale = 0.96f;
        float continueTarget = 1f;
        bool onScreen; // between Show and Hide: only then do the buttons move
        float moveProgress = 1f;
        readonly Vector2[] moveFrom = new Vector2[3], moveTo = new Vector2[3];
        PillButton[] movingButtons;
        PillButton[] MovingButtons => movingButtons ??= new[] { newGame, howTo, leaderboard };

        /// <summary>Whether Continue is on show (with no game it is an invisible slot under Leaderboard).</summary>
        public bool ContinueShown => continueTarget > 0f;

        void SetContinueShown(bool shown, bool animate)
        {
            bool changes = ContinueShown != shown;
            continueTarget = shown ? 1f : 0f;
            ApplyContinueFade(shown && animate && changes ? 0f : continueTarget);
            if (!changes || layout.Unit <= 0f) return;
            var moving = MovingButtons;
            for (int i = 0; i < moving.Length; i++) moveFrom[i] = ((RectTransform)moving[i].transform).anchoredPosition;
            ApplyLayout(layout); // the new order
            for (int i = 0; i < moving.Length; i++) moveTo[i] = ((RectTransform)moving[i].transform).anchoredPosition;
            moveProgress = animate ? 0f : 1f;
            AdvanceButtons(0f);
        }

        void ApplyContinueFade(float visibility)
        {
            continueButton.Visibility = visibility;
            float s = Mathf.Lerp(ContinueHiddenScale, 1f, visibility);
            continueButton.transform.localScale = new Vector3(s, s, 1f);
        }

        /// <summary>Moves the buttons' slide and Continue's fade on by <paramref name="seconds"/> (every frame; tests call it directly).</summary>
        public void AdvanceButtons(float seconds)
        {
            float v = continueButton.Visibility;
            if (!Mathf.Approximately(v, continueTarget))
                ApplyContinueFade(Mathf.MoveTowards(v, continueTarget, seconds / ButtonsMoveSeconds));
            if (moveProgress >= 1f && seconds > 0f) return;
            moveProgress = Mathf.Min(1f, moveProgress + seconds / ButtonsMoveSeconds);
            float eased = 1f - (1f - moveProgress) * (1f - moveProgress);
            var moving = MovingButtons;
            for (int i = 0; i < moving.Length; i++)
                ((RectTransform)moving[i].transform).anchoredPosition = Vector2.LerpUnclamped(moveFrom[i], moveTo[i], eased);
        }

        /// <summary>Puts every text in the current language (<see cref="Texts"/>).</summary>
        static float LogoFontSize() => Texts.Current == Language.Russian ? LogoSizeRussian : LogoSize;

        public void RefreshTexts()
        {
            logo.text = Texts.Get("title");
            if (layout.Unit > 0f) logo.fontSize = LogoFontSize() * layout.Unit;
            tagline.text = Texts.Get("tagline");
            newGame.SetText(Texts.Get("newGame"));
            modes.RefreshTexts();
            howTo.SetText(Texts.Get("howToPlay"));
            leaderboard.SetText(Texts.Get("leaderboard"));
            lobby.SetText(Texts.Get("lobby"));
            if (layout.Unit > 0f) PlaceLobby();
            // L18: the time left gets the game clock's stopwatch icon (an image placed in the gap before it).
            string time = savedTimeLeft.HasValue ? " · <space=0.95em>" + ClockText(savedTimeLeft.Value) : "";
            clockPlaced = false;
            continueButton.SetText(savedScore.HasValue
                ? $"{Texts.Get("continue")} <size=78%><alpha=#BF>· {Texts.Get("scoreShort")} {savedScore.Value}{time}<alpha=#FF></size>"
                : Texts.Get("continue"));
        }

        /// <summary>
        /// Shows the menu. <paramref name="savedScore"/> is the unfinished game's score, or null when there is
        /// none: then Continue's place goes to the buttons below it (the empty slot is under Leaderboard) and
        /// New game is the gold main button, so the menu always has exactly one.
        /// </summary>
        public void Show(int? savedScore, PieceSet pieceSet, bool timed = false, float? timeLeft = null)
        {
            pieces = pieceSet ?? PieceSet.Balls();
            this.savedScore = savedScore;
            savedTimeLeft = savedScore.HasValue && timed ? timeLeft : null;
            modes.SetChosen(timed);
            continueButton.Interactable = savedScore.HasValue;
            SetContinueShown(savedScore.HasValue, animate: onScreen && IsShowing);
            onScreen = true;
            newGame.SetPrimary(!savedScore.HasValue);
            RefreshTexts();
            var colors = BallColors.All;
            for (int i = 0; i < deco.Count; i++) deco[i].sprite = pieces.SpriteFor(colors[i]);
            gameObject.SetActive(true);
            PlaceContinueClock(); // L18: the stopwatch before the time
            StopFloating(); // start from the bottom
        }

        Image continueClock;
        bool clockPlaced;

        /// <summary>Whether Continue shows the stopwatch next to the time (tests).</summary>
        public bool ContinueClockShowing => continueClock != null && continueClock.enabled;

        void LateUpdate()
        {
            if (!clockPlaced) PlaceContinueClock();
        }

        // Puts the stopwatch right before the time's first digit, on the text's line.
        void PlaceContinueClock()
        {
            clockPlaced = true;
            if (continueClock == null)
            {
                continueClock = new GameObject("Stopwatch", typeof(RectTransform)).AddComponent<Image>();
                continueClock.rectTransform.SetParent(continueButton.Label.rectTransform, false);
                continueClock.sprite = SpriteFactory.StopwatchIcon();
                continueClock.preserveAspect = true;
                continueClock.raycastTarget = false;
            }
            var label = continueButton.Label;
            continueClock.enabled = false;
            if (!savedTimeLeft.HasValue) return;
            label.ForceMeshUpdate();
            string parsed = label.GetParsedText(), time = ClockText(savedTimeLeft.Value);
            int index = parsed.LastIndexOf(time, System.StringComparison.Ordinal);
            if (index < 0 || index >= label.textInfo.characterCount) return;
            var c = label.textInfo.characterInfo[index];
            float size = c.pointSize * 0.85f;
            var rt = continueClock.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = new Vector2(c.bottomLeft.x - 0.12f * size, (c.bottomLeft.y + c.topLeft.y) / 2f);
            continueClock.color = label.color * new Color(1f, 1f, 1f, 0.75f);
            continueClock.enabled = continueButton.Interactable;
        }

        /// <summary>The time left on a clock as m:ss, rounded up (1.2 s left shows 0:02).</summary>
        public static string ClockText(float seconds)
        {
            int s = Mathf.CeilToInt(Mathf.Max(0f, seconds) - 1e-4f);
            return (s / 60) + ":" + (s % 60).ToString("00");
        }

        public void Hide()
        {
            StopFloating();
            onScreen = false;
            gameObject.SetActive(false);
        }

        /// <summary>Greys out the How to play and Leaderboard buttons until those screens exist.</summary>
        public void SetSecondaryScreensAvailable(bool howToPlay, bool leaderboardScreen)
        {
            howTo.Interactable = howToPlay;
            leaderboard.Interactable = leaderboardScreen;
        }

        // The pieces bob up and down one after another (prototype: 1.4 s each way, 0.17 s apart). The motion
        // follows a clock rather than restarting animations, so refreshing the layout can't freeze it.
        float floatClock;
        readonly List<Vector2> restPositions = new List<Vector2>();

        void Update()
        {
            if (!IsShowing) return;
            AdvanceFloating(Time.deltaTime);
            AdvanceButtons(Time.unscaledDeltaTime);
        }

        /// <summary>Moves the bobbing on by <paramref name="seconds"/> (called every frame; tests call it directly).</summary>
        public void AdvanceFloating(float seconds)
        {
            floatClock += seconds;
            if (restPositions.Count != deco.Count) return;
            float height = FloatHeight * PieceSize * layout.Unit;
            for (int i = 0; i < deco.Count; i++)
            {
                float t = floatClock - i * FloatStagger;
                float rise = t <= 0f ? 0f : Easing.Evaluate(Ease.InOutSine, Mathf.PingPong(t / FloatHalfPeriod, 1f));
                deco[i].rectTransform.anchoredPosition = restPositions[i] + Vector2.up * (height * rise);
            }
        }

        void StopFloating()
        {
            floatClock = 0f;
            for (int i = 0; i < restPositions.Count && i < deco.Count; i++)
                deco[i].rectTransform.anchoredPosition = restPositions[i];
        }

        RectTransform NewRect(string name)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(root, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            return rt;
        }

        TextMeshProUGUI NewText(string name, string text, Color color)
        {
            var tmp = NewRect(name).gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.color = color;
            tmp.fontStyle = FontStyles.Bold;
            UiFonts.UseBody(tmp);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;
            return tmp;
        }

        static void Place(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, height);
        }
    }
}
