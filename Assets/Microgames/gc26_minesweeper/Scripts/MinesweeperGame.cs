using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using GC26.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace GC26.Minesweeper
{
    /// <summary>
    /// Manosweeper (Minesweeper): the only IMicrogame in gc26_minesweeper_Main.
    /// Builds its whole UI from code when it begins, so the scene needs only this component
    /// (plus a camera for running the scene on its own). Rules: see Docs~/Minesweeper_GDD.md.
    /// </summary>
    // "partial": the debug mode lives in MinesweeperGameDebug.cs.
    public partial class MinesweeperGame : MonoBehaviour, IMicrogame
    {
        public const string Id = "gc26_minesweeper";

        [SerializeField] float longPressSeconds = 0.4f;
        public float LongPressSeconds => longPressSeconds;

        // Colours, the same as the browser prototype.
        static readonly Color BgColor = Hex(0x1F2430);
        static readonly Color OuterColor = Hex(0x12151C);
        static readonly Color PanelColor = Hex(0x2B3242);
        static readonly Color ButtonColor = Hex(0x3A4256);
        static readonly Color TextColor = Hex(0xF1F3F7);
        static readonly Color RedColor = Hex(0xE0302B);
        static readonly Color YellowColor = Hex(0xF2C418);
        static readonly Color DarkText = Hex(0x222222);
        static readonly Color LossPanelColor = Hex(0x4A1D24);     // dark red: the loss window
        const float TutorialWidth = 760f;
        const float VersionHeight = 48f;           // the version line; the bottom bar keeps 72 units clear for it

        // The tutorial runs in the first game each time Manosweeper is opened (GDD 6.5). A normal field,
        // not static and not saved: class rule 6 forbids state that outlives the game's scene.
        bool tutorialSeen;

        Action<int> exit;
        bool started;
        MinesweeperSprites sprites;
        Font font;
        readonly System.Random random = new System.Random();
        string[] lossLines;

        // ---- UI references
        Canvas canvas;
        GameObject menuScreen, gameScreen, tutorialBox, endPanel, helpOverlay, pauseOverlay, confirmOverlay;
        RectTransform tutorialRect;
        Text confirmTitle, confirmYesLabel, confirmNoLabel;
        Action confirmYes;                      // what "Yes" does in the "Are you sure?" dialog
        readonly List<Text> levelLabels = new List<Text>();
        RectTransform boardArea, boardRect, highlightFrame;
        GridLayoutGroup grid;
        Text counterText, timerText, tutorialText, endTitle, endLine;
        Image faceImage;
        GameObject tutorialOkButton;
        Text tutorialOkLabel;
        MinesweeperHowToPlayDemo helpDemo;
        Text helpButtonLabel;
        Button helpCloseButton;
        Outline revealOutline, flagOutline, endOutline;
        GameObject revealButton, flagButton;
        Image endPanelImage;

        // ---- game state
        MinesweeperBoard board;
        int boardSeed;                          // the "board number": same number + shape + first tap = same board
        Vector2Int? firstTap;
        MinesweeperDifficulty level;
        MinesweeperCellView[,] cells;
        MinesweeperState state;
        bool flagMode, appPaused;
        float elapsed;
        int tutorialStep;                       // 0 = off, 1 = first tap, 2 = number, 3 = mark a red flag, 4 = good luck
        MinesweeperCellView tutorialTarget, pressedCell;
        Vector2 lastAreaSize;
        RectTransform loupe;                    // the magnifier
        Image[,] loupeTiles, loupeIcons;
        Text[,] loupeLabels;

        // True on phones and tablets, and in Unity's Device Simulator. The Simulator turns the mouse into a
        // finger, so right-click doesn't exist there: the texts must say "Long press". UnityEngine.Device.Application
        // follows the Simulator; the plain Application.isMobilePlatform doesn't (it said "Right-click" there).
        internal static bool TouchDevice => UnityEngine.Device.Application.isMobilePlatform || Pointer.current is Touchscreen;

        bool IsOver => state == MinesweeperState.Won || state == MinesweeperState.Lost;
        bool InGame => gameScreen != null && gameScreen.activeSelf;
        bool OverlayOpen => (helpOverlay != null && helpOverlay.activeSelf) || (pauseOverlay != null && pauseOverlay.activeSelf)
                            || (confirmOverlay != null && confirmOverlay.activeSelf) || (zoomHintOverlay != null && zoomHintOverlay.activeSelf)
                            || (debugOverlay != null && debugOverlay.activeSelf) || (settingsOverlay != null && settingsOverlay.activeSelf);

        // ---- zoom (GDD 3.5): pinch / mouse wheel; the view never leaves the board and has no scroll bars
        const float ZoomTargetCell = 130f;      // zooming in stops once cells are this big (canvas units)
        const float MaxZoom = 4f;
        float zoom = 1f;
        Vector2 pan;                            // board centre's offset from the board area's centre
        bool pinching, middleDragging;
        float pinchStartDistance, pinchStartZoom;
        Vector2 pinchLastMid, lastMousePos;
        GameObject zoomHintOverlay;

        // ---- short hints (counters, yellow flag)
        RectTransform hintRect;
        Text hintText;
        string hintClosedByPress;               // the hint the current press just closed (so tapping a counter again toggles it off)
        bool flagTapHintShown;                  // once each time Manosweeper is opened, like the tutorial (not static: rule 6)
        string ZoomHintKey => MicrogameSave.Key(Id, "zoom_hint_seen");

        // =====================================================================
        // Connection to the GC26 shell
        // =====================================================================

        public void Begin(Action<int> exitCallback)
        {
            started = true;
            exit = exitCallback;
            if (canvas == null) BuildUI();
            ShowMenu();
        }

        void Start()
        {
            // Scene opened on its own (no shell): run it, e.g. in the Editor or in the Windows build.
            if (started || MicrogameRunner.IsRunning) return;
#if UNITY_STANDALONE && !UNITY_EDITOR
            // Portrait window that fits the screen.
            int h = Mathf.Min(960, Screen.currentResolution.height - 120);
            Screen.SetResolution(h * 9 / 16, h, FullScreenMode.Windowed);
#endif
            Begin(score =>
            {
                Debug.Log($"[{Id}] exit, score = {score}");
                QuitApp();                // no shell: Lobby closes Manosweeper's own app (in the Editor: stops Play mode)
            });

            string testDir = SelfTestFolder();
            if (testDir != null) StartCoroutine(SelfTest(testDir));
            string shotsDir = ShotsFolder();      // MinesweeperGameCapture.cs: Full HD screenshots
            if (shotsDir != null) StartCoroutine(FullHdShots(shotsDir));
            string gifsDir = GifsFolder();        // MinesweeperGameCapture.cs: four short GIF clips
            if (gifsDir != null) StartCoroutine(MakeGifs(gifsDir));
            if (DemoMode()) StartCoroutine(Demo());   // MinesweeperGameCapture.cs: self-playing round for the video
            string videoDir = VideoFolder();       // MinesweeperGameCapture.cs: that round as Full HD video frames
            if (videoDir != null) StartCoroutine(MakeVideo(videoDir));
        }

        /// <summary>Called by the Lobby buttons (start screen, pause, win/loss panel) and Back on the start
        /// screen (RULES.md rule 9): calls the shell's exit(score) once, which returns to the GC26 menu.</summary>
        public void ExitToMenu(int score)
        {
            var e = exit;
            exit = null;
            if (e != null) { e(score); return; }
            QuitApp();                    // already used once and still here: on our own, leave anyway
        }

        // Only when Manosweeper runs on its own (Windows / Android build of this game alone, or Play on its
        // scene): inside the GC26 menu this would close the whole app, so it does nothing there (rule 9).
        // Application.Quit does nothing in the Editor, so there it stops Play mode instead.
        static void QuitApp()
        {
            if (MicrogameRunner.IsRunning) return;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            if (!MicrogameRunner.IsRunning) Application.Quit();   // checked again right here, as rule 9 asks
#endif
        }

        void OnApplicationPause(bool paused) => appPaused = paused;

        // =====================================================================
        // Per-frame: timer, face, Back button, board layout, tutorial highlight
        // =====================================================================

        void Update()
        {
            if (canvas == null) return;

            ClearButtonSelection();
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) OnBack();
            UpdateDebug();                        // F1, and the live info line (debug builds only)

            if (!InGame) return;
            if (hintRect.gameObject.activeSelf && OverlayOpen) HideHint();
            if (!OverlayOpen) UpdateZoomInput();
            RightClickFlag();
            if (pressing) UpdatePress();
            // The clock stops while a pop-up or a tutorial explanation is shown (reading isn't playing).
            // A frame longer than a quarter second is the game coming back from the background or an
            // unfocused window: that time isn't counted either.
            if (state == MinesweeperState.Playing && !appPaused && !OverlayOpen && !TutorialExplaining)
                elapsed = Mathf.Min(999f, elapsed + Mathf.Min(Time.unscaledDeltaTime, MaxCountedFrame));
            UpdateHud();
        }

        const float MaxCountedFrame = 0.25f;

        // Tutorial steps 2–4 (the bubble with a button): the player is reading.
        bool TutorialExplaining => tutorialStep >= 2 && tutorialBox != null && (tutorialBox.activeSelf || tutorialWaiting);

        // Keyboard keys (Enter, Space, arrows, WASD) must not press the button the mouse clicked last:
        // nothing stays selected after a click, except a text field being typed in (debug only).
        void ClearButtonSelection()
        {
            EventSystem es = EventSystem.current;
            if (es == null || es.currentSelectedGameObject == null) return;
            if (es.currentSelectedGameObject.GetComponent<InputField>() != null) return;
            es.SetSelectedGameObject(null);
        }

        // =====================================================================
        // Pressing a cell: aim by sliding, release = tap, hold still = yellow flag.
        // On small cells (Expert, and Intermediate on phones) a magnifier above the finger shows the
        // cells around it, enlarged, with the one that will be hit framed in yellow.
        // =====================================================================

        const float LoupeBelowCellSize = 80f;   // canvas units; below this cells count as "small"
        const float LoupeDelay = 0.12f;         // seconds before it appears, so quick taps don't flash it
        const float LoupeCell = 120f;           // size of one enlarged cell
        const float LoupeOffset = 300f;         // how far above the finger it floats

        bool pressing, pressLongDone, pressIsTouch;
        bool pressFlagMode;                     // the mode when the press began (a second finger may switch it meanwhile)
        float pressStart, pressBegan;
        MinesweeperCellView pressTarget;

        bool SmallCells => grid != null && grid.cellSize.x * zoom < LoupeBelowCellSize;   // as big as they look now
        // Only fingers need the magnifier: a finger hides the cell, a mouse pointer doesn't.
        bool LoupeFor(bool touch) => touch && SmallCells;

        // The camera the canvas is drawn with: none on its own (screen overlay); inside the EhuOS menu the
        // game is put in a window and its canvas is drawn by the window camera. Every screen-point sum uses it.
        Camera UiCamera => canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;

        // The device that started the press. Followed directly, not via Pointer.current: in Unity's Device
        // Simulator the real mouse is switched off and clicks arrive from a simulated touch screen, and
        // Pointer.current can then be empty or the switched-off mouse, which used to cancel every tap.
        Pointer pressPointer;

        public void BeginPress(MinesweeperCellView cell, PointerEventData e = null)
        {
            if (IsOver || OverlayOpen || pinching) return;
            pressing = true;
            pressPointer = (e as ExtendedPointerEventData)?.device as Pointer;
            if (pressPointer == null || !pressPointer.enabled) pressPointer = Pointer.current;
            pressIsTouch = e is ExtendedPointerEventData ext ? ext.pointerType == UIPointerType.Touch : pressPointer is Touchscreen;
            pressFlagMode = flagMode;
            pressLongDone = false;
            pressTarget = cell;
            pressStart = pressBegan = Time.unscaledTime;
            SetPressedCell(cell);
        }

        void UpdatePress()
        {
            if (IsOver || OverlayOpen) { EndPress(false); return; }
            Pointer p = pressPointer != null && pressPointer.added && pressPointer.enabled ? pressPointer : null;

            // No readable device: the UI's pointer-up (EndPressFromUI) ends the press; a long press still works.
            if (p != null && (p.press.wasReleasedThisFrame || !p.press.isPressed)) { EndPress(!pressLongDone); return; }

            Vector2 pos = p != null ? p.position.ReadValue()
                        : pressTarget != null ? RectTransformUtility.WorldToScreenPoint(UiCamera, pressTarget.Rect.position) : Vector2.zero;
            MinesweeperCellView cell = p != null ? CellAt(pos) : pressTarget;
            if (cell != pressTarget)
            {
                // Slid to another cell: aim there instead, and start the long-press wait again.
                pressTarget = cell;
                pressStart = Time.unscaledTime;
                SetPressedCell(cell);
            }
            if (pressLongDone) return;

            // A long press only means something on a hidden cell (yellow flag). On an opened number the
            // hold keeps waiting, so lifting the finger still taps it (opens its neighbours), however slowly.
            if (cell != null && !board.GetCell(cell.X, cell.Y).IsRevealed && Time.unscaledTime - pressStart >= longPressSeconds)
            {
                pressLongDone = true;                 // held still long enough: yellow flag
                SetPressedCell(null);
                HideLoupe();
                OnLongPress(cell.X, cell.Y);
                return;
            }

            if (cell != null && LoupeFor(pressIsTouch) && Time.unscaledTime - pressBegan >= LoupeDelay) ShowLoupe(cell, pos);
            else HideLoupe();
        }

        // ---- Right mouse button = yellow flag (PC). A must-have, so it doesn't depend on the UI input module
        // (its actions may come from the GC26 shell or not send right clicks): the game reads the mouse itself
        // and asks the canvas what is under the pointer. Only a cell that is the TOPMOST thing there gets the
        // flag, so a right-click on a pop-up, the tutorial bubble, a hint or a bar never flags the cell behind it.
        readonly List<RaycastResult> rightClickHits = new List<RaycastResult>();

        void RightClickFlag()
        {
            Mouse m = Mouse.current;
            if (m == null || !m.rightButton.wasPressedThisFrame) return;
            if (IsOver || OverlayOpen || board == null) return;
            var data = new PointerEventData(EventSystem.current) { position = m.position.ReadValue() };
            rightClickHits.Clear();
            canvas.GetComponent<GraphicRaycaster>().Raycast(data, rightClickHits);
            if (rightClickHits.Count == 0) return;
            rightClickHits.Sort((a, b) => b.depth.CompareTo(a.depth));        // topmost first
            var cell = rightClickHits[0].gameObject.GetComponentInParent<MinesweeperCellView>();
            if (cell != null) OnSecondaryClick(cell.X, cell.Y);
        }

        // Forget a press without acting on it (a new board or the menu replaced the cells, or a pinch began).
        void CancelPress()
        {
            pressing = false;
            pressPointer = null;
            pressTarget = null;
            HideLoupe();
            if (pressedCell != null) SetPressedCell(null);
        }

        // =====================================================================
        // Zoom (GDD 3.5). Phones: pinch with two fingers to zoom, drag with two fingers to move.
        // Computers: mouse wheel zooms around the pointer, drag with the wheel held to move.
        // One finger / the left button still aims and taps as before. The board is scaled inside the
        // board area (which cuts off what's outside it); there are no scroll bars, and the view is kept
        // on the board: zoomed out the whole board fits, zoomed in its edges can't come off the screen's edges.
        // =====================================================================

        float MaxZoomNow => grid == null || grid.cellSize.x <= 0f ? 1f : Mathf.Clamp(ZoomTargetCell / grid.cellSize.x, 1f, MaxZoom);

        void UpdateZoomInput()
        {
            // Two fingers down: pinch zoom and move. A press that had started is cancelled, not tapped.
            int down = 0;
            Vector2 a = default, b = default;
            Touchscreen ts = Touchscreen.current;
            if (ts != null)
                foreach (var t in ts.touches)
                {
                    if (!t.press.isPressed) continue;
                    if (down == 0) a = t.position.ReadValue(); else if (down == 1) b = t.position.ReadValue();
                    down++;
                }
            if (down >= 2)
            {
                Vector2 mid = (a + b) * 0.5f;
                float dist = Mathf.Max((a - b).magnitude, 1f);
                if (!pinching)
                {
                    pinching = true;
                    CancelPress();
                    pinchStartDistance = dist;
                    pinchStartZoom = zoom;
                }
                else
                {
                    PanBy(mid - pinchLastMid);
                    ZoomAround(mid, pinchStartZoom * dist / pinchStartDistance);
                }
                pinchLastMid = mid;
                return;
            }
            // Stays "pinching" until every finger is up, so the finger lifted last doesn't open a cell.
            if (pinching && down == 0) pinching = false;

            Mouse m = Mouse.current;
            if (m == null) return;
            Vector2 pos = m.position.ReadValue();
            float wheel = m.scroll.ReadValue().y;
            if (wheel != 0f && RectTransformUtility.RectangleContainsScreenPoint(boardArea, pos, UiCamera))
                ZoomAround(pos, zoom * (wheel > 0f ? 1.2f : 1f / 1.2f));
            if (m.middleButton.isPressed)
            {
                if (middleDragging) PanBy(pos - lastMousePos);
                middleDragging = true;
            }
            else middleDragging = false;
            lastMousePos = pos;
        }

        // Zooms so the board point under "screenPos" stays under it.
        void ZoomAround(Vector2 screenPos, float newZoom)
        {
            newZoom = Mathf.Clamp(newZoom, 1f, MaxZoomNow);
            if (Mathf.Approximately(newZoom, zoom)) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(boardArea, screenPos, UiCamera, out Vector2 local);
            Vector2 p = local - boardArea.rect.center;
            pan = p - (p - pan) * (newZoom / zoom);
            zoom = newZoom;
            ApplyZoom();
        }

        void PanBy(Vector2 screenDelta)
        {
            if (zoom <= 1f) return;
            pan += screenDelta / canvas.scaleFactor;
            ApplyZoom();
        }

        // Scale and position the board, keeping the view on it.
        void ApplyZoom()
        {
            zoom = Mathf.Clamp(zoom, 1f, MaxZoomNow);
            Vector2 shown = boardRect.rect.size * zoom;
            Vector2 room = boardArea.rect.size - new Vector2(BoardMargin, BoardMargin);
            Vector2 limit = new Vector2(Mathf.Max(0f, (shown.x - room.x) / 2f), Mathf.Max(0f, (shown.y - room.y) / 2f));
            pan = new Vector2(Mathf.Clamp(pan.x, -limit.x, limit.x), Mathf.Clamp(pan.y, -limit.y, limit.y));
            boardRect.localScale = new Vector3(zoom, zoom, 1f);
            boardRect.anchoredPosition = pan;     // anchored at the area's centre
            if (pressing && !SmallCells) HideLoupe();
        }

        void ResetZoom()
        {
            zoom = 1f;
            pan = Vector2.zero;
            pinching = middleDragging = false;
            if (boardRect != null) ApplyZoom();
        }

        // ---- "Zoom in and out" hint: once, the first time Expert opens (after the tutorial if it's running)

        void MaybeShowZoomHint()
        {
            if (level != MinesweeperDifficulty.Expert || tutorialStep != 0 || OverlayOpen) return;
            if (PlayerPrefs.GetInt(ZoomHintKey, 0) == 1) return;
            ShowZoomHint();
        }

        void ShowZoomHint()
        {
            CancelPress();
            PlayerPrefs.SetInt(ZoomHintKey, 1);
            PlayerPrefs.Save();
            zoomHintOverlay.SetActive(true);    // the animation starts again (OnEnable)
        }

        void HideZoomHint() => zoomHintOverlay.SetActive(false);

        // The UI's pointer-up for a cell press. Usually UpdatePress has already ended it (then nothing to do).
        public void EndPressFromUI(Vector2 screenPos)
        {
            if (!pressing) return;
            if (IsOver || OverlayOpen) { EndPress(false); return; }
            pressTarget = CellAt(screenPos);               // the cell under the release (none: off the board)
            EndPress(!pressLongDone);
        }

        void EndPress(bool tap)
        {
            pressing = false;
            pressPointer = null;
            HideLoupe();
            MinesweeperCellView target = pressTarget;
            pressTarget = null;
            SetPressedCell(null);
            if (tap && target != null) TapCell(target.X, target.Y, pressFlagMode);
        }

        // The cell under a screen position, or null when it's off the board.
        MinesweeperCellView CellAt(Vector2 screenPos)
        {
            if (cells == null) return null;
            if (!RectTransformUtility.RectangleContainsScreenPoint(boardArea, screenPos, UiCamera)) return null;   // cut off when zoomed in
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(boardRect, screenPos, UiCamera, out Vector2 local)) return null;
            float size = grid.cellSize.x;
            Rect r = boardRect.rect;                 // y grows upwards; row 0 is at the top
            int x = Mathf.FloorToInt((local.x - r.xMin) / size);
            int y = Mathf.FloorToInt((r.yMax - local.y) / size);
            return board.InBounds(x, y) ? cells[x, y] : null;
        }

        // The magnifier: 3×3 enlarged copies of the cells around "target", floating above the finger
        // (below it if there's no room above), kept inside the screen.
        void ShowLoupe(MinesweeperCellView target, Vector2 screenPos)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = target.X + dx, y = target.Y + dy;
                    int lx = dx + 1, ly = dy + 1;
                    bool inside = board.InBounds(x, y);
                    loupeTiles[lx, ly].enabled = inside;
                    loupeIcons[lx, ly].enabled = false;
                    loupeLabels[lx, ly].text = "";
                    if (!inside) continue;
                    MinesweeperCellView c = cells[x, y];
                    loupeTiles[lx, ly].sprite = c.TileSprite;
                    loupeTiles[lx, ly].color = dx == 0 && dy == 0 ? new Color(0.8f, 0.8f, 0.8f, 1f) : Color.white;
                    if (c.IconSprite != null) { loupeIcons[lx, ly].sprite = c.IconSprite; loupeIcons[lx, ly].enabled = true; }
                    loupeLabels[lx, ly].text = c.NumberText;
                    loupeLabels[lx, ly].color = c.NumberColor;
                }

            var screen = (RectTransform)gameScreen.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(screen, screenPos, UiCamera, out Vector2 local);
            Vector2 half = loupe.rect.size / 2f;
            Rect area = screen.rect;
            float y0 = local.y + LoupeOffset;
            if (y0 + half.y > area.yMax - 170f) y0 = local.y - LoupeOffset;          // no room above: below
            float x0 = Mathf.Clamp(local.x, area.xMin + half.x + 10f, area.xMax - half.x - 10f);
            y0 = Mathf.Clamp(y0, area.yMin + half.y + 10f, area.yMax - half.y - 10f);
            loupe.anchoredPosition = new Vector2(x0, y0);
            loupe.gameObject.SetActive(true);
        }

        void HideLoupe()
        {
            if (loupe != null && loupe.gameObject.activeSelf) loupe.gameObject.SetActive(false);
        }

        void BuildLoupe(RectTransform gameRoot)
        {
            loupe = NewRect("Magnifier", gameRoot);
            loupe.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            loupe.anchorMin = loupe.anchorMax = loupe.pivot = new Vector2(0.5f, 0.5f);
            float side = 3 * LoupeCell + 30f;
            loupe.sizeDelta = new Vector2(side, side);
            Image bg = AddImage(loupe, PanelColor, sprites.Rounded);
            bg.raycastTarget = false;
            var outline = loupe.gameObject.AddComponent<Outline>();
            outline.effectColor = YellowColor;
            outline.effectDistance = new Vector2(4, -4);
            loupe.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -12);

            loupeTiles = new Image[3, 3];
            loupeIcons = new Image[3, 3];
            loupeLabels = new Text[3, 3];
            for (int ly = 0; ly < 3; ly++)
                for (int lx = 0; lx < 3; lx++)
                {
                    RectTransform c = NewRect($"Cell {lx},{ly}", loupe);
                    c.anchorMin = c.anchorMax = new Vector2(0.5f, 0.5f);
                    c.sizeDelta = new Vector2(LoupeCell - 4f, LoupeCell - 4f);
                    c.anchoredPosition = new Vector2((lx - 1) * LoupeCell, (1 - ly) * LoupeCell);
                    loupeTiles[lx, ly] = c.gameObject.AddComponent<Image>();
                    loupeTiles[lx, ly].type = Image.Type.Sliced;
                    loupeTiles[lx, ly].raycastTarget = false;

                    RectTransform i = NewRect("Icon", c);
                    Stretch(i, 0.12f);
                    loupeIcons[lx, ly] = i.gameObject.AddComponent<Image>();
                    loupeIcons[lx, ly].preserveAspect = true;
                    loupeIcons[lx, ly].raycastTarget = false;

                    RectTransform t = NewRect("Number", c);
                    Stretch(t);
                    loupeLabels[lx, ly] = AddText(t, "", 74, DarkText, FontStyle.Bold);
                }

            // Yellow frame around the middle cell: the one that will be tapped.
            RectTransform f = NewRect("Aim", loupe);
            f.anchorMin = f.anchorMax = new Vector2(0.5f, 0.5f);
            f.sizeDelta = new Vector2(LoupeCell + 14f, LoupeCell + 14f);
            AddImage(f, Color.white, sprites.Frame).raycastTarget = false;
            loupe.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            // In LateUpdate, after the UI has handled this frame's press: the hint still blocked it,
            // so a tap on the hint closes it without opening the cell underneath.
            if (InGame && PressBeganThisFrame()) OnAnyPress();
            if (!InGame || board == null) return;
            if (boardArea.rect.size != lastAreaSize) LayoutBoard();   // e.g. the window was resized

            if (tutorialTarget != null)
            {
                // Keep the pulsing frame on top of the highlighted cell.
                RectTransform t = tutorialTarget.Rect;
                highlightFrame.anchorMin = t.anchorMin;
                highlightFrame.anchorMax = t.anchorMax;
                highlightFrame.pivot = t.pivot;
                highlightFrame.anchoredPosition = t.anchoredPosition;
                float pad = 8f + 6f * Mathf.PingPong(Time.unscaledTime * 2f, 1f);
                highlightFrame.sizeDelta = t.rect.size + Vector2.one * (pad * 2f);
            }
            if (tutorialBox.activeSelf) PlaceTutorialBubble();
        }

        // The tutorial bubble sits in the middle of the screen and may cover the board, but never the
        // highlighted cell: if it would, it moves just above the cell, or just below it if there's no room above.
        void PlaceTutorialBubble()
        {
            var screen = (RectTransform)gameScreen.transform;
            float half = tutorialRect.rect.height / 2f;    // up to date: ShowTutorial re-lays it out at once
            float y = 0f;                                          // 0 = middle of the game screen
            MinesweeperCellView keepClear = tutorialTarget != null ? tutorialTarget : tutorialAvoid;
            if (keepClear != null)
            {
                const float gap = 30f;
                var corners = new Vector3[4];
                keepClear.Rect.GetWorldCorners(corners);           // 0 = bottom-left, 2 = top-right
                float cellBottom = screen.InverseTransformPoint(corners[0]).y - gap;
                float cellTop = screen.InverseTransformPoint(corners[2]).y + gap;
                bool covers = y - half < cellTop && y + half > cellBottom;
                if (covers)
                {
                    float roomTop = screen.rect.yMax - 170f;      // below the top bar
                    y = cellTop + half <= roomTop - half ? cellTop + half : cellBottom - half;
                }
            }
            tutorialRect.anchoredPosition = new Vector2(0, y);
        }

        // True if the tutorial bubble and the highlighted cell overlap on screen (used by the self-test).
        bool TutorialBubbleCoversTarget() => TutorialBubbleCovers(tutorialTarget);

        bool TutorialBubbleCovers(MinesweeperCellView cell)
        {
            if (cell == null || !tutorialBox.activeSelf) return false;
            var a = new Vector3[4]; var b = new Vector3[4];
            tutorialRect.GetWorldCorners(a);
            cell.Rect.GetWorldCorners(b);
            return a[0].x < b[2].x && a[2].x > b[0].x && a[0].y < b[2].y && a[2].y > b[0].y;
        }

        // Android Back / Escape: close a pop-up first, then game -> level screen -> exit.
        void OnBack()
        {
            if (confirmOverlay.activeSelf) { ConfirmNo(); return; }       // Back = "Keep playing"
            if (helpOverlay.activeSelf) { HideHelp(); return; }
            if (zoomHintOverlay.activeSelf) { HideZoomHint(); return; }
            if (debugOverlay != null && debugOverlay.activeSelf) { HideDebug(); return; }
            if (settingsOverlay.activeSelf) { HideSettings(); return; }
            if (pauseOverlay.activeSelf) { pauseOverlay.SetActive(false); return; }
            if (InGame) { RequestMenu(); return; }
            if (ShowingLevels) { ShowHome(); return; }                     // levels page: back to Play / Settings
            RequestLobby();                                                // home page: Back works as Lobby (rule 9)
        }

        // =====================================================================
        // "Are you sure?" (GDD 6.7): before anything that throws away a game in progress
        // =====================================================================

        // A game is in progress once the first cell is opened (or a yellow flag placed) and until it is won
        // or lost. Without one (nothing done yet, or the round is over) there is nothing to lose, so the
        // action runs at once.
        void ConfirmIfGameInProgress(string question, string yesLabel, Action onYes)
        {
            pauseOverlay.SetActive(false);
            if (!GameInProgress) { onYes(); return; }
            Confirm(question, yesLabel, onYes);
        }

        // Also before the first opened cell once the player has placed a yellow flag: that's work to lose too.
        bool GameInProgress => InGame && board != null &&
                               (state == MinesweeperState.Playing || (state == MinesweeperState.Ready && board.FlagCount > 0));

        // Always asks (leaving Manosweeper). The safe button says "Keep playing" in a game, "Stay" on the level screen.
        void Confirm(string question, string yesLabel, Action onYes)
        {
            pauseOverlay.SetActive(false);
            SetPressedCell(null);
            confirmTitle.text = question;
            confirmYesLabel.text = yesLabel;
            confirmNoLabel.text = InGame ? "Keep playing" : "Stay";
            confirmYes = onYes;
            confirmOverlay.SetActive(true);
        }

        void ConfirmYes()
        {
            Action action = confirmYes;
            confirmYes = null;
            confirmOverlay.SetActive(false);
            action?.Invoke();
        }

        void ConfirmNo()
        {
            confirmYes = null;
            confirmOverlay.SetActive(false);     // back to the same game; the timer continues
        }

        // Button words mean the same everywhere:
        //   Menu  = Manosweeper's own menu (Play / Settings / Lobby)
        //   Lobby = leave Manosweeper: back to the GC26 menu (RULES.md rule 9); on its own, closes the app
        void RequestNewRound() =>
            ConfirmIfGameInProgress("Are you sure you want to start a new game and lose your progress?", "New game", NewRound);

        void RequestMenu() =>
            ConfirmIfGameInProgress("Are you sure you want to go to the menu and lose your progress?", "Menu", ShowMenu);

        // Lobby: leaving Manosweeper always asks first; during a game the question mentions the lost progress.
        void RequestLobby() =>
            Confirm(GameInProgress ? "Are you sure you want to go to the lobby and lose your progress?" : "Are you sure you want to go to the lobby?",
                    "Lobby", () => ExitToMenu(0));

        // =====================================================================
        // Screens
        // =====================================================================

        void ShowMenu()
        {
            CancelPress();
            EndTutorial();
            helpOverlay.SetActive(false);
            pauseOverlay.SetActive(false);
            confirmOverlay.SetActive(false);
            endPanel.SetActive(false);
            if (debugOverlay != null) debugOverlay.SetActive(false);
            settingsOverlay.SetActive(false);
            gameScreen.SetActive(false);
            ClearBoard();
            board = null;
            RefreshLevelLabels();
            ShowHome();                           // the menu always opens on Play / Settings / Lobby
            menuScreen.SetActive(true);
        }

        void RefreshLevelLabels()
        {
            for (int i = 0; i < MinesweeperDifficulty.All.Length; i++)
            {
                var lv = MinesweeperDifficulty.All[i];
                int best = PlayerPrefs.GetInt(BestKey(lv), -1);
                string bestText = best >= 0 ? $" · Best: {best} s" : "";      // nothing until the level is won once
                levelLabels[i].text = $"<b>{lv.Name}</b>\n<size=40>{lv.Width}×{lv.Height} · {lv.Mines} red flags{bestText}</size>";
            }
        }

        void StartGame(MinesweeperDifficulty difficulty)
        {
            level = difficulty;
            menuScreen.SetActive(false);
            gameScreen.SetActive(true);
            NewRound();
        }

        // A new board: every cell hidden, nothing opened until the player taps (GDD 3.1).
        void NewRound()
        {
            CancelPress();
            HideHint();
            var shape = ShapeForScreen();
            boardSeed = TakeNextSeed();
            firstTap = null;
            board = new MinesweeperBoard(shape.cols, shape.rows, level.Mines, boardSeed);
            DebugLog($"new {level.Name} board {boardSeed}, {shape.cols}×{shape.rows}");
            state = MinesweeperState.Ready;
            elapsed = 0f;
            SetFlagMode(false);
            endPanel.SetActive(false);
            SetModeButtonsVisible(true);
            pauseOverlay.SetActive(false);
            EndTutorial();
            BuildCells();
            RefreshAll(false, null);
            UpdateHud();
            StartTutorialIfNeeded();
            MaybeShowZoomHint();                 // Expert, first time, when no tutorial is running
        }

        // =====================================================================
        // Player actions (called by MinesweeperCellView)
        // =====================================================================

        public void OnTap(int x, int y) => TapCell(x, y, flagMode);

        // asFlag: Flag mode as it was when the finger went down (a press passes that, not the mode now).
        void TapCell(int x, int y, bool asFlag)
        {
            if (IsOver || OverlayOpen) return;

            MinesweeperCell c = board.GetCell(x, y);
            // During the tutorial only the first tap opens cells. After it (steps 2–4) a tap that would open
            // a cell (or open a number's neighbours) moves the tutorial to its next message instead.
            // Yellow flags (Flag mode, long press, right-click) are allowed as often as the player likes.
            if (tutorialStep >= 2 && (c.IsRevealed || !asFlag)) { OnTutorialButton(); return; }
            if (c.IsRevealed)                                         // tap a number = chord
            {
                var opened = board.Chord(x, y);
                if (opened.Count > 0) PlaySound(Sfx.Flood);
                AfterOpen(opened);
            }
            else if (asFlag) ToggleFlag(x, y);
            else if (!c.IsFlagged)
            {
                bool firstReveal = !board.MinesPlaced;
                if (firstReveal)
                {
                    // The first tap is always safe. The red flags are placed now, once, for the whole round.
                    PlaceMinesForLevel(x, y);
                    state = MinesweeperState.Playing;
                    firstTap = new Vector2Int(x, y);
                }
                DebugLog($"tap {x},{y}");
                var opened = board.Reveal(x, y);
                if (opened.Count > 0 && !board.GetCell(x, y).IsMine) PlaySound(opened.Count > 1 ? Sfx.Flood : Sfx.Open);
                AfterOpen(opened);
                if (firstReveal) { TutorialAfterFirstReveal(); return; }
            }
            else if (!flagTapHintShown)
            {
                // Tapped a yellow flag: it's protected and doesn't open. Say so (once) and how to remove it.
                flagTapHintShown = true;
                string how = TouchDevice ? "Long press" : "Right-click";
                ShowHint($"A cell with a yellow flag doesn't open.\n{how} it to remove the flag.");
            }
            TutorialAfterAction();
        }

        // How much guessing a board may need (GDD 3.1), decided on the first tap:
        //   Beginner:               logic only, never a guess
        //   Intermediate / Expert:  at least one guess, at most 4% of the opening clicks are guesses
        //   (debug menu can switch Intermediate / Expert back to the older rule: 4% of boards need a guess)
        void PlaceMinesForLevel(int x, int y)
        {
            int tries;
            if (level == MinesweeperDifficulty.Beginner) tries = board.PlaceMinesNoGuess(x, y);
            else if (DebugOldGuessRule) tries = board.PlaceMinesFair(x, y);
            else tries = board.PlaceMinesGuessShare(x, y);
            if (DebugAllowed)
            {
                MinesweeperSolver.Result r = MinesweeperSolver.Analyze(board, x, y);
                DebugLog($"board placed after {(tries < 0 ? "giving up (closest kept)" : tries + " tries")}: {r.Moves} moves, {r.Guesses} guesses ({(r.Moves > 0 ? 100f * r.Guesses / r.Moves : 0f):F1}%)");
            }
        }

        public void OnLongPress(int x, int y)
        {
            if (IsOver || OverlayOpen) return;
            if (!board.GetCell(x, y).IsRevealed && ToggleFlag(x, y)) Vibrate();
            TutorialAfterAction();
        }

        public void OnSecondaryClick(int x, int y)
        {
            if (IsOver || OverlayOpen) return;
            ToggleFlag(x, y);
            TutorialAfterAction();
        }

        public void SetPressedCell(MinesweeperCellView cell)
        {
            if (pressedCell != null) pressedCell.SetPressed(false);
            pressedCell = null;
            if (cell == null || IsOver || OverlayOpen || board.GetCell(cell.X, cell.Y).IsRevealed) return;
            pressedCell = cell;
            cell.SetPressed(true);
        }

        bool ToggleFlag(int x, int y)
        {
            if (!board.ToggleFlag(x, y)) return false;
            DebugLog($"{(board.GetCell(x, y).IsFlagged ? "yellow flag on" : "yellow flag off")} {x},{y}");
            PlaySound(Sfx.Flag);
            cells[x, y].Show(board.GetCell(x, y), false, false, sprites);
            UpdateHud();
            return true;
        }

        void AfterOpen(List<Vector2Int> changed)
        {
            foreach (var p in changed) cells[p.x, p.y].Show(board.GetCell(p.x, p.y), false, false, sprites);
            foreach (var p in changed)
                if (board.GetCell(p.x, p.y).IsMine) { Lose(p); return; }
            if (board.IsWon) Win();
            UpdateHud();
        }

        void Lose(Vector2Int hit)
        {
            state = MinesweeperState.Lost;
            DebugLog($"lost: red flag at {hit.x},{hit.y} after {elapsed:F0} s (board {boardSeed})");
            RefreshAll(true, hit);
            PlaySound(Sfx.Lose);
            Vibrate();
            UpdateHud();
            ShowEnd("You hit a red flag!", MinesweeperLossLines.PickRandom(lossLines, random));
        }

        void Win()
        {
            state = MinesweeperState.Won;
            DebugLog($"won in {elapsed:F0} s (board {boardSeed})");
            PlaySound(Sfx.Win);
            // Cover the remaining red flags with yellow flags.
            for (int x = 0; x < board.Width; x++)
                for (int y = 0; y < board.Height; y++)
                {
                    MinesweeperCell c = board.GetCell(x, y);
                    if (c.IsMine && !c.IsFlagged) c.IsFlagged = true;
                }
            RefreshAll(false, null);

            int time = Mathf.FloorToInt(elapsed);
            int best = PlayerPrefs.GetInt(BestKey(level), -1);
            bool record = best < 0 || time < best;
            if (record) { PlayerPrefs.SetInt(BestKey(level), time); PlayerPrefs.Save(); }
            UpdateHud();
            ShowEnd("You won!", $"Time: {time} s{(record ? " · New record!" : "")}");
        }

        void RefreshAll(bool gameOver, Vector2Int? hit)
        {
            for (int x = 0; x < board.Width; x++)
                for (int y = 0; y < board.Height; y++)
                    cells[x, y].Show(board.GetCell(x, y), gameOver, hit.HasValue && hit.Value == new Vector2Int(x, y), sprites);
        }

        void ShowEnd(string title, string line)
        {
            endTitle.text = title;
            endLine.text = line;
            endLine.gameObject.SetActive(!string.IsNullOrEmpty(line));
            // The loss panel is dark red with a red edge, so it doesn't look like the other windows.
            bool lost = state == MinesweeperState.Lost;
            endPanelImage.color = lost ? LossPanelColor : PanelColor;
            endOutline.enabled = lost;
            SetModeButtonsVisible(false);         // the round is over: only New game and Menu
            endPanel.SetActive(true);
        }

        void SetModeButtonsVisible(bool on)
        {
            revealButton.SetActive(on);
            flagButton.SetActive(on);
        }

        void SetFlagMode(bool on)
        {
            flagMode = on;
            revealOutline.enabled = !on;
            flagOutline.enabled = on;
        }

        void UpdateHud()
        {
            if (board == null) return;
            counterText.text = state == MinesweeperState.Won ? "000" : Digits(board.MineCount - board.FlagCount);
            timerText.text = Digits(Mathf.FloorToInt(elapsed));
            faceImage.sprite = state == MinesweeperState.Won ? sprites.FaceCool
                             : state == MinesweeperState.Lost ? sprites.FaceDead
                             : pressedCell != null ? sprites.FaceOh
                             : sprites.FaceSmile;
        }

        static string Digits(int n) =>
            n < 0 ? "-" + Mathf.Min(99, -n).ToString("00") : Mathf.Min(999, n).ToString("000");

        static string BestKey(MinesweeperDifficulty lv) => MicrogameSave.Key(Id, "best_" + lv.Name);

        static void Vibrate()
        {
#if UNITY_ANDROID || UNITY_IOS
            if (PlayerPrefs.GetInt(MicrogameSave.Key(Id, "vibration"), 1) == 1) Handheld.Vibrate();
#endif
        }

        // =====================================================================
        // First-game tutorial (GDD 6.5), in the first game each time Manosweeper is opened:
        //   1. "Tap any cell to start"                (waits for the first tap)
        //   2. the biggest opened number is explained (Got it, or any move)
        //   3. a cell that must hide a red flag is highlighted: mark it with a yellow flag (or Skip)
        //   4. "Avoid the red flags! Good luck!"      (Let's go!, or any move)
        // =====================================================================

        void StartTutorialIfNeeded()
        {
            if (tutorialSeen) return;
            tutorialStep = 1;
            ShowTutorial("Tap any cell to start. Your first tap is always safe.", null);
        }

        // Called after every move during the tutorial.
        void TutorialAfterAction()
        {
            if (tutorialStep == 0) return;
            if (IsOver) { EndTutorial(); return; }
            switch (tutorialStep)
            {
                case 2: TutorialMarkStep(); break;                          // any move after step 2 moves on
                case 3:
                    if (board.GetCell(tutorialTarget.X, tutorialTarget.Y).IsFlagged) StartCoroutine(TutorialAfterFlag(tutorialTarget));
                    break;
                case 4: FinishTutorial(); break;
            }
        }

        // The button in the tutorial bubble: Got it / Skip / Let's go!
        void OnTutorialButton()
        {
            if (tutorialStep == 2) TutorialMarkStep();
            else if (tutorialStep == 3) TutorialGoodLuck();
            else FinishTutorial();
        }

        // A tap on the bubble (not its button). Step 1 waits for the first tap on a cell, so it does nothing there.
        void OnTutorialBubbleTapped()
        {
            if (tutorialStep >= 2) OnTutorialButton();
        }

        // The tutorial is done; on Expert the zoom hint comes next (the first time only).
        void FinishTutorial()
        {
            EndTutorial();
            MaybeShowZoomHint();
        }

        // Step 3: a cell the numbers prove is a red flag; the player marks it with a yellow flag.
        void TutorialMarkStep()
        {
            MinesweeperCellView target = FindObviousRedFlag();
            if (target == null) { TutorialGoodLuck(); return; }      // none on this board yet
            tutorialStep = 3;
            SetTutorialTarget(target);
            // Phones, tablets and the Device Simulator: long press. Computers: right-click (long press also works).
            // The Flag button is mentioned too: it works everywhere.
            string how = TouchDevice ? "Long press" : "Right-click";
            ShowTutorial($"The numbers show this cell must hide a red flag. {how} it (or use the Flag button) to mark it with a yellow flag.", "Skip");
        }

        // The player just marked the red flag: the bubble steps aside for a moment so the new yellow flag
        // (still framed) can be seen, then the send-off appears where it doesn't cover that cell.
        IEnumerator TutorialAfterFlag(MinesweeperCellView flagged)
        {
            tutorialStep = 4;                     // a move during the pause ends the tutorial, as on step 4
            tutorialWaiting = true;
            tutorialBox.SetActive(false);
            yield return new WaitForSecondsRealtime(TutorialFlagPause);
            tutorialWaiting = false;
            if (tutorialStep != 4 || !InGame || IsOver) yield break;    // ended meanwhile (a move, Menu, new game)
            TutorialGoodLuck(flagged);
        }

        // Step 4: the send-off. keepVisible: a cell the bubble must not cover (the yellow flag just placed).
        void TutorialGoodLuck(MinesweeperCellView keepVisible = null)
        {
            tutorialStep = 4;
            SetTutorialTarget(null);
            tutorialAvoid = keepVisible;
            ShowTutorial("Avoid the red flags! Good luck!", "Let's go!");
        }

        const float TutorialFlagPause = 1f;     // seconds the new yellow flag is shown alone
        bool tutorialWaiting;                   // in that pause
        MinesweeperCellView tutorialAvoid;      // step 4: the bubble stays off this cell

        // A hidden cell that must be a red flag: next to an opened number whose hidden, unflagged
        // neighbours are exactly as many as its missing red flags. Null if there is none.
        MinesweeperCellView FindObviousRedFlag()
        {
            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++)
                {
                    MinesweeperCell c = board.GetCell(x, y);
                    if (!c.IsRevealed || c.AdjacentMines == 0) continue;
                    int flagged = 0, hidden = 0;
                    Vector2Int first = default;
                    foreach (var n in board.Neighbours(x, y))
                    {
                        MinesweeperCell nc = board.GetCell(n.x, n.y);
                        if (nc.IsFlagged) flagged++;
                        else if (!nc.IsRevealed) { if (hidden == 0) first = n; hidden++; }
                    }
                    if (hidden > 0 && hidden == c.AdjacentMines - flagged && board.GetCell(first.x, first.y).IsMine)
                        return cells[first.x, first.y];
                }
            return null;
        }

        void SetTutorialTarget(MinesweeperCellView cell)
        {
            tutorialTarget = cell;
            highlightFrame.gameObject.SetActive(cell != null);
            if (cell != null) highlightFrame.SetAsLastSibling();
        }

        void TutorialAfterFirstReveal()
        {
            if (tutorialStep != 1 || IsOver) { EndTutorial(); return; }

            // The opened cell with the biggest number (the first one found if several are equal).
            MinesweeperCellView best = null;
            int bestNumber = 0;
            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++)
                {
                    MinesweeperCell c = board.GetCell(x, y);
                    if (c.IsRevealed && !c.IsMine && c.AdjacentMines > bestNumber) { best = cells[x, y]; bestNumber = c.AdjacentMines; }
                }
            if (best == null) { EndTutorial(); return; }

            tutorialStep = 2;
            tutorialSeen = true;
            SetTutorialTarget(best);
            ShowTutorial($"This cell has {bestNumber} red flag{(bestNumber == 1 ? "" : "s")} around it — be careful!", "Got it");
        }

        // buttonLabel null = no button (step 1 waits for the first tap).
        void ShowTutorial(string text, string buttonLabel)
        {
            tutorialText.text = text;
            tutorialOkButton.SetActive(buttonLabel != null);
            if (buttonLabel != null) tutorialOkLabel.text = buttonLabel;
            tutorialBox.SetActive(true);
            // Size the bubble for the new text NOW (not next frame), so it's placed with its real height
            // and never overlaps the highlighted cell, even for one frame.
            LayoutRebuilder.ForceRebuildLayoutImmediate(tutorialRect);
            PlaceTutorialBubble();
        }

        void EndTutorial()
        {
            tutorialStep = 0;
            tutorialTarget = null;
            tutorialAvoid = null;
            tutorialWaiting = false;
            if (tutorialBox != null) tutorialBox.SetActive(false);
            if (highlightFrame != null) highlightFrame.gameObject.SetActive(false);
        }

        // =====================================================================
        // Pop-ups
        // =====================================================================

        void ShowHelp()
        {
            SetPressedCell(null);
            helpOverlay.SetActive(true);         // the demo starts again at page 1 (OnEnable)
            UpdateHelpButton();
        }
        void HideHelp() => helpOverlay.SetActive(false);
        void ShowPause() { SetPressedCell(null); pauseOverlay.SetActive(true); }

        // =====================================================================
        // Board cells
        // =====================================================================

        void ClearBoard()
        {
            for (int i = boardRect.childCount - 1; i >= 0; i--)
            {
                Transform child = boardRect.GetChild(i);
                if (child == highlightFrame) continue;
                child.SetParent(null);
                Destroy(child.gameObject);
            }
            cells = null;
            pressedCell = null;
        }

        void BuildCells()
        {
            ClearBoard();
            grid.constraintCount = board.Width;
            cells = new MinesweeperCellView[board.Width, board.Height];

            // Row by row from the top, so the grid fills left to right, top to bottom.
            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++)
                {
                    RectTransform rt = NewRect($"Cell {x},{y}", boardRect);
                    var bg = rt.gameObject.AddComponent<Image>();
                    bg.type = Image.Type.Sliced;

                    RectTransform iconRt = NewRect("Icon", rt);
                    Stretch(iconRt, 0.12f);
                    var icon = iconRt.gameObject.AddComponent<Image>();
                    icon.raycastTarget = false;
                    icon.preserveAspect = true;

                    RectTransform labelRt = NewRect("Number", rt);
                    Stretch(labelRt);
                    Text label = AddText(labelRt, "", 30, DarkText, FontStyle.Bold);

                    var view = rt.gameObject.AddComponent<MinesweeperCellView>();
                    view.Init(this, x, y, bg, icon, label);
                    cells[x, y] = view;
                }
            highlightFrame.SetAsLastSibling();
            ResetZoom();                          // a new board starts zoomed out
            lastAreaSize = Vector2.zero;          // lay out again next frame
        }

        // Only a thin margin (12 units): on phones the board's width decides the cell size, so every
        // unit counts. Expert on a phone can't get much bigger than screen width / 16 (about 4 mm);
        // the magnifier (ShowLoupe) makes those small cells easy to hit.
        const float BoardMargin = 12f;
        const float MaxCellSize = 130f;

        // The level's cells arranged to fit the free space best (e.g. Expert 16×30 on a tall phone,
        // 20×24 on a wider portrait window, 30×16 on a landscape PC screen). GDD 3.5.
        (int cols, int rows) ShapeForScreen()
        {
            Vector2 area = boardArea != null ? boardArea.rect.size : Vector2.zero;
            if (area.x <= 1f || area.y <= 1f) return (level.Width, level.Height);
            return level.ShapeFor(area.x - BoardMargin, area.y - BoardMargin, MaxCellSize);
        }

        // Fits the board into the free space between the bars.
        void LayoutBoard()
        {
            Vector2 area = boardArea.rect.size;
            lastAreaSize = area;
            if (cells == null || area.x <= 1f || area.y <= 1f) return;

            // Until the first move the board is empty, so it can still be rearranged for this screen
            // (the window was resized, or the free space wasn't known yet). After that it keeps its shape.
            if (state == MinesweeperState.Ready && board.FlagCount == 0)
            {
                var shape = ShapeForScreen();
                if (shape.cols != board.Width || shape.rows != board.Height)
                {
                    CancelPress();
                    board = new MinesweeperBoard(shape.cols, shape.rows, level.Mines, boardSeed);
                    BuildCells();
                    RefreshAll(false, null);
                    lastAreaSize = area;
                }
            }

            const float margin = BoardMargin;
            float size = Mathf.Floor(Mathf.Min((area.x - margin) / board.Width, (area.y - margin) / board.Height, MaxCellSize));
            size = Mathf.Max(size, 20f);
            grid.cellSize = new Vector2(size, size);
            boardRect.sizeDelta = new Vector2(size * board.Width, size * board.Height);
            int fontSize = Mathf.RoundToInt(size * 0.62f);
            foreach (var c in cells) c.SetFontSize(fontSize);
            ApplyZoom();                          // keep the zoomed view on the board after a resize
        }

        // =====================================================================
        // Building the UI from code
        // =====================================================================

        void BuildUI()
        {
            sprites = MinesweeperSprites.Create();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var linesAsset = Resources.Load<TextAsset>(Id + "/loss_lines");
            lossLines = MinesweeperLossLines.Parse(linesAsset != null ? linesAsset.text : "");

            // Input for UI clicks and touches (the shell may already have one).
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("MinesweeperEventSystem", typeof(EventSystem));
                es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            var canvasGo = new GameObject("MinesweeperCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform outer = NewRect("Background", canvasGo.transform);
            Stretch(outer);
            // Behind the safe area (the notch strip at the top, the gesture strip at the bottom): the same
            // colour as the game's background, not black, so the edges don't look like a frame.
            AddImage(outer, BgColor, null);

            RectTransform safe = NewRect("SafeArea", canvasGo.transform);
            Stretch(safe);
            safe.gameObject.AddComponent<MinesweeperSafeArea>();

            RectTransform app = NewRect("App", safe);
            Stretch(app);
            AddImage(app, BgColor, null);

            BuildMenu(app);
            BuildGame(app);
            BuildVersionLabel(app);       // before the pop-ups, so they dim it too
            BuildHelp(app);
            BuildPause(app);
            BuildZoomHint(app);
            BuildSettings(app);           // MinesweeperGameSettings.cs
            if (DebugAllowed) BuildDebug(app);   // MinesweeperGameDebug.cs; not in normal builds
            BuildConfirm(app);            // last, so it draws on top of everything
        }

        // Manosweeper's own menu, the first screen. Two pages under the title:
        //   home:   Play, Settings, Main menu
        //   levels: "Choose a level", the three levels (with the best time once there is one), Back
        // Play opens the levels; Back (button, Esc, Android Back) returns home.
        void BuildMenu(RectTransform app)
        {
            RectTransform menu = NewRect("Menu", app);
            Stretch(menu);
            menuScreen = menu.gameObject;
            var col = menu.gameObject.AddComponent<VerticalLayoutGroup>();
            col.padding = new RectOffset(80, 80, 180, 96);    // room for the version number under Settings
            col.spacing = 40;
            col.childAlignment = TextAnchor.UpperCenter;
            col.childControlWidth = col.childControlHeight = true;
            col.childForceExpandWidth = true;
            col.childForceExpandHeight = false;

            RectTransform title = NewRect("Title", menu);
            // The game's name, with its motto above it.
            AddText(title, $"<size=60>Avoid the red flags</size>\n<color=#{ColorUtility.ToHtmlStringRGB(RedColor)}>Manosweeper</color>", 120, TextColor, FontStyle.Bold);
            Layout(title, h: 340);

            // ---- home page: Play, Settings, Lobby, in the middle of the free space.
            // Lobby (RULES.md rule 9) returns to the GC26 menu; Back / Esc on this page does the same.
            RectTransform home = MenuPage(menu, "Home", 60);
            homePage = home.gameObject;
            Layout(NewRect("SpacerTop", home), h: 10, fh: 1);
            Button play = MakeButton(home, "Play", "Play", 64, YellowColor, DarkText, ShowLevels, out _);
            Layout(play, h: 180);
            playButton = (RectTransform)play.transform;
            Layout(MakeButton(home, "Settings", "Settings", 50, ButtonColor, TextColor, ShowSettings, out _), h: 140);
            Button lobby = MakeButton(home, "Lobby", "Lobby", 50, ButtonColor, TextColor, RequestLobby, out _);
            Layout(lobby, h: 140);
            lobbyButton = lobby.gameObject;
            // Under the buttons: a small looping animation of the game being played.
            RectTransform demo = NewRect("GameplayDemo", home);
            menuDemo = demo.gameObject.AddComponent<MinesweeperMenuDemo>();
            menuDemo.Init(sprites, font, YellowColor);
            Layout(NewRect("SpacerBottom", home), h: 10, fh: 1);

            // ---- levels page: the three levels, then Back.
            RectTransform levels = MenuPage(menu, "Levels", 0);
            levelsPage = levels.gameObject;
            RectTransform heading = NewRect("Heading", levels);
            AddText(heading, "Choose a level", 52, TextColor, FontStyle.Bold);
            Layout(heading, h: 80);
            levelLabels.Clear();
            foreach (var lv in MinesweeperDifficulty.All)
            {
                var chosen = lv;
                Button b = MakeButton(levels, "Level " + lv.Name, "", 60, PanelColor, TextColor, () => StartGame(chosen), out Text label);
                label.alignment = TextAnchor.MiddleLeft;
                label.fontStyle = FontStyle.Normal;
                RectTransform lrt = label.rectTransform;
                lrt.offsetMin = new Vector2(50, 0);
                lrt.offsetMax = new Vector2(-30, 0);
                levelLabels.Add(label);
                Layout(b, h: 230);
            }
            Layout(NewRect("Spacer", levels), h: 10, fh: 1);
            Layout(MakeButton(levels, "Back", "Back", 50, ButtonColor, TextColor, ShowHome, out _), h: 140);
            levelsPage.SetActive(false);
        }

        GameObject homePage, levelsPage;
        RectTransform playButton;
        MinesweeperMenuDemo menuDemo;
        bool ShowingLevels => levelsPage != null && levelsPage.activeSelf;

        // One page of the menu: a column that takes all the height under the title.
        RectTransform MenuPage(RectTransform menu, string name, int sidePadding)
        {
            RectTransform page = NewRect(name, menu);
            Layout(page, fh: 1);
            var v = page.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(sidePadding, sidePadding, 0, 0);
            v.spacing = 40;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return page;
        }

        void ShowHome()
        {
            levelsPage.SetActive(false);
            homePage.SetActive(true);
        }

        void ShowLevels()
        {
            RefreshLevelLabels();
            homePage.SetActive(false);
            levelsPage.SetActive(true);
        }

        // The start screen's Lobby button: always shown (rule 9), also when Manosweeper runs on its own.
        GameObject lobbyButton;

        // Game screen: top bar, tutorial, board, bottom bar, end-of-round panel.
        void BuildGame(RectTransform app)
        {
            RectTransform g = NewRect("Game", app);
            Stretch(g);
            gameScreen = g.gameObject;
            var v = g.gameObject.AddComponent<VerticalLayoutGroup>();
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            // ---- top bar: menu, red flag counter, face, timer, help
            RectTransform top = NewRect("TopBar", g);
            AddImage(top, PanelColor, null);
            Layout(top, h: 170, fh: 0);       // fh 0: fixed height, all spare height goes to the board
            var h = top.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(30, 30, 25, 25);
            h.spacing = 24;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;

            Button menuButton = MakeIconButton(top, "Pause", sprites.MenuIcon, ShowPause, out _);
            Layout(menuButton, w: 130);
            counterText = MakeDigits(top, "Counter", () => ShowHint("Red flags left to find:\nall red flags minus your yellow flags"));
            Button faceButton = MakeIconButton(top, "Face", sprites.FaceSmile, RequestNewRound, out faceImage);
            Layout(faceButton, w: 150);
            timerText = MakeDigits(top, "Timer", () => ShowHint("Time in seconds since your first tap"));
            Button helpButton = MakeButton(top, "Help", "?", 72, ButtonColor, TextColor, ShowHelp, out _);
            Layout(helpButton, w: 130);

            // ---- tutorial: a bubble in the middle of the screen, on top of the board (outside the column
            // layout). LateUpdate moves it up or down so it never covers the highlighted cell.
            RectTransform tut = NewRect("Tutorial", g);
            tutorialRect = tut;
            tut.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            // A compact bubble (760 units wide, centred), not the full width of the screen.
            tut.anchorMin = tut.anchorMax = tut.pivot = new Vector2(0.5f, 0.5f);
            tut.sizeDelta = new Vector2(TutorialWidth, 0);
            tut.anchoredPosition = Vector2.zero;
            tut.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            tutorialBox = tut.gameObject;
            Image bubbleImage = AddImage(tut, PanelColor, sprites.Rounded);
            // A tap on the bubble itself moves to the next message, like its button (from step 2 on).
            var bubbleTap = tut.gameObject.AddComponent<Button>();
            bubbleTap.transition = Selectable.Transition.None;
            bubbleTap.navigation = new Navigation { mode = Navigation.Mode.None };
            bubbleTap.targetGraphic = bubbleImage;
            bubbleTap.onClick.AddListener(OnTutorialBubbleTapped);
            tut.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -10);
            var outline = tut.gameObject.AddComponent<Outline>();
            outline.effectColor = YellowColor;
            outline.effectDistance = new Vector2(4, -4);
            var tv = tut.gameObject.AddComponent<VerticalLayoutGroup>();
            tv.padding = new RectOffset(40, 40, 30, 30);
            tv.spacing = 20;
            tv.childAlignment = TextAnchor.UpperCenter;
            tv.childControlWidth = tv.childControlHeight = true;
            tv.childForceExpandWidth = false;
            tv.childForceExpandHeight = false;

            RectTransform tutTextRt = NewRect("Text", tut);
            tutorialText = AddText(tutTextRt, "", 46, TextColor, FontStyle.Normal);
            Layout(tutTextRt, fw: 1);
            Button ok = MakeButton(tut, "TutorialButton", "Got it", 46, YellowColor, DarkText, OnTutorialButton, out tutorialOkLabel);
            Layout(ok, w: 340, h: 110);
            tutorialOkButton = ok.gameObject;          // no ×: a tap anywhere moves the tutorial on instead
            tutorialBox.SetActive(false);

            // ---- board area (takes all remaining height)
            boardArea = NewRect("BoardArea", g);
            Layout(boardArea, fh: 1);
            boardArea.gameObject.AddComponent<RectMask2D>();   // a zoomed-in board is cut off at the bars
            boardRect = NewRect("Board", boardArea);
            boardRect.anchorMin = boardRect.anchorMax = boardRect.pivot = new Vector2(0.5f, 0.5f);
            grid = boardRect.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.spacing = Vector2.zero;
            grid.childAlignment = TextAnchor.UpperLeft;

            highlightFrame = NewRect("TutorialHighlight", boardRect);
            highlightFrame.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Image frame = AddImage(highlightFrame, Color.white, sprites.Frame);
            frame.raycastTarget = false;
            highlightFrame.gameObject.SetActive(false);

            // ---- bottom bar: Reveal / Flag mode
            RectTransform bottom = NewRect("BottomBar", g);
            AddImage(bottom, PanelColor, null);
            Layout(bottom, h: 216, fh: 0);
            var bh = bottom.gameObject.AddComponent<HorizontalLayoutGroup>();
            bh.padding = new RectOffset(30, 30, 30, 72);    // a clear gap above the version number
            bh.spacing = 24;
            bh.childControlWidth = bh.childControlHeight = true;
            bh.childForceExpandWidth = bh.childForceExpandHeight = true;

            Button reveal = MakeButton(bottom, "RevealMode", "Reveal", 52, ButtonColor, TextColor, () => SetFlagMode(false), out _);
            revealOutline = AddModeOutline(reveal);
            Button flag = MakeButton(bottom, "FlagMode", "    Flag", 52, ButtonColor, TextColor, () => SetFlagMode(true), out Text flagLabel);
            flagOutline = AddModeOutline(flag);
            RectTransform flagIcon = NewRect("Icon", flag.transform);
            flagIcon.anchorMin = flagIcon.anchorMax = new Vector2(0.5f, 0.5f);
            flagIcon.sizeDelta = new Vector2(70, 70);
            flagIcon.anchoredPosition = new Vector2(-70, 0);
            AddImage(flagIcon, Color.white, sprites.YellowFlag).raycastTarget = false;
            flagLabel.alignment = TextAnchor.MiddleCenter;
            revealButton = reveal.gameObject;
            flagButton = flag.gameObject;

            // ---- end-of-round panel, above the bottom bar (outside the column layout)
            RectTransform end = NewRect("EndPanel", g);
            end.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            end.anchorMin = new Vector2(0, 0);
            end.anchorMax = new Vector2(1, 0);
            end.pivot = new Vector2(0.5f, 0);
            end.offsetMin = new Vector2(30, 0);
            end.offsetMax = new Vector2(-30, 0);
            end.anchoredPosition = new Vector2(0, 246);
            endPanelImage = AddImage(end, PanelColor, sprites.Rounded);
            end.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -10);
            endOutline = end.gameObject.AddComponent<Outline>();      // red edge on the loss panel only
            endOutline.effectColor = RedColor;
            endOutline.effectDistance = new Vector2(5, -5);
            var ev = end.gameObject.AddComponent<VerticalLayoutGroup>();
            ev.padding = new RectOffset(40, 40, 40, 40);
            ev.spacing = 24;
            ev.childControlWidth = ev.childControlHeight = true;
            ev.childForceExpandWidth = true;
            ev.childForceExpandHeight = false;
            end.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            endTitle = AddText(NewRect("Title", end), "", 64, TextColor, FontStyle.Bold);
            endLine = AddText(NewRect("Line", end), "", 44, TextColor, FontStyle.Normal);
            RectTransform row = NewRect("Buttons", end);
            Layout(row, h: 120);
            var rh = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rh.spacing = 24;
            rh.childControlWidth = rh.childControlHeight = true;
            rh.childForceExpandWidth = rh.childForceExpandHeight = true;
            MakeButton(row, "NewGame", "New game", 46, YellowColor, DarkText, NewRound, out _);
            MakeButton(row, "Levels", "Menu", 46, ButtonColor, TextColor, ShowMenu, out _);
            MakeButton(row, "Lobby", "Lobby", 46, ButtonColor, TextColor, RequestLobby, out _);   // rule 9: on game over too
            // No ×: after a win or loss the choices are New game, Menu and Lobby (Back goes to Menu).
            endPanel = end.gameObject;
            endPanel.SetActive(false);

            BuildHint(g);
            tutorialRect.SetAsLastSibling();      // the tutorial bubble draws on top of the board
            hintRect.SetAsLastSibling();          // the short hint on top of the tutorial
            BuildLoupe(g);                        // and the magnifier on top of everything in the game screen
            gameScreen.SetActive(false);
        }

        // A short hint just below the top bar (what a counter means, why a flagged cell didn't open).
        // It stays until the next tap or click anywhere (on the hint itself, the counter again, the board…).
        void BuildHint(RectTransform gameRoot)
        {
            hintRect = NewRect("Hint", gameRoot);
            hintRect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            hintRect.anchorMin = new Vector2(0, 1);
            hintRect.anchorMax = new Vector2(1, 1);
            hintRect.pivot = new Vector2(0.5f, 1);
            hintRect.offsetMin = new Vector2(60, 0);
            hintRect.offsetMax = new Vector2(-60, 0);
            hintRect.anchoredPosition = new Vector2(0, -190);
            AddImage(hintRect, PanelColor, sprites.Rounded);   // catches taps, so a tap on it doesn't reach the board
            hintRect.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -8);
            var outline = hintRect.gameObject.AddComponent<Outline>();
            outline.effectColor = YellowColor;
            outline.effectDistance = new Vector2(3, -3);
            var hv = hintRect.gameObject.AddComponent<VerticalLayoutGroup>();
            hv.padding = new RectOffset(36, 36, 24, 24);
            hv.childControlWidth = hv.childControlHeight = true;
            hv.childForceExpandWidth = true;
            hv.childForceExpandHeight = false;
            hintRect.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            hintText = AddText(NewRect("Text", hintRect), "", 42, TextColor, FontStyle.Normal);
            hintRect.gameObject.SetActive(false);
        }

        void ShowHint(string text)
        {
            // The press on the counter already closed this same hint: that tap means "close", not "show again".
            if (text == hintClosedByPress) { hintClosedByPress = null; return; }
            hintText.text = text;
            hintRect.gameObject.SetActive(true);
        }

        // Any new tap or click (any button, any finger) closes the hint.
        void OnAnyPress()
        {
            if (hintRect.gameObject.activeSelf) { hintClosedByPress = hintText.text; HideHint(); }
            else hintClosedByPress = null;
        }

        static bool PressBeganThisFrame()
        {
            Mouse m = Mouse.current;
            if (m != null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame || m.middleButton.wasPressedThisFrame)) return true;
            Touchscreen ts = Touchscreen.current;
            if (ts != null)
                foreach (var t in ts.touches)
                    if (t.press.wasPressedThisFrame) return true;
            return false;
        }

        void HideHint()
        {
            if (hintRect != null) hintRect.gameObject.SetActive(false);
        }

        // Small version number at the very bottom of every screen. It sits in the bottom padding of the
        // level screen and the bottom bar, so it never covers a button.
        void BuildVersionLabel(RectTransform app)
        {
            RectTransform v = NewRect("Version", app);
            v.anchorMin = new Vector2(0, 0);
            v.anchorMax = new Vector2(1, 0);
            v.pivot = new Vector2(0.5f, 0);
            v.sizeDelta = new Vector2(0, VersionHeight);
            v.anchoredPosition = new Vector2(0, 8);
            Text label = AddText(v, "v" + MinesweeperVersion.Number, 32, new Color(TextColor.r, TextColor.g, TextColor.b, 0.6f), FontStyle.Normal);
            if (!DebugAllowed) return;
            // Debug builds: 5 quick taps on the version open the debug pop-up (phones have no F1).
            // Only the middle of the line counts, so taps near the bottom bar's buttons aren't caught.
            v.anchorMin = v.anchorMax = new Vector2(0.5f, 0);
            v.sizeDelta = new Vector2(300, VersionHeight);
            label.raycastTarget = true;
            var b = v.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.targetGraphic = label;
            b.onClick.AddListener(OnVersionTapped);
        }

        // "How to play" (GDD 6.6): OK or a tap anywhere closes it; the tap never reaches the board.
        void BuildHelp(RectTransform app)
        {
            RectTransform dialog = MakeOverlay(app, "HowToPlay", out helpOverlay, closeOnTap: true);
            AddText(NewRect("Title", dialog), "How to play", 64, TextColor, FontStyle.Bold);

            // Four pages, one per tap: an animation with one short caption each.
            RectTransform demo = NewRect("Demo", dialog);
            RectTransform captionRt = NewRect("Caption", dialog);
            Text caption = AddText(captionRt, "", 48, TextColor, FontStyle.Bold);
            Layout(captionRt, h: 130);
            RectTransform pageRt = NewRect("Page", dialog);
            Text page = AddText(pageRt, "", 34, new Color(TextColor.r, TextColor.g, TextColor.b, 0.6f), FontStyle.Normal);
            Layout(pageRt, h: 44);
            helpDemo = demo.gameObject.AddComponent<MinesweeperHowToPlayDemo>();
            helpDemo.Init(sprites, font, caption, page, RedColor, YellowColor);

            Button next = MakeButton(dialog, "Next", "Next", 50, YellowColor, DarkText, HelpNext, out helpButtonLabel);
            Layout(next, h: 120);

            // × in the top-right corner closes How to play from any page (a tap elsewhere goes to the next page).
            helpCloseButton = AddCloseButton(dialog, HideHelp);
            helpOverlay.SetActive(false);
        }

        // A tap anywhere on How to play (or its button) shows the next page; after the last one it closes.
        void HelpNext()
        {
            if (!helpDemo.Next()) { HideHelp(); return; }
            UpdateHelpButton();
        }

        void UpdateHelpButton() =>
            helpButtonLabel.text = helpDemo.Page == MinesweeperHowToPlayDemo.PageCount - 1 ? "Got it" : "Next";

        // "Zoom in and out" (GDD 3.5): an animation and one short caption; only "Got it" closes it.
        void BuildZoomHint(RectTransform app)
        {
            RectTransform dialog = MakeOverlay(app, "ZoomHint", out zoomHintOverlay, closeOnTap: false);
            AddText(NewRect("Title", dialog), "Zoom in and out", 64, TextColor, FontStyle.Bold);
            bool touch = TouchDevice;
            RectTransform demo = NewRect("Demo", dialog);
            demo.gameObject.AddComponent<MinesweeperZoomHintDemo>().Init(sprites, font, touch);
            RectTransform captionRt = NewRect("Caption", dialog);
            AddText(captionRt, touch
                ? "Pinch with two fingers to zoom.\nDrag with two fingers to move."
                : "Mouse wheel to zoom.\nHold the wheel and drag to move.", 44, TextColor, FontStyle.Normal);
            Layout(captionRt, h: 130);
            Layout(MakeButton(dialog, "GotIt", "Got it", 50, YellowColor, DarkText, HideZoomHint, out _), h: 120);
            AddCloseButton(dialog, HideZoomHint);
            zoomHintOverlay.SetActive(false);
        }

        // Pause (class rule: every game has a pause and "Exit to menu").
        void BuildPause(RectTransform app)
        {
            RectTransform dialog = MakeOverlay(app, "Pause", out pauseOverlay, closeOnTap: false);
            AddText(NewRect("Title", dialog), "Paused", 64, TextColor, FontStyle.Bold);
            Layout(MakeButton(dialog, "Resume", "Resume", 50, YellowColor, DarkText, () => pauseOverlay.SetActive(false), out _), h: 130);
            Layout(MakeButton(dialog, "Settings", "Settings", 50, ButtonColor, TextColor, ShowSettings, out _), h: 130);
            Layout(MakeButton(dialog, "Menu", "Menu", 50, ButtonColor, TextColor, RequestMenu, out _), h: 130);   // level screen
            Layout(MakeButton(dialog, "Lobby", "Lobby", 50, ButtonColor, TextColor, RequestLobby, out _), h: 130);   // back to the GC26 menu (rule 9)
            AddCloseButton(dialog, () => pauseOverlay.SetActive(false));                                         // × = Resume
            pauseOverlay.SetActive(false);
        }

        // "Are you sure?" dialog. Only its buttons close it, so a stray tap can't decide for the player.
        // "Keep playing" is the big yellow button: the safe choice is the easy one.
        void BuildConfirm(RectTransform app)
        {
            RectTransform dialog = MakeOverlay(app, "Confirm", out confirmOverlay, closeOnTap: false);
            confirmTitle = AddText(NewRect("Question", dialog), "", 52, TextColor, FontStyle.Bold);
            Layout(MakeButton(dialog, "KeepPlaying", "Keep playing", 50, YellowColor, DarkText, ConfirmNo, out confirmNoLabel), h: 130);
            Layout(MakeButton(dialog, "Yes", "", 50, RedColor, Color.white, ConfirmYes, out confirmYesLabel), h: 130);
            AddCloseButton(dialog, ConfirmNo);                                                                   // × = Keep playing (safe)
            confirmOverlay.SetActive(false);
        }

        // ---- small UI helpers

        RectTransform MakeOverlay(RectTransform parent, string name, out GameObject overlay, bool closeOnTap)
        {
            RectTransform o = NewRect(name, parent);
            Stretch(o);
            Image dim = AddImage(o, new Color(0, 0, 0, 0.6f), null);
            overlay = o.gameObject;
            if (closeOnTap)
            {
                var close = o.gameObject.AddComponent<Button>();
                close.transition = Selectable.Transition.None;
                close.navigation = new Navigation { mode = Navigation.Mode.None };
                close.targetGraphic = dim;
                close.onClick.AddListener(HelpNext);
            }

            RectTransform d = NewRect("Dialog", o);
            d.anchorMin = d.anchorMax = d.pivot = new Vector2(0.5f, 0.5f);
            d.sizeDelta = new Vector2(920, 0);
            Image bg = AddImage(d, PanelColor, sprites.Rounded);
            bg.raycastTarget = !closeOnTap;      // for "tap anywhere closes", taps on the dialog go to the overlay
            var dv = d.gameObject.AddComponent<VerticalLayoutGroup>();
            dv.padding = new RectOffset(50, 50, 50, 50);
            dv.spacing = 30;
            dv.childControlWidth = dv.childControlHeight = true;
            dv.childForceExpandWidth = true;
            dv.childForceExpandHeight = false;
            d.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return d;
        }

        // The × close button every pop-up has, always in its top-right corner. Makes room for it by
        // raising the pop-up's top padding, so a long title or question never runs under it.
        Button AddCloseButton(RectTransform popup, UnityAction onClose, float size = 100f, float inset = 24f)
        {
            var layout = popup.GetComponent<VerticalLayoutGroup>();
            if (layout != null) layout.padding.top = Mathf.Max(layout.padding.top, Mathf.RoundToInt(size + inset));
            Button close = MakeButton(popup, "Close", "×", Mathf.RoundToInt(size * 0.72f), ButtonColor, TextColor, onClose, out _);
            var rt = (RectTransform)close.transform;
            rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 1);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = new Vector2(-inset, -inset);
            return close;
        }

        // A red-digits display; tapping it shows what it counts (onClick).
        Text MakeDigits(RectTransform parent, string name, UnityAction onClick)
        {
            RectTransform rt = NewRect(name, parent);
            Image bg = AddImage(rt, Color.black, sprites.Rounded);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            ColorBlock colors = b.colors;
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.highlightedColor = Color.white;
            b.colors = colors;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(onClick);
            Layout(rt, fw: 1);
            RectTransform t = NewRect("Text", rt);
            Stretch(t);
            Text text = AddText(t, "000", 72, RedColor, FontStyle.Bold);
            return text;
        }

        Button MakeButton(Transform parent, string name, string label, int fontSize, Color bg, Color fg, UnityAction onClick, out Text text)
        {
            RectTransform rt = NewRect(name, parent);
            Image img = AddImage(rt, bg, sprites.Rounded);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ColorBlock colors = b.colors;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.highlightedColor = new Color(0.95f, 0.95f, 0.95f, 1f);
            b.colors = colors;
            b.navigation = new Navigation { mode = Navigation.Mode.None };   // no moving between buttons with keys
            b.onClick.AddListener(onClick);

            RectTransform t = NewRect("Label", rt);
            Stretch(t);
            text = AddText(t, label, fontSize, fg, FontStyle.Bold);
            return b;
        }

        Button MakeIconButton(Transform parent, string name, Sprite icon, UnityAction onClick, out Image iconImage)
        {
            Button b = MakeButton(parent, name, "", 10, ButtonColor, TextColor, onClick, out _);
            RectTransform i = NewRect("Icon", b.transform);
            Stretch(i, 0.15f);
            iconImage = AddImage(i, Color.white, icon);
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            return b;
        }

        Outline AddModeOutline(Button b)
        {
            var o = b.gameObject.AddComponent<Outline>();
            o.effectColor = YellowColor;
            o.effectDistance = new Vector2(5, -5);
            return o;
        }

        Text AddText(RectTransform rt, string s, int size, Color color, FontStyle style)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = s;
            t.fontSize = size;
            t.color = color;
            t.fontStyle = style;
            t.alignment = TextAnchor.MiddleCenter;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static Image AddImage(RectTransform rt, Color color, Sprite sprite)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.sprite = sprite;
            if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            return img;
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = new Vector2(inset, inset);
            rt.anchorMax = new Vector2(1f - inset, 1f - inset);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void Layout(Component c, float w = -1, float h = -1, float fw = -1, float fh = -1)
        {
            var le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = w;
            le.preferredHeight = h;
            le.flexibleWidth = fw;
            le.flexibleHeight = fh;
        }

        static Color Hex(int rgb) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        // =====================================================================
        // Self-test for the standalone build: Manosweeper.exe -minesweeperSelfTest <folder>
        // Plays a short scripted round, saves screenshots and results, then quits.
        // =====================================================================

        static string SelfTestFolder()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-minesweeperSelfTest") return args[i + 1];
            return null;
        }

        IEnumerator SelfTest(string folder)
        {
            Directory.CreateDirectory(folder);
            var log = new List<string>();
            int hintSeenBefore = PlayerPrefs.GetInt(ZoomHintKey, 0);   // put back at the end
            PlayerPrefs.DeleteKey(ZoomHintKey);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Screenshot(folder, "1_levels");
            log.Add($"level screen has no Exit button: {menuScreen.transform.Find("Exit") == null}");
            log.Add($"menu opens on Play / Settings / Main menu: home {homePage.activeSelf}, levels hidden {!levelsPage.activeSelf}");
            int demoBefore = menuDemo.Changes;
            yield return new WaitForSecondsRealtime(2.5f);
            log.Add($"gameplay animation under the buttons plays: {menuDemo.Changes > demoBefore} ({menuDemo.Changes - demoBefore} cells opened / flagged in 2.5 s)");
            yield return Screenshot(folder, "1_menu_animation");
            ShowLevels();
            yield return null;
            log.Add($"Play shows the levels: {levelsPage.activeSelf && !homePage.activeSelf} ({levelLabels.Count} levels)");
            yield return Screenshot(folder, "1a_levels");
            OnBack();
            log.Add($"Back on the levels returns to Play / Settings: {homePage.activeSelf && !levelsPage.activeSelf && !confirmOverlay.activeSelf}");
            log.Add($"Lobby button on the start screen shown {lobbyButton.activeSelf} (expected True: always, also on its own), label '{lobbyButton.GetComponentInChildren<Text>().text}'");
            for (int i = 0; i < MinesweeperDifficulty.All.Length; i++)
            {
                bool hasBest = PlayerPrefs.GetInt(BestKey(MinesweeperDifficulty.All[i]), -1) >= 0;
                log.Add($"{MinesweeperDifficulty.All[i].Name} label shows Best only when there is one: {levelLabels[i].text.Contains("Best") == hasBest} ('{levelLabels[i].text.Replace("\n", " / ")}')");
            }

            StartGame(MinesweeperDifficulty.Beginner);
            yield return null; yield return null; yield return null;
            log.Add($"tutorial step 1 shown: {tutorialBox.activeSelf && tutorialStep == 1} ({tutorialText.text})");
            log.Add($"tutorial bubble is compact: {tutorialRect.rect.width:F0} of {((RectTransform)gameScreen.transform).rect.width:F0} units wide; Reveal / Flag shown {revealButton.activeSelf && flagButton.activeSelf}");
            log.Add($"Beginner {board.Width}×{board.Height} (expected 9×9), cell size {grid.cellSize.x:F0} units, magnifier for a finger: {LoupeFor(true)} (expected False)");
            yield return Screenshot(folder, "2_tutorial_step1");

            OnTap(4, 4);
            yield return null; yield return null; yield return null;
            log.Add($"tutorial step 2 shown: {tutorialBox.activeSelf && tutorialStep == 2} ({tutorialText.text})");
            float clockBefore = elapsed;
            yield return new WaitForSecondsRealtime(0.6f);
            log.Add($"timer stands still while the tutorial explains: {Mathf.Approximately(elapsed, clockBefore)} ({clockBefore:F2} -> {elapsed:F2})");
            log.Add($"tutorial bubble covers the highlighted cell: {TutorialBubbleCoversTarget()} (expected False), bubble y {tutorialRect.anchoredPosition.y:F0}");
            yield return Screenshot(folder, "3_tutorial_step2");

            // Worst case: highlight the cell in the very middle, right where the bubble would be.
            MinesweeperCellView realTarget = tutorialTarget;
            tutorialTarget = cells[board.Width / 2, board.Height / 2];
            yield return null; yield return null;
            log.Add($"middle cell highlighted: bubble covers it {TutorialBubbleCoversTarget()} (expected False), bubble moved to y {tutorialRect.anchoredPosition.y:F0}");
            yield return Screenshot(folder, "3b_tutorial_moved");
            tutorialTarget = realTarget;

            // Step 3: mark the obvious red flag. Step 4: good luck.
            // Step 2: a tap on a hidden cell doesn't open it (only one opening tap in the tutorial), it moves on.
            log.Add($"tutorial bubble has no ×: {tutorialRect.Find("Close") == null}");
            int openedBefore = board.RevealedCount;
            Vector2Int? closed = null;
            for (int y = 0; y < board.Height && closed == null; y++)
                for (int x = 0; x < board.Width && closed == null; x++)
                    if (!board.GetCell(x, y).IsRevealed && !board.GetCell(x, y).IsFlagged) closed = new Vector2Int(x, y);
            if (closed.HasValue) OnTap(closed.Value.x, closed.Value.y); else OnTutorialButton();
            yield return null; yield return null;
            MinesweeperCellView markTarget = tutorialTarget;
            log.Add($"tap on a hidden cell during the tutorial: nothing opened {board.RevealedCount == openedBefore}, tutorial moved on to step 3 {tutorialStep == 3}");
            log.Add($"tutorial step 3 shown: {tutorialStep == 3} ('{tutorialText.text}', button '{tutorialOkLabel.text}')");
            // Yellow flags are allowed as often as the player likes: a flag somewhere else keeps step 3.
            Vector2Int? other = null;
            for (int y = 0; y < board.Height && other == null; y++)
                for (int x = 0; x < board.Width && other == null; x++)
                {
                    MinesweeperCell oc = board.GetCell(x, y);
                    if (!oc.IsRevealed && !oc.IsFlagged && (markTarget == null || markTarget.X != x || markTarget.Y != y)) other = new Vector2Int(x, y);
                }
            if (other.HasValue && markTarget != null)
            {
                OnSecondaryClick(other.Value.x, other.Value.y);
                OnSecondaryClick(other.Value.x, other.Value.y);
                log.Add($"yellow flags on another cell during step 3: allowed, still step 3 {tutorialStep == 3}");
            }
            if (markTarget != null)
            {
                log.Add($"step 3 highlights a real red flag: {board.GetCell(markTarget.X, markTarget.Y).IsMine}, bubble covers it {TutorialBubbleCoversTarget()} (expected False)");
                yield return Screenshot(folder, "3c_tutorial_mark");
                OnSecondaryClick(markTarget.X, markTarget.Y);    // right-click = yellow flag
                yield return null; yield return null;
                log.Add($"right after the flag: bubble hidden {!tutorialBox.activeSelf}, flag still framed {highlightFrame.gameObject.activeSelf}, timer paused {TutorialExplaining}");
                yield return Screenshot(folder, "3c2_tutorial_flag_shown");
                yield return new WaitForSecondsRealtime(TutorialFlagPause + 0.2f);
                log.Add($"after the pause, 'Good luck' doesn't cover the new yellow flag: {!TutorialBubbleCovers(markTarget)} (bubble shown {tutorialBox.activeSelf})");
            }
            log.Add($"tutorial step 4 shown: {tutorialStep == 4 && tutorialBox.activeSelf} ('{tutorialText.text}', button '{tutorialOkLabel.text}')");
            yield return Screenshot(folder, "3d_tutorial_good_luck");
            tutorialRect.GetComponent<Button>().onClick.Invoke();   // a tap on the bubble itself
            log.Add($"tutorial closed after a tap on the bubble: {!tutorialBox.activeSelf && tutorialStep == 0}");
            float clockAfter = elapsed;
            yield return new WaitForSecondsRealtime(0.4f);
            log.Add($"timer runs again after the tutorial: {elapsed > clockAfter}");
            bool keysOff = true;
            foreach (var sel in canvas.GetComponentsInChildren<Selectable>(true))
                if (!(sel is InputField) && sel.navigation.mode != Navigation.Mode.None) keysOff = false;
            log.Add($"no button can be reached with arrow keys: {keysOff}");

            // A real right-click through the Input System (mouse moved onto a hidden cell, right button down
            // and up), not a direct call: proves the whole PC path, event system and raycast included.
            Vector2Int? hidden = null;
            for (int y = 0; y < board.Height && hidden == null; y++)
                for (int x = 0; x < board.Width && hidden == null; x++)
                {
                    MinesweeperCell c = board.GetCell(x, y);
                    if (!c.IsRevealed && !c.IsFlagged) hidden = new Vector2Int(x, y);
                }
            if (hidden.HasValue)
            {
                var hx = hidden.Value;
                yield return SimulatedRightClick(cells[hx.x, hx.y]);
                bool flaggedByClick = board.GetCell(hx.x, hx.y).IsFlagged;
                yield return SimulatedRightClick(cells[hx.x, hx.y]);
                log.Add($"real right-click (Input System mouse) on cell {hx.x},{hx.y}: yellow flag on {flaggedByClick}, second right-click takes it off {!board.GetCell(hx.x, hx.y).IsFlagged}");
            }

            // A right-click on something covering the board (here the counter hint) never flags the cell behind it.
            ShowHint("Red flags left to find:\nall red flags minus your yellow flags");
            yield return null;
            Vector2 hintSpot = RectTransformUtility.WorldToScreenPoint(UiCamera, hintRect.TransformPoint(hintRect.rect.center));
            MinesweeperCellView behind = CellAt(hintSpot);
            if (behind != null && !board.GetCell(behind.X, behind.Y).IsRevealed)
            {
                bool before = board.GetCell(behind.X, behind.Y).IsFlagged;
                yield return SimulatedRightClickAt(hintSpot);
                log.Add($"right-click on the hint over cell {behind.X},{behind.Y}: cell unchanged {board.GetCell(behind.X, behind.Y).IsFlagged == before}, hint closed {!hintRect.gameObject.activeSelf}");
            }
            HideHint();

            // How to play: one page per tap; a screenshot of each page mid-animation.
            ShowHelp();
            string[] pageShots = { "4a_help_tap", "4b_help_number", "4c_help_red_flag", "4d_help_yellow_flag" };
            float[] waits = { 1.6f, 1.6f, 1.2f, 1.6f };
            for (int p = 0; p < pageShots.Length; p++)
            {
                yield return new WaitForSecondsRealtime(waits[p]);
                log.Add($"help page {helpDemo.Page + 1}: '{helpDemo.GetComponentInParent<VerticalLayoutGroup>().transform.Find("Caption").GetComponent<Text>().text}', button '{helpButtonLabel.text}'");
                yield return Screenshot(folder, pageShots[p]);
                HelpNext();                                       // = a tap
            }
            log.Add($"help closed after the last page: {!helpOverlay.activeSelf}");

            // × closes it from any page.
            ShowHelp();
            HelpNext();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Screenshot(folder, "4e_help_close_button");
            int pageBefore = helpDemo.Page;
            helpCloseButton.onClick.Invoke();
            log.Add($"× on page {pageBefore + 1} closes How to play: {!helpOverlay.activeSelf}");

            Vector2Int? mine = null, safe = null;
            for (int x = 0; x < board.Width; x++)
                for (int y = 0; y < board.Height; y++)
                {
                    MinesweeperCell c = board.GetCell(x, y);
                    if (c.IsMine && !c.IsFlagged && mine == null) mine = new Vector2Int(x, y);
                    if (!c.IsMine && !c.IsRevealed && !c.IsFlagged && safe == null) safe = new Vector2Int(x, y);
                }
            if (safe.HasValue)
            {
                OnLongPress(safe.Value.x, safe.Value.y);
                log.Add($"long press placed a yellow flag: {board.GetCell(safe.Value.x, safe.Value.y).IsFlagged}, counter {counterText.text}");

                // Tapping the yellow flag: it stays, and the first time a hint says why.
                OnTap(safe.Value.x, safe.Value.y);
                yield return null;
                log.Add($"tap on a yellow flag: still flagged {board.GetCell(safe.Value.x, safe.Value.y).IsFlagged}, hint shown {hintRect.gameObject.activeSelf} ('{hintText.text.Replace("\n", " / ")}')");
                yield return Screenshot(folder, "4f_flag_tap_hint");
                HideHint();
                OnTap(safe.Value.x, safe.Value.y);
                log.Add($"second tap on a yellow flag: hint shown again {hintRect.gameObject.activeSelf} (expected False)");
            }

            // Tapping the counters explains them; the next tap anywhere closes the hint.
            // (A real tap = OnAnyPress when the finger goes down, then the button's onClick when it lifts.)
            Button counterButton = counterText.GetComponentInParent<Button>(), timerButton = timerText.GetComponentInParent<Button>();
            OnAnyPress(); counterButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(4f);         // no time limit any more
            log.Add($"tap on the red flag counter: hint '{hintText.text.Replace("\n", " / ")}', still shown after 4 s {hintRect.gameObject.activeSelf}");
            yield return Screenshot(folder, "4g_counter_hint");
            OnAnyPress(); counterButton.onClick.Invoke();
            log.Add($"tap on the counter again closes it: {!hintRect.gameObject.activeSelf}");
            OnAnyPress(); counterButton.onClick.Invoke();
            log.Add($"and the next tap on it shows it again: {hintRect.gameObject.activeSelf}");
            OnAnyPress(); timerButton.onClick.Invoke();
            log.Add($"tap on the timer while the counter hint is up: now '{hintText.text}', shown {hintRect.gameObject.activeSelf}");
            OnAnyPress();                                        // a tap somewhere else (board, bar, hint itself)
            log.Add($"tap anywhere else closes it: {!hintRect.gameObject.activeSelf}");
            log.Add($"the hint catches taps (a tap on it doesn't reach the board): {hintRect.GetComponent<Image>().raycastTarget}");

            // × on every pop-up, top-right corner.
            ShowPause();
            Button pauseClose = pauseOverlay.transform.Find("Dialog/Close").GetComponent<Button>();
            yield return Screenshot(folder, "6a_pause_close");
            pauseClose.onClick.Invoke();
            log.Add($"pause × closes it (= Resume): {!pauseOverlay.activeSelf}");
            RequestNewRound();
            yield return null;
            yield return Screenshot(folder, "5b_confirm_close");
            confirmOverlay.transform.Find("Dialog/Close").GetComponent<Button>().onClick.Invoke();
            log.Add($"'Are you sure?' × = Keep playing: closed {!confirmOverlay.activeSelf}, same game {state == MinesweeperState.Playing}");
            ShowZoomHint();
            zoomHintOverlay.transform.Find("Dialog/Close").GetComponent<Button>().onClick.Invoke();
            log.Add($"zoom hint × closes it: {!zoomHintOverlay.activeSelf}");
            PlayerPrefs.DeleteKey(ZoomHintKey);                  // so the first Expert board below still shows it

            // Settings from pause: switches flip and are saved; closing goes back to pause.
            ShowPause();
            ShowSettings();
            yield return null;
            bool soundBefore = SoundOn;
            log.Add($"pause -> Settings: settings shown {settingsOverlay.activeSelf}, pause hidden {!pauseOverlay.activeSelf}, '{soundLabel.text}', '{vibrationLabel.text}'");
            yield return Screenshot(folder, "6b_settings");
            ToggleSound();
            log.Add($"Sound switch flips and is saved: {SoundOn != soundBefore} ('{soundLabel.text}')");
            ToggleSound();
            settingsOverlay.transform.Find("Dialog/Close").GetComponent<Button>().onClick.Invoke();
            log.Add($"settings × goes back to pause: {!settingsOverlay.activeSelf && pauseOverlay.activeSelf}, sound back to {SoundOn == soundBefore}");
            pauseOverlay.SetActive(false);
            log.Add($"every pop-up's × sits in the same corner: {SameCorner(helpCloseButton, pauseClose, confirmOverlay.transform.Find("Dialog/Close").GetComponent<Button>(), zoomHintOverlay.transform.Find("Dialog/Close").GetComponent<Button>())}");

            // Restart during a game must ask first; "Keep playing" keeps everything.
            RequestNewRound();
            yield return null;
            log.Add($"restart during a game asks first: {confirmOverlay.activeSelf} ('{confirmTitle.text}')");
            yield return Screenshot(folder, "5a_confirm");
            ConfirmNo();
            log.Add($"after 'Keep playing': state {state}, yellow flag kept {(safe.HasValue && board.GetCell(safe.Value.x, safe.Value.y).IsFlagged)}");
            ShowPause();
            RequestMenu();
            log.Add($"pause -> Menu asks first: {confirmOverlay.activeSelf} ('{confirmTitle.text}', button '{confirmYesLabel.text}'), pause closed: {!pauseOverlay.activeSelf}");
            ConfirmNo();
            ShowPause();
            log.Add($"pause has a Lobby button: {pauseOverlay.transform.Find("Dialog/Lobby") != null}, no Exit button: {pauseOverlay.transform.Find("Dialog/Exit") == null}");
            RequestLobby();
            log.Add($"pause -> Lobby asks first: {confirmOverlay.activeSelf} ('{confirmTitle.text}', button '{confirmYesLabel.text}')");
            ConfirmNo();
            log.Add($"still in the same game after both 'Keep playing': {InGame && state == MinesweeperState.Playing}");
            OnTap(mine.Value.x, mine.Value.y);
            yield return null; yield return null;
            log.Add($"after tapping a red flag: state {state}, panel '{endTitle.text}', line '{endLine.text}'");
            yield return Screenshot(folder, "5_loss");
            log.Add($"end panel buttons: '{endPanel.transform.Find("Buttons/NewGame/Label").GetComponent<Text>().text}' and '{endPanel.transform.Find("Buttons/Levels/Label").GetComponent<Text>().text}' and '{endPanel.transform.Find("Buttons/Lobby/Label").GetComponent<Text>().text}', no ×: {endPanel.transform.Find("Close") == null}");
            log.Add($"loss window: Reveal / Flag hidden {!revealButton.activeSelf && !flagButton.activeSelf}, dark red {endPanelImage.color == LossPanelColor} with a red edge {endOutline.enabled}");
            bool ranAtOnce = false;
            ConfirmIfGameInProgress("test", "Yes", () => ranAtOnce = true);
            log.Add($"after the round is over, leaving doesn't ask: {ranAtOnce && !confirmOverlay.activeSelf}");
            RequestLobby();
            log.Add($"but Lobby after the round still asks: {confirmOverlay.activeSelf} ('{confirmTitle.text}', '{confirmNoLabel.text}' / '{confirmYesLabel.text}')");
            ConfirmNo();
            RequestMenu();
            yield return null;
            log.Add($"after the round, pause Menu goes straight to the level screen: {menuScreen.activeSelf && !InGame}");
            OnBack();                                            // Back / Esc on the level screen
            log.Add($"Back on the start screen works as Lobby (asks first): {confirmOverlay.activeSelf} ('{confirmTitle.text}', '{confirmNoLabel.text}' / '{confirmYesLabel.text}')");
            yield return Screenshot(folder, "1b_exit_question");
            ConfirmNo();
            log.Add($"'Stay' keeps Manosweeper open on the level screen: {menuScreen.activeSelf && !confirmOverlay.activeSelf}");

            // A yellow flag before the first tap is progress too: a restart asks first.
            StartGame(MinesweeperDifficulty.Beginner);
            yield return null;
            OnLongPress(0, 0);
            RequestNewRound();
            log.Add($"flag before the first tap, then restart: asks first {confirmOverlay.activeSelf} (state {state}, {board.FlagCount} flag)");
            ConfirmNo();
            log.Add($"'Keep playing' keeps that flag: {board.GetCell(0, 0).IsFlagged}");
            ShowMenu();
            StartGame(MinesweeperDifficulty.Beginner);
            yield return null;

            ShowPause();
            yield return null;
            yield return Screenshot(folder, "6_pause");
            pauseOverlay.SetActive(false);

            StartGame(MinesweeperDifficulty.Expert);
            yield return null; yield return null;
            log.Add($"second game, tutorial shown again: {tutorialBox.activeSelf} (expected False)");
            log.Add($"first Expert board: zoom hint shown {zoomHintOverlay.activeSelf} (expected True), counts as an open pop-up {OverlayOpen}");
            yield return new WaitForSecondsRealtime(1.3f);
            yield return Screenshot(folder, "7a_zoom_hint");
            OnBack();                                            // Back / Esc closes it
            log.Add($"Back closes the zoom hint: {!zoomHintOverlay.activeSelf}, still in the game {InGame}");
            NewRound();
            log.Add($"next Expert board: zoom hint shown again {zoomHintOverlay.activeSelf} (expected False)");
            float tallSize = Mathf.Floor(Mathf.Min((boardArea.rect.width - BoardMargin) / 16f, (boardArea.rect.height - BoardMargin) / 30f));
            log.Add($"Expert on {Screen.width}×{Screen.height}: arranged {board.Width}×{board.Height} = {board.Width * board.Height} cells (expected 480), cell size {grid.cellSize.x:F0} units, as 16×30 it would be {tallSize:F0}");
            OnTap(8, 15);
            yield return null; yield return null;
            yield return Screenshot(folder, "7_expert");

            // Aiming: the screen centre of a cell must map back to that same cell.
            log.Add($"Expert small cells: {SmallCells}; magnifier with a finger {LoupeFor(true)} (expected True), with a mouse {LoupeFor(false)} (expected False)");
            int W = board.Width, H = board.Height;
            Vector2Int[] probes = { new Vector2Int(0, 0), new Vector2Int(W - 1, H - 1), new Vector2Int(W / 2, H / 2), new Vector2Int(3, H - 8), new Vector2Int(W - 4, 4) };
            int hits = 0;
            foreach (var pr in probes)
            {
                RectTransform rt = cells[pr.x, pr.y].Rect;
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(UiCamera, rt.TransformPoint(rt.rect.center));
                if (CellAt(screen) == cells[pr.x, pr.y]) hits++;
            }
            log.Add($"finger position -> cell is right for {hits}/{probes.Length} cells");

            // The magnifier over a cell in the middle and one at the top edge (it must stay on screen).
            foreach (var pr in new[] { new Vector2Int(8, 15), new Vector2Int(2, 0) })
            {
                RectTransform rt = cells[pr.x, pr.y].Rect;
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(UiCamera, rt.TransformPoint(rt.rect.center));
                ShowLoupe(cells[pr.x, pr.y], screen);
                yield return null;
                var lc = new Vector3[4]; loupe.GetWorldCorners(lc);
                bool onScreen = lc[0].x >= 0 && lc[0].y >= 0 && lc[2].x <= Screen.width && lc[2].y <= Screen.height;
                log.Add($"magnifier for cell {pr.x},{pr.y}: shown {loupe.gameObject.activeSelf}, fully on screen {onScreen}, middle shows '{loupeLabels[1, 1].text}' = cell '{cells[pr.x, pr.y].NumberText}'");
                yield return Screenshot(folder, $"8_magnifier_{pr.x}_{pr.y}");
            }
            HideLoupe();

            // Zoom: in around a cell, it stays under the same spot; the view can't leave the board.
            {
                RectTransform rt = cells[W / 2, H / 2].Rect;
                Vector2 spot = RectTransformUtility.WorldToScreenPoint(UiCamera, rt.TransformPoint(rt.rect.center));
                ZoomAround(spot, 100f);                          // asks for far too much: clamped
                yield return null;
                Vector2 after = RectTransformUtility.WorldToScreenPoint(UiCamera, rt.TransformPoint(rt.rect.center));
                log.Add($"zoom in: {zoom:F2}× (max {MaxZoomNow:F2}), cells look {grid.cellSize.x * zoom:F0} units, same cell under the spot {CellAt(spot) == cells[W / 2, H / 2]} (moved {(after - spot).magnitude:F1} px), magnifier with a finger now {LoupeFor(true)} (expected False)");
                yield return Screenshot(folder, "10a_zoomed_in");
                PanBy(new Vector2(100000f, -100000f));           // try to drag far past the corner
                yield return null;
                var bc = new Vector3[4]; boardRect.GetWorldCorners(bc);
                var ac = new Vector3[4]; boardArea.GetWorldCorners(ac);
                bool covers = bc[0].x <= ac[0].x + 8f && bc[2].y >= ac[2].y - 8f;   // board's left and top edges still reach the area's
                log.Add($"dragged far past the top-left corner: board edge stops at the screen edge {covers}");
                yield return Screenshot(folder, "10b_zoomed_corner");
                RectTransform c0 = cells[0, 0].Rect;
                Vector2 s0 = RectTransformUtility.WorldToScreenPoint(UiCamera, c0.TransformPoint(c0.rect.center));
                log.Add($"zoomed in, cell 0,0 is hit by a tap on it: {CellAt(s0) == cells[0, 0]}");
                ZoomAround(spot, 0.01f);
                yield return null;
                log.Add($"zoom out: back to {zoom:F2}× with offset {pan} (expected 1.00×, (0.00, 0.00))");
            }

            // A wide (landscape) window: a new Expert board lies on its side and gets much bigger cells.
            int oldW = Screen.width, oldH = Screen.height;
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(0.5f);
            StartGame(MinesweeperDifficulty.Expert);
            yield return null; yield return null; yield return null;
            log.Add($"Expert on {Screen.width}×{Screen.height}: arranged {board.Width}×{board.Height} = {board.Width * board.Height} cells, {board.MineCount} red flags (expected 30×16, 99), cell size {grid.cellSize.x:F0} units");
            yield return Screenshot(folder, "9a_expert_wide");

            // Once the game has started the shape stays, even if the window changes.
            OnTap(board.Width / 2, board.Height / 2);
            Screen.SetResolution(oldW, oldH, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return null;
            bool fits = boardRect.rect.width <= boardArea.rect.width + 0.5f && boardRect.rect.height <= boardArea.rect.height + 0.5f;
            log.Add($"window made tall again mid-game: still {board.Width}×{board.Height} (expected 30×16), state {state}, board fits {fits}, cell size {grid.cellSize.x:F0}");
            yield return Screenshot(folder, "9b_expert_wide_then_tall");

            if (hintSeenBefore == 1) PlayerPrefs.SetInt(ZoomHintKey, 1); else PlayerPrefs.DeleteKey(ZoomHintKey);
            PlayerPrefs.Save();

            File.WriteAllLines(Path.Combine(folder, "selftest.txt"), log);
            QuitApp();
        }

        // Sends a right mouse click on "cell" through the Input System, as a real mouse would.
        IEnumerator SimulatedRightClick(MinesweeperCellView cell)
        {
            RectTransform rt = cell.Rect;
            yield return SimulatedRightClickAt(RectTransformUtility.WorldToScreenPoint(UiCamera, rt.TransformPoint(rt.rect.center)));
        }

        static IEnumerator SimulatedRightClickAt(Vector2 pos)
        {
            Mouse mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            InputSystem.QueueStateEvent(mouse, new UnityEngine.InputSystem.LowLevel.MouseState { position = pos });
            yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new UnityEngine.InputSystem.LowLevel.MouseState { position = pos }
                .WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Right, true));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new UnityEngine.InputSystem.LowLevel.MouseState { position = pos }
                .WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Right, false));
            yield return null; yield return null;
        }

        // All × buttons have the same anchor, size and inset (top-right corner of their pop-up).
        static bool SameCorner(params Button[] buttons)
        {
            var first = (RectTransform)buttons[0].transform;
            foreach (var b in buttons)
            {
                var rt = (RectTransform)b.transform;
                if (rt.anchorMin != new Vector2(1, 1) || rt.anchoredPosition != first.anchoredPosition || rt.sizeDelta != first.sizeDelta) return false;
            }
            return true;
        }

        static IEnumerator Screenshot(string folder, string name)
        {
            yield return new WaitForEndOfFrame();
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
        }
    }
}
