using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GC26.Towerdefence
{
    /// <summary>
    /// Debug mode (exam requirement). Turned on by tapping the version number in the main menu 5 times
    /// quickly, or with F1. Then a small DEBUG button stays on the left; it opens a panel with:
    /// any level at once (locked or not), +500 gold, kill all enemies, invincible castle, win / lose the level now, bonus cards
    /// (between waves), all levels open, show the enemy cards again, and FPS.
    /// Built from code with plain uGUI, like the other screens.
    /// </summary>
    public class DebugMenu : MonoBehaviour
    {
        [SerializeField] LevelFlow level;
        [SerializeField] EconomyManager economy;
        [SerializeField] WaveSpawner enemies;
        [SerializeField] MainMenuView mainMenu;
        [Tooltip("Own button frames (Art/Own/32px/UI_Buttons, see UiSkin): DEBUG, the purple panel and buttons.")]
        [SerializeField] Texture2D buttonSheet;
        [Tooltip("Screen units per pixel of the DEBUG button.")]
        [SerializeField, Min(1)] int toggleScale = 7;
        [Tooltip("Screen units per pixel of the panel and button frames (how thick the black line is).")]
        [SerializeField, Min(1)] int frameScale = 5;

        const int TapsToUnlock = 5;
        const float TapWindow = 2f; // seconds for all the taps

        static readonly Color Panel = new(0.1f, 0.1f, 0.14f, 0.95f);
        static readonly Color ButtonColor = new(0.3f, 0.3f, 0.42f);
        static readonly Color OnColor = new(0.22f, 0.55f, 0.24f);

        bool _enabled;
        int _taps;
        float _firstTap;
        float _fps;

        CanvasScaler _scaler;
        GameObject _toggle;
        GameObject _panel;
        TMP_Text _fpsText;
        Button _godButton;
        Vector2Int _appliedScreen;

        void Start()
        {
            if (level == null || economy == null || enemies == null)
            {
                Debug.LogError($"[{TowerdefenceGame.Id}] DebugMenu: assign Level, Economy and Enemies", this);
                enabled = false;
                return;
            }
            Build();
            _toggle.SetActive(false);
            _panel.SetActive(false);
            Debug.Log($"[{TowerdefenceGame.Id}] debug menu ready: F1, or tap the version number 5 times");
        }

        void Update()
        {
            if (_toggle == null) return;
            ApplyScreen();

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f1Key.wasPressedThisFrame) SetEnabled(!_enabled);
            CountVersionTaps();

            // Smoothed frames per second, independent of pause and 2x speed.
            if (Time.unscaledDeltaTime > 0f) _fps = Mathf.Lerp(_fps, 1f / Time.unscaledDeltaTime, 0.1f);
            if (_panel.activeSelf)
            {
                _fpsText.text = $"FPS {_fps:0}   ·   {level.State}   ·   wave {level.CurrentWave}/{level.TotalWaves}";
                if (buttonSheet != null) UiSkin.Apply(_godButton, buttonSheet, level.GodMode ? UiSkin.Green : UiSkin.DebugButton, frameScale, sliced: true);
                else SetColor(_godButton, level.GodMode ? OnColor : ButtonColor);
            }
        }

        /// <summary>5 quick taps on the version number (bottom-right corner of the main menu).</summary>
        void CountVersionTaps()
        {
            if (mainMenu == null || !mainMenu.IsShown) return;
            if (!TapInput.Began(out Vector2 p)) return;

            Rect area = GameView.Area;
            p -= area.position;
            bool inCorner = p.x > area.width * 0.75f && p.x <= area.width && p.y >= 0f && p.y < area.height * 0.12f;
            if (!inCorner) { _taps = 0; return; }

            if (_taps == 0 || Time.unscaledTime - _firstTap > TapWindow)
            {
                _taps = 0;
                _firstTap = Time.unscaledTime;
            }
            if (++_taps >= TapsToUnlock)
            {
                _taps = 0;
                SetEnabled(!_enabled);
            }
        }

        void SetEnabled(bool on)
        {
            _enabled = on;
            _toggle.SetActive(on);
            if (!on)
            {
                _panel.SetActive(false);
                level.GodMode = false;
            }
            Debug.Log($"[{TowerdefenceGame.Id}] debug mode {(on ? "on" : "off")}");
        }

        void ApplyScreen()
        {
            var screen = GameView.Size;
            if (screen == _appliedScreen || screen.x <= 0 || screen.y <= 0) return;
            _appliedScreen = screen;
            bool portrait = screen.y > screen.x;
            _scaler.referenceResolution = portrait ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
            _scaler.matchWidthOrHeight = portrait ? 0f : 1f;
        }

        // ---------- layout (reference pixels, short side = 1080) ----------

        void Build()
        {
            var canvasGo = new GameObject("DebugCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200; // above everything
            _scaler = canvasGo.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Small DEBUG button on the left edge, middle height.
            var safe = SafeAreaFitter.Create(canvasGo.transform);
            var toggle = NewButton("DebugToggle", safe, new Color(0.55f, 0.2f, 0.55f), () => _panel.SetActive(!_panel.activeSelf));
            var t = (RectTransform)toggle.transform;
            t.anchorMin = t.anchorMax = t.pivot = new Vector2(0f, 0.5f);
            t.anchoredPosition = new Vector2(24f, 0f);
            if (UiSkin.Apply(toggle, buttonSheet, UiSkin.Debug, 1, sliced: false, UiSkin.DebugTrim))
                t.sizeDelta = new Vector2(UiSkin.DebugTrim.width, UiSkin.DebugTrim.height) * toggleScale;
            else
            {
                t.sizeDelta = new Vector2(170f, 80f);
                Label(t, "DEBUG", 36f);
            }
            _toggle = toggle.gameObject;

            // Panel next to it.
            var panel = new GameObject("DebugPanel", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(safe, false);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0f, 0.5f);
            panel.anchoredPosition = new Vector2(24f + t.sizeDelta.x + 16f, 0f);
            panel.sizeDelta = new Vector2(560f, 1068f);
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.color = Panel;
            UiSkin.Apply(panelImage, buttonSheet, UiSkin.DebugPanel, frameScale);
            _panel = panel.gameObject;

            _fpsText = Label(panel, "", 30f);
            _fpsText.enableAutoSizing = true; // stays inside the panel
            _fpsText.fontSizeMin = 16f;
            _fpsText.fontSizeMax = 30f;
            Place(_fpsText.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(16f, -70f), new Vector2(-16f, -16f));

            float y = -90f;
            LevelRow(panel, ref y);
            Row(panel, ref y, "+500 crystals", () => { if (level.Data == null || !level.Data.CountsMines) economy.Add(500); });
            Row(panel, ref y, "Kill all enemies", enemies.KillAll);
            _godButton = Row(panel, ref y, "Invincible castle", () => level.GodMode = !level.GodMode);
            Half(Row(panel, ref y, "Win level", () => level.DebugFinish(true)), 0);
            y += RowStep;
            Half(Row(panel, ref y, "Lose level", () => level.DebugFinish(false)), 1);
            Half(Row(panel, ref y, "Bonus cards", () => { if (LevelPerks.Current != null) LevelPerks.Current.DebugOffer(); }), 0);
            y += RowStep;
            Half(Row(panel, ref y, "Open tunnel", () => { if (Tunnels.Current != null) Tunnels.Current.DebugOpen(); }), 1);
            Row(panel, ref y, "Next wave is the last", level.DebugLastWave);
            Row(panel, ref y, "Open all levels", () =>
            {
                if (mainMenu == null) return;
                foreach (var data in mainMenu.Levels)
                    if (data != null && data.special != null) LevelFlow.Open(data.special);
            });
            Row(panel, ref y, "Cards and lock again", () =>
            {
                if (mainMenu == null) return;
                EnemyIntroView.ResetMet(mainMenu.Levels);
                foreach (var data in mainMenu.Levels)
                    if (data != null && data.special != null) { LevelFlow.Lock(data.special); EnemyIntroView.ResetRules(data.special); }
            });
            Row(panel, ref y, "Turn debug off", () => SetEnabled(false));
        }

        Button Row(RectTransform panel, ref float y, string text, UnityEngine.Events.UnityAction onClick)
        {
            var button = NewButton(text, panel, ButtonColor, onClick);
            UiSkin.Apply(button, buttonSheet, UiSkin.DebugButton, frameScale, sliced: true);
            var r = (RectTransform)button.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 1f);
            r.anchoredPosition = new Vector2(0f, y);
            r.sizeDelta = new Vector2(500f, 84f);
            Label(r, text, 38f);
            y -= RowStep;
            return button;
        }

        const float RowStep = 96f;

        /// <summary>Two buttons in one row: 0 = left, 1 = right.</summary>
        static void Half(Button button, int side)
        {
            var r = (RectTransform)button.transform;
            r.anchoredPosition = new Vector2(side == 0 ? -128f : 128f, r.anchoredPosition.y);
            r.sizeDelta = new Vector2(244f, r.sizeDelta.y);
            button.GetComponentInChildren<TMP_Text>().fontSize = 32f;
        }

        /// <summary>One small button per level: T (tutorial), 1, 2, 3, 3.1. It starts at once, from the menu or from another level.</summary>
        void LevelRow(RectTransform panel, ref float y)
        {
            if (mainMenu == null) return;
            var levels = mainMenu.Levels;
            const float gap = 10f;
            float width = (500f - gap * (levels.Count - 1)) / Mathf.Max(1, levels.Count);
            for (int i = 0; i < levels.Count; i++)
            {
                var data = levels[i];
                if (data == null) continue;
                float row = y;
                var r = (RectTransform)Row(panel, ref row, data.isTutorial ? "T" : data.displayName.Replace("Level ", ""), () => Play(data)).transform;
                r.anchoredPosition = new Vector2(-250f + width / 2f + i * (width + gap), y);
                r.sizeDelta = new Vector2(width, r.sizeDelta.y);
            }
            y -= RowStep;
        }

        void Play(LevelData data)
        {
            var hud = FindAnyObjectByType<LevelHud>();
            if (hud != null) hud.Unpause();
            foreach (var view in FindObjectsByType<SettingsView>()) if (view.IsOpen) view.Close();
            foreach (var view in FindObjectsByType<HandbookView>()) if (view.IsOpen) view.Close();
            if (level.State != LevelState.Waiting) level.CloseLevel();
            level.StartLevel(data);
            _panel.SetActive(false);
        }

        static Button NewButton(string name, Transform parent, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>().color = Color.white;
            var button = go.AddComponent<Button>();
            SetColor(button, color);
            button.onClick.AddListener(onClick);
            return button;
        }

        static void SetColor(Button button, Color color)
        {
            var colors = button.colors;
            colors.normalColor = color;
            colors.selectedColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.15f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.3f);
            button.colors = colors;
        }

        static TMP_Text Label(RectTransform parent, string text, float size)
        {
            var label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            TowerdefenceFont.Apply(label);
            label.transform.SetParent(parent, false);
            label.text = text;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            Place(label.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return label;
        }

        static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }
}
