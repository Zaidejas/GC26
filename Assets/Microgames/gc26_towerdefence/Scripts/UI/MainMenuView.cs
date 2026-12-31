using System.Collections.Generic;
using TMPro;
using GC26.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace GC26.Towerdefence
{
    /// <summary>
    /// The game's own main menu, shown whenever no level is being played (LevelState.Waiting):
    /// title with Play, Settings, How to play and Lobby (back to the GC26 menu, rule 9; also in the pause menu
    /// and on the result screen); Play opens the level select,
    /// one button per level, and Back.
    /// How to play is a screen of its own with pictures of everything (HandbookView).
    /// Built from code with plain uGUI like the HUD; final look comes with the art (W5-W6).
    /// </summary>
    public class MainMenuView : MonoBehaviour
    {
        [SerializeField] TowerdefenceGame game;
        [SerializeField] LevelFlow level;
        [SerializeField] PlaceholderArt art;
        [Tooltip("Levels offered in the menu, in this order.")]
        [SerializeField] LevelData[] levels;
        [Tooltip("Button frame of the tutorial in the level list (Art/Own/32px/Button_Simulation), so it stands apart " +
                 "from the real levels. Empty = green like them.")]
        [SerializeField] Texture2D simulationButton;
        [Tooltip("Own button frames (Art/Own/32px/UI_Buttons, see UiSkin), also used by the settings screen.")]
        [SerializeField] Texture2D buttonSheet;
        [Tooltip("Screen units per pixel of the button frame (how thick the black line is).")]
        [SerializeField, Min(1)] int textButtonScale = 5;
        [Tooltip("Screen units per pixel of the settings screen buttons (Auto / upright / sideways).")]
        [SerializeField, Min(1)] int settingsIconScale = 5;
        [Tooltip("Screen units per pixel of the back arrow by the title of Settings and How to play.")]
        [SerializeField, Min(1)] int backArrowScale = 2;
        [Tooltip("Icons of How to play (Art/Own/16px/Handbook_Icons, 16x16): towers, enemies, bonuses, map, other, \"i\".")]
        [SerializeField] Texture2D handbookIcons;
        [Tooltip("Scroll bar of the handbook (Art/Own/16px/Scroll_Bar): the handle (4x12 in a 4x24 frame) and the track.")]
        [SerializeField] Texture2D scrollBar;
        [Tooltip("Letters of the title (Art/Own/32px/Title_Letters): L A S T B I O N, square " +
                 "(TitleBanner). Empty = the name in text.")]
        [SerializeField] Texture2D titleLetters;
        [Tooltip("Screen units per pixel of the title letters.")]
        [SerializeField, Min(1)] int titleScale = 4;
        [Tooltip("Black menu with dust falling behind it (TitleBanner.AddDust). Off for now: kept for later, for " +
                 "after the last level.")]
        [SerializeField] bool blackWithDust;

        /// <summary>Levels offered in the menu (the debug menu shows their enemy cards again).</summary>
        public System.Collections.Generic.IReadOnlyList<LevelData> Levels => WithSpecials();

        LevelData[] WithSpecials()
        {
            var all = new System.Collections.Generic.List<LevelData>();
            if (levels != null)
                foreach (var data in levels)
                {
                    all.Add(data);
                    if (data != null && data.special != null) all.Add(data.special);
                }
            return all.ToArray();
        }

        /// <summary>True while the menu is shown (no level running).</summary>
        public bool IsShown => _root != null && _root.activeSelf;

        static readonly Color Gold = new(1f, 0.84f, 0.31f);
        static readonly Color Green = new(0.22f, 0.55f, 0.24f);
        static readonly Color Grey = new(0.35f, 0.35f, 0.38f);
        static Texture2D _sheet;
        static int _textScale = 5;

        CanvasScaler _scaler;
        GameObject _root;
        GameObject _mainPage;
        GameObject _levelsPage;
        SettingsView _settings;
        HandbookView _handbook;
        Vector2Int _appliedScreen;

        void Start()
        {
            if (level == null || art == null)
            {
                Debug.LogError($"[{TowerdefenceGame.Id}] MainMenuView: assign Level and Art", this);
                enabled = false;
                return;
            }
            EnsureEventSystem();
            // The settings screen is built from code here, so the scene needs no extra object.
            _settings = gameObject.AddComponent<SettingsView>();
            _settings.UseArt(buttonSheet, textButtonScale, settingsIconScale, backArrowScale);
            _handbook = gameObject.AddComponent<HandbookView>();
            _handbook.Use(WithSpecials(), art, buttonSheet, textButtonScale, backArrowScale, handbookIcons, scrollBar);
            _sheet = buttonSheet;
            _textScale = textButtonScale;
            Build();
            ShowMain();
        }

        void Update()
        {
            if (_root == null) return;

            // Visible whenever no level is running, once the game has begun.
            bool show = level.State == LevelState.Waiting && (game == null || game.IsStarted);
            bool wasShown = _root.activeSelf;
            if (wasShown != show)
            {
                _root.SetActive(show);
                if (show) ShowMain();
            }
            if (!show) return;
            UpdateLock();
            ApplyScreen();
            if (wasShown) HandleBack(); // not with the key press that has just opened the menu
        }

        /// <summary>Esc on PC, Back on Android: a page back, on the first page the same as Lobby (rule 9).</summary>
        void HandleBack()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
            if (_settings.IsOpen || _settings.ClosedFrame == Time.frameCount) return; // the settings close themselves
            if (_handbook.IsOpen || _handbook.ClosedFrame == Time.frameCount) return;
            if (_lockWindow != null && _lockWindow.activeSelf) CloseLockWindow();
            else if (_mainPage.activeSelf) ExitToLobby();
            else ShowMain();
        }

        void ShowMain() => ShowPage(_mainPage);

        void ShowLevels() => ShowPage(_levelsPage);

        void ShowPage(GameObject page)
        {
            _mainPage.SetActive(page == _mainPage);
            _levelsPage.SetActive(page == _levelsPage);
            _lockTime = 0f;
            if (_lockWindow != null) CloseLockWindow();
        }

        /// <summary>Back to the GC26 menu; the score is the number of levels won.</summary>
        public void ExitToLobby()
        {
            int total = 0;
            if (levels != null)
                foreach (var l in WithSpecials()) if (LevelFlow.WasWon(l)) total++;
            if (game != null) game.ExitToMenu(total);
        }

        /// <summary>The shell scene has its own EventSystem; create one only when the game runs alone.</summary>
        void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem (towerdefence)");
            go.transform.SetParent(transform, false);
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        void ApplyScreen()
        {
            var screen = GameView.Size;
            if (screen == _appliedScreen || screen.x <= 0 || screen.y <= 0) return;
            _appliedScreen = screen;
            // Same rule as the HUD: the short side of the screen is 1080 reference pixels.
            bool portrait = screen.y > screen.x;
            _scaler.referenceResolution = portrait ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
            _scaler.matchWidthOrHeight = portrait ? 0f : 1f;
        }

        // ---------- layout (reference pixels, short side = 1080) ----------

        void Build()
        {
            var canvasGo = new GameObject("MainMenuCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 110; // above the HUD
            _scaler = canvasGo.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Dark layer over the field (the road stays faintly visible) that also blocks taps; or black with
            // falling dust (Black With Dust, for later).
            var dim = NewRect("Background", canvasGo.transform);
            Stretch(dim);
            dim.gameObject.AddComponent<Image>().color = blackWithDust ? Color.black : new Color(0.06f, 0.1f, 0.06f, 0.88f);
            if (blackWithDust) TitleBanner.AddDust(dim, titleScale);
            _root = dim.gameObject;

            // Buttons and text stay inside the safe area; the dark background covers the whole screen.
            var safe = SafeAreaFitter.Create(dim);
            BuildMainPage(safe);
            BuildLevelsPage(safe);

            var version = Label("Version", safe, 32f, new Color(1f, 1f, 1f, 0.45f));
            version.text = "v" + TowerdefenceGame.Version;
            version.alignment = TextAlignmentOptions.BottomRight;
            Place(version.rectTransform, Vector2.zero, Vector2.one, new Vector2(24f, 24f), new Vector2(-32f, -24f));
        }

        void BuildMainPage(Transform parent)
        {
            var page = Column("Main", parent, 760f);
            _mainPage = page.gameObject;

            float y = 0f;
            if (titleLetters != null)
            {
                float height = TitleBanner.Height(titleLetters, titleScale);
                var name = TitleBanner.Title(page, titleLetters, titleScale);
                Row(name, ref y, height);
                y += 40f;
            }
            else
            {
                var title = Label("Title", page, 120f, Gold);
                title.text = "Last Bastion";
                title.fontStyle = FontStyles.Bold;
                Row(title.rectTransform, ref y, 150f);
            }
            var subtitle = Label("Subtitle", page, 44f, new Color(1f, 1f, 1f, 0.7f));
            subtitle.text = "Tower Defense";
            Row(subtitle.rectTransform, ref y, 110f);

            var play = NewButton("Play", page, Green, ShowLevels);
            Row((RectTransform)play.transform, ref y, 140f);
            var playLabel = CenterLabel(play.transform, "Play");
            playLabel.fontSize = 64f;
            playLabel.fontStyle = FontStyles.Bold;
            y += 24f;
            var settings = NewButton("Settings", page, Green, () => _settings.Open());
            Row((RectTransform)settings.transform, ref y, 110f);
            CenterLabel(settings.transform, "Settings");
            y += 24f;
            var howTo = NewButton("HowTo", page, Grey, () => _handbook.Open());
            Row((RectTransform)howTo.transform, ref y, 110f);
            CenterLabel(howTo.transform, "How to play");
            if (_handbook.InfoIcon != null)
            {
                var icon = NewRect("Icon", howTo.transform);
                icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
                icon.anchoredPosition = new Vector2(75f, 0f);
                icon.sizeDelta = new Vector2(96f, 96f);
                var image = icon.gameObject.AddComponent<Image>();
                image.sprite = _handbook.InfoIcon;
                image.raycastTarget = false;
            }

            y += 24f;
            // Rule 9: always there, at least 120 tall; without the shell it only writes to the Console.
            var lobby = NewButton("Lobby", page, Grey, ExitToLobby);
            Row((RectTransform)lobby.transform, ref y, 120f);
            CenterLabel(lobby.transform, "Lobby");

            page.sizeDelta = new Vector2(page.sizeDelta.x, y);
        }

        /// <summary>Level select: one button per level, then Back.</summary>
        void BuildLevelsPage(Transform parent)
        {
            var page = Column("Levels", parent, 760f);
            _levelsPage = page.gameObject;

            float y = 0f;
            var title = Label("Title", page, 84f, Gold);
            title.text = "Choose a level";
            title.fontStyle = FontStyles.Bold;
            Row(title.rectTransform, ref y, 140f);

            if (levels != null)
            {
                foreach (var data in levels)
                {
                    if (data == null) continue;
                    var chosen = data;
                    var button = NewButton(data.displayName, page, Green, () => level.StartLevel(chosen));
                    if (data.isTutorial) UiSkin.Apply(button, simulationButton, 0, _textScale, sliced: true);
                    Row((RectTransform)button.transform, ref y, 130f);
                    CenterLabel(button.transform, data.displayName);
                    if (data.special != null)
                    {
                        // The same place from another side: a smaller button hanging under this one, their frames joined.
                        var special = data.special;
                        var other = NewButton(special.displayName, page, Green, () => OpenSpecial(special));
                        UiSkin.Apply(other, special.menuButton, 0, _textScale, sliced: true);
                        y -= _textScale;
                        Row((RectTransform)other.transform, ref y, SpecialHeight);
                        ((RectTransform)other.transform).sizeDelta = new Vector2(-SpecialNarrower, SpecialHeight);
                        button.transform.SetAsLastSibling(); // over its upper edge
                        CenterLabel(other.transform, special.displayName).fontSize = 44f;
                        AddLock(other, special);
                    }
                    y += 20f;
                }
            }

            y += 20f;
            var back = NewButton("Back", page, Grey, ShowMain);
            Row((RectTransform)back.transform, ref y, 110f);
            CenterLabel(back.transform, "Back");

            page.sizeDelta = new Vector2(page.sizeDelta.x, y);
        }

        // ---------- the lock on a special level ----------

        const float SpecialHeight = 90f, SpecialNarrower = 110f;
        const int LockScale = 5;         // screen units per pixel
        const float LockWait = 0.5f;     // seconds before it opens, so it is seen closed
        const float LockFps = 9f;
        const float CoverSeconds = 0.8f; // then the grey falls off the button, from the lock to the other side
        static readonly Color32 CoverColor = new(52, 52, 55, 255), CoverEdge = new(0, 0, 0, 255);
        LevelData _special;
        Image _lock;
        Sprite[] _lockFrames;
        float _lockTime; // seconds the level list has been open
        Texture2D _cover; // the locked button's grey, pixel by pixel
        RawImage _coverImage;
        float[] _coverGoes; // when each pixel goes, 0..1
        float _coverShown = -1f;
        GameObject _lockWindow;
        TMP_Text _lockCount;
        readonly System.Collections.Generic.List<Image> _lockMines = new();

        void AddLock(Button button, LevelData special)
        {
            if (special.lockSheet == null) return;
            _special = special;
            var cover = NewRect("Cover", button.transform);
            Stretch(cover);
            cover.SetAsFirstSibling(); // under the name
            _coverImage = cover.gameObject.AddComponent<RawImage>();
            _coverImage.raycastTarget = false;
            var area = ((RectTransform)button.transform).rect;
            int w = Mathf.Max(4, Mathf.RoundToInt(area.width / _textScale)), h = Mathf.Max(4, Mathf.RoundToInt(area.height / _textScale));
            _cover = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            _coverImage.texture = _cover;
            _coverGoes = new float[w * h];
            var random = new System.Random(31);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                // Every second pixel first, like the smoke and the lock itself.
                float far = Mathf.Clamp01(Vector2.Distance(new Vector2(x, y), new Vector2(w, h)) / w);
                _coverGoes[y * w + x] = 0.65f * far + ((x + y) % 2 == 0 ? 0f : 0.2f) + 0.14f * (float)random.NextDouble();
            }

            int size = special.lockSheet.height;
            _lockFrames = art.Frames(special.lockSheet, size, size, new Vector2(0.5f, 0.5f), size);
            var rect = NewRect("Lock", button.transform);
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f); // on the right edge
            rect.anchoredPosition = new Vector2(-10f, 0f);
            rect.sizeDelta = Vector2.one * size * LockScale;
            _lock = rect.gameObject.AddComponent<Image>();
            _lock.raycastTarget = false;
        }

        void OnDestroy() { if (_cover != null) Destroy(_cover); }

        void OpenSpecial(LevelData special)
        {
            if (LevelFlow.IsOpen(special)) level.StartLevel(special);
            else ShowLockWindow();
        }

        void UpdateLock()
        {
            if (_lock == null || !_levelsPage.activeSelf) return;
            float opening = 0f; // seconds since the lock began to open
            if (LevelFlow.OpensNow(_special))
            {
                _lockTime += Time.unscaledDeltaTime;
                opening = Mathf.Max(0f, _lockTime - LockWait);
                if (opening * LockFps >= _lockFrames.Length + CoverSeconds * LockFps) LevelFlow.SeenOpen(_special);
            }
            bool seen = LevelFlow.IsOpen(_special) && !LevelFlow.OpensNow(_special);
            int frame = opening > 0f ? Mathf.FloorToInt(opening * LockFps) + 1 : 0;
            _lock.enabled = !seen && frame < _lockFrames.Length;
            if (_lock.enabled) _lock.sprite = _lockFrames[frame];
            ShowCover(seen ? 1f : Mathf.Clamp01((opening - (_lockFrames.Length - 2) / LockFps) / CoverSeconds));
        }

        /// <summary>The grey over the button: 0 whole, 1 gone.</summary>
        void ShowCover(float gone)
        {
            if (Mathf.Approximately(gone, _coverShown)) return;
            _coverShown = gone;
            _coverImage.enabled = gone < 1f;
            int w = _cover.width, h = _cover.height;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (gone > 0f && _coverGoes[y * w + x] <= gone) continue; // clear
                pixels[y * w + x] = x == 0 || y == 0 || x == w - 1 || y == h - 1 ? CoverEdge : CoverColor;
            }
            _cover.SetPixels32(pixels);
            _cover.Apply(false);
        }

        /// <summary>The window over the level list: what opens the lock and how much of it is done.</summary>
        void ShowLockWindow()
        {
            if (_lockWindow == null) BuildLockWindow();
            int done = LevelFlow.TaskDone(_special);
            _lockCount.text = $"{done} / {_special.lockKills}";
            for (int i = 0; i < _lockMines.Count; i++) _lockMines[i].color = i < done ? Color.white : new Color(0f, 0f, 0f, 0.45f);
            _lockWindow.SetActive(true);
        }

        void BuildLockWindow()
        {
            var dim = NewRect("LockWindow", _root.transform);
            Stretch(dim);
            dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
            var away = dim.gameObject.AddComponent<Button>(); // a tap beside the window closes it too
            away.transition = Selectable.Transition.None;
            away.onClick.AddListener(CloseLockWindow);
            _lockWindow = dim.gameObject;

            var window = Column("Window", dim, 820f);
            var back = window.gameObject.AddComponent<Image>();
            back.sprite = UiSkin.Frame(_sheet, UiSkin.Plain, _textScale, sliced: true);
            back.type = Image.Type.Sliced;
            if (back.sprite == null) back.color = Grey;
            float y = 40f;
            var picture = NewRect("Lock", window);
            picture.anchorMin = picture.anchorMax = picture.pivot = new Vector2(0.5f, 1f);
            picture.anchoredPosition = new Vector2(0f, -y);
            picture.sizeDelta = Vector2.one * _lockFrames[0].rect.width * 10f;
            var image = picture.gameObject.AddComponent<Image>();
            image.sprite = _lockFrames[0];
            image.raycastTarget = false;
            y += picture.sizeDelta.y + 20f;
            var title = Label("Title", window, 60f, Gold);
            title.text = _special.displayName;
            Row(title.rectTransform, ref y, 80f);
            var task = Label("Task", window, 44f, Color.white);
            task.text = _special.lockTask;
            task.textWrappingMode = TextWrappingModes.Normal;
            Row(task.rectTransform, ref y, 130f);
            task.rectTransform.sizeDelta = new Vector2(-150f, 130f);

            var build = FindAnyObjectByType<BuildManager>();
            var mine = build != null && build.Mine != null ? MineUnit.Frames(build.Mine, art) : null;
            if (mine != null)
            {
                const float size = 80f, step = 104f;
                y += 16f;
                for (int i = 0; i < _special.lockKills; i++)
                {
                    var spot = NewRect("Mine", window);
                    spot.anchorMin = spot.anchorMax = spot.pivot = new Vector2(0.5f, 1f);
                    spot.anchoredPosition = new Vector2((i - (_special.lockKills - 1) / 2f) * step, -y);
                    spot.sizeDelta = Vector2.one * size;
                    var icon = spot.gameObject.AddComponent<Image>();
                    icon.sprite = mine[0];
                    icon.raycastTarget = false;
                    _lockMines.Add(icon);
                }
                y += size;
            }
            _lockCount = Label("Count", window, 60f, Color.white);
            Row(_lockCount.rectTransform, ref y, 110f);
            var ok = NewButton("Ok", window, Green, CloseLockWindow);
            y += 8f;
            Row((RectTransform)ok.transform, ref y, 120f);
            ((RectTransform)ok.transform).sizeDelta = new Vector2(-420f, 120f);
            CenterLabel(ok.transform, "OK");
            window.sizeDelta = new Vector2(window.sizeDelta.x, y + 40f);
        }

        void CloseLockWindow() => _lockWindow.SetActive(false);

        // ---------- small builders ----------

        /// <summary>A centered column; children are stacked from the top with Row.</summary>
        static RectTransform Column(string name, Transform parent, float width)
        {
            var rect = NewRect(name, parent);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, 0f);
            return rect;
        }

        /// <summary>Places a child as the next row of a column, full width, `height` tall.</summary>
        static void Row(RectTransform child, ref float y, float height)
        {
            child.anchorMin = new Vector2(0f, 1f);
            child.anchorMax = new Vector2(1f, 1f);
            child.pivot = new Vector2(0.5f, 1f);
            child.anchoredPosition = new Vector2(0f, -y);
            child.sizeDelta = new Vector2(0f, height);
            y += height;
        }

        static Button NewButton(string name, Transform parent, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var rect = NewRect(name, parent);
            rect.gameObject.AddComponent<Image>().color = Color.white;
            var button = rect.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.15f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.3f);
            colors.selectedColor = color; // otherwise the last pressed button stays white
            button.colors = colors;
            button.onClick.AddListener(GameSounds.Click);
            button.onClick.AddListener(onClick);
            // Own art: the green frame for green buttons (Play, Settings, levels), the grey one for the rest.
            UiSkin.Apply(button, _sheet, color == Green ? UiSkin.Green : UiSkin.Plain, _textScale, sliced: true);
            return button;
        }

        static TMP_Text CenterLabel(Transform button, string text)
        {
            var label = Label("Label", button, 52f, Color.white);
            label.text = text;
            Stretch(label.rectTransform);
            return label;
        }

        static TMP_Text Label(string name, Transform parent, float size, Color color)
        {
            var text = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            TowerdefenceFont.Apply(text);
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.richText = true;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            PixelLabel.Attach(text); // numbers in the drawn digits
            return text;
        }

        static RectTransform NewRect(string name, Transform parent)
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
