using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GC26.Towerdefence
{
    /// <summary>
    /// Settings screen, opened from the main menu and from the pause menu (exam: navigation to the settings).
    /// Screen (Auto / upright / sideways), camera shake and floating numbers; saved in TowerdefenceSettings.
    /// Created from code by MainMenuView (no scene object needed). It also applies the saved screen
    /// orientation and gives the original one back when the game closes (rule 6).
    /// </summary>
    public class SettingsView : MonoBehaviour
    {
        static readonly Color Green = new(0.22f, 0.55f, 0.24f);
        static readonly Color Grey = new(0.35f, 0.35f, 0.38f);
        static readonly Color Gold = new(1f, 0.84f, 0.31f);

        CanvasScaler _scaler;
        GameObject _root;
        Button _auto, _portrait, _landscape, _shake, _numbers;
        TMP_Text _shakeLabel, _numbersLabel;
        Vector2Int _appliedScreen;
        ScreenOrientation _startOrientation;
        bool _orientationChanged;

        public bool IsOpen => _root != null && _root.activeSelf;

        /// <summary>Frame the screen was closed on, so the same Esc press does not also toggle the pause.</summary>
        public int ClosedFrame { get; private set; } = -1;

        void Start()
        {
            _startOrientation = UnityEngine.Screen.orientation;
            ApplyScreenChoice(TowerdefenceSettings.Screen);
            Build();
            _root.SetActive(false);
        }

        void OnDisable()
        {
            // Rule 6: give the shell its orientation back.
            if (_orientationChanged)
            {
                UnityEngine.Screen.orientation = _startOrientation;
                _orientationChanged = false;
            }
        }

        public void Open()
        {
            if (_root == null) return;
            _root.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            if (_root == null || !_root.activeSelf) return;
            _root.SetActive(false);
            ClosedFrame = Time.frameCount;
        }

        void Update()
        {
            if (!IsOpen) return;
            ApplyScaling();
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Close();
        }

        void ApplyScreenChoice(ScreenChoice choice)
        {
            switch (choice)
            {
                case ScreenChoice.Portrait:
                    UnityEngine.Screen.orientation = ScreenOrientation.Portrait;
                    _orientationChanged = true;
                    break;
                case ScreenChoice.Landscape:
                    UnityEngine.Screen.orientation = ScreenOrientation.LandscapeLeft;
                    _orientationChanged = true;
                    break;
                default:
                    if (_orientationChanged)
                    {
                        UnityEngine.Screen.orientation = _startOrientation;
                        _orientationChanged = false;
                    }
                    break;
            }
        }

        void ChooseScreen(ScreenChoice choice)
        {
            TowerdefenceSettings.Screen = choice;
            ApplyScreenChoice(choice);
            Refresh();
        }

        void Refresh()
        {
            var screen = TowerdefenceSettings.Screen;
            Highlight(_auto, screen == ScreenChoice.Auto);
            Highlight(_portrait, screen == ScreenChoice.Portrait);
            Highlight(_landscape, screen == ScreenChoice.Landscape);

            bool shake = TowerdefenceSettings.CameraShake;
            Highlight(_shake, shake);
            _shakeLabel.text = shake ? "On" : "Off";
            bool numbers = TowerdefenceSettings.FloatingNumbers;
            Highlight(_numbers, numbers);
            _numbersLabel.text = numbers ? "On" : "Off";
        }

        void ApplyScaling()
        {
            var s = new Vector2Int(UnityEngine.Screen.width, UnityEngine.Screen.height);
            if (s == _appliedScreen || s.x <= 0 || s.y <= 0) return;
            _appliedScreen = s;
            bool portrait = s.y > s.x;
            _scaler.referenceResolution = portrait ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
            _scaler.matchWidthOrHeight = portrait ? 0f : 1f;
        }

        // ---------- layout (reference pixels, short side = 1080) ----------

        void Build()
        {
            var canvasGo = new GameObject("SettingsCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150; // above the main menu and the HUD, under the debug menu
            _scaler = canvasGo.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.AddComponent<GraphicRaycaster>();

            var dim = Rect("Settings", canvasGo.transform);
            Stretch(dim);
            dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);
            _root = dim.gameObject;
            ApplyScaling();

            var box = Rect("Box", SafeAreaFitter.Create(dim));
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0.5f);
            box.sizeDelta = new Vector2(720f, 900f);
            box.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.14f, 0.12f, 0.97f);

            var title = Label("Title", box, 72f, Gold);
            title.text = "Settings";
            title.fontStyle = FontStyles.Bold;
            Place(title.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -120f), new Vector2(0f, -20f));

            // Screen: Auto and two phone pictures.
            RowLabel(box, "Screen", -150f);
            _auto = NewButton("Auto", box, new Vector2(-200f, -210f), new Vector2(170f, 140f), () => ChooseScreen(ScreenChoice.Auto));
            var autoLabel = Label("Label", _auto.transform, 44f, Color.white);
            autoLabel.text = "Auto";
            Stretch(autoLabel.rectTransform);
            _portrait = NewButton("Portrait", box, new Vector2(0f, -210f), new Vector2(170f, 140f), () => ChooseScreen(ScreenChoice.Portrait));
            Phone(_portrait.transform, portrait: true);
            _landscape = NewButton("Landscape", box, new Vector2(200f, -210f), new Vector2(170f, 140f), () => ChooseScreen(ScreenChoice.Landscape));
            Phone(_landscape.transform, portrait: false);

            // On / Off switches.
            RowLabel(box, "Camera shake", -400f);
            _shake = NewButton("Shake", box, new Vector2(0f, -460f), new Vector2(300f, 100f), () =>
            {
                TowerdefenceSettings.CameraShake = !TowerdefenceSettings.CameraShake;
                Refresh();
            });
            _shakeLabel = Label("Label", _shake.transform, 48f, Color.white);
            Stretch(_shakeLabel.rectTransform);

            RowLabel(box, "Floating numbers", -580f);
            _numbers = NewButton("Numbers", box, new Vector2(0f, -640f), new Vector2(300f, 100f), () =>
            {
                TowerdefenceSettings.FloatingNumbers = !TowerdefenceSettings.FloatingNumbers;
                Refresh();
            });
            _numbersLabel = Label("Label", _numbers.transform, 48f, Color.white);
            Stretch(_numbersLabel.rectTransform);

            var back = NewButton("Back", box, new Vector2(0f, -770f), new Vector2(420f, 100f), Close);
            var backLabel = Label("Label", back.transform, 52f, Color.white);
            backLabel.text = "Back";
            Stretch(backLabel.rectTransform);
            Highlight(back, true);

            var version = Label("Version", box, 30f, new Color(1f, 1f, 1f, 0.45f));
            version.text = "v" + TowerdefenceGame.Version;
            version.alignment = TextAlignmentOptions.BottomRight;
            Place(version.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, 10f), new Vector2(-16f, 50f));
        }

        void RowLabel(Transform box, string text, float top)
        {
            var label = Label(text, box, 44f, new Color(1f, 1f, 1f, 0.85f));
            label.text = text;
            Place(label.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, top - 50f), new Vector2(0f, top));
        }

        /// <summary>A phone drawing: body, screen and camera dot, upright or sideways.</summary>
        static void Phone(Transform parent, bool portrait)
        {
            var body = Rect("Phone", parent);
            body.anchorMin = body.anchorMax = new Vector2(0.5f, 0.5f);
            body.sizeDelta = portrait ? new Vector2(58f, 100f) : new Vector2(100f, 58f);
            Img(body, Color.white);

            var screen = Rect("Screen", body);
            screen.anchorMin = Vector2.zero;
            screen.anchorMax = Vector2.one;
            screen.offsetMin = portrait ? new Vector2(6f, 14f) : new Vector2(14f, 6f);
            screen.offsetMax = portrait ? new Vector2(-6f, -14f) : new Vector2(-14f, -6f);
            Img(screen, new Color(0.15f, 0.2f, 0.28f));

            var dot = Rect("Camera", body);
            dot.anchorMin = dot.anchorMax = portrait ? new Vector2(0.5f, 1f) : new Vector2(0f, 0.5f);
            dot.anchoredPosition = portrait ? new Vector2(0f, -7f) : new Vector2(7f, 0f);
            dot.sizeDelta = new Vector2(6f, 6f);
            Img(dot, new Color(0.15f, 0.2f, 0.28f));
        }

        static void Img(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        static Button NewButton(string name, Transform parent, Vector2 topCenter, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var rect = Rect(name, parent);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = topCenter;
            rect.sizeDelta = size;
            rect.gameObject.AddComponent<Image>().color = Color.white;
            var button = rect.gameObject.AddComponent<Button>();
            button.onClick.AddListener(onClick);
            Highlight(button, false);
            return button;
        }

        static void Highlight(Button button, bool on)
        {
            var colors = button.colors;
            colors.normalColor = colors.selectedColor = on ? Green : Grey;
            colors.highlightedColor = Color.Lerp(colors.normalColor, Color.white, 0.15f);
            colors.pressedColor = Color.Lerp(colors.normalColor, Color.black, 0.3f);
            button.colors = colors;
        }

        static TMP_Text Label(string name, Transform parent, float size, Color color)
        {
            var text = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            TowerdefenceFont.Apply(text);
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform rect) => Place(rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }
}
