using System;
using System.Collections;
using System.Collections.Generic;
using GC26.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace GC26._2048
{
    /// <summary>
    /// «Mousey's Cheese / Мышкин сыр» — the single IMicrogame in gc26_2048_Main. Builds its whole UI from code under
    /// this object, so everything it creates lives in the game scene and goes away when the shell unloads it.
    /// All text comes from <see cref="CheeseLocale"/> (English by default, Russian in Settings).
    /// Screens: title → level map (<see cref="CheeseLevels"/>) → game of the chosen level → back to the map, which shows how the level went.
    /// </summary>
    public class Game2048 : MonoBehaviour, IMicrogame
    {
        public const string Id = "gc26_2048";

        const string Pause = "pause", Settings = "settings", Rules = "rules", Confirm = "confirm", Replay = "replay",
            Cheats = "cheats";

        /// <summary>The debug button and its cheats exist only in the Editor and in development builds.</summary>
        static bool DebugTools => Debug.isDebugBuild;

        Action<int> _exit;
        bool _started;

        CheeseArt art;
        CheeseStorage storage;
        CheeseSession session;
        CheeseAudio sound;
        CheeseLocale loc;
        BoardView boardView;
        MousePeek mousePeek;

        RectTransform frame, titleScreen, mapScreen, gameScreen, overlay;
        readonly Dictionary<string, RectTransform> sheets = new Dictionary<string, RectTransform>();
        readonly List<(TextMeshProUGUI label, Func<string> text)> bound = new List<(TextMeshProUGUI, Func<string>)>();

        TextMeshProUGUI scoreText, bestText, movesText, cheeseText, levelTitle;
        Image movesCard;
        RectTransform scoreCard, cheeseCard;

        Button continueButton, playButton, soundButton;
        TextMeshProUGUI menuBestText, menuFindText;
        Image menuFindIcon;


        string settingsReturn, rulesReturn, confirmReturn;
        /// <summary>What "yes" in the Start over? window does: restart this level or start another one.</summary>
        Action confirmAction;
        bool playing;
        Coroutine resultsLater;
        Direction? queued;
        int recordAtStart;
        /// <summary>Best result of the level being played, as it was when the game started (0 = never complete).</summary>
        int levelBestAtStart;
        /// <summary>Completed level the Play again? window asks about.</summary>
        int replayLevel;
        TextMeshProUGUI replayTitle, replayText;
        int lastScore;

        // ---------------- lifecycle and shell contract ----------------

        void Awake()
        {
            art = new CheeseArt(Id);
            storage = new CheeseStorage(Id);
            loc = new CheeseLocale(storage.Language);
            session = new CheeseSession(Environment.TickCount);
            sound = gameObject.AddComponent<CheeseAudio>();
            sound.Enabled = storage.Sound;
            EnsureEventSystem();
            Build();
            ShowTitle();
        }

        void OnDestroy() => art?.Dispose();

        public void Begin(Action<int> exit)
        {
            _started = true;
            _exit = exit;
        }

        void Start()
        {
            // Scene opened on its own (no shell): run for testing.
            if (!_started && !MicrogameRunner.IsRunning)
            {
                EnsureCamera();
                Begin(score => Debug.Log($"[{Id}] exit, score = {score}"));
            }
        }

        /// <summary>
        /// The Lobby button (RULES.md, rule 9): saves and hands control back to the GC26 menu, once. Run on its own
        /// (no shell) it only logs the score.
        /// </summary>
        public void ExitToMenu(int score)
        {
            CancelResults();
            if (playing) storage.SaveGame(session);
            var exit = _exit;
            _exit = null;
            exit?.Invoke(score);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && playing) storage.SaveGame(session);
        }

        void OnApplicationQuit()
        {
            if (playing) storage.SaveGame(session);
        }

        void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.transform.SetParent(transform, false);
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        void EnsureCamera()
        {
            if (Camera.main != null) return;
            var go = new GameObject("Camera");
            go.transform.SetParent(transform, false);
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = CheeseArt.Page;
            cam.orthographic = true;
            if (FindAnyObjectByType<AudioListener>() == null) go.AddComponent<AudioListener>();
        }

        // ---------------- language ----------------

        /// <summary>Remembers how to fill a label, so it can be refilled when the language changes.</summary>
        TextMeshProUGUI Bind(TextMeshProUGUI label, Func<string> text)
        {
            bound.Add((label, text));
            label.text = text();
            return label;
        }

        TextMeshProUGUI Bind(TextMeshProUGUI label, string key) => Bind(label, () => loc[key]);

        // Button text key → icon, so every button with the same meaning shows the same picture.
        static readonly Dictionary<string, string> ButtonIcons = new Dictionary<string, string>
        {
            ["play"] = "play", ["continue"] = "play", ["resume"] = "play",
            ["new_game"] = "plus",
            ["levels"] = "menu",
            ["play_again"] = "restart",
            ["restart"] = "restart", ["confirm_yes"] = "restart",
            ["rules"] = "rules",
            ["settings"] = "settings",
            ["lobby"] = "exit",
            ["main_menu"] = "home",
            ["menu"] = "menu",
            ["close"] = "close", ["cancel"] = "close",
            ["got_it"] = "check",
        };

        Sprite IconFor(string key) => ButtonIcons.TryGetValue(key, out var name) ? art.Icon(name) : null;

        Button LocButton(Transform parent, string key, bool primary, Action onClick, float fontSize = 46f)
        {
            var b = CheeseUi.Button(parent, loc[key], primary, art, onClick, fontSize, IconFor(key));
            Bind(b.GetComponentInChildren<TextMeshProUGUI>(), key);
            return b;
        }

        void SwitchLanguage()
        {
            loc.Set(loc.Next);
            storage.Language = loc.Language;
            foreach (var (label, text) in bound)
                if (label != null) label.text = text();
            RefreshTitle();
            RefreshMap();
            RenderHud();
            if (sheets[Replay].gameObject.activeSelf) FillReplay();
            sound.Play(CheeseSound.Chime, 2);
        }

        // ---------------- input ----------------

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame) Back();
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) TryMove(Direction.Left);
            else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) TryMove(Direction.Right);
            else if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) TryMove(Direction.Up);
            else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) TryMove(Direction.Down);
#endif
        }

        /// <summary>Esc / Android back: opens the game menu, closes a window, or leaves from the title screen.</summary>
        void Back()
        {
            if (overlay.gameObject.activeSelf)
            {
                if (sheets[Pause].gameObject.activeSelf) Show(null);
                else if (sheets[Settings].gameObject.activeSelf) Show(settingsReturn);
                else if (sheets[Rules].gameObject.activeSelf) Show(rulesReturn);
                else if (sheets[Confirm].gameObject.activeSelf) Show(confirmReturn);
                else if (sheets[Replay].gameObject.activeSelf) Show(null);
                else if (sheets.TryGetValue(Cheats, out var cheats) && cheats.gameObject.activeSelf) Show(null);
                return;
            }
            if (gameScreen.gameObject.activeSelf && playing) Show(Pause);
            else if (mapScreen.gameObject.activeSelf) ShowTitle();
            else if (titleScreen.gameObject.activeSelf) ExitToMenu(lastScore); // Esc / Back on the start screen = Lobby
        }

        void TryMove(Direction dir)
        {
            if (!playing || session.IsOver || overlay.gameObject.activeSelf || !gameScreen.gameObject.activeSelf) return;
            if (boardView.Busy)
            {
                queued = dir;
                return;
            }
            var result = session.Move(dir);
            if (!result.Changed) return;
            lastScore = session.Score;
            SaveRecords(); // now, not after the animation: the player may leave the game before it ends
            mousePeek.Shoo(); // a move (and its merges) starts: the mouse hides before its time is up
            sound.Play(CheeseSound.Rustle);
            boardView.Play(result, () => AfterMove(result));
        }

        void AfterMove(MoveResult r)
        {
            if (r.Cheeses > 0)
            {
                sound.Play(CheeseSound.Fanfare);
                StartCoroutine(Bump(cheeseCard));
            }
            else if (r.TopLevel == 3) sound.Play(CheeseSound.Moo);
            else if (r.TopLevel > 0) sound.Play(CheeseSound.Chime, r.TopLevel);

            if (r.FirstCheese) StartCoroutine(Toast(loc["cheese_ready"]));
            if (r.HoleOpened)
            {
                sound.Play(CheeseSound.Chime, CheeseRules.CheeseLevel);
                StartCoroutine(Toast(loc["hole_opened"], art.MouseRun));
            }
            if (r.MouseRan) sound.Play(r.Eaten.Count > 0 ? CheeseSound.Beep : CheeseSound.Rustle);
            if (r.Eaten.Count > 0 && r.Cheeses == 0) StartCoroutine(Bump(cheeseCard)); // the count just dropped
            if (r.Points > 0) StartCoroutine(FloatPoints(r.Points));
            if (session.MovesLeft > 0 && session.MovesLeft <= CheeseRules.WarnMovesLeft) sound.Play(CheeseSound.Beep);

            RenderHud();
            storage.SaveGame(session);

            if (session.IsOver)
            {
                EndGame();
                return;
            }
            if (queued.HasValue)
            {
                var q = queued.Value;
                queued = null;
                TryMove(q);
            }
        }

        void SaveRecords()
        {
            if (session.Score > storage.Best) storage.Best = session.Score;
            if (session.BestLevel > storage.BestLevel) storage.BestLevel = session.BestLevel;
        }

        // ---------------- game flow ----------------

        /// <summary>The game is over: a moment later the level map opens and shows how the level went.</summary>
        void EndGame()
        {
            if (session.Won)
            {
                storage.LevelsDone = CheeseLevels.AfterWin(storage.LevelsDone, session.Level);
                if (CheeseLevels.IsBetter(true, session.Score, storage.LevelBest(session.Level)))
                    storage.SetLevelBest(session.Level, session.Score);
            }
            playing = false;
            queued = null;
            CancelResults();
            resultsLater = StartCoroutine(ShowResultsLater());
        }

        /// <summary>The player started another game or left before the map opened: it must not open over that.</summary>
        void CancelResults()
        {
            if (resultsLater != null) StopCoroutine(resultsLater);
            resultsLater = null;
        }

        /// <summary>Leaves the game (saving it) and shows one screen: title or level map.</summary>
        void ShowScreen(RectTransform screen)
        {
            CancelResults();
            if (playing) storage.SaveGame(session);
            playing = false;
            queued = null;
            Show(null);
            titleScreen.gameObject.SetActive(screen == titleScreen);
            mapScreen.gameObject.SetActive(screen == mapScreen);
            gameScreen.gameObject.SetActive(screen == gameScreen);
        }

        void ShowTitle()
        {
            ShowScreen(titleScreen);
            RefreshTitle();
        }

        void ShowMap()
        {
            ShowScreen(mapScreen);
            RefreshMap();
        }

        void RefreshTitle()
        {
            bool hasGame = storage.HasGame;
            continueButton.gameObject.SetActive(hasGame);
            // with a saved game "Continue" is the main button and this one only opens the map
            playButton.SetText(loc[hasGame ? "levels" : "play"]);
            playButton.SetIcon(IconFor(hasGame ? "levels" : "play"));
            playButton.SetPrimary(!hasGame);
            menuBestText.text = storage.Best.ToString();
            int bestLevel = storage.BestLevel;
            menuFindIcon.gameObject.SetActive(bestLevel > 0);
            menuFindIcon.sprite = art.Item(bestLevel);
            menuFindText.text = bestLevel > 0 ? loc.ItemName(bestLevel) : "—";
        }

        void ShowGame()
        {
            titleScreen.gameObject.SetActive(false);
            mapScreen.gameObject.SetActive(false);
            gameScreen.gameObject.SetActive(true);
            Show(null);
            Canvas.ForceUpdateCanvases();
            boardView.ShowBoard(session.Board);
            boardView.ShowMouse(session.Mouse);
            RenderHud();
        }

        /// <summary>A level point on the map was tapped.</summary>
        void PickLevel(int level)
        {
            if (!CheeseLevels.IsUnlocked(level, storage.LevelsDone))
            {
                sound.Play(CheeseSound.Beep);
                StartCoroutine(Toast(string.Format(loc["level_locked"], level - 1), art.Lock, mapScreen));
                return;
            }
            sound.Play(CheeseSound.Chime, 2);
            var saved = storage.LoadGame();
            if (saved != null && saved.Level == level) ContinueGame(); // the unfinished game of this level goes on
            else if (CheeseLevels.IsDone(level, storage.LevelsDone)) OpenReplay(level); // complete: ask before playing again
            else StartLevel(level);
        }

        /// <summary>New game of a level; a saved game of another level would be lost, so that is asked first.</summary>
        void StartLevel(int level)
        {
            var saved = storage.LoadGame();
            if (saved == null || saved.Level == level) NewGame(level);
            else Ask(() => NewGame(level), null);
        }

        /// <summary>"Level complete. Play it again?" with the level's best result, to beat it.</summary>
        void OpenReplay(int level)
        {
            replayLevel = level;
            FillReplay();
            Show(Replay);
        }

        void FillReplay()
        {
            replayTitle.text = string.Format(loc["level_n"], replayLevel);
            replayText.text = loc["replay_text"] + "\n" + string.Format(loc["level_best"], storage.LevelBest(replayLevel));
        }

        /// <summary>Opens the Start over? window; "yes" runs <paramref name="yes"/>, "cancel" goes back to <paramref name="from"/>.</summary>
        void Ask(Action yes, string from)
        {
            confirmAction = yes;
            confirmReturn = from;
            Show(Confirm);
        }

        void RestartLevel() => NewGame(session.Level);

        void NewGame(int level)
        {
            CancelResults();
            storage.DeleteGame();
            session.StartNew(level);
            recordAtStart = storage.Best;
            levelBestAtStart = storage.LevelBest(session.Level);
            lastScore = 0;
            playing = true;
            queued = null;
            storage.SaveGame(session);
            ShowGame();
        }

        void ContinueGame()
        {
            var d = storage.LoadGame();
            if (d == null)
            {
                ShowMap();
                return;
            }
            session.Restore(d.cells, d.score, d.moves, d.cheeseShown, d.bestLevel, d.MoveLimit, d.Level);
            session.Mouse.Restore((MouseState)d.mouse, d.mouseCountdown, d.mouseRow, d.mouseCol);
            recordAtStart = storage.Best;
            levelBestAtStart = storage.LevelBest(session.Level);
            lastScore = session.Score;
            playing = true;
            queued = null;
            ShowGame();
        }


        IEnumerator ShowResultsLater()
        {
            yield return new WaitForSecondsRealtime(0.6f); // the last move is seen before the map opens
            resultsLater = null;
            ShowMap();
            bool won = session.Won;
            StartCoroutine(Toast(LevelOutcome(), won ? art.Item(CheeseRules.CheeseLevel) : art.MouseRun, mapScreen, 5f));
            sound.Play(won ? CheeseSound.Fanfare : CheeseSound.Beep);
        }

        /// <summary>How the level went, shown on the map: complete or not, why, and a new record.</summary>
        string LevelOutcome()
        {
            bool won = session.Won;
            string text = string.Format(loc[won ? "level_won" : "level_lost"], session.Level) + "\n" + (won
                ? loc[storage.LevelsDone >= CheeseLevels.Count ? "all_levels_done" : "won_reason"]
                : loc[session.Ended == EndReason.BoardFull ? "lost_field_full" : "lost_no_cheese"]);
            if (session.Score > recordAtStart && session.Score > 0) text += $"\n{loc["new_record"]} {session.Score}";
            else if (won && levelBestAtStart > 0 && session.Score > levelBestAtStart)
                text += "\n" + string.Format(loc["new_level_best"], session.Score); // a replay beat the level's best
            return text;
        }

        void RenderHud()
        {
            levelTitle.text = string.Format(loc["level_n"], session.Level);
            scoreText.text = session.Score.ToString();
            bestText.text = storage.Best.ToString();
            movesText.text = session.MovesLeft.ToString();
            bool warn = session.MovesLeft <= CheeseRules.WarnMovesLeft;
            movesText.color = warn ? (Color)CheeseArt.Warn : CheeseArt.Ink;
            movesCard.color = warn ? new Color(1f, 0.86f, 0.82f) : (Color)CheeseArt.Panel;
            cheeseText.text = session.Cheeses.ToString();
        }

        void Show(string sheet)
        {
            foreach (var kv in sheets) kv.Value.gameObject.SetActive(kv.Key == sheet);
            overlay.gameObject.SetActive(sheet != null);
            if (sheet != null) LayoutRebuilder.ForceRebuildLayoutImmediate(sheets[sheet]);
        }

        void OpenSettings(string from)
        {
            settingsReturn = from;
            soundButton.SetPrimary(sound.Enabled);
            soundButton.SetIcon(SoundIcon());
            Show(Settings);
        }

        Sprite SoundIcon() => art.Icon(sound.Enabled ? "sound_on" : "sound_off");

        void OpenRules(string from)
        {
            rulesReturn = from;
            Show(Rules);
        }

        void ToggleSound()
        {
            sound.Enabled = !sound.Enabled;
            storage.Sound = sound.Enabled;
            soundButton.SetText(loc[sound.Enabled ? "on" : "off"]);
            soundButton.SetPrimary(sound.Enabled);
            soundButton.SetIcon(SoundIcon());
            if (sound.Enabled) sound.Play(CheeseSound.Chime, 3);
        }

        // ---------------- debug cheats (Editor and development builds) ----------------

        void CheatLastMove()
        {
            Show(null);
            if (!playing || boardView.Busy || !session.CheatLastMove()) return;
            sound.Play(CheeseSound.Beep);
            RenderHud();
            storage.SaveGame(session);
        }

        void CheatAddCheese()
        {
            Show(null);
            if (!playing || boardView.Busy) return;
            var e = session.CheatAddCheese();
            if (!e.HasValue)
            {
                StartCoroutine(Toast(loc["cheat_no_room"]));
                return;
            }
            boardView.AddTile(e.Value);
            sound.Play(CheeseSound.Fanfare);
            StartCoroutine(Bump(cheeseCard));
            RenderHud();
            storage.SaveGame(session);
            if (session.IsOver) EndGame(); // the cheese took the last free cell and no moves are left
        }

        // ---------------- small effects ----------------

        IEnumerator Bump(RectTransform card)
        {
            for (float t = 0; t < 0.35f; t += Time.unscaledDeltaTime)
            {
                card.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(t / 0.35f * Mathf.PI));
                yield return null;
            }
            card.localScale = Vector3.one;
        }

        IEnumerator FloatPoints(int points)
        {
            StartCoroutine(Bump(scoreCard));
            var label = CheeseUi.Label(scoreCard, "+" + points, 44f, CheeseArt.CheeseDeep, TextAlignmentOptions.Right, true);
            label.Outline(0.2f, CheeseArt.Ink);
            var rt = label.rectTransform;
            rt.Place(0f, -0.45f, 0.95f, 0.1f);
            var start = rt.anchoredPosition;
            for (float t = 0; t < 0.8f; t += Time.unscaledDeltaTime)
            {
                rt.anchoredPosition = start + new Vector2(0, 60f * t / 0.8f);
                label.alpha = 1f - t / 0.8f;
                yield return null;
            }
            Destroy(label.gameObject);
        }

        IEnumerator Toast(string text, Sprite picture = null, RectTransform screen = null, float seconds = 4f)
        {
            var box = CheeseUi.Box(screen != null ? screen : gameScreen, "Toast", art.Box, CheeseArt.Cheese, true);
            var rt = box.rectTransform;
            // taller for every extra line of text, around the same middle
            float half = 0.045f + 0.03f * (text.Split('\n').Length - 1);
            rt.Place(0.06f, 0.515f - half, 0.94f, 0.515f + half);
            var icon = CheeseUi.Picture(rt, "Picture", picture != null ? picture : art.Item(CheeseRules.CheeseLevel));
            icon.rectTransform.Place(0.03f, 0.5f - Mathf.Min(0.4f, 0.04f / half), 0.21f, 0.5f + Mathf.Min(0.4f, 0.04f / half));
            var label = CheeseUi.Label(rt, text, 70f, CheeseArt.Ink, TextAlignmentOptions.Center, true);
            label.rectTransform.Place(0.22f, 0.06f, 0.97f, 0.94f);
            label.textWrappingMode = TextWrappingModes.Normal; // long texts wrap, then shrink to fit
            label.enableAutoSizing = true;
            label.fontSizeMin = 28f;
            label.fontSizeMax = 70f;
            var group = box.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                rt.localScale = Vector3.one * (k < 0.15f ? Mathf.Lerp(0.6f, 1.05f, k / 0.15f) : 1f);
                group.alpha = k < 0.15f ? k / 0.15f : k > 0.8f ? 1f - (k - 0.8f) / 0.2f : 1f;
                yield return null;
            }
            Destroy(box.gameObject);
        }

        // ---------------- building the UI ----------------

        void Build()
        {
            var canvasRect = CheeseUi.Rect("Canvas", transform);
            var canvas = canvasRect.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvasRect.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            canvasRect.gameObject.AddComponent<GraphicRaycaster>();

            var page = CheeseUi.Box(canvasRect, "Page", null, CheeseArt.Page);
            page.rectTransform.Fill();
            page.raycastTarget = true; // the shell menu behind stays untouched while we play

            var safe = CheeseUi.Rect("SafeArea", canvasRect).Fill();
            frame = CheeseUi.Rect("Frame", safe);
            frame.gameObject.AddComponent<CheeseFrame>().Init(safe);
            frame.gameObject.AddComponent<RectMask2D>();

            CheeseUi.Box(frame, "Sky", null, CheeseArt.Sky).rectTransform.Place(0, 0, 1, 0.152f);
            CheeseUi.Box(frame, "Cloud", art.Soft, Color.white).rectTransform.Place(0.1f, 0.03f, 0.34f, 0.06f);
            CheeseUi.Box(frame, "Cloud", art.Soft, Color.white).rectTransform.Place(0.64f, 0.015f, 0.84f, 0.04f);
            CheeseUi.Box(frame, "Meadow", null, CheeseArt.Meadow).rectTransform.Place(0, 0.15f, 1, 1);
            var deep = CheeseUi.Box(frame, "MeadowDeep", null, CheeseArt.MeadowDeep);
            deep.rectTransform.Place(0, 0.7f, 1, 1);
            deep.color = new Color(deep.color.r, deep.color.g, deep.color.b, 0.6f);

            titleScreen = BuildTitle();
            mapScreen = BuildMap();
            gameScreen = BuildGame();
            overlay = BuildOverlay();

            // last child of the frame: above every screen and window, clipped by the frame's edges
            mousePeek = CheeseUi.Rect("MousePeek", frame).Fill().gameObject.AddComponent<MousePeek>();
            mousePeek.Init(art.MouseFace);
        }

        RectTransform BuildTitle()
        {
            var s = CheeseUi.Rect("TitleScreen", frame).Fill();

            var eyebrow = Bind(CheeseUi.Label(s, "", 34f, CheeseArt.InkDim, TextAlignmentOptions.Center, true), "eyebrow");
            eyebrow.characterSpacing = 12f;
            eyebrow.rectTransform.Place(0.05f, 0.028f, 0.95f, 0.058f);

            var logo = Bind(CheeseUi.Label(s, "", 150f, CheeseArt.Cheese, TextAlignmentOptions.Center, true), "title");
            logo.Outline(0.22f, CheeseArt.Ink);
            logo.textWrappingMode = TextWrappingModes.NoWrap;
            logo.enableAutoSizing = true;
            logo.fontSizeMin = 70f;
            logo.fontSizeMax = 150f;
            logo.rectTransform.Place(0.03f, 0.058f, 0.97f, 0.15f);

            CheeseUi.Picture(s, "MouseHole", art.Mouse).rectTransform.Place(0.05f, 0.165f, 0.95f, 0.535f);

            var stats = CheeseUi.Rect("Stats", s).Place(0.06f, 0.555f, 0.94f, 0.63f);
            CheeseUi.RowGroup(stats.gameObject, 24f);
            menuBestText = Card(stats, "best_caps", out _, out _);
            menuFindText = Card(stats, "best_item_caps", out _, out menuFindIcon, withIcon: true);

            continueButton = LocButton(s, "continue", true, () => { sound.Play(CheeseSound.Chime, 2); ContinueGame(); }, 56f);
            ((RectTransform)continueButton.transform).Place(0.06f, 0.655f, 0.94f, 0.72f);
            // opens the level map; its text switches between "Play" and "Levels" in RefreshTitle
            playButton = CheeseUi.Button(s, loc["play"], true, art, () => { sound.Play(CheeseSound.Chime, 2); ShowMap(); }, 56f, IconFor("play"));
            ((RectTransform)playButton.transform).Place(0.06f, 0.737f, 0.94f, 0.802f);

            // 124 units tall: the Lobby button is at least 120×120 at 1080×1920 (RULES.md, rule 9)
            var row = CheeseUi.Rect("Row", s).Place(0.06f, 0.816f, 0.94f, 0.8806f);
            CheeseUi.RowGroup(row.gameObject, 24f);
            LocButton(row, "rules", false, () => OpenRules(null));
            LocButton(row, "settings", false, () => OpenSettings(null));
            LocButton(row, "lobby", false, () => ExitToMenu(lastScore));

            Bind(CheeseUi.Label(s, "", 36f, CheeseArt.Light, TextAlignmentOptions.Center, true), "facts")
                .rectTransform.Place(0.05f, 0.905f, 0.95f, 0.945f);
            var version = CheeseUi.Label(s, "v" + CheeseVersion.Display, 26f, CheeseArt.Light, TextAlignmentOptions.Center);
            version.alpha = 0.75f;
            version.rectTransform.Place(0.05f, 0.95f, 0.95f, 0.98f);
            return s;
        }

        // ---------------- level map ----------------

        /// <summary>Level points from level 1 (bottom) to the last (top): x and y as fractions of the frame, y from the top.</summary>
        static readonly Vector2[] MapSpots =
        {
            new Vector2(0.30f, 0.80f), new Vector2(0.70f, 0.67f), new Vector2(0.32f, 0.54f),
            new Vector2(0.68f, 0.41f), new Vector2(0.50f, 0.28f)
        };

        const float MapPointSize = 200f, MapDotSize = 24f, MapDotStep = 50f;
        static readonly Color MapLocked = new Color32(0xc9, 0xbf, 0xae, 0xff);
        static readonly Color MapPathOpen = CheeseArt.Cheese;
        static readonly Color MapPathLocked = new Color(1f, 1f, 1f, 0.55f);

        /// <summary>One level point on the map with the dotted path that leads to it from the level before.</summary>
        class MapPoint
        {
            public Image circle, glow, lockIcon;
            public TextMeshProUGUI number;
            public GameObject doneBadge, bestChip;
            public TextMeshProUGUI best;
            public readonly List<Image> pathIn = new List<Image>();
        }

        readonly List<MapPoint> mapPoints = new List<MapPoint>();
        TextMeshProUGUI mapGoal;
        RectTransform mapMarker;
        Image mapGlow;

        /// <summary>Centre of a map spot in frame units (1080 × 1920, y up from the frame centre).</summary>
        static Vector2 SpotPosition(Vector2 spot) =>
            new Vector2((spot.x - 0.5f) * CheeseFrame.Width, (0.5f - spot.y) * CheeseFrame.Height);

        static RectTransform At(RectTransform rt, Vector2 position, float size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = position;
            return rt;
        }

        RectTransform BuildMap()
        {
            var s = CheeseUi.Rect("MapScreen", frame).Fill();

            var title = Bind(CheeseUi.Label(s, "", 120f, CheeseArt.Cheese, TextAlignmentOptions.Center, true), "levels");
            title.Outline(0.22f, CheeseArt.Ink);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.rectTransform.Place(0.05f, 0.025f, 0.95f, 0.1f);
            mapGoal = CheeseUi.Label(s, "", 34f, CheeseArt.Ink, TextAlignmentOptions.Center, true);
            mapGoal.enableAutoSizing = true;
            mapGoal.fontSizeMin = 24f;
            mapGoal.fontSizeMax = 34f;
            mapGoal.rectTransform.Place(0.06f, 0.1f, 0.94f, 0.145f);

            var map = CheeseUi.Rect("Map", s).Fill();
            // three layers so every dot is under every glow and every glow under every point
            var dots = CheeseUi.Rect("Path", map).Fill();
            var glows = CheeseUi.Rect("Glows", map).Fill();
            var points = CheeseUi.Rect("Points", map).Fill();

            for (int i = 0; i < CheeseLevels.Count; i++)
            {
                int level = i + 1;
                var p = new MapPoint();
                var center = SpotPosition(MapSpots[i]);

                if (i > 0)
                {
                    var from = SpotPosition(MapSpots[i - 1]);
                    float length = Vector2.Distance(from, center);
                    float gap = MapPointSize / 2f + 26f;
                    int count = Mathf.Max(1, Mathf.FloorToInt((length - 2f * gap) / MapDotStep) + 1);
                    float step = count > 1 ? (length - 2f * gap) / (count - 1) : 0f;
                    for (int d = 0; d < count; d++)
                    {
                        float t = count > 1 ? (gap + d * step) / length : 0.5f;
                        var dot = CheeseUi.Box(dots, "Dot", art.Dot, MapPathLocked);
                        At(dot.rectTransform, Vector2.Lerp(from, center, t), MapDotSize);
                        p.pathIn.Add(dot);
                    }
                }

                p.glow = CheeseUi.Box(glows, "Glow" + level, art.Glow, new Color(1f, 0.95f, 0.6f, 0.8f));
                At(p.glow.rectTransform, center, MapPointSize * 1.8f);

                p.circle = CheeseUi.Box(points, "Level" + level, art.Circle, CheeseArt.Panel, true);
                At(p.circle.rectTransform, center, MapPointSize);
                p.circle.raycastTarget = true;
                var button = p.circle.gameObject.AddComponent<Button>();
                var colors = button.colors;
                colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
                button.colors = colors;
                button.onClick.AddListener(() => PickLevel(level));

                p.number = CheeseUi.Label(p.circle.transform, level.ToString(), 100f, CheeseArt.Ink, TextAlignmentOptions.Center, true);
                p.number.rectTransform.Fill();
                p.lockIcon = CheeseUi.Picture(p.circle.transform, "Lock", art.Lock);
                p.lockIcon.rectTransform.Place(0.24f, 0.22f, 0.76f, 0.74f);
                p.lockIcon.color = CheeseArt.InkDim;

                var badge = CheeseUi.Box(p.circle.transform, "Done", art.Circle, CheeseArt.Panel);
                badge.rectTransform.anchorMin = badge.rectTransform.anchorMax = new Vector2(0.86f, 0.14f);
                badge.rectTransform.sizeDelta = new Vector2(84f, 84f);
                badge.rectTransform.anchoredPosition = Vector2.zero;
                CheeseUi.Picture(badge.transform, "Check", art.Icon("check")).rectTransform.Place(0.18f, 0.18f, 0.82f, 0.82f);
                p.doneBadge = badge.gameObject;

                // best result of a complete level, under its point
                var chip = CheeseUi.Box(p.circle.transform, "Best", art.Box, CheeseArt.Panel);
                var cr = chip.rectTransform;
                cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0f);
                cr.pivot = new Vector2(0.5f, 1f);
                cr.sizeDelta = new Vector2(170f, 54f);
                cr.anchoredPosition = new Vector2(0f, -8f);
                p.best = CheeseUi.Label(cr, "0", 34f, CheeseArt.Ink, TextAlignmentOptions.Center, true);
                p.best.rectTransform.Fill();
                p.best.textWrappingMode = TextWrappingModes.NoWrap;
                p.bestChip = chip.gameObject;

                mapPoints.Add(p);
            }

            // the mouse waits next to the level to play now
            var marker = CheeseUi.Picture(points, "Mouse", art.MouseRun);
            mapMarker = marker.rectTransform;
            At(mapMarker, Vector2.zero, 190f);

            // the map is also the end-of-level screen, so it has Lobby too (RULES.md, rule 9)
            var row = CheeseUi.Rect("Row", s).Place(0.06f, 0.893f, 0.94f, 0.9576f);
            CheeseUi.RowGroup(row.gameObject, 24f);
            LocButton(row, "main_menu", false, ShowTitle);
            LocButton(row, "lobby", false, () => ExitToMenu(lastScore));
            s.gameObject.SetActive(false);
            return s;
        }

        void RefreshMap()
        {
            if (mapPoints.Count == 0) return;
            int done = storage.LevelsDone;
            bool allDone = done >= CheeseLevels.Count;
            int current = Mathf.Min(done + 1, CheeseLevels.Count);
            mapGoal.text = loc[allDone ? "all_levels_done" : "goal"];
            mapGlow = null;
            for (int i = 0; i < mapPoints.Count; i++)
            {
                int level = i + 1;
                var p = mapPoints[i];
                bool isDone = CheeseLevels.IsDone(level, done);
                bool open = CheeseLevels.IsUnlocked(level, done);
                p.circle.color = isDone ? (Color)CheeseArt.Cheese : open ? (Color)CheeseArt.Panel : MapLocked;
                p.number.gameObject.SetActive(open);
                p.lockIcon.gameObject.SetActive(!open);
                p.doneBadge.SetActive(isDone);
                int best = storage.LevelBest(level);
                p.bestChip.SetActive(isDone && best > 0);
                p.best.text = best.ToString();
                bool here = level == current && !allDone;
                p.glow.gameObject.SetActive(here);
                if (here) mapGlow = p.glow;
                foreach (var dot in p.pathIn) dot.color = open ? MapPathOpen : MapPathLocked;
            }
            // beside the current point, on the outer side, away from the path
            var spot = MapSpots[current - 1];
            float side = spot.x > 0.5f ? 1f : -1f;
            mapMarker.anchoredPosition = SpotPosition(spot) + new Vector2(side * 190f, 60f);
            mapMarker.localScale = new Vector3(side > 0 ? 1f : -1f, 1f, 1f);
        }

        void LateUpdate()
        {
            if (mapGlow == null || !mapScreen.gameObject.activeSelf) return;
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
            mapGlow.rectTransform.localScale = Vector3.one * (0.9f + 0.15f * k);
            var c = mapGlow.color;
            c.a = 0.55f + 0.35f * k;
            mapGlow.color = c;
        }

        RectTransform BuildGame()
        {
            var s = CheeseUi.Rect("GameScreen", frame).Fill();

            var title = levelTitle = Bind(CheeseUi.Label(s, "", 80f, CheeseArt.Cheese, TextAlignmentOptions.Left, true),
                () => string.Format(loc["level_n"], session.Level));
            title.Outline(0.2f, CheeseArt.Ink);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.enableAutoSizing = true;
            title.fontSizeMin = 40f;
            title.fontSizeMax = 80f;
            title.rectTransform.Place(0.05f, 0.022f, 0.64f, 0.075f);
            var menu = LocButton(s, "menu", false, () => { if (playing) Show(Pause); });
            ((RectTransform)menu.transform).Place(0.66f, 0.02f, 0.95f, 0.074f);

            var hud = CheeseUi.Rect("Hud", s).Place(0.04f, 0.09f, 0.96f, 0.165f);
            CheeseUi.RowGroup(hud.gameObject, 20f);
            scoreText = Card(hud, "score_caps", out scoreCard, out _);
            bestText = Card(hud, "best_caps", out _, out _);
            movesText = Card(hud, "moves_caps", out var movesRect, out _);
            movesCard = movesRect.GetComponent<Image>();
            cheeseText = Card(hud, "cheese_caps", out cheeseCard, out var cheeseIcon, withIcon: true);
            cheeseIcon.sprite = art.Item(CheeseRules.CheeseLevel);

            var area = CheeseUi.Rect("FieldArea", s).Place(0.04f, 0.18f, 0.96f, 0.875f);
            var hit = area.gameObject.AddComponent<Image>();
            hit.color = Color.clear; // catches swipes over the whole area
            area.gameObject.AddComponent<CheeseSwipe>().Swiped += TryMove;
            var field = CheeseUi.Rect("Field", area);
            var fit = field.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 1f;
            boardView = area.gameObject.AddComponent<BoardView>();
            boardView.Init(field, art);

            var hint = Bind(CheeseUi.Label(s, "", 36f, CheeseArt.Light, TextAlignmentOptions.Left, true), "goal");
            hint.enableAutoSizing = true;
            hint.fontSizeMin = 24f;
            hint.fontSizeMax = 36f;
            hint.rectTransform.Place(0.05f, 0.9f, 0.64f, 0.95f);
            var restart = LocButton(s, "restart", false, () =>
            {
                if (playing) Ask(RestartLevel, null);
                else RestartLevel();
            });
            ((RectTransform)restart.transform).Place(0.66f, 0.893f, 0.95f, 0.952f);

            if (DebugTools)
            {
                var debug = LocButton(s, "debug", false, () => { if (playing) Show(Cheats); }, 28f);
                ((RectTransform)debug.transform).Place(0.05f, 0.957f, 0.3f, 0.993f);
            }
            return s;
        }

        RectTransform BuildOverlay()
        {
            var o = CheeseUi.Rect("Overlay", frame).Fill();
            var dim = o.gameObject.AddComponent<Image>();
            dim.color = CheeseArt.Shade;

            var pause = Sheet(o, Pause, "menu");
            Btn(pause, "resume", true, () => Show(null));
            Btn(pause, "restart", false, () => Ask(RestartLevel, Pause));
            Btn(pause, "rules", false, () => OpenRules(Pause));
            Btn(pause, "settings", false, () => OpenSettings(Pause));
            Btn(pause, "main_menu", false, ShowTitle);
            Btn(pause, "lobby", false, () => ExitToMenu(lastScore));

            var settings = Sheet(o, Settings, "settings");
            soundButton = SettingRow(settings, "sound", () => loc[sound.Enabled ? "on" : "off"], ToggleSound, SoundIcon());
            SettingRow(settings, "language", () => loc["language_name"], SwitchLanguage, art.Icon("language"));
            Btn(settings, "rules", false, () => OpenRules(Settings));
            Btn(settings, "close", true, () => Show(settingsReturn));
            Bind(CheeseUi.Label(settings, "", 30f, CheeseArt.InkDim, TextAlignmentOptions.Center),
                () => $"{loc["version"]} {CheeseVersion.Display}");

            var rules = Sheet(o, Rules, "rules");
            var text = Bind(CheeseUi.Label(rules, "", 32f, CheeseArt.Ink, TextAlignmentOptions.TopLeft), "rules_text");
            text.lineSpacing = 4f;
            text.paragraphSpacing = 10f;
            var chain = CheeseUi.Rect("Chain", rules);
            CheeseUi.Column(chain.gameObject, 6f);
            for (int i = 1; i <= CheeseRules.CheeseLevel; i++)
            {
                int level = i;
                var line = CheeseUi.Rect("Item" + level, chain);
                var lh = CheeseUi.RowGroup(line.gameObject, 18f);
                lh.childForceExpandWidth = false;
                line.Size(76f);
                CheeseUi.Picture(line, "Icon", art.Item(level)).Size(76f, 76f, 0f);
                Bind(CheeseUi.Label(line, "", 32f, CheeseArt.Ink, TextAlignmentOptions.Left), () =>
                {
                    string from = level == 1 ? loc["chain_first"]
                        : $"2 × {loc.ItemName(level - 1).ToLower()}{(level == CheeseRules.CheeseLevel ? loc["chain_last"] : "")}";
                    return $"<b>{loc.ItemName(level)}</b>\n<size=24><color=#6e5a45>{from}</color></size>";
                }).Size(76f, -1f, 1f);
                CheeseUi.Label(line, level > 1 ? "+" + CheeseRules.PointsForMerge(level - 1) : "", 34f,
                    CheeseArt.CheeseDeep, TextAlignmentOptions.Right, true).Size(76f, 150f, 0f);
            }
            Btn(rules, "got_it", true, () => Show(rulesReturn));

            var confirm = Sheet(o, Confirm, "confirm_title");
            Bind(CheeseUi.Label(confirm, "", 40f, CheeseArt.InkDim, TextAlignmentOptions.Left), "confirm_text");
            Btn(confirm, "confirm_yes", true, () => confirmAction?.Invoke());
            Btn(confirm, "cancel", false, () => Show(confirmReturn));

            var replay = Sheet(o, Replay, null);
            replayTitle = replay.GetChild(0).GetComponent<TextMeshProUGUI>(); // filled in FillReplay
            replayText = CheeseUi.Label(replay, "", 40f, CheeseArt.InkDim, TextAlignmentOptions.Left);
            Btn(replay, "play_again", true, () => StartLevel(replayLevel));
            Btn(replay, "cancel", false, () => Show(null));

            if (DebugTools)
            {
                var cheats = Sheet(o, Cheats, "debug_title");
                Btn(cheats, "cheat_cheese", true, CheatAddCheese);
                Btn(cheats, "cheat_last_move", false, CheatLastMove);
                Btn(cheats, "close", false, () => Show(null));
            }


            o.gameObject.SetActive(false);
            return o;
        }

        /// <summary>HUD / menu card: small caption on top, value (with optional icon) below.</summary>
        TextMeshProUGUI Card(Transform parent, string captionKey, out RectTransform card, out Image icon, bool withIcon = false)
        {
            var box = CheeseUi.Box(parent, captionKey, art.Box, CheeseArt.Panel, true);
            card = box.rectTransform;
            var caption = Bind(CheeseUi.Label(card, "", 26f, CheeseArt.InkDim, TextAlignmentOptions.Center, true), captionKey);
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            caption.enableAutoSizing = true;
            caption.fontSizeMin = 16f;
            caption.fontSizeMax = 26f;
            caption.rectTransform.Place(0.05f, 0.1f, 0.95f, 0.42f);
            icon = null;
            float textLeft = 0.05f;
            if (withIcon)
            {
                icon = CheeseUi.Picture(card, "Icon", null);
                icon.rectTransform.Place(0.08f, 0.42f, 0.4f, 0.92f);
                textLeft = 0.45f;
            }
            var value = CheeseUi.Label(card, "0", 52f, CheeseArt.Ink, withIcon ? TextAlignmentOptions.Left : TextAlignmentOptions.Center, true);
            value.textWrappingMode = TextWrappingModes.NoWrap;
            value.enableAutoSizing = true;
            value.fontSizeMin = 24f;
            value.fontSizeMax = 52f;
            value.rectTransform.Place(textLeft, 0.4f, 0.95f, 0.95f);
            return value;
        }

        /// <summary>Overlay window; its first child is the title (bound to <paramref name="titleKey"/> when given).</summary>
        RectTransform Sheet(RectTransform parent, string key, string titleKey)
        {
            var panel = CheeseUi.Box(parent, key, art.Box, CheeseArt.Panel, true);
            var rt = panel.rectTransform;
            rt.anchorMin = new Vector2(0.07f, 0.5f);
            rt.anchorMax = new Vector2(0.93f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(0f, 600f);
            CheeseUi.Column(panel.gameObject, 22f, 56);
            var fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var title = CheeseUi.Label(rt, "", 72f, CheeseArt.Ink, TextAlignmentOptions.Left, true);
            if (titleKey != null) Bind(title, titleKey);
            sheets[key] = rt;
            return rt;
        }

        void Btn(Transform sheet, string key, bool primary, Action onClick) =>
            LocButton(sheet, key, primary, onClick).Size(124f);

        /// <summary>"Caption ........ [value button]" row in Settings; the button shows the current value.</summary>
        Button SettingRow(Transform sheet, string captionKey, Func<string> value, Action onClick, Sprite icon)
        {
            var row = CheeseUi.Rect(captionKey, sheet);
            var h = CheeseUi.RowGroup(row.gameObject, 20f);
            h.childForceExpandWidth = false;
            row.Size(120f);
            Bind(CheeseUi.Label(row, "", 48f, CheeseArt.Ink, TextAlignmentOptions.Left, true), captionKey).Size(120f, -1f, 1f);
            var button = CheeseUi.Button(row, value(), true, art, onClick, 46f, icon);
            Bind(button.GetComponentInChildren<TextMeshProUGUI>(), value);
            button.Size(120f, 300f, 0f);
            return button;
        }
    }
}
