using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GC26.Towerdefence
{
    /// <summary>
    /// Walks the player through the tutorial level (LevelData.isTutorial) one step at a time. A step moves on when
    /// the player has done it, or pressed NEXT where there is only something to read. The wave is held back until
    /// the player has built a tower and seen the crystals and the road.
    /// Corners close in on what the step is about and the rest of the screen goes dark; while the player has to see
    /// the field (a fight, building) an arrow points at it instead.
    /// </summary>
    public class TutorialGuide : MonoBehaviour
    {
        [SerializeField] LevelFlow level;
        [SerializeField] BuildManager build;
        [SerializeField] BuildMenuView menu;
        [SerializeField] LevelHud hud;
        [SerializeField] EnemyPath path;

        [Header("Look")]
        [Tooltip("Art/Own/32px/UI_Tutorial, 32x32 frames: NEXT, text box, corners, arrow up-left, arrow up. " +
                 "Without it the tutorial is off.")]
        [SerializeField] Texture2D sheet;
        [Tooltip("Canvas units per pixel of the drawings.")]
        [SerializeField, Min(1)] int pixelScale = 6;
        [Tooltip("How dark the screen gets around the corners.")]
        [SerializeField, Range(0f, 1f)] float dimming = 0.6f;
        [Tooltip("Seconds the corners take to close in.")]
        [SerializeField, Min(0.05f)] float closeInSeconds = 0.4f;

        [Header("Steps")]
        [Tooltip("Slot the first step points at (index in the level's slots).")]
        [SerializeField, Min(0)] int firstSlot;
        [Tooltip("Seconds the text shown over a fight stays (the first enemy in the base).")]
        [SerializeField, Min(1f)] float lookSeconds = 6f;

        enum Step { Off, Intro, Plan, Base, TapSlot, PickTower, Crystals, Road, PressGo, TowersShoot, TowerMenu, WaitWave,
            // Lessons between waves, see BetweenWaves.
            WaveBonus, FreeSquare, TowerTour, BuildOther, ChooseTower, TowerTarget, SellTower, SellWhen, Ready }

        Step _step = Step.Off;
        float _stepTime;
        int _tour;             // tower button the tour is at
        bool _leakShown;       // the "enemy got in" text is shown once per start of the level
        float _leakTime;       // seconds it still stays
        Canvas _canvas;
        CanvasScaler _scaler;
        RectTransform _canvasRect;
        RectTransform _box;
        TMP_Text _text;
        Image _corners;
        readonly Image[] _dim = new Image[4]; // left, right, below and above the corners
        Image _arrow;
        Sprite _arrowUp, _arrowDiagonal;
        GameObject _blocker; // keeps taps off the field while there is only something to read
        GameObject _next;
        bool _nextPressed;
        float _focusTime;    // since the corners started to close in
        readonly List<Sprite> _owned = new();

        /// <summary>How a step points at its target.</summary>
        enum Focus { None, Corners, Arrow }

        void OnEnable()
        {
            if (level == null) return;
            level.LevelBegun += OnLevelBegun;
            level.LevelClosed += Stop;
            level.EnemyLeaked += OnEnemyLeaked;
        }

        void OnDisable()
        {
            if (level == null) return;
            level.LevelBegun -= OnLevelBegun;
            level.LevelClosed -= Stop;
            level.EnemyLeaked -= OnEnemyLeaked;
            Stop();
        }

        /// <summary>The first enemy to reach the base: says what happened, over the text of the current step.</summary>
        void OnEnemyLeaked(EnemyUnit enemy)
        {
            if (_step == Step.Off || _leakShown) return;
            _leakShown = true;
            _leakTime = lookSeconds;
        }

        void OnLevelBegun()
        {
            if (level.Data != null && level.Data.isTutorial && sheet != null)
            {
                if (_canvas == null) BuildUi();
                level.HoldWaves = true;
                if (hud != null) hud.HideHints = true;
                _leakShown = false;
                _leakTime = 0f;
                Go(Step.Intro);
            }
            else Stop();
        }

        void Stop()
        {
            if (level != null) level.HoldWaves = false;
            if (hud != null) hud.HideHints = false;
            if (path != null) path.ShowRouteNow = false;
            _step = Step.Off;
            ShowHudParts();
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        void Go(Step step)
        {
            _step = step;
            _stepTime = 0f;
            _focusTime = 0f;
            _nextPressed = false;
            ShowHudParts();
        }

        /// <summary>Each part of the HUD appears with the step that is about it and stays from then on.</summary>
        void ShowHudParts()
        {
            if (hud == null) return;
            bool off = _step == Step.Off;
            hud.ShowStats = off || _step >= Step.Crystals;
            hud.ShowWave = off || _step >= Step.PressGo;
            hud.ShowSpeed = off || _step >= Step.TowersShoot;
        }

        void Update()
        {
            if (_step == Step.Off || _canvas == null) return;
            bool hidden = level.IsOver || Time.timeScale == 0f || (hud != null && hud.IsPaused);
            _canvas.gameObject.SetActive(!hidden);
            if (hidden) return;
            // Same scaling rule as the HUD: the short side of the screen is 1080 reference pixels.
            bool portrait = GameView.IsPortrait;
            _scaler.referenceResolution = portrait ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
            _scaler.matchWidthOrHeight = portrait ? 0f : 1f;
            _stepTime += Time.unscaledDeltaTime;
            _focusTime += Time.unscaledDeltaTime;
            string text = "";
            Rect? target = null;
            var focus = Focus.Corners;
            bool read = false; // only something to read: NEXT moves on, the field takes no taps
            if (_step >= Step.WaveBonus && level.State == LevelState.Wave) Go(Step.WaitWave); // started: the lesson is over
            switch (_step)
            {
                case Step.Intro:
                    text = "Welcome to the SIMULATION! This is a training level: try everything here, mistakes cost nothing";
                    read = true;
                    if (_nextPressed) Go(Step.Plan);
                    break;
                case Step.Plan:
                    text = "Here is what will happen: enemies come in waves and walk to your base. You build towers to stop them. Survive every wave and you win";
                    read = true;
                    if (_nextPressed) Go(Step.Base);
                    break;
                case Step.Base:
                    text = "This is your base. Every enemy that gets in takes a life. No lives left and you lose";
                    target = BaseTarget();
                    read = true;
                    if (_nextPressed) Go(Step.TapSlot);
                    break;
                case Step.TapSlot:
                    text = "Towers protect the base. Tap the grey square to build one";
                    if (build.SlotCount > 0) target = WorldTarget(build.SlotPosition(Mathf.Min(firstSlot, build.SlotCount - 1)), 0.6f);
                    if (build.HasAnyTower) Go(Step.Crystals);
                    else if (build.MenuOpen && !build.MenuOnTower) Go(Step.PickTower);
                    break;
                case Step.PickTower:
                    text = "Start with the " + Archer + ". The number under a tower is its price. Grey tower: not enough crystals";
                    target = TowerButton(0);
                    if (build.HasAnyTower) Go(Step.Crystals);
                    else if (!build.MenuOpen) Go(Step.TapSlot);
                    break;
                case Step.Crystals:
                    text = "Your crystals and your lives. Towers cost crystals. Every enemy you destroy gives you more";
                    target = UiTarget(hud != null ? hud.StatsRect : null);
                    read = true;
                    if (_nextPressed) Go(Step.Road);
                    break;
                case Step.Road:
                    text = "Enemies follow these dots to your base. Build your towers close to the road";
                    path.ShowRouteNow = true;
                    read = true;
                    if (_nextPressed) Go(Step.PressGo);
                    break;
                case Step.PressGo:
                    text = "Ready? Press GO and the enemies will come";
                    level.HoldWaves = false;
                    target = UiTarget(hud != null ? hud.StartButtonRect : null);
                    if (level.State == LevelState.Wave)
                    {
                        path.ShowRouteNow = false;
                        Go(Step.TowersShoot);
                    }
                    break;
                case Step.TowersShoot:
                    text = "Towers shoot by themselves. Tap your tower to see what it can do";
                    focus = Focus.Arrow;
                    if (build.FirstTowerPosition is { } tower) target = WorldTarget(tower, 0.7f);
                    if (build.MenuOnTower) Go(Step.TowerMenu);
                    else if (level.State == LevelState.Build) Go(Step.WaitWave);
                    break;
                case Step.TowerMenu:
                    var open = build.MenuTower;
                    if (open == null || !open.CanUpgrade || build.CanPay(open.UpgradeCost))
                        text = "Tap Upgrade to make the tower stronger: more damage, longer range. Tap anywhere else to close";
                    else if (open.Data.displayName != "Archer")
                        text = "Towers can be upgraded. You did not start with the " + Archer + ", so you do not have enough crystals for it yet. Tap anywhere else to close";
                    else
                        text = "Towers can be upgraded, but you do not have enough crystals for it yet. Tap anywhere else to close";
                    if (!build.MenuOnTower || level.State == LevelState.Build) Go(Step.WaitWave);
                    break;
                case Step.WaitWave: // nothing to say until the wave is over; the next lesson needs the menu closed
                    if (level.State != LevelState.Build) break;
                    if (build.MenuOpen) text = "The wave is over! Tap anywhere else to close the menu";
                    else Go(BetweenWaves);
                    break;
                case Step.WaveBonus:
                    text = CanBuildAny()
                        ? "Well done! Every wave you clear gives you bonus crystals, and each next one gives more. Build another tower, then press GO"
                        : "Well done! Every wave you clear gives you bonus crystals, and each next one gives more. Not enough for a new tower yet, so press GO";
                    target = UiTarget(hud != null ? hud.StartButtonRect : null);
                    focus = Focus.Arrow;
                    break;

                // Before wave 3: the other towers.
                case Step.FreeSquare:
                    text = "Every tower has its own job. Tap a free square to see them all";
                    if (build.FirstFreeSlotPosition is { } free) target = WorldTarget(free, 0.6f);
                    else Go(Step.Ready);
                    focus = Focus.Arrow;
                    if (build.MenuOpen && !build.MenuOnTower)
                    {
                        _tour = 0;
                        Go(Step.TowerTour);
                    }
                    break;
                case Step.TowerTour:
                    if (_nextPressed)
                    {
                        _tour++;
                        Go(Step.TowerTour);
                    }
                    if (_tour >= build.Towers.Count || !build.MenuOpen)
                    {
                        Go(build.MenuOpen ? Step.BuildOther : Step.FreeSquare);
                        break;
                    }
                    text = TowerJob(build.Towers[_tour]);
                    target = TowerButton(_tour);
                    read = true;
                    break;
                case Step.BuildOther:
                    int slowing = SlowingTower();
                    bool advised = slowing >= 0 && build.CanAfford(build.Towers[slowing]);
                    text = advised
                        ? "Build one! Try " + Frost + " next to your other towers: " + Slow("slow") + " enemies stay under fire longer"
                        : "Build the one you like, or save your crystals for a stronger tower";
                    if (advised) target = TowerButton(slowing);
                    focus = Focus.Arrow;
                    if (!build.MenuOpen) Go(Step.Ready);
                    break;

                // Before wave 4: who to shoot.
                case Step.ChooseTower:
                    text = "A strong enemy is coming! Your towers can choose who to shoot. Tap a tower";
                    if (build.FirstTowerPosition is { } chooser) target = WorldTarget(chooser, 0.7f);
                    else Go(Step.Ready);
                    focus = Focus.Arrow;
                    if (build.MenuOnTower) Go(Step.TowerTarget);
                    break;
                case Step.TowerTarget:
                    text = "Target: who the tower shoots. You do not have to change it, it depends on the tower. First suits most of them, Strongest suits the " + Sniper + ". Tap anywhere else to close";
                    target = UiTarget(menu.ButtonRect(2)); // BuildManager: Upgrade, Sell, Target
                    focus = Focus.Arrow;
                    if (!build.MenuOnTower) Go(Step.Ready);
                    break;

                // Before wave 5: when selling pays off.
                case Step.SellTower:
                    text = "No free squares, but you want a stronger tower? You can sell an old one to make room. Tap a tower";
                    if (build.FirstTowerPosition is { } old) target = WorldTarget(old, 0.7f);
                    else Go(Step.Ready);
                    focus = Focus.Arrow;
                    if (build.MenuOnTower) Go(Step.SellWhen);
                    break;
                case Step.SellWhen:
                    text = "Sell returns only half of what you spent. You do not have to sell: if your defense holds, keep your towers. Tap anywhere else to close";
                    target = UiTarget(menu.ButtonRect(1));
                    focus = Focus.Arrow;
                    if (!build.MenuOnTower) Go(Step.Ready);
                    break;

                case Step.Ready:
                    text = level.CurrentWave >= level.TotalWaves - 1
                        ? "The last wave! Press GO, stop the enemies and you win"
                        : "Press GO when you are ready";
                    target = UiTarget(hud != null ? hud.StartButtonRect : null);
                    focus = Focus.Arrow;
                    break;
            }
            // Between waves GO waits for the lesson to end and the menu to close.
            if (level.CurrentWave > 0)
                level.HoldWaves = build.MenuOpen || (_step != Step.WaveBonus && _step != Step.Ready);
            if (level.State != LevelState.Wave) _leakTime = 0f; // a lesson is not covered by it
            if (_leakTime > 0f)
            {
                _leakTime -= Time.unscaledDeltaTime;
                text = "An enemy got into the base: you lost a life! Build or upgrade towers to stop the others";
                target = BaseTarget();
                focus = Focus.Arrow;
                read = false;
            }

            Show(text, target, focus, read);
        }

        /// <summary>The lesson after each wave of the tutorial level.</summary>
        Step BetweenWaves => level.CurrentWave switch
        {
            1 => Step.WaveBonus,
            2 => Step.FreeSquare,
            3 => Step.ChooseTower,
            4 => Step.SellTower,
            _ => Step.Ready,
        };

        // Colors in the texts: the tower's button in the build menu (Menu_Build), lighter so it reads on the grey box;
        // an effect has the color of its tower.
        static string Paint(string word, string hex) => $"<color=#{hex}>{word}</color>";
        static string Slow(string word) => Paint(word, "3FF5E6");
        static readonly string Archer = Paint("Archer", "B9F06E");
        static readonly string Cannon = Paint("Cannon", "FF8A80");
        static readonly string Frost = Paint("Frost", "3FF5E6");
        static readonly string Tesla = Paint("Tesla", "E3EB20");
        static readonly string Sniper = Paint("Sniper", "D9A6FF");

        bool CanBuildAny()
        {
            if (!build.HasFreeSlot) return false;
            foreach (var tower in build.Towers)
                if (tower != null && build.CanAfford(tower)) return true;
            return false;
        }

        static string TowerJob(TowerData tower) => tower == null ? "" : tower.displayName switch
        {
            "Archer" => Archer + ": cheap but weak. Good when your defense slips and you must finish an enemy fast",
            "Cannon" => Cannon + ": hits a whole group, but cannot shoot flying enemies",
            "Frost" => Frost + ": little damage, but it " + Slow("slows") + " enemies down",
            "Tesla" => Tesla + ": its " + Paint("lightning", "E3EB20") + " jumps to enemies standing close together",
            "Sniper" => Sniper + ": shoots far and hard, but slowly. Best against strong enemies",
            _ => tower.displayName,
        };

        /// <summary>The tower that slows enemies, by its place in the build menu; -1 = none.</summary>
        int SlowingTower()
        {
            for (int i = 0; i < build.Towers.Count; i++)
                if (build.Towers[i] != null && build.Towers[i].slowAmount > 0f) return i;
            return -1;
        }

        // --- targets in canvas coordinates ---

        Rect? BaseTarget() => path != null ? WorldTarget(path.CastlePosition, 0.8f) : null;

        Rect? WorldTarget(Vector3 world, float halfTiles)
        {
            var cam = build.WorldCamera;
            if (cam == null) return null;
            Vector2 a = Local(cam.WorldToScreenPoint(world - new Vector3(halfTiles, halfTiles)));
            Vector2 b = Local(cam.WorldToScreenPoint(world + new Vector3(halfTiles, halfTiles)));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        /// <summary>A tower's button in the open build menu, with the price under it.</summary>
        Rect? TowerButton(int index) => UiTarget(menu.ButtonRect(index)) is { } r
            ? Rect.MinMaxRect(r.xMin, r.yMin - 70f, r.xMax, r.yMax) : null;

        Rect? UiTarget(RectTransform rect)
        {
            if (rect == null || !rect.gameObject.activeInHierarchy) return null;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var uiCamera = GameView.UiCamera(rect); // null on an overlay canvas, where world = screen pixels
            Vector2 a = Local(RectTransformUtility.WorldToScreenPoint(uiCamera, corners[0]));
            Vector2 b = Local(RectTransformUtility.WorldToScreenPoint(uiCamera, corners[2]));
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        Vector2 Local(Vector3 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screen, GameView.UiCamera(_canvasRect), out var local);
            return local;
        }

        // --- drawing ---

        void Show(string text, Rect? target, Focus focus, bool read)
        {
            bool on = !string.IsNullOrEmpty(text);
            // Under the HUD panels, which keep off the notch (safe area).
            float notch = (GameView.Size.y - GameView.SafeArea.yMax) / Mathf.Max(0.01f, _canvas.scaleFactor);
            _box.anchoredPosition = new Vector2(0f, -300f - notch);
            _box.gameObject.SetActive(on);
            _next.SetActive(read);
            _blocker.SetActive(read);
            if (_text.text != text) _text.text = text;
            // The box fits the text, at most most of the screen wide; NEXT gets its own line at the bottom.
            float maxWidth = Mathf.Min(900f, _canvasRect.rect.width - 80f);
            float nextLine = read ? NextLine : 0f;
            var size = _text.GetPreferredValues(text, maxWidth - 2f * PadX, 0f);
            _box.sizeDelta = new Vector2(Mathf.Min(maxWidth, size.x + 2f * PadX), size.y + 2f * PadY + nextLine);
            _text.rectTransform.offsetMin = new Vector2(PadX, PadY + nextLine);

            bool corners = on && target.HasValue && focus == Focus.Corners;
            bool arrow = on && target.HasValue && focus == Focus.Arrow;
            _corners.gameObject.SetActive(corners);
            foreach (var side in _dim) side.gameObject.SetActive(corners);
            _arrow.gameObject.SetActive(arrow);
            if (corners) CloseIn(target.Value);
            else if (arrow) PointAt(target.Value);
        }

        /// <summary>The corners close in on the target from outside, then breathe; everything around them goes dark.</summary>
        void CloseIn(Rect r)
        {
            float k = Mathf.Clamp01(_focusTime / closeInSeconds);
            k = 1f - (1f - k) * (1f - k);
            float grow = 24f + 260f * (1f - k) + 6f * Mathf.Sin(Time.unscaledTime * 5f);
            float xMin = r.xMin - grow, xMax = r.xMax + grow, yMin = r.yMin - grow, yMax = r.yMax + grow;
            Fill(_corners, xMin, yMin, xMax, yMax);

            // Dark up to the line of the corners, whatever is left of the screen on each side.
            float px = pixelScale;
            xMin += px; yMin += px; xMax -= px; yMax -= px;
            var all = _canvasRect.rect;
            var dark = new Color(0f, 0f, 0f, dimming * k);
            foreach (var side in _dim) side.color = dark;
            Fill(_dim[0], all.xMin, all.yMin, Mathf.Max(all.xMin, xMin), all.yMax);
            Fill(_dim[1], Mathf.Min(all.xMax, xMax), all.yMin, all.xMax, all.yMax);
            Fill(_dim[2], Mathf.Max(all.xMin, xMin), all.yMin, Mathf.Min(all.xMax, xMax), Mathf.Max(all.yMin, yMin));
            Fill(_dim[3], Mathf.Max(all.xMin, xMin), Mathf.Min(all.yMax, yMax), Mathf.Min(all.xMax, xMax), all.yMax);
        }

        static void Fill(Image image, float xMin, float yMin, float xMax, float yMax)
        {
            image.rectTransform.anchoredPosition = new Vector2((xMin + xMax) / 2f, (yMin + yMax) / 2f);
            image.rectTransform.sizeDelta = new Vector2(Mathf.Max(0f, xMax - xMin), Mathf.Max(0f, yMax - yMin));
        }

        /// <summary>
        /// The arrow stands above the target (below it near the top of the screen). Near the left or right edge
        /// the diagonal one is used, from the middle of the screen, which leaves the space over the target free.
        /// </summary>
        void PointAt(Rect r)
        {
            var screen = _canvasRect.rect;
            bool fromBelow = r.yMax > screen.height * 0.25f;
            float bob = 10f + 10f * Mathf.Sin(Time.unscaledTime * 5f);
            float up = fromBelow ? 1f : -1f; // which way it points
            var rect = _arrow.rectTransform;
            if (Mathf.Abs(r.center.x) > screen.width * 0.25f)
            {
                float side = Mathf.Sign(r.center.x);
                _arrow.sprite = _arrowDiagonal;
                rect.sizeDelta = _arrowDiagonal.rect.size * pixelScale;
                rect.localScale = new Vector3(-side, up, 1f); // drawn pointing up and left
                rect.anchoredPosition = new Vector2(
                    (side > 0f ? r.xMin : r.xMax) - side * (rect.sizeDelta.x / 2f + bob),
                    (fromBelow ? r.yMin : r.yMax) - up * (rect.sizeDelta.y / 2f + bob));
            }
            else
            {
                _arrow.sprite = _arrowUp;
                rect.sizeDelta = _arrowUp.rect.size * pixelScale;
                rect.localScale = new Vector3(1f, up, 1f);
                rect.anchoredPosition = new Vector2(r.center.x,
                    (fromBelow ? r.yMin : r.yMax) - up * (rect.sizeDelta.y / 2f + 10f + bob));
            }
        }

        const float PadX = 48f, PadY = 40f, NextLine = 80f;

        // The drawings inside their 32x32 frames: x, y from the bottom, width, height.
        static readonly RectInt NextArea = new(5, 13, 23, 7);
        static readonly RectInt BoxArea = new(1, 1, 30, 30);
        static readonly RectInt DiagonalArea = new(9, 6, 17, 17);
        static readonly RectInt UpArea = new(7, 7, 17, 19);
        const int BoxBorder = 3;

        Sprite Cut(int frame, RectInt area, int border = 0)
        {
            var sprite = Sprite.Create(sheet, new Rect(frame * 32 + area.x, area.y, area.width, area.height),
                new Vector2(0.5f, 0.5f), 100f / pixelScale, 0, SpriteMeshType.FullRect, Vector4.one * border);
            _owned.Add(sprite);
            return sprite;
        }

        Image NewImage(string name, Transform parent, Sprite sprite, bool sliced = false)
        {
            var image = NewRect(name, parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.raycastTarget = false;
            return image;
        }

        void BuildUi()
        {
            var go = new GameObject("TutorialCanvas", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 95; // over the build menu, under the HUD (its pause menu covers this)
            _scaler = go.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(1080, 1920);
            go.AddComponent<GraphicRaycaster>();
            _canvasRect = (RectTransform)go.transform;

            var blocker = NewImage("Blocker", _canvasRect, null);
            blocker.color = Color.clear;
            blocker.raycastTarget = true;
            blocker.rectTransform.anchorMin = Vector2.zero;
            blocker.rectTransform.anchorMax = Vector2.one;
            blocker.rectTransform.offsetMin = blocker.rectTransform.offsetMax = Vector2.zero;
            _blocker = blocker.gameObject;

            // Placed from the canvas center, the origin of the local points worked out from the screen.
            for (int i = 0; i < _dim.Length; i++) _dim[i] = NewImage("Dim", _canvasRect, null);
            _corners = NewImage("Corners", _canvasRect, Cut(2, BoxArea, BoxBorder), sliced: true);
            _arrowDiagonal = Cut(3, DiagonalArea);
            _arrowUp = Cut(4, UpArea);
            _arrow = NewImage("Arrow", _canvasRect, _arrowUp);

            // Text box: top middle, under the crystals and wave panels.
            var box = NewImage("Box", _canvasRect, Cut(1, BoxArea, BoxBorder), sliced: true);
            _box = box.rectTransform;
            _box.anchorMin = _box.anchorMax = _box.pivot = new Vector2(0.5f, 1f);
            _text = NewRect("Text", _box).gameObject.AddComponent<TextMeshProUGUI>();
            TowerdefenceFont.Apply(_text);
            _text.fontSize = 44f;
            _text.color = Color.white;
            _text.alignment = TextAlignmentOptions.Center;
            _text.textWrappingMode = TextWrappingModes.Normal;
            _text.raycastTarget = false;
            _text.rectTransform.anchorMin = Vector2.zero;
            _text.rectTransform.anchorMax = Vector2.one;
            _text.rectTransform.offsetMin = new Vector2(PadX, PadY);
            _text.rectTransform.offsetMax = new Vector2(-PadX, -PadY);
            PixelLabel.Attach(_text);

            // NEXT, bottom right in the box; the area that takes the tap is bigger than the drawing.
            var area = NewImage("Next", _box, null);
            area.color = Color.clear;
            area.raycastTarget = true;
            var areaRect = area.rectTransform;
            areaRect.anchorMin = areaRect.anchorMax = areaRect.pivot = new Vector2(1f, 0f);
            areaRect.anchoredPosition = Vector2.zero;
            areaRect.sizeDelta = new Vector2(NextArea.width * pixelScale + 2f * PadX, NextArea.height * pixelScale + 2f * PadY);
            var drawing = NewImage("Drawing", areaRect, Cut(0, NextArea));
            drawing.rectTransform.sizeDelta = new Vector2(NextArea.width, NextArea.height) * pixelScale;
            var button = area.gameObject.AddComponent<Button>();
            button.targetGraphic = drawing;
            UiSkin.Tint(button, Color.white);
            button.onClick.AddListener(GameSounds.Click);
            button.onClick.AddListener(() => _nextPressed = true);
            _next = area.gameObject;
        }

        void OnDestroy()
        {
            foreach (var sprite in _owned)
                if (sprite != null) Destroy(sprite);
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }
    }
}
