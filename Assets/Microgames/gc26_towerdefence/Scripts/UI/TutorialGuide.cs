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
        [Tooltip("Seconds the texts shown during a fight stay (last wave, first enemy in the base).")]
        [SerializeField, Min(1f)] float lookSeconds = 6f;

        enum Step { Off, Base, TapSlot, PickTower, Crystals, Road, PressGo, TowersShoot, TowerMenu, WaitWave, EarlyStart, LastWave, Done }

        Step _step = Step.Off;
        float _stepTime;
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
                Go(Step.Base);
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
            bool portrait = Screen.height > Screen.width;
            _scaler.referenceResolution = portrait ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
            _scaler.matchWidthOrHeight = portrait ? 0f : 1f;
            _stepTime += Time.unscaledDeltaTime;
            _focusTime += Time.unscaledDeltaTime;
            string text = "";
            Rect? target = null;
            var focus = Focus.Corners;
            bool read = false; // only something to read: NEXT moves on
            switch (_step)
            {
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
                    text = "Pick a tower. The number under it is its price. Grey tower: not enough crystals";
                    target = UiTarget(menu.ButtonRect(0));
                    if (target is { } button) target = Rect.MinMaxRect(button.xMin, button.yMin - 70f, button.xMax, button.yMax); // with the price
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
                    else if (level.State == LevelState.Build) Go(Step.EarlyStart);
                    break;
                case Step.TowerMenu:
                    text = "Upgrade makes the tower stronger. Sell gives some crystals back. Tap anywhere else to close";
                    if (!build.MenuOpen) Go(level.State == LevelState.Build ? Step.EarlyStart : Step.WaitWave);
                    break;
                case Step.WaitWave:
                    if (level.State == LevelState.Build) Go(Step.EarlyStart);
                    break;
                case Step.EarlyStart:
                    text = "Well done! Build more towers, then press GO. The sooner you press, the more bonus crystals you get";
                    target = UiTarget(hud != null ? hud.StartButtonRect : null);
                    focus = Focus.Arrow;
                    if (level.State == LevelState.Wave) Go(Step.LastWave);
                    break;
                case Step.LastWave:
                    text = "The last wave! Stop the enemies and you win";
                    if (_stepTime >= lookSeconds) Go(Step.Done);
                    break;
            }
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

        Rect? UiTarget(RectTransform rect)
        {
            if (rect == null || !rect.gameObject.activeInHierarchy) return null;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners); // overlay canvases: world = screen pixels
            Vector2 a = Local(corners[0]), b = Local(corners[2]);
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        Vector2 Local(Vector3 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screen, null, out var local);
            return local;
        }

        // --- drawing ---

        void Show(string text, Rect? target, Focus focus, bool read)
        {
            bool on = !string.IsNullOrEmpty(text);
            // Under the HUD panels, which keep off the notch (safe area).
            float notch = (Screen.height - Screen.safeArea.yMax) / Mathf.Max(0.01f, _canvas.scaleFactor);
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
