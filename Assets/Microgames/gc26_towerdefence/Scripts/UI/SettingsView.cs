using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GC26.Towerdefence
{
    /// <summary>
    /// Settings screen, opened from the main menu and from the pause menu (exam: navigation to the settings).
    /// Screen (Auto / upright / sideways), music, sounds, camera shake and floating numbers; saved in TowerdefenceSettings.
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
        Button _auto, _portrait, _landscape, _shake, _numbers, _music, _sound;
        TMP_Text _shakeLabel, _numbersLabel, _musicLabel, _soundLabel;
        Vector2Int _appliedScreen;
        ScreenOrientation _startOrientation;
        bool _orientationChanged;
        Texture2D _sheet;
        int _textScale = 5, _iconScale = 5, _backScale = 2;

        /// <summary>Own button frames (see UiSkin); call before Start. Without them the plain colours stay.</summary>
        public void UseArt(Texture2D sheet, int textScale, int iconScale, int backScale)
        {
            _sheet = sheet;
            _textScale = Mathf.Max(1, textScale);
            _iconScale = Mathf.Max(1, iconScale);
            _backScale = Mathf.Max(1, backScale);
        }

        /// <summary>
        /// The drawn back arrow, left of a screen's title (settings, how to play); the outlined arrow shows while
        /// it is pressed. Null without the sheet.
        /// </summary>
        public static Button BackArrow(Transform box, Texture2D sheet, int pixelScale, float titleCenterY,
            UnityEngine.Events.UnityAction onClick)
        {
            if (sheet == null) return null;
            float size = UiSkin.FrameSize * pixelScale;
            var rect = Rect("Back", box);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(30f, titleCenterY);
            rect.sizeDelta = new Vector2(size, size);
            rect.gameObject.AddComponent<Image>();
            var back = rect.gameObject.AddComponent<Button>();
            back.onClick.AddListener(GameSounds.Click);
            back.onClick.AddListener(onClick);
            UiSkin.Apply(back, sheet, UiSkin.Back, 1, sliced: false);
            back.transition = Selectable.Transition.SpriteSwap;
            var sprites = back.spriteState;
            sprites.pressedSprite = UiSkin.Frame(sheet, UiSkin.BackPressed);
            back.spriteState = sprites;
            return back;
        }

        public bool IsOpen => _root != null && _root.activeSelf;

        /// <summary>Frame the screen was closed on, so the same Esc press does not also toggle the pause.</summary>
        public int ClosedFrame { get; private set; } = -1;

        ScreenChoice? _appliedChoice; // null: the orientation is left alone
        RectTransform _box, _screenRow, _switches;
        int _frames;

        void Start()
        {
            _startOrientation = UnityEngine.Screen.orientation;
            Build();
            _root.SetActive(false);
        }

        void OnDisable()
        {
            _appliedChoice = null;
            _frames = 0;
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
            // In a desktop window the shell owns the orientation. It sets the window up a moment after the scene loads.
            if (_frames < 3) _frames++;
            else
            {
                ScreenChoice? choice = GameView.InWindow ? null : TowerdefenceSettings.Screen;
                if (choice != _appliedChoice)
                {
                    _appliedChoice = choice;
                    ApplyScreenChoice(choice);
                }
            }
            if (!IsOpen) return;
            ApplyScaling();
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Close();
        }

        void ApplyScreenChoice(ScreenChoice? choice)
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
                case ScreenChoice.Auto: // turns with the phone, also when the shell keeps its desktop sideways
                    UnityEngine.Screen.orientation = ScreenOrientation.AutoRotation;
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
            TowerdefenceSettings.Screen = choice; // Update applies it
            Refresh();
        }

        void Refresh()
        {
            var screen = TowerdefenceSettings.Screen;
            // A desktop window has the shape the shell gives it: no screen choice there, the rest moves up.
            bool window = GameView.InWindow;
            _screenRow.gameObject.SetActive(!window);
            _switches.offsetMin = _switches.offsetMax = new Vector2(0f, window ? ScreenRowHeight : 0f);
            _box.sizeDelta = new Vector2(BoxWidth, 900f - (window ? ScreenRowHeight : 0f));
            Choice(_auto, screen == ScreenChoice.Auto);
            Choice(_portrait, screen == ScreenChoice.Portrait);
            Choice(_landscape, screen == ScreenChoice.Landscape);

            bool shake = TowerdefenceSettings.CameraShake;
            Switch(_shake, shake);
            _shakeLabel.text = shake ? "On" : "Off";
            bool numbers = TowerdefenceSettings.FloatingNumbers;
            Switch(_numbers, numbers);
            _numbersLabel.text = numbers ? "On" : "Off";
            bool music = TowerdefenceSettings.Music;
            Switch(_music, music);
            _musicLabel.text = music ? "On" : "Off";
            bool sound = TowerdefenceSettings.Sound;
            Switch(_sound, sound);
            _soundLabel.text = sound ? "On" : "Off";
        }

        /// <summary>Screen choice: with the drawings the picked one is bright and the others darker.</summary>
        void Choice(Button button, bool chosen)
        {
            if (_sheet != null) UiSkin.Tint(button, chosen ? Color.white : UiSkin.NotChosen);
            else Highlight(button, chosen);
        }

        /// <summary>On / Off switch: the green frame when on, the grey one when off.</summary>
        void Switch(Button button, bool on)
        {
            if (!UiSkin.Apply(button, _sheet, on ? UiSkin.Green : UiSkin.Plain, _textScale, sliced: true))
                Highlight(button, on);
        }

        void ApplyScaling()
        {
            var s = GameView.Size;
            if (s == _appliedScreen || s.x <= 0 || s.y <= 0) return;
            _appliedScreen = s;
            bool portrait = s.y > s.x;
            _scaler.referenceResolution = portrait ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
            _scaler.matchWidthOrHeight = portrait ? 0f : 1f;
        }

        // ---------- layout (reference pixels, short side = 1080) ----------

        const float ScreenRowHeight = 250f, BoxWidth = 860f;
        const float Column = 205f; // from the middle to each of two buttons side by side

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
            box.sizeDelta = new Vector2(BoxWidth, 900f);
            _box = box;
            _screenRow = Rect("ScreenRow", box);
            Stretch(_screenRow);
            _switches = Rect("Switches", box);
            Stretch(_switches);
            box.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.14f, 0.12f, 0.97f);

            var title = Label("Title", box, 72f, Gold);
            title.text = "Settings";
            title.fontStyle = FontStyles.Bold;
            Place(title.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -120f), new Vector2(0f, -20f));

            // Screen: Auto and two phone pictures.
            float d = _sheet != null ? -60f : 0f; // rows lower when the back arrow sits up by the title
            RowLabel(_screenRow, "Screen", -150f + d);
            // With the drawings the three are square pictures; without them plain buttons.
            bool drawn = _sheet != null;
            var screenSize = drawn ? Vector2.one * UiSkin.FrameSize * _iconScale : new Vector2(170f, 140f);
            float step = drawn ? screenSize.x + 30f : 200f;
            _auto = NewButton("Auto", _screenRow, new Vector2(-step, -210f + d), screenSize, () => ChooseScreen(ScreenChoice.Auto));
            _portrait = NewButton("Portrait", _screenRow, new Vector2(0f, -210f + d), screenSize, () => ChooseScreen(ScreenChoice.Portrait));
            _landscape = NewButton("Landscape", _screenRow, new Vector2(step, -210f + d), screenSize, () => ChooseScreen(ScreenChoice.Landscape));
            if (drawn)
            {
                UiSkin.Apply(_auto, _sheet, UiSkin.ScreenAuto, 1, sliced: false);
                UiSkin.Apply(_portrait, _sheet, UiSkin.ScreenPortrait, 1, sliced: false);
                UiSkin.Apply(_landscape, _sheet, UiSkin.ScreenLandscape, 1, sliced: false);
            }
            else
            {
                var autoLabel = Label("Label", _auto.transform, 44f, Color.white);
                autoLabel.text = "Auto";
                Stretch(autoLabel.rectTransform);
                Phone(_portrait.transform, portrait: true);
                Phone(_landscape.transform, portrait: false);
            }

            // On / Off switches, two in a row: a row each would not fit a sideways screen.
            RowLabel(_switches, "Music", -400f + d, -Column);
            _music = NewButton("Music", _switches, new Vector2(-Column, -460f + d), new Vector2(300f, 100f), () =>
            {
                TowerdefenceSettings.Music = !TowerdefenceSettings.Music;
                Refresh();
            });
            _musicLabel = Label("Label", _music.transform, 48f, Color.white);
            Stretch(_musicLabel.rectTransform);

            RowLabel(_switches, "Sounds", -400f + d, Column);
            _sound = NewButton("Sounds", _switches, new Vector2(Column, -460f + d), new Vector2(300f, 100f), () =>
            {
                TowerdefenceSettings.Sound = !TowerdefenceSettings.Sound;
                Refresh();
            });
            _soundLabel = Label("Label", _sound.transform, 48f, Color.white);
            Stretch(_soundLabel.rectTransform);

            RowLabel(_switches, "Camera shake", -580f + d, -Column);
            _shake = NewButton("Shake", _switches, new Vector2(-Column, -640f + d), new Vector2(300f, 100f), () =>
            {
                TowerdefenceSettings.CameraShake = !TowerdefenceSettings.CameraShake;
                Refresh();
            });
            _shakeLabel = Label("Label", _shake.transform, 48f, Color.white);
            Stretch(_shakeLabel.rectTransform);

            RowLabel(_switches, "Floating numbers", -580f + d, Column);
            _numbers = NewButton("Numbers", _switches, new Vector2(Column, -640f + d), new Vector2(300f, 100f), () =>
            {
                TowerdefenceSettings.FloatingNumbers = !TowerdefenceSettings.FloatingNumbers;
                Refresh();
            });
            _numbersLabel = Label("Label", _numbers.transform, 48f, Color.white);
            Stretch(_numbersLabel.rectTransform);

            // With the drawings: the arrow left of the title (the rows above are moved down to fill the space).
            if (BackArrow(box, _sheet, _backScale, -70f, Close) == null)
            {
                var back = NewButton("Back", _switches, new Vector2(0f, -770f), new Vector2(420f, 100f), Close);
                var backLabel = Label("Label", back.transform, 52f, Color.white);
                backLabel.text = "Back";
                Stretch(backLabel.rectTransform);
                Highlight(back, true);
            }

            var version = Label("Version", box, 30f, new Color(1f, 1f, 1f, 0.45f));
            version.text = "v" + TowerdefenceGame.Version;
            version.alignment = TextAlignmentOptions.BottomRight;
            Place(version.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, 10f), new Vector2(-16f, 50f));
        }

        /// <summary>Over the whole row, or over one of two buttons side by side (x = its middle).</summary>
        void RowLabel(Transform box, string text, float top, float x = 0f)
        {
            var label = Label(text, box, 44f, new Color(1f, 1f, 1f, 0.85f));
            label.text = text;
            float side = x != 0f ? BoxWidth / 2f - Column + 5f : 0f; // room left and right of a column
            Place(label.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(side + x, top - 50f), new Vector2(x - side, top));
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
            button.onClick.AddListener(GameSounds.Click);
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
            PixelLabel.Attach(text); // numbers in the drawn digits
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
