using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static GC26.Core.Menu.DesktopUi;

namespace GC26.Core.Menu
{
    /// <summary>
    /// EhuOS: the shell's main menu as a desktop in the style of Windows 11 (dark theme), built in code from the
    /// registry that GC26 → Sync Microgames writes.
    /// - Every game is an icon on the desktop: double-click opens it in a window, hold (or right click) shows "About".
    /// - Game windows can be moved by the title bar, minimized, maximized and closed; several can be open,
    ///   only the focused one runs (see <see cref="WindowedGame"/>). Lobby in a game closes its window.
    /// - The taskbar (50% transparent) has Start and a button per open game in the middle, the clock on the right.
    /// - Start: all games, Help, Properties (system info and activation key) and Shut down ("Are you sure?").
    /// Icon of a game: Assets/Microgames/&lt;id&gt;/Resources/&lt;id&gt;/&lt;id&gt;_icon.png, PNG 256x256
    /// (optional, a coloured tile with initials otherwise).
    /// </summary>
    [RequireComponent(typeof(MicrogameRunner))]
    public class MicrogameMenu : MonoBehaviour
    {
        [SerializeField] string systemName = "EhuOS";
        [SerializeField] string wallpaperTitle = "EHU GAME CREATION";

        // Sizes in reference pixels (canvas 1920x1080, landscape).
        const float TaskbarHeight = 64f, TaskButton = 52f;
        const float CellWidth = 116f, CellHeight = 124f, DesktopPad = 10f, IconSize = 56f;
        const float TitleHeight = 40f;
        static readonly Vector2 PortraitArea = new Vector2(405, 720), LandscapeArea = new Vector2(960, 540);
        const float AnimTime = 0.22f;
        const int ShellLayer = 5; // UI

        MicrogameRunner runner;
        GameObject view;
        Camera shellCamera;
        RectTransform desktopRoot, topRoot, desktop, windowLayer, popupLayer, fxLayer;
        RectTransform taskButtons, taskbarBar;
        // Screen.safeArea (notch, rounded corners, home bar) on each canvas: icons, windows, taskbar content and
        // Start stay inside; the wallpaper and the taskbar background still fill the whole screen.
        RectTransform desktopSafe, topSafe;
        Rect lastSafeArea;
        Vector2Int lastSafeScreen;
        readonly List<CanvasScaler> scalers = new List<CanvasScaler>();
        float uiScale;
        DesktopRaycaster desktopRaycaster;
        GameObject eventSystem;
        Text clock, date;
        string clockMinute;
        readonly List<RectTransform> icons = new List<RectTransform>();
        readonly List<WindowedGame> games = new List<WindowedGame>();
        WindowedGame focused;
        DesktopIcon selectedIcon;
        GameObject startMenu, dialog;
        Vector2 lastDesktopSize;
        bool switching, shuttingDown;
        DisplaySettings display;
        Vector2Int screenSize; // the game screen, read in Update (Screen.* outside the player loop can be another view)

        void Awake()
        {
            // The desktop is landscape; games stay portrait inside their windows.
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.LandscapeLeft;
        }

        void Start()
        {
            runner = GetComponent<MicrogameRunner>();
            display = DisplaySettings.Load();
            Build();
        }

        void Update()
        {
            screenSize = new Vector2Int(Screen.width, Screen.height);
            ApplyScale();
            ApplySafeArea();
            LayoutIcons();
            KeepOneListenerAndEvents();

            var now = DateTime.Now;
            var minute = now.ToString("HH:mm");
            if (clock && minute != clockMinute)
            {
                clock.text = clockMinute = minute;
                date.text = now.ToString("dd.MM.yyyy");
            }

            // The focused game draws into its window; the desktop ignores taps there.
            desktopRaycaster.blocked = default;
            if (focused != null && focused.Loaded && !focused.fullscreen && !switching && focused.window.gameObject.activeSelf)
            {
                var px = ScreenRect(focused.window.gameArea);
                focused.Adapt(new Rect(px.x / Screen.width, px.y / Screen.height, px.width / Screen.width, px.height / Screen.height));
                desktopRaycaster.blocked = px;
            }

            // Esc on PC, Back on Android, when no game has focus: close what is open, otherwise ask to shut down.
            if (focused == null && !shuttingDown && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (dialog) CloseDialog();
                else if (startMenu) CloseStart();
                else ShowShutDown();
            }
        }

        // ================================================================ build

        void Build()
        {
            view = new GameObject("MenuView");
            view.transform.SetParent(transform, false);

            // Draws first: wallpaper, icons and windows. Game cameras draw over it inside their windows.
            shellCamera = new GameObject("MenuCamera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            shellCamera.transform.SetParent(view.transform, false);
            shellCamera.clearFlags = CameraClearFlags.SolidColor;
            shellCamera.backgroundColor = Color.black;
            shellCamera.orthographic = true;
            shellCamera.cullingMask = 1 << ShellLayer;
            shellCamera.depth = -1000;
            shellCamera.nearClipPlane = 0.1f;
            shellCamera.farClipPlane = 100f;

            var es = eventSystem = new GameObject("MenuEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(view.transform, false);

            // Desktop canvas: on the shell camera, under the games. Top canvas: overlay, above everything.
            desktopRoot = NewCanvas("DesktopCanvas", RenderMode.ScreenSpaceCamera, 0);
            desktopRaycaster = desktopRoot.gameObject.AddComponent<DesktopRaycaster>();
            topRoot = NewCanvas("TopCanvas", RenderMode.ScreenSpaceOverlay, 100);
            topRoot.gameObject.AddComponent<GraphicRaycaster>();

            var wallpaper = NewImage("Wallpaper", desktopRoot, DesktopArt.Wallpaper(), Color.white);
            wallpaper.raycastTarget = false;
            var fitter = wallpaper.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 1024f / 576f;

            var title = NewText("WallpaperTitle", desktopRoot, wallpaperTitle, 92, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.9f), true);
            // Proportional box, so the title fits both a 1920x1080 monitor and a phone.
            title.rectTransform.anchorMin = new Vector2(0.1f, 0.4f);
            title.rectTransform.anchorMax = new Vector2(0.9f, 0.62f);
            title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 30;
            title.resizeTextMaxSize = 92;
            var glow = title.gameObject.AddComponent<Shadow>();
            glow.effectColor = new Color(0.3f, 0.75f, 1f, 0.35f);
            glow.effectDistance = new Vector2(0, -4);

            desktopSafe = NewRect("SafeArea", desktopRoot);
            Stretch(desktopSafe);
            topSafe = NewRect("SafeArea", topRoot);
            Stretch(topSafe);

            // Empty desktop: clears the selection, closes Start, takes focus away from games.
            var desk = NewImage("Desktop", desktopSafe, null, Color.clear);
            desktop = desk.rectTransform;
            Stretch(desktop, 0, TaskbarHeight, 0, 0);
            desk.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                SelectIcon(null);
                CloseStart();
                Focus(null);
            });

            var watermark = NewText("Version", desktop, $"{systemName}\nVersion {Application.version}", 18, TextAnchor.LowerRight, new Color(1, 1, 1, 0.45f));
            Pin(watermark.rectTransform, new Vector2(1, 0), new Vector2(-16, 12), new Vector2(400, 60));

            var registry = runner.Registry.games;
            if (registry.Length == 0)
            {
                var msg = NewText("Empty", desktop, "No games yet. GC26 → Sync Microgames", 24, TextAnchor.UpperCenter, DesktopArt.TextSecondary);
                Stretch(msg.rectTransform, 0, 0, 0, 640);
            }
            foreach (var game in registry)
                icons.Add(NewDesktopIcon(game));

            windowLayer = NewRect("Windows", desktopSafe);
            Stretch(windowLayer, 0, TaskbarHeight, 0, 0);

            BuildTaskbar();
            popupLayer = NewRect("Popups", topRoot); // full screen: the dialog veil covers the notch strip too
            Stretch(popupLayer);
            fxLayer = NewRect("Effects", topRoot);
            Stretch(fxLayer);
            ApplyScale();
            ApplySafeArea();
        }

        /// <summary>
        /// UI scale: on a PC monitor the desktop is laid out for 1920x1080 (as before); on a phone or tablet one
        /// unit is at least 1/160 inch (Android "dp"), so icons, the taskbar and windows are finger-sized and
        /// a portrait game window fills about the screen width. Whichever is larger wins.
        /// </summary>
        void ApplyScale()
        {
            float w = Screen.width, h = Screen.height;
            if (w <= 0 || h <= 0) return;
            var fit = Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(w / 1920f, 2f), Mathf.Log(h / 1080f, 2f), 0.5f));
            var physical = Screen.dpi > 0 ? Screen.dpi / 160f : 0f;
            var scale = Mathf.Max(fit, physical, 0.25f);
            if (Mathf.Approximately(scale, uiScale)) return;
            uiScale = scale;
            foreach (var s in scalers) s.scaleFactor = scale;
            lastDesktopSize = default; // lay the icons out again
        }

        /// <summary>
        /// Fits the safe-area rects to Screen.safeArea, and stretches the taskbar background from the bottom
        /// of the screen up to the top of the taskbar, so no strip under the home bar is left uncovered.
        /// </summary>
        void ApplySafeArea()
        {
            var area = Screen.safeArea;
            var screen = new Vector2Int(Screen.width, Screen.height);
            if (!desktopSafe || screen.x <= 0 || screen.y <= 0 || (area == lastSafeArea && screen == lastSafeScreen)) return;
            lastSafeArea = area;
            lastSafeScreen = screen;

            var min = new Vector2(area.xMin / screen.x, area.yMin / screen.y);
            var max = new Vector2(area.xMax / screen.x, area.yMax / screen.y);
            foreach (var rt in new[] { desktopSafe, topSafe })
            {
                rt.anchorMin = min;
                rt.anchorMax = max;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
            }
            taskbarBar.anchorMin = Vector2.zero;
            taskbarBar.anchorMax = new Vector2(1, min.y);
            taskbarBar.pivot = new Vector2(0.5f, 0);
            taskbarBar.offsetMin = Vector2.zero;
            taskbarBar.offsetMax = new Vector2(0, TaskbarHeight);
            lastDesktopSize = default; // lay the icons out again in the new space
        }

        RectTransform NewCanvas(string name, RenderMode mode, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler));
            go.layer = ShellLayer;
            go.transform.SetParent(view.transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = mode;
            canvas.sortingOrder = order;
            if (mode == RenderMode.ScreenSpaceCamera)
            {
                canvas.worldCamera = shellCamera;
                canvas.planeDistance = 10f;
            }
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; // factor set by ApplyScale
            scalers.Add(scaler);
            return (RectTransform)go.transform;
        }

        RectTransform NewDesktopIcon(MicrogameManifest game)
        {
            var highlight = NewPanel(game.id, desktop, Color.white, Color.white, 4, 0);
            highlight.color = Color.clear;
            var rt = highlight.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(CellWidth - 8, CellHeight - 8);

            var card = Card(rt, game, IconSize);
            Pin(card, new Vector2(0.5f, 1), new Vector2(0, -8), card.sizeDelta);

            var label = NewText("Title", rt, TitleOf(game), 17, TextAnchor.UpperCenter, Color.white);
            label.resizeTextForBestFit = true; // long one-word titles shrink instead of breaking mid-word
            label.resizeTextMinSize = 12;
            label.resizeTextMaxSize = 17;
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.9f);
            shadow.effectDistance = new Vector2(1, -1.5f);
            Stretch(label.rectTransform, 4, 2, 4, IconSize + 14);

            var icon = highlight.gameObject.AddComponent<DesktopIcon>();
            icon.highlight = highlight;
            icon.onSelect = i => { CloseStart(); SelectIcon(i); };
            icon.onOpen = i => Launch(game, card);
            icon.onAbout = i => ShowAbout(game, card);
            return rt;
        }

        void BuildTaskbar()
        {
            // Background: from the bottom of the screen (under the home bar) up to the taskbar top, see ApplySafeArea.
            var bar = NewImage("Taskbar", topRoot, null, DesktopArt.Taskbar);
            taskbarBar = bar.rectTransform;
            taskbarBar.anchorMin = Vector2.zero;
            taskbarBar.anchorMax = new Vector2(1, 0);
            taskbarBar.pivot = new Vector2(0.5f, 0);
            taskbarBar.sizeDelta = new Vector2(0, TaskbarHeight);
            var line = NewImage("TopLine", taskbarBar, null, new Color(1, 1, 1, 0.08f));
            line.raycastTarget = false;
            Top(line.rectTransform, 1);
            topSafe.SetAsLastSibling(); // taskbar content and Start draw over the taskbar background

            // Content: Start, game buttons and the clock, in the bottom strip of the safe area.
            var rt = NewRect("TaskbarContent", topSafe);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(0, TaskbarHeight);

            // Centre: Start, then a button per open game (Windows 11 layout).
            taskButtons = NewRect("Center", rt);
            taskButtons.anchorMin = taskButtons.anchorMax = taskButtons.pivot = new Vector2(0.5f, 0.5f);
            var row = taskButtons.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 6;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = false;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var fit = taskButtons.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            taskButtons.sizeDelta = new Vector2(0, TaskButton);

            var start = NewFlatButton("Start", taskButtons, ToggleStart);
            ((RectTransform)start.transform).sizeDelta = new Vector2(TaskButton, TaskButton);
            var logo = NewLogo(start.transform, 30);
            Pin(logo, new Vector2(0.5f, 0.5f), Vector2.zero, logo.sizeDelta);

            // Right: time and date.
            var tray = NewRect("Clock", rt);
            Pin(tray, new Vector2(1, 0.5f), new Vector2(-16, 0), new Vector2(140, TaskbarHeight));
            clock = NewText("Time", tray, "", 18, TextAnchor.LowerRight, DesktopArt.Text);
            Stretch(clock.rectTransform, 0, TaskbarHeight / 2, 0, 6);
            date = NewText("Date", tray, "", 17, TextAnchor.UpperRight, DesktopArt.Text);
            Stretch(date.rectTransform, 0, 6, 0, TaskbarHeight / 2);
        }

        /// <summary>EhuOS logo: an accent tile with a white "E".</summary>
        static RectTransform NewLogo(Transform parent, float size)
        {
            var tile = NewPanel("Logo", parent, DesktopArt.Accent, DesktopArt.Accent, 6, 0);
            tile.raycastTarget = false;
            var rt = tile.rectTransform;
            rt.sizeDelta = new Vector2(size, size);
            var e = NewText("E", rt, "E", Mathf.RoundToInt(size * 0.7f), TextAnchor.MiddleCenter, Color.white, true);
            Stretch(e.rectTransform);
            return rt;
        }

        // ================================================================ desktop

        /// <summary>Icons go top to bottom, then the next column, like on a PC desktop.</summary>
        void LayoutIcons()
        {
            var size = desktop.rect.size;
            if (size == lastDesktopSize || size.y <= 0) return;
            lastDesktopSize = size;

            // Portrait (a phone): a home-screen grid, 4 big icons per row, left to right.
            if (size.y > size.x)
            {
                const int columns = 4;
                var k = (size.x - DesktopPad * 2) / (columns * CellWidth);
                for (var i = 0; i < icons.Count; i++)
                {
                    int col = i % columns, row = i / columns;
                    icons[i].localScale = new Vector3(k, k, 1);
                    icons[i].anchoredPosition = new Vector2(DesktopPad + col * CellWidth * k, -(DesktopPad + row * CellHeight * k));
                }
                return;
            }

            // Landscape (a PC): desktop icons top to bottom, then the next column.
            var rows = Mathf.Max(1, Mathf.FloorToInt((size.y - DesktopPad * 2) / CellHeight));
            for (var i = 0; i < icons.Count; i++)
            {
                int col = i / rows, row = i % rows;
                icons[i].localScale = Vector3.one;
                icons[i].anchoredPosition = new Vector2(DesktopPad + col * CellWidth, -(DesktopPad + row * CellHeight));
            }
        }

        /// <summary>
        /// Hides the desktop for a full-screen game. The shell camera stays on and keeps the screen black under
        /// the game (a game may have no camera drawing to the screen, only overlay UI).
        /// </summary>
        void SetDesktopShown(bool shown)
        {
            desktopRoot.gameObject.SetActive(shown);
            topRoot.gameObject.SetActive(shown);
            nextShellCheck = 0f;
            KeepOneListenerAndEvents();
        }

        float nextShellCheck;

        /// <summary>
        /// Unity needs exactly one active AudioListener and one EventSystem. The shell's are on unless a
        /// full-screen game brings its own. Many games have no listener, and some make an EventSystem only when
        /// EventSystem.current is null, which it isn't while they load, so they end up with none.
        /// </summary>
        void KeepOneListenerAndEvents()
        {
            if (Time.unscaledTime < nextShellCheck) return;
            nextShellCheck = Time.unscaledTime + 0.25f;

            var own = shellCamera.GetComponent<AudioListener>();
            var otherListener = false;
            foreach (var listener in FindObjectsByType<AudioListener>())
                if (listener != own && listener.isActiveAndEnabled) { otherListener = true; break; }
            own.enabled = !otherListener;

            // Windowed games have their EventSystems switched off (WindowedGame.Scan); the desktop needs the shell's.
            var shellEvents = desktopRoot.gameObject.activeSelf;
            if (!shellEvents)
            {
                shellEvents = true;
                foreach (var es in FindObjectsByType<EventSystem>())
                    if (es.gameObject != eventSystem && es.isActiveAndEnabled) { shellEvents = false; break; }
            }
            if (eventSystem.activeSelf != shellEvents) eventSystem.SetActive(shellEvents);
        }

        void SelectIcon(DesktopIcon icon)
        {
            if (selectedIcon && selectedIcon != icon) selectedIcon.SetSelected(false);
            selectedIcon = icon;
            if (icon) icon.SetSelected(true);
        }

        // ================================================================ game windows

        void Launch(MicrogameManifest game, RectTransform from)
        {
            CloseStart();
            CloseDialog();
            SelectIcon(null);

            foreach (var open in games)
                if (open.game.id == game.id) { Restore(open); return; }

            if (!Application.CanStreamedLevelBeLoaded(game.entry_scene))
            {
                Debug.LogError($"[GC26] {game.id}: scene {game.entry_scene} is not in Build Settings. Run GC26 → Sync Microgames.");
                ShowMessage("Can't open " + TitleOf(game), "The game is not installed. Run GC26 → Sync Microgames.");
                return;
            }

            var entry = new WindowedGame(game, NewGameWindow(game));
            games.Add(entry);
            RefreshTaskbar();
            StartCoroutine(RunGame(entry, from));
        }

        IEnumerator RunGame(WindowedGame entry, RectTransform from)
        {
            var win = entry.window;
            var target = new Rect(win.Rect.anchoredPosition - win.Rect.sizeDelta / 2, win.Rect.sizeDelta);
            yield return Focusing(entry);
            yield return Morph(win.Rect, RectIn(from, windowLayer), target);

            float keepScale = 1f;
            yield return runner.Play(entry.game,
                score =>
                {
                    Debug.Log($"[GC26] {entry.game.id} finished, score {score?.ToString() ?? "none"}");
                    // The runner resets Time.timeScale; give the focused game its own back.
                    if (focused != null && focused != entry) Time.timeScale = keepScale;
                },
                scene =>
                {
                    entry.scene = scene;
                    win.loading.enabled = false;
                    if (WindowedGame.NeedsFullscreen(win.mode, scene, out var reason))
                    {
                        // Full screen: the other games freeze, the desktop hides until this game exits.
                        Debug.Log($"[EhuOS] {entry.game.id} opens full screen: {reason}");
                        entry.fullscreen = true;
                        foreach (var g in games) if (g != entry) g.Freeze();
                        focused = entry;
                        SetDesktopShown(false); // the game uses its own EventSystem and listener
                        return;
                    }
                    entry.Adapt(ViewportOf(win), true);
                    if (focused != entry)
                    {
                        entry.Freeze();
                        if (focused != null && focused.Loaded) SceneManager.SetActiveScene(focused.scene);
                    }
                },
                () =>
                {
                    if (entry.closeRequested) keepScale = Time.timeScale; // belongs to the focused game
                    return entry.closeRequested;
                });

            // The game called exit (Lobby / Quit) or the window was closed.
            games.Remove(entry);
            if (entry.fullscreen) SetDesktopShown(true);
            if (focused == entry)
            {
                focused = null;
                Time.timeScale = 1f;
            }
            if (focused != null && focused.Loaded) SceneManager.SetActiveScene(focused.scene);
            RefreshTaskbar();
            yield return FadeOut(win.Rect);
            Destroy(win.gameObject);
        }

        GameWindow NewGameWindow(MicrogameManifest game)
        {
            var mode = display.Resolve(game);
            var areaSize = mode == DisplaySettings.Landscape ? LandscapeArea : PortraitArea;
            // On a small screen (a phone) the window shrinks to fit the desktop, keeping the game's aspect.
            var room = windowLayer.rect.size - new Vector2(8, 8);
            var fitK = Mathf.Min(1f, room.x / NormalWindowSize(areaSize).x, room.y / NormalWindowSize(areaSize).y);
            if (fitK < 1f) areaSize *= fitK;
            var size = NormalWindowSize(areaSize);
            var rt = NewRect(game.id, windowLayer);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            var cascade = games.Count % 6;
            // Cascade new windows only where there is room for it; on a phone they open in the middle.
            rt.anchoredPosition = fitK < 1f || size.x > room.x - 200 ? Vector2.zero : new Vector2(-80 + cascade * 40, 20 - cascade * 30);
            Surface(rt, DesktopArt.Mica, DesktopArt.Stroke);
            var win = rt.gameObject.AddComponent<GameWindow>();
            win.mode = mode;
            win.areaSize = areaSize;
            win.NormalPosition = rt.anchoredPosition;

            // Title bar: icon, title, minimize / maximize / close (46x40 like Windows 11 caption buttons).
            var bar = NewImage("TitleBar", rt, null, Color.clear);
            win.titleBar = bar.rectTransform;
            Top(bar.rectTransform, TitleHeight);
            var drag = bar.gameObject.AddComponent<WindowTitleBar>();
            drag.window = win;
            drag.onDrag = delta => MoveWindow(win, delta);
            drag.onDoubleClick = () => ToggleMaximize(win);

            var card = Card(bar.rectTransform, game, 18);
            Pin(card, new Vector2(0, 0.5f), new Vector2(12, 0), card.sizeDelta);
            win.title = NewText("Title", bar.rectTransform, TitleOf(game), 16, TextAnchor.MiddleLeft, DesktopArt.Text);
            win.title.horizontalOverflow = HorizontalWrapMode.Overflow;
            Stretch(win.title.rectTransform, 40, 0, 140, 0);

            CaptionButton(bar.rectTransform, 0, "close", DesktopArt.CloseRed, () => CloseGame(win));
            win.maximizeButton = CaptionButton(bar.rectTransform, 1, "max", null, () => ToggleMaximize(win));
            CaptionButton(bar.rectTransform, 2, "min", null, () => StartCoroutine(Minimize(win)));

            // Body: black behind the game area (9:16 or 16:9, centred when maximized).
            var body = NewImage("Body", rt, null, Color.black);
            Stretch(body.rectTransform, 1, 1, 1, TitleHeight);
            var area = NewRect("GameArea", body.rectTransform);
            Stretch(area);
            var aspect = area.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = areaSize.x / areaSize.y;
            win.gameArea = area;

            win.snapshot = new GameObject("Snapshot", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            win.snapshot.transform.SetParent(area, false);
            win.snapshot.raycastTarget = false;
            win.snapshot.enabled = false;
            Stretch(win.snapshot.rectTransform);

            win.loading = NewText("Loading", area, "Loading…", 20, TextAnchor.MiddleCenter, DesktopArt.TextSecondary);
            Stretch(win.loading.rectTransform);

            win.onFocus = () => FocusWindow(win);
            win.SetFocused(false);
            return win;
        }

        static Vector2 NormalWindowSize(Vector2 area) => new Vector2(area.x + 2, area.y + TitleHeight + 1);

        static RectTransform CaptionButton(RectTransform bar, int index, string glyph, Color? hover, Action onClick)
        {
            var b = NewFlatButton(glyph, bar, onClick, hover, 0);
            var rt = (RectTransform)b.transform;
            Pin(rt, new Vector2(1, 1), new Vector2(-index * 46, 0), new Vector2(46, TitleHeight));
            Glyph(rt, glyph, DesktopArt.Text, glyph == "close" ? 11 : 10);
            return rt;
        }

        WindowedGame EntryOf(GameWindow win)
        {
            foreach (var g in games) if (g.window == win) return g;
            return null;
        }

        void FocusWindow(GameWindow win)
        {
            CloseStart();
            var entry = EntryOf(win);
            if (entry != null) Focus(entry);
        }

        void Focus(WindowedGame target)
        {
            if (target == focused && (target == null || !target.Frozen)) { BringToFront(target); return; }
            StartCoroutine(Focusing(target));
        }

        /// <summary>
        /// Moves focus between windows: the old game leaves a still frame in its window and freezes,
        /// the new one wakes up with its own time scale.
        /// </summary>
        IEnumerator Focusing(WindowedGame target)
        {
            while (switching) yield return null;
            switching = true;

            var previous = focused;
            if (previous != null && previous != target && previous.Loaded && !previous.Frozen)
            {
                yield return new WaitForEndOfFrame();
                if (previous.Loaded)
                {
                    previous.window.ShowSnapshot(Capture(ScreenRect(previous.window.gameArea)));
                    previous.Freeze();
                }
            }

            focused = target;
            if (target != null)
            {
                target.window.gameObject.SetActive(true);
                target.Unfreeze();
                target.window.ClearSnapshot();
            }
            else Time.timeScale = 1f;

            BringToFront(target);
            foreach (var g in games) g.window.SetFocused(g == focused);
            RefreshTaskbar();
            switching = false;
        }

        void BringToFront(WindowedGame target)
        {
            if (target != null) target.window.transform.SetAsLastSibling();
        }

        IEnumerator Minimize(GameWindow win)
        {
            var entry = EntryOf(win);
            if (entry == null) yield break;
            if (focused == entry) yield return Focusing(null);
            win.gameObject.SetActive(false);
            RefreshTaskbar();
        }

        void Restore(WindowedGame entry)
        {
            entry.window.gameObject.SetActive(true);
            Focus(entry);
        }

        void CloseGame(GameWindow win)
        {
            var entry = EntryOf(win);
            if (entry != null) entry.closeRequested = true;
        }

        void ToggleMaximize(GameWindow win)
        {
            FocusWindow(win);
            var rt = win.Rect;
            if (win.Maximized)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = NormalWindowSize(win.areaSize);
                rt.anchoredPosition = win.NormalPosition;
            }
            else
            {
                win.NormalPosition = rt.anchoredPosition;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
            }
            win.Maximized = !win.Maximized;
            // swap the caption glyph: maximize <-> restore
            var old = win.maximizeButton.Find("Glyph");
            if (old) Destroy(old.gameObject);
            Glyph(win.maximizeButton, win.Maximized ? "restore" : "max", DesktopArt.Text, 10);
        }

        /// <summary>Moves a window, keeping its title bar on the screen.</summary>
        void MoveWindow(GameWindow win, Vector2 delta)
        {
            if (win.Maximized) return;
            var rt = win.Rect;
            var half = windowLayer.rect.size / 2;
            var pos = rt.anchoredPosition + delta;
            pos.x = Mathf.Clamp(pos.x, -half.x - rt.sizeDelta.x / 2 + 120, half.x + rt.sizeDelta.x / 2 - 120);
            pos.y = Mathf.Clamp(pos.y, -half.y + 40 - rt.sizeDelta.y / 2 + TitleHeight, half.y - rt.sizeDelta.y / 2);
            rt.anchoredPosition = pos;
            win.NormalPosition = pos;
        }

        /// <summary>A button per open game: its icon and a line under it (long accent line = active window).</summary>
        void RefreshTaskbar()
        {
            for (var i = taskButtons.childCount - 1; i >= 1; i--) // child 0 is Start
                Destroy(taskButtons.GetChild(i).gameObject);

            foreach (var entry in games)
            {
                var e = entry;
                var active = e == focused && e.window.gameObject.activeSelf;
                var b = NewFlatButton(e.game.id, taskButtons, () => TaskbarClick(e));
                var rt = (RectTransform)b.transform;
                rt.sizeDelta = new Vector2(TaskButton, TaskButton);
                if (active)
                {
                    var colors = b.colors;
                    colors.normalColor = Color.white; // keeps the veil on the active app
                    b.colors = colors;
                }

                var card = Card(rt, e.game, 30);
                Pin(card, new Vector2(0.5f, 0.5f), new Vector2(0, 2), card.sizeDelta);
                var pill = NewPanel("Indicator", rt, active ? DesktopArt.Accent : DesktopArt.TextTertiary,
                    active ? DesktopArt.Accent : DesktopArt.TextTertiary, 2, 0);
                pill.raycastTarget = false;
                Pin(pill.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 3), new Vector2(active ? 18 : 6, 3));
            }
        }

        void TaskbarClick(WindowedGame entry)
        {
            CloseStart();
            if (!entry.window.gameObject.activeSelf) Restore(entry);
            else if (entry == focused) StartCoroutine(Minimize(entry.window));
            else Focus(entry);
        }

        // ================================================================ start menu

        void ToggleStart()
        {
            if (startMenu) { CloseStart(); return; }
            CloseDialog();
            SelectIcon(null);

            var height = Mathf.Min(680f, topSafe.rect.height - TaskbarHeight - 24);
            var root = NewRect("Start", topSafe);
            Pin(root, new Vector2(0.5f, 0), new Vector2(0, TaskbarHeight + 12), new Vector2(Mathf.Min(640f, topSafe.rect.width - 24), height));
            var surface = Surface(root, DesktopArt.Flyout, DesktopArt.Stroke);
            surface.gameObject.AddComponent<Button>().transition = Selectable.Transition.None; // eats clicks
            startMenu = root.gameObject;

            var heading = NewText("Heading", root, "All games", 20, TextAnchor.MiddleLeft, DesktopArt.Text, true);
            Top(heading.rectTransform, 40, 24, 36, 36);

            // Footer: user strip with the logo, Help, Properties and Power on the right.
            const float footer = 68f;
            var foot = NewPanel("Footer", root, DesktopArt.Footer, DesktopArt.Stroke, DesktopUi.Radius, 1);
            foot.rectTransform.anchorMin = Vector2.zero;
            foot.rectTransform.anchorMax = new Vector2(1, 0);
            foot.rectTransform.pivot = new Vector2(0.5f, 0);
            foot.rectTransform.sizeDelta = new Vector2(0, footer);
            var logo = NewLogo(foot.rectTransform, 30);
            Pin(logo, new Vector2(0, 0.5f), new Vector2(36, 0), logo.sizeDelta);
            // The name sits between the logo and the buttons (Help starts 260 from the right edge); on a narrow
            // screen there is no room for it, so it is left out instead of breaking into one letter per line.
            var osName = NewText("Name", foot.rectTransform, systemName, 18, TextAnchor.MiddleLeft, DesktopArt.Text);
            osName.horizontalOverflow = HorizontalWrapMode.Overflow;
            Stretch(osName.rectTransform, 78, 0, 268, 0);
            osName.gameObject.SetActive(root.sizeDelta.x - 78 - 268 >= osName.preferredWidth);

            var power = NewFlatButton("Power", foot.rectTransform, ShowShutDown);
            Pin((RectTransform)power.transform, new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(44, 44));
            Glyph(power.transform, "power", DesktopArt.Text, 16);
            var props = NewFlatButton("Properties", foot.rectTransform, ShowProperties);
            Pin((RectTransform)props.transform, new Vector2(1, 0.5f), new Vector2(-74, 0), new Vector2(110, 44));
            Stretch(NewText("Label", props.transform, "Properties", 16, TextAnchor.MiddleCenter, DesktopArt.Text).rectTransform);
            var help = NewFlatButton("Help", foot.rectTransform, ShowHelp);
            Pin((RectTransform)help.transform, new Vector2(1, 0.5f), new Vector2(-190, 0), new Vector2(70, 44));
            Stretch(NewText("Label", help.transform, "Help", 16, TextAnchor.MiddleCenter, DesktopArt.Text).rectTransform);

            // All games.
            var scrollGo = new GameObject("List", typeof(RectTransform), typeof(ScrollRect), typeof(RectMask2D));
            var scrollRt = (RectTransform)scrollGo.transform;
            scrollRt.SetParent(root, false);
            Stretch(scrollRt, 24, footer + 12, 24, 72);
            var content = NewRect("Content", scrollRt);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1);
            var list = content.gameObject.AddComponent<VerticalLayoutGroup>();
            list.spacing = 2;
            list.childControlHeight = list.childControlWidth = true;
            list.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.viewport = scrollRt;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            foreach (var game in runner.Registry.games)
                NewStartEntry(content, game);
            if (runner.Registry.games.Length == 0)
            {
                var empty = NewText("Empty", content, "No games yet.", 18, TextAnchor.MiddleCenter, DesktopArt.TextTertiary);
                empty.gameObject.AddComponent<LayoutElement>().preferredHeight = 60;
            }

            StartCoroutine(SlideUp(root));
        }

        void NewStartEntry(Transform parent, MicrogameManifest game)
        {
            var b = NewFlatButton(game.id, parent, () => { });
            b.gameObject.AddComponent<LayoutElement>().preferredHeight = 64;
            var rt = (RectTransform)b.transform;
            var card = Card(rt, game, 36);
            Pin(card, new Vector2(0, 0.5f), new Vector2(12, 0), card.sizeDelta);
            b.onClick.AddListener(() => Launch(game, card));

            var title = NewText("Title", rt, TitleOf(game), 17, TextAnchor.LowerLeft, DesktopArt.Text);
            Stretch(title.rectTransform, 62, 32, 12, 8);
            var desc = NewText("Description", rt, game.description ?? "", 14, TextAnchor.UpperLeft, DesktopArt.TextTertiary);
            desc.horizontalOverflow = HorizontalWrapMode.Overflow;
            Stretch(desc.rectTransform, 62, 6, 12, 34);
        }

        void CloseStart()
        {
            if (startMenu) Destroy(startMenu);
            startMenu = null;
        }

        // ================================================================ dialogs

        void ShowAbout(MicrogameManifest game, RectTransform from)
        {
            var body = OpenDialog(TitleOf(game), 560, 380, out var buttons);
            var card = Card(body, game, 96);
            Pin(card, new Vector2(0, 1), new Vector2(0, 0), card.sizeDelta);
            var authors = game.authors != null && game.authors.Length > 0 ? string.Join(", ", game.authors) : "—";
            var info = NewText("Info", body, $"{game.description}\n\n<color=#9D9D9D>Authors</color>\n{authors}", 18, TextAnchor.UpperLeft, DesktopArt.TextSecondary);
            Stretch(info.rectTransform, 116, 0, 0, 0);
            DialogButton(buttons, "Play", () => Launch(game, from), true);
            DialogButton(buttons, "Close", CloseDialog);
        }

        void ShowHelp()
        {
            CloseStart();
            var body = OpenDialog("Help", 640, 560, out var buttons);
            var text = NewText("Text", body,
                $"Welcome to {systemName}.\n\n" +
                "•  Double-click (double-tap) a game icon to open the game in a window.\n" +
                "•  Hold an icon or right-click it to see what the game is about.\n" +
                "•  Drag a window by its title bar. Buttons on the title bar: minimize, maximize, close.\n" +
                "•  Open games are on the taskbar: click to switch, click again to minimize.\n" +
                "•  Only the active window plays; the others wait on pause.\n" +
                "•  Lobby or Quit in a game closes its window.\n" +
                "•  Start → Properties shows this computer and the activation key.\n" +
                "•  Start → Power (or Esc / Back on the desktop) shuts EhuOS down.",
                18, TextAnchor.UpperLeft, DesktopArt.TextSecondary);
            text.lineSpacing = 1.2f;
            Stretch(text.rectTransform);
            DialogButton(buttons, "OK", CloseDialog, true);
        }

        void ShowProperties()
        {
            CloseStart();
            var body = OpenDialog("About", 640, 600, out var buttons);

            var logo = NewLogo(body, 64);
            Pin(logo, new Vector2(0, 1), Vector2.zero, logo.sizeDelta);
            var osName = NewText("Name", body, systemName, 34, TextAnchor.UpperLeft, DesktopArt.Text, true);
            Top(osName.rectTransform, 44, 0, 84, 0);
            var version = NewText("Version", body, $"Version {Application.version}  ·  {Application.productName}", 16, TextAnchor.UpperLeft, DesktopArt.TextTertiary);
            Top(version.rectTransform, 24, 44, 84, 0);

            var memory = SystemInfo.systemMemorySize >= 1024 ? $"{SystemInfo.systemMemorySize / 1024f:0.#} GB" : $"{SystemInfo.systemMemorySize} MB";
            var rows = new[]
            {
                ("Device name", SystemInfo.deviceName),
                ("Device", SystemInfo.deviceModel),
                ("Processor", $"{SystemInfo.processorType} ({SystemInfo.processorCount} cores)"),
                ("Installed RAM", memory),
                ("Graphics", SystemInfo.graphicsDeviceName),
                ("System", SystemInfo.operatingSystem),
                ("Screen", $"{screenSize.x} x {screenSize.y}"),
            };
            var specs = NewPanel("Specs", body, DesktopArt.Control, DesktopArt.Stroke, 6, 1);
            Top(specs.rectTransform, 26 * rows.Length + 52, 92);
            var specsTitle = NewText("Title", specs.rectTransform, "Device specifications", 17, TextAnchor.UpperLeft, DesktopArt.Text, true);
            Top(specsTitle.rectTransform, 26, 12, 16, 16);
            // Two columns: label | value, with a gap. A long value shrinks to fit its cell instead of running
            // past the panel edge (narrow screens, long processor names).
            const float split = 0.34f;
            for (var i = 0; i < rows.Length; i++)
            {
                var label = FitText(NewText(rows[i].Item1, specs.rectTransform, rows[i].Item1, 15, TextAnchor.MiddleLeft, DesktopArt.TextTertiary));
                Cell(label.rectTransform, 0f, split, 40 + i * 26, 26, 16, 8);
                var value = FitText(NewText("Value", specs.rectTransform, rows[i].Item2, 15, TextAnchor.MiddleLeft, DesktopArt.Text));
                Cell(value.rectTransform, split, 1f, 40 + i * 26, 26, 0, 16);
            }

            var activation = NewPanel("Activation", body, DesktopArt.Control, DesktopArt.Stroke, 6, 1);
            Top(activation.rectTransform, 70, 92 + 26 * rows.Length + 64);
            var state = FitText(NewText("State", activation.rectTransform, $"<b>Activation</b>   <color=#6CCB5F>●  {systemName} is activated</color>", 16, TextAnchor.MiddleLeft, DesktopArt.Text));
            Top(state.rectTransform, 24, 10, 16, 16);
            var keyLabel = FitText(NewText("KeyLabel", activation.rectTransform, "Product key", 15, TextAnchor.MiddleLeft, DesktopArt.TextTertiary));
            Cell(keyLabel.rectTransform, 0f, split, 36, 24, 16, 8);
            var key = FitText(NewText("Key", activation.rectTransform, ActivationKey(), 15, TextAnchor.MiddleLeft, DesktopArt.Text));
            Cell(key.rectTransform, split, 1f, 36, 24, 0, 16);

            DialogButton(buttons, "OK", CloseDialog, true);
        }

        /// <summary>One line that shrinks (down to 9) to fit its rect, never wrapping or spilling out.</summary>
        static Text FitText(Text t)
        {
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 9;
            t.resizeTextMaxSize = t.fontSize;
            return t;
        }

        /// <summary>A cell of a table row: horizontal anchors from..to, a strip of height h at fromTop.</summary>
        static void Cell(RectTransform rt, float from, float to, float fromTop, float h, float left, float right)
        {
            rt.anchorMin = new Vector2(from, 1);
            rt.anchorMax = new Vector2(to, 1);
            rt.pivot = new Vector2(0, 1);
            rt.offsetMin = new Vector2(left, -fromTop - h);
            rt.offsetMax = new Vector2(-right, -fromTop);
        }

        static CanvasGroup GroupOf(RectTransform rt)
        {
            var group = rt.GetComponent<CanvasGroup>();
            return group ? group : rt.gameObject.AddComponent<CanvasGroup>();
        }

        /// <summary>Product key of this device: EHU26-XXXXX-XXXXX-XXXXX-XXXXX, the same every time on one device.</summary>
        string ActivationKey()
        {
            var id = SystemInfo.deviceUniqueIdentifier;
            if (string.IsNullOrEmpty(id) || id == SystemInfo.unsupportedIdentifier)
                id = SystemInfo.deviceName + SystemInfo.deviceModel;
            const string alphabet = "BCDFGHJKMPQRTVWXY2346789";
            ulong hash = 14695981039346656037UL; // FNV-1a
            foreach (var ch in systemName + id)
            {
                hash ^= ch;
                hash *= 1099511628211UL;
            }
            var result = "EHU26";
            for (var group = 0; group < 4; group++)
            {
                result += "-";
                for (var i = 0; i < 5; i++)
                {
                    hash = hash * 6364136223846793005UL + 1442695040888963407UL;
                    result += alphabet[(int)((hash >> 33) % (ulong)alphabet.Length)];
                }
            }
            return result;
        }

        void ShowShutDown()
        {
            CloseStart();
            var body = OpenDialog($"Shut down {systemName}?", 520, 260, out var buttons);
            var text = NewText("Text", body, games.Count > 0
                    ? "Are you sure? Open games will be closed."
                    : "Are you sure?", 18, TextAnchor.UpperLeft, DesktopArt.TextSecondary);
            Stretch(text.rectTransform);
            DialogButton(buttons, "Shut down", () => StartCoroutine(ShutDown()), true);
            DialogButton(buttons, "Cancel", CloseDialog);
        }

        void ShowMessage(string title, string message)
        {
            var body = OpenDialog(title, 520, 240, out var buttons);
            var text = NewText("Text", body, message, 18, TextAnchor.UpperLeft, DesktopArt.TextSecondary);
            Stretch(text.rectTransform);
            DialogButton(buttons, "OK", CloseDialog, true);
        }

        /// <summary>
        /// Windows 11 content dialog in the middle of a dimmed screen: title, body, footer with buttons on the right.
        /// Returns the body; buttons go into <paramref name="buttons"/> (right to left in the order added: first is
        /// the leftmost primary).
        /// </summary>
        RectTransform OpenDialog(string title, float width, float height, out RectTransform buttons)
        {
            CloseDialog();
            var dim = NewImage("Dialog", popupLayer, null, new Color(0, 0, 0, 0.45f));
            Stretch(dim.rectTransform);
            dim.gameObject.AddComponent<Button>().onClick.AddListener(CloseDialog);
            dialog = dim.gameObject;

            var root = NewRect("Window", dim.rectTransform);
            root.sizeDelta = new Vector2(Mathf.Min(width, topSafe.rect.width - 40), Mathf.Min(height, topSafe.rect.height - 40));
            root.anchoredPosition = topSafe.localPosition; // centre of the safe area, not of the whole screen
            var surface = Surface(root, DesktopArt.Layer, DesktopArt.Stroke);
            surface.gameObject.AddComponent<Button>().transition = Selectable.Transition.None; // eats clicks

            var heading = NewText("Title", root, title, 24, TextAnchor.UpperLeft, DesktopArt.Text, true);
            Top(heading.rectTransform, 36, 24, 24, 24);

            const float footer = 80f;
            var foot = NewPanel("Footer", root, DesktopArt.Footer, DesktopArt.Stroke, DesktopUi.Radius, 1);
            foot.rectTransform.anchorMin = Vector2.zero;
            foot.rectTransform.anchorMax = new Vector2(1, 0);
            foot.rectTransform.pivot = new Vector2(0.5f, 0);
            foot.rectTransform.sizeDelta = new Vector2(0, footer);
            buttons = NewRect("Buttons", foot.rectTransform);
            Stretch(buttons, 24, 20, 24, 20);
            var row = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 8;
            row.childAlignment = TextAnchor.MiddleRight;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;

            var body = NewRect("Body", root);
            Stretch(body, 24, footer + 16, 24, 76);
            StartCoroutine(Pop(root));
            return body;
        }

        static void DialogButton(RectTransform buttons, string text, Action onClick, bool primary = false)
        {
            var b = NewButton(text, buttons, text, onClick, primary, 17);
            var le = b.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = Mathf.Max(130, text.Length * 11 + 40);
            le.preferredHeight = 40;
        }

        void CloseDialog()
        {
            if (dialog) Destroy(dialog);
            dialog = null;
        }

        // ================================================================ effects and geometry

        IEnumerator Morph(RectTransform win, Rect from, Rect to)
        {
            var group = GroupOf(win);
            for (var t = 0f; t < 1f && win; t += Time.unscaledDeltaTime / AnimTime)
            {
                var k = 1f - Mathf.Pow(1f - t, 3f); // ease out
                win.anchoredPosition = Vector2.Lerp(from.center, to.center, k);
                win.sizeDelta = Vector2.Lerp(from.size, to.size, k);
                group.alpha = Mathf.Clamp01(t * 2.5f);
                yield return null;
            }
            if (!win) yield break;
            win.anchoredPosition = to.center;
            win.sizeDelta = to.size;
            group.alpha = 1f;
        }

        IEnumerator FadeOut(RectTransform rt)
        {
            if (!rt || !rt.gameObject.activeInHierarchy) yield break;
            var group = GroupOf(rt);
            for (var t = 0f; t < 1f && rt; t += Time.unscaledDeltaTime / 0.15f)
            {
                rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.94f, t);
                group.alpha = 1f - t;
                yield return null;
            }
        }

        /// <summary>Dialog appears: scale 0.95 → 1 with a fade, as in Windows 11.</summary>
        IEnumerator Pop(RectTransform rt)
        {
            var group = GroupOf(rt);
            for (var t = 0f; t < 1f && rt; t += Time.unscaledDeltaTime / 0.15f)
            {
                var k = 1f - Mathf.Pow(1f - t, 3f);
                rt.localScale = Vector3.one * Mathf.Lerp(0.95f, 1f, k);
                group.alpha = k;
                yield return null;
            }
            if (!rt) yield break;
            rt.localScale = Vector3.one;
            group.alpha = 1f;
        }

        /// <summary>Start menu slides up from the taskbar.</summary>
        IEnumerator SlideUp(RectTransform rt)
        {
            var group = GroupOf(rt);
            var end = rt.anchoredPosition;
            for (var t = 0f; t < 1f && rt; t += Time.unscaledDeltaTime / 0.18f)
            {
                var k = 1f - Mathf.Pow(1f - t, 3f);
                rt.anchoredPosition = end + new Vector2(0, -40f * (1f - k));
                group.alpha = k;
                yield return null;
            }
            if (!rt) yield break;
            rt.anchoredPosition = end;
            group.alpha = 1f;
        }

        IEnumerator ShutDown()
        {
            shuttingDown = true;
            CloseDialog();
            var fade = NewImage("ShutDown", fxLayer, null, new Color(0, 0, 0, 0));
            Stretch(fade.rectTransform);
            var bye = NewText("Bye", fade.rectTransform, "Shutting down", 28, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0));
            Stretch(bye.rectTransform);
            for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.6f)
            {
                fade.color = new Color(0, 0, 0, t);
                bye.color = new Color(1, 1, 1, t);
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.6f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>Screen-pixel rectangle of a UI element on the desktop canvas.</summary>
        Rect ScreenRect(RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Vector2 a = RectTransformUtility.WorldToScreenPoint(shellCamera, corners[0]);
            Vector2 b = RectTransformUtility.WorldToScreenPoint(shellCamera, corners[2]);
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        Rect ViewportOf(GameWindow win)
        {
            var px = ScreenRect(win.gameArea);
            return new Rect(px.x / Screen.width, px.y / Screen.height, px.width / Screen.width, px.height / Screen.height);
        }

        /// <summary>Rect of any UI element (either canvas) in the local space of a desktop-canvas rect, around its centre.</summary>
        Rect RectIn(RectTransform rt, RectTransform space)
        {
            if (!rt) return new Rect(-80, -80, 160, 160);
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            var cam = rt.GetComponentInParent<Canvas>().rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : shellCamera;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
            Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(space, a, shellCamera, out var la);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(space, b, shellCamera, out var lb);
            return Rect.MinMaxRect(la.x, la.y, lb.x, lb.y);
        }

        /// <summary>Copies a part of the last rendered frame (call after WaitForEndOfFrame).</summary>
        static Texture2D Capture(Rect px)
        {
            var x = Mathf.Clamp(Mathf.RoundToInt(px.x), 0, Screen.width - 1);
            var y = Mathf.Clamp(Mathf.RoundToInt(px.y), 0, Screen.height - 1);
            var w = Mathf.Clamp(Mathf.RoundToInt(px.width), 1, Screen.width - x);
            var h = Mathf.Clamp(Mathf.RoundToInt(px.height), 1, Screen.height - y);
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false) { hideFlags = HideFlags.DontSave };
            tex.ReadPixels(new Rect(x, y, w, h), 0, 0, false);
            tex.Apply(false, true);
            return tex;
        }
    }
}
