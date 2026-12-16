using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GC26.Towerdefence
{
    /// <summary>
    /// Walks the player through the tutorial level (LevelData.isTutorial) one step at a time: a text box,
    /// a pulsing frame around what to tap and an arrow pointing at it. A step moves on only when the player
    /// has done it (or, for "look at this" steps, tapped or waited). The wave is held back until the player
    /// has built a tower and seen the crystals and the road.
    /// The look is a placeholder (plain shapes) until the drawn pointer and frame are set.
    /// </summary>
    public class TutorialGuide : MonoBehaviour
    {
        [SerializeField] LevelFlow level;
        [SerializeField] BuildManager build;
        [SerializeField] BuildMenuView menu;
        [SerializeField] LevelHud hud;
        [SerializeField] EnemyPath path;
        [SerializeField] PlaceholderArt art;

        [Header("Look (optional; placeholders without it)")]
        [Tooltip("Frame behind the text (Art/Own/32px/UI_Buttons, see UiSkin.Plain). Empty = a dark box.")]
        [SerializeField] Texture2D panelSheet;
        [SerializeField, Min(1)] int panelScale = 5;
        [Tooltip("Pointer frames side by side, square, drawn pointing DOWN (it is turned over below a target " +
                 "near the top). Empty = a plain triangle.")]
        [SerializeField] Texture2D pointerSheet;
        [SerializeField, Min(1)] int pointerFrameSize = 32;
        [SerializeField, Min(0.1f)] float pointerFps = 4f;
        [SerializeField, Min(1)] int pointerScale = 4;
        [SerializeField] Color highlightColor = new(1f, 0.85f, 0.2f, 1f);

        [Header("Steps")]
        [Tooltip("Slot the first step points at (index in the level's slots).")]
        [SerializeField, Min(0)] int firstSlot;
        [Tooltip("Seconds a \"look at this\" step stays before it moves on by itself (a tap moves on sooner).")]
        [SerializeField, Min(1f)] float lookSeconds = 6f;

        enum Step { Off, TapSlot, PickTower, Crystals, Road, PressGo, TowersShoot, TowerMenu, WaitWave, EarlyStart, Done }

        Step _step = Step.Off;
        float _stepTime;
        Canvas _canvas;
        CanvasScaler _scaler;
        RectTransform _canvasRect;
        RectTransform _box;
        TMP_Text _text;
        Image _frame;
        Image _pointer;
        Sprite[] _pointerFrames;
        Sprite _triangle;

        void OnEnable()
        {
            if (level == null) return;
            level.LevelBegun += OnLevelBegun;
            level.LevelClosed += Stop;
        }

        void OnDisable()
        {
            if (level == null) return;
            level.LevelBegun -= OnLevelBegun;
            level.LevelClosed -= Stop;
            Stop();
        }

        void OnLevelBegun()
        {
            if (level.Data != null && level.Data.isTutorial)
            {
                if (_canvas == null) BuildUi();
                level.HoldWaves = true;
                if (hud != null) hud.HideHints = true;
                Go(Step.TapSlot);
            }
            else Stop();
        }

        void Stop()
        {
            if (level != null) level.HoldWaves = false;
            if (hud != null) hud.HideHints = false;
            if (path != null) path.ShowRouteNow = false;
            _step = Step.Off;
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        void Go(Step step)
        {
            _step = step;
            _stepTime = 0f;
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
            bool tapped = _stepTime > 1f && Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
            bool looked = tapped || _stepTime >= lookSeconds;

            string text = "";
            Rect? target = null;
            switch (_step)
            {
                case Step.TapSlot:
                    text = "Tap the grey square to build a tower here";
                    if (build.SlotCount > 0) target = WorldTarget(build.SlotPosition(Mathf.Min(firstSlot, build.SlotCount - 1)), 0.6f);
                    if (build.HasAnyTower) Go(Step.Crystals);
                    else if (build.MenuOpen && !build.MenuOnTower) Go(Step.PickTower);
                    break;
                case Step.PickTower:
                    text = "Pick a tower. Its price is under it: red means not enough crystals";
                    target = UiTarget(menu.ButtonRect(0));
                    if (build.HasAnyTower) Go(Step.Crystals);
                    else if (!build.MenuOpen) Go(Step.TapSlot);
                    break;
                case Step.Crystals:
                    text = "These are your crystals and lives. Towers cost crystals, every enemy killed gives more";
                    target = UiTarget(hud != null ? hud.StatsRect : null);
                    if (looked) Go(Step.Road);
                    break;
                case Step.Road:
                    text = "Enemies walk along these dots to your base. Towers next to the road hit them";
                    path.ShowRouteNow = true;
                    if (looked) Go(Step.PressGo);
                    break;
                case Step.PressGo:
                    text = "Press GO to send the wave";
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
                    if (build.FirstTowerPosition is { } tower) target = WorldTarget(tower, 0.7f);
                    if (build.MenuOnTower) Go(Step.TowerMenu);
                    else if (level.State == LevelState.Build) Go(Step.EarlyStart);
                    break;
                case Step.TowerMenu:
                    text = "Upgrade makes it stronger, Sell gives crystals back. Tap anywhere else to close";
                    if (!build.MenuOpen) Go(level.State == LevelState.Build ? Step.EarlyStart : Step.WaitWave);
                    break;
                case Step.WaitWave:
                    if (level.State == LevelState.Build) Go(Step.EarlyStart);
                    break;
                case Step.EarlyStart:
                    text = "Build more towers. The number above GO is a bonus: start the wave early to get it";
                    target = UiTarget(hud != null ? hud.StartButtonRect : null);
                    if (level.State == LevelState.Wave) Go(Step.Done);
                    break;
            }

            Show(text, target);
        }

        // --- targets in canvas coordinates ---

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

        void Show(string text, Rect? target)
        {
            _box.gameObject.SetActive(!string.IsNullOrEmpty(text));
            if (_text.text != text) _text.text = text;
            // The box fits the text, at most most of the screen wide.
            float maxWidth = Mathf.Min(900f, _canvasRect.rect.width - 80f);
            var size = _text.GetPreferredValues(text, maxWidth - 80f, 0f);
            _box.sizeDelta = new Vector2(Mathf.Min(maxWidth, size.x + 80f), size.y + 60f);

            bool on = target.HasValue && _box.gameObject.activeSelf;
            _frame.gameObject.SetActive(on);
            _pointer.gameObject.SetActive(on);
            if (!on) return;
            var r = target.Value;
            float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 6f);
            _frame.rectTransform.anchoredPosition = r.center;
            _frame.rectTransform.sizeDelta = (r.size + new Vector2(30f, 30f)) * pulse;
            var c = highlightColor;
            c.a *= 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);
            _frame.color = c;

            // The arrow above the target, pointing down; below it when the target is near the top.
            bool below = r.yMax > _canvasRect.rect.height * 0.25f;
            float bob = 14f * Mathf.Sin(Time.unscaledTime * 5f);
            float h = _pointer.rectTransform.sizeDelta.y;
            _pointer.rectTransform.anchoredPosition = below
                ? new Vector2(r.center.x, r.yMin - 20f - h / 2f - bob)
                : new Vector2(r.center.x, r.yMax + 20f + h / 2f + bob);
            _pointer.rectTransform.localEulerAngles = new Vector3(0f, 0f, below ? 180f : 0f);
            if (_pointerFrames != null)
                _pointer.sprite = _pointerFrames[Mathf.FloorToInt(Time.unscaledTime * pointerFps) % _pointerFrames.Length];
        }

        void BuildUi()
        {
            var go = new GameObject("TutorialCanvas", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 95; // over the build menu, under the HUD (its pause menu covers this)
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            _scaler = scaler;
            _canvasRect = (RectTransform)go.transform;

            _frame = NewRect("Highlight", _canvasRect).gameObject.AddComponent<Image>();
            _frame.sprite = art != null ? art.Ring : null;
            _frame.raycastTarget = false;

            _pointer = NewRect("Pointer", _canvasRect).gameObject.AddComponent<Image>();
            _pointer.raycastTarget = false;
            if (pointerSheet != null && art != null)
            {
                _pointerFrames = art.Frames(pointerSheet, pointerFrameSize, pointerFrameSize, new Vector2(0.5f, 0.5f), pointerFrameSize);
                _pointer.sprite = _pointerFrames[0];
                _pointer.rectTransform.sizeDelta = Vector2.one * pointerFrameSize * pointerScale;
            }
            else
            {
                _pointer.sprite = Triangle();
                _pointer.color = highlightColor;
                _pointer.rectTransform.sizeDelta = new Vector2(90f, 90f);
            }

            // Text box: top middle, under the crystals and wave panels.
            _box = NewRect("Box", _canvasRect);
            _box.anchorMin = _box.anchorMax = new Vector2(0.5f, 1f);
            _box.pivot = new Vector2(0.5f, 1f);
            _box.anchoredPosition = new Vector2(0f, -300f);
            var boxImage = _box.gameObject.AddComponent<Image>();
            boxImage.raycastTarget = false;
            if (!UiSkin.Apply(boxImage, panelSheet, UiSkin.Plain, panelScale)) boxImage.color = new Color(0f, 0f, 0f, 0.8f);
            _text = NewRect("Text", _box).gameObject.AddComponent<TextMeshProUGUI>();
            TowerdefenceFont.Apply(_text);
            _text.fontSize = 44f;
            _text.color = Color.white;
            _text.alignment = TextAlignmentOptions.Center;
            _text.textWrappingMode = TextWrappingModes.Normal;
            _text.raycastTarget = false;
            _text.rectTransform.anchorMin = Vector2.zero;
            _text.rectTransform.anchorMax = Vector2.one;
            _text.rectTransform.offsetMin = new Vector2(40f, 30f);
            _text.rectTransform.offsetMax = new Vector2(-40f, -30f);
            PixelLabel.Attach(_text);

            // Anchored at the canvas center, the origin of the local points worked out from the screen.
            foreach (var rect in new[] { _frame.rectTransform, _pointer.rectTransform })
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        }

        /// <summary>Placeholder pointer: a plain triangle pointing down.</summary>
        Sprite Triangle()
        {
            if (_triangle != null) return _triangle;
            const int n = 16;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float half = (y + 0.5f) / n * (n / 2f); // wide at the top, a point at the bottom
                bool inside = Mathf.Abs(x + 0.5f - n / 2f) <= half;
                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
            tex.Apply();
            _triangle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return _triangle;
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }
    }
}
