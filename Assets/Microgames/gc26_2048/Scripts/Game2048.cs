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

        const string Pause = "pause", Settings = "settings", Rules = "rules", Confirm = "confirm", Quit = "quit", Win = "win", Replay = "replay",
            Cheats = "cheats", MapCheats = "map_cheats", MouseIntro = "mouse_intro";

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
        // the cat ability: bar, button with the cat, its glow and the counter of moves it still guards
        Image catFill, catPicture, catGlow;
        TextMeshProUGUI catBarText, catCounterText;
        GameObject catCounter;
        RectTransform catButton, catRow, fieldArea;
        float catHintUntil;
        RectTransform scoreCard, cheeseCard;

        Button continueButton, playButton, soundButton;
        TextMeshProUGUI menuBestText, menuFindText;
        Image menuFindIcon;


        string settingsReturn, rulesReturn, confirmReturn;
        readonly RectTransform[] rulesPages = new RectTransform[4];
        /// <summary>What "yes" in the Start over? window does: restart this level or start another one.</summary>
        Action confirmAction;
        /// <summary>Where "No" in the Quit question goes back to (the pause, or nothing).</summary>
        string quitReturn;
        bool playing;
        Coroutine resultsLater;
        Direction? queued;
        int recordAtStart;
        /// <summary>Best result of the level being played, as it was when the game started (0 = never complete).</summary>
        int levelBestAtStart;
        /// <summary>Completed level the Play again? window asks about.</summary>
        int replayLevel;
        TextMeshProUGUI replayTitle, replayText;
        // the "Congratulations! Level complete" window, and what the map offers after it
        TextMeshProUGUI winText;
        // the three hints before the first level with the mouse: picture, text, "1 / 3", Next or Got it
        static readonly string[] MouseIntroKeys = { "mouse_intro_1", "mouse_intro_2", "mouse_intro_3" };
        int mouseIntroPage;
        Image mouseIntroPicture;
        TextMeshProUGUI mouseIntroText, mouseIntroCount;
        Button mouseIntroNext, mouseIntroDone;
        int winUnlocked;
        bool winAllDone;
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
            ["yes"] = "exit", ["no"] = "close",
            ["to_menu"] = "home",
            ["main_menu"] = "home",
            ["menu"] = "menu",
            ["close"] = "close", ["cancel"] = "close",
            ["got_it"] = "check",
            ["rules_next"] = "play",
        };

        Sprite IconFor(string key) => ButtonIcons.TryGetValue(key, out var name) ? art.Icon(name) : null;

        /// <summary>A button with only the icon of <paramref name="key"/>, no text.</summary>
        Button IconButton(Transform parent, string key, Action onClick)
        {
            var b = CheeseUi.Button(parent, key, false, art, onClick);
            var label = b.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) Destroy(label.gameObject);
            var pic = CheeseUi.Picture(b.transform, "Icon", IconFor(key));
            pic.preserveAspect = true;
            pic.rectTransform.Place(0.3f, 0.22f, 0.7f, 0.78f);
            return b;
        }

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
                else if (sheets[Quit].gameObject.activeSelf) Show(quitReturn);
                else if (sheets[Win].gameObject.activeSelf) ContinueAfterWin();
                else if (sheets[Replay].gameObject.activeSelf) Show(null);
                else if (sheets[MouseIntro].gameObject.activeSelf) // back = next hint, the last one closes them
                {
                    if (mouseIntroPage < MouseIntroKeys.Length - 1) ShowMouseIntro(mouseIntroPage + 1);
                    else CloseMouseIntro();
                }
                else if (sheets.TryGetValue(Cheats, out var cheats) && cheats.gameObject.activeSelf) Show(null);
                else if (sheets.TryGetValue(MapCheats, out var mapCheats) && mapCheats.gameObject.activeSelf) Show(null);
                return;
            }
            if (gameScreen.gameObject.activeSelf && playing) Show(Pause);
            else if (mapScreen.gameObject.activeSelf) ShowTitle();
            else if (titleScreen.gameObject.activeSelf) AskQuit(null); // Esc / Back on the start screen = Lobby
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

            if (r.FirstCheese) // on a level without the mouse there is no mouse to warn about
                StartCoroutine(Toast(loc[CheeseLevels.HasMouse(session.Level) ? "cheese_ready" : "cheese_ready_safe"]));
            if (r.HoleOpened)
            {
                sound.Play(CheeseSound.Chime, CheeseRules.CheeseLevel);
                StartCoroutine(Toast(loc["hole_opened"], art.MouseRun));
            }
            if (r.MouseRan) sound.Play(r.Eaten.Count > 0 ? CheeseSound.Beep : CheeseSound.Rustle);
            if (r.CatLeft)
            {
                sound.Play(CheeseSound.Beep);
                StartCoroutine(Toast(loc["mouse_returns"], art.MouseRun));
            }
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
            winUnlocked = 0;
            winAllDone = false;
            if (session.Won)
            {
                int before = storage.LevelsDone;
                storage.LevelsDone = CheeseLevels.AfterWin(before, session.Level);
                int after = storage.LevelsDone;
                if (after > before && after < CheeseLevels.Count) winUnlocked = after + 1; // this win opened a level
                winAllDone = after >= CheeseLevels.Count && before < CheeseLevels.Count;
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

        /// <summary>The Lobby button: asks "Leave the game?" first; "No" goes back to <paramref name="from"/>.</summary>
        void AskQuit(string from)
        {
            quitReturn = from;
            Show(Quit);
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
            LevelHints();
        }

        /// <summary>Hints shown once for good when the player first meets a stone or the mouse.</summary>
        void LevelHints()
        {
            StoneHint();
            if (CheeseLevels.HasMouse(session.Level) && !storage.MouseIntroShown) ShowMouseIntro(0);
        }

        /// <summary>
        /// Page <paramref name="page"/> (0–2) of the hints at the start of the first level with the mouse: the cheese
        /// lures the mouse, the cat scares it away, the cat comes when its bar is full. "Got it" on the last page closes
        /// them and the level can be played; moves wait while the window is open.
        /// </summary>
        void ShowMouseIntro(int page)
        {
            mouseIntroPage = page;
            mouseIntroText.text = loc[MouseIntroKeys[page]];
            mouseIntroPicture.sprite = page == 0 ? art.MouseRun : art.Cat;
            mouseIntroCount.text = $"{page + 1} / {MouseIntroKeys.Length}";
            bool last = page == MouseIntroKeys.Length - 1;
            mouseIntroNext.gameObject.SetActive(!last);
            mouseIntroDone.gameObject.SetActive(last);
            Show(MouseIntro);
        }

        void CloseMouseIntro()
        {
            storage.MouseIntroShown = true;
            Show(null);
        }

        /// <summary>The first time the player sees a stone on the field: a hint with its picture, once for good.</summary>
        void StoneHint()
        {
            if (!session.Board.HasStone || storage.StoneHintShown) return;
            storage.StoneHintShown = true;
            StartCoroutine(Toast(loc["stone_hint"], art.Stone, null, 5f));
        }

        void ContinueGame()
        {
            var d = storage.LoadGame();
            if (d == null)
            {
                ShowMap();
                return;
            }
            session.Restore(d.cells, d.score, d.moves, d.cheeseShown, d.bestLevel, d.MoveLimit, d.Level, d.stone - 1);
            if (CheeseLevels.HasMouse(session.Level)) // a level without the mouse ignores a hole in an older save
                session.Mouse.Restore((MouseState)d.mouse, d.mouseCountdown, d.mouseRow, d.mouseCol);
            session.RestoreCat(d.catUsed, d.catMoves);
            recordAtStart = storage.Best;
            levelBestAtStart = storage.LevelBest(session.Level);
            lastScore = session.Score;
            playing = true;
            queued = null;
            ShowGame();
            LevelHints(); // a saved game of a level whose hints were not shown yet
        }


        IEnumerator ShowResultsLater()
        {
            yield return new WaitForSecondsRealtime(0.6f); // the last move is seen before the map opens
            resultsLater = null;
            bool won = session.Won;
            if (won)
            {
                // a win stays on the field under the Congratulations window; the player goes on when ready
                winText.text = WinText();
                Show(Win);
                sound.Play(CheeseSound.Fanfare);
                yield break;
            }
            ShowMap();
            StartCoroutine(Toast(LevelOutcome(), won ? art.Item(CheeseRules.CheeseLevel) : art.MouseRun, mapScreen, 5f));
            sound.Play(won ? CheeseSound.Fanfare : CheeseSound.Beep);
        }

        /// <summary>The text of the Congratulations window: the level, why it is complete, points and records.</summary>
        string WinText()
        {
            string text = string.Format(loc["level_won"], session.Level) + "\n" + loc["won_reason"] + "\n" +
                          string.Format(loc["win_points"], session.Score);
            if (session.Score > recordAtStart && session.Score > 0) text += "\n" + loc["new_record"];
            else if (levelBestAtStart > 0 && session.Score > levelBestAtStart)
                text += "\n" + string.Format(loc["new_level_best"], session.Score);
            return text;
        }

        /// <summary>"Continue" in the Congratulations window: the map, with the level this win opened offered.</summary>
        void ContinueAfterWin()
        {
            ShowMap();
            if (winUnlocked > 0)
                StartCoroutine(Toast(string.Format(loc["level_opened"], winUnlocked), art.Item(CheeseRules.CheeseLevel), mapScreen));
            else if (winAllDone)
                StartCoroutine(Toast(loc["all_levels_done"], art.Item(CheeseRules.CheeseLevel), mapScreen));
            winUnlocked = 0;
            winAllDone = false;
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
            RenderCat();
        }

        // ---------------- the cat ----------------

        // where the field area starts: under the cat bar, or right under the HUD on a level without the cat
        const float FieldTopWithCat = 0.272f, FieldTopNoCat = 0.18f;

        void RenderCat()
        {
            bool hasCat = CheeseLevels.HasCat(session.Level);
            if (catRow.gameObject.activeSelf != hasCat)
            {
                catRow.gameObject.SetActive(hasCat); // level 1 has no mouse, so no cat bar either
                fieldArea.Place(0.04f, hasCat ? FieldTopWithCat : FieldTopNoCat, 0.96f, 0.875f);
            }
            if (!hasCat) return;
            float p = session.CatProgress;
            catFill.gameObject.SetActive(p > 0.03f);
            catFill.rectTransform.anchorMax = new Vector2(p, 1f);
            catBarText.text = session.CatHere ? loc["cat_guard"]
                : session.CatUsed ? loc["cat_sleeping"]
                : $"{Math.Min(session.Score, CheeseRules.CatCost)} / {CheeseRules.CatCost}";
            bool ready = !session.IsOver && session.CatStatus == CatStatus.Ready;
            catPicture.sprite = session.CatUsed && !session.CatHere ? art.CatSleep : art.Cat;
            catPicture.color = ready || session.CatUsed ? Color.white : new Color(1f, 1f, 1f, 0.5f);
            catGlow.gameObject.SetActive(ready);
            catCounter.SetActive(session.CatHere);
            catCounterText.text = session.CatMovesLeft.ToString();
        }

        /// <summary>The cat button: calls the cat when it can come, otherwise says why not.</summary>
        void TapCat()
        {
            if (!playing || session.IsOver || overlay.gameObject.activeSelf || boardView.Busy) return;
            if (!CheeseLevels.HasCat(session.Level)) return; // the button is hidden there anyway
            string hint;
            Sprite picture = art.Cat;
            if (session.CatHere) hint = string.Format(loc["cat_guarding"], session.CatMovesLeft);
            else
            {
                var status = session.CallCat();
                if (status == CatStatus.Ready)
                {
                    sound.Play(CheeseSound.Fanfare);
                    boardView.ShowMouse(session.Mouse); // the hole is gone
                    StartCoroutine(Bump(catButton));
                    RenderHud();
                    storage.SaveGame(session);
                    catHintUntil = 0f;
                    StartCoroutine(Toast(loc["cat_called"], art.Cat));
                    return;
                }
                if (status == CatStatus.Sleeping) picture = art.CatSleep;
                hint = status == CatStatus.Sleeping ? loc["cat_sleeping"]
                    : status == CatStatus.NeedPoints ? string.Format(loc["cat_need_points"], CheeseRules.CatCost)
                    : loc["cat_no_mouse"];
            }
            if (Time.unscaledTime < catHintUntil) return; // one hint at a time, however fast the taps
            catHintUntil = Time.unscaledTime + 2.5f;
            sound.Play(CheeseSound.Rustle);
            StartCoroutine(Toast(hint, picture));
        }

        void BuildCat(RectTransform s)
        {
            var row = catRow = CheeseUi.Rect("Cat", s).Place(0.04f, 0.172f, 0.96f, 0.262f);

            var track = CheeseUi.Box(row, "Bar", art.Box, CheeseArt.Slot);
            track.rectTransform.Place(0.01f, 0.27f, 0.8f, 0.73f);
            catFill = CheeseUi.Box(track.transform, "Fill", art.Soft, CheeseArt.Cheese);
            var fill = catFill.rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = new Vector2(7f, 7f);
            fill.offsetMax = new Vector2(-7f, -7f);
            catBarText = CheeseUi.Label(track.transform, "", 34f, CheeseArt.Ink, TextAlignmentOptions.Center, true);
            catBarText.rectTransform.Place(0.03f, 0.05f, 0.97f, 0.95f);
            catBarText.enableAutoSizing = true;
            catBarText.fontSizeMin = 22f;
            catBarText.fontSizeMax = 34f;

            var at = new Vector2(0.905f, 0.5f);
            catGlow = CheeseUi.Box(row, "Glow", art.Glow, new Color(1f, 0.93f, 0.45f, 1f));
            catGlow.rectTransform.anchorMin = catGlow.rectTransform.anchorMax = at;
            catGlow.rectTransform.sizeDelta = new Vector2(290f, 290f);

            var circle = CheeseUi.Box(row, "CatButton", art.Circle, CheeseArt.Panel, true);
            catButton = circle.rectTransform;
            catButton.anchorMin = catButton.anchorMax = at;
            catButton.sizeDelta = new Vector2(150f, 150f);
            circle.raycastTarget = true;
            var button = circle.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            button.colors = colors;
            button.onClick.AddListener(TapCat);
            catPicture = CheeseUi.Picture(circle.transform, "Cat", art.Cat);
            catPicture.rectTransform.Place(0.1f, 0.1f, 0.9f, 0.9f);

            // moves the cat still guards, under the button
            var chip = CheeseUi.Box(circle.transform, "Counter", art.Box, CheeseArt.Cheese);
            var chipRect = chip.rectTransform;
            chipRect.anchorMin = chipRect.anchorMax = new Vector2(0.5f, 0f);
            chipRect.sizeDelta = new Vector2(104f, 58f);
            chipRect.anchoredPosition = new Vector2(0f, -14f);
            catCounterText = CheeseUi.Label(chip.transform, "", 38f, CheeseArt.Ink, TextAlignmentOptions.Center, true);
            catCounterText.rectTransform.Fill();
            catCounter = chip.gameObject;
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
            ShowRulesPage(0);
        }

        /// <summary>Opens the rules on page <paramref name="page"/> (0 to 3).</summary>
        void ShowRulesPage(int page)
        {
            Show(Rules);
            // every page is as tall as the fullest one (measured now: the texts depend on the language), so the
            // window keeps its size and the buttons their place when the page changes
            float tallest = 0f;
            for (int i = 0; i < rulesPages.Length; i++)
            {
                var p = rulesPages[i];
                p.GetComponent<LayoutElement>().minHeight = -1f;
                for (int j = 0; j < rulesPages.Length; j++) rulesPages[j].gameObject.SetActive(j == i);
                LayoutRebuilder.ForceRebuildLayoutImmediate(p);
                tallest = Mathf.Max(tallest, LayoutUtility.GetPreferredHeight(p));
            }
            for (int i = 0; i < rulesPages.Length; i++)
            {
                rulesPages[i].GetComponent<LayoutElement>().minHeight = tallest;
                rulesPages[i].gameObject.SetActive(i == page);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(sheets[Rules]);
        }

        /// <summary>A rules page that starts with the text of <paramref name="key"/>.</summary>
        RectTransform RulesPage(RectTransform rules, int index, string key, float fontSize)
        {
            var page = rulesPages[index] = CheeseUi.Rect("Page" + (index + 1), rules);
            CheeseUi.Column(page.gameObject, 22f);
            page.gameObject.AddComponent<LayoutElement>(); // its min height is set in ShowRulesPage
            var text = Bind(CheeseUi.Label(page, "", fontSize, CheeseArt.Ink, TextAlignmentOptions.TopLeft), key);
            text.lineSpacing = 4f;
            text.paragraphSpacing = 12f;
            return page;
        }

        /// <summary>The bottom row of a rules page: a button, "page / 3", a button.</summary>
        /// <summary>A rules page with a row of pictures on top and its text under them.</summary>
        RectTransform PicturePage(RectTransform rules, int index, string key, params Sprite[] sprites)
        {
            var page = rulesPages[index] = CheeseUi.Rect("Page" + (index + 1), rules);
            CheeseUi.Column(page.gameObject, 22f);
            page.gameObject.AddComponent<LayoutElement>(); // its min height is set in ShowRulesPage
            var pictures = CheeseUi.Rect("Pictures", page);
            CheeseUi.RowGroup(pictures.gameObject, 40f);
            pictures.Size(200f);
            foreach (var sprite in sprites) CheeseUi.Picture(pictures, sprite.name, sprite);
            var text = Bind(CheeseUi.Label(page, "", 34f, CheeseArt.Ink, TextAlignmentOptions.TopLeft), key);
            text.lineSpacing = 4f;
            text.paragraphSpacing = 16f;
            return page;
        }

        void RulesButtons(RectTransform page, int number, (string key, bool primary, Action click) left,
            (string key, bool primary, Action click) right)
        {
            // the free space of a shorter page goes above the buttons, so they stay at the bottom: everything else on
            // the page keeps its own height
            foreach (RectTransform child in page)
            {
                var le = child.GetComponent<LayoutElement>();
                if (le == null) le = child.gameObject.AddComponent<LayoutElement>();
                le.flexibleHeight = 0f;
            }
            CheeseUi.Rect("Space", page).gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var row = CheeseUi.Rect("Buttons", page);
            CheeseUi.RowGroup(row.gameObject, 20f).childForceExpandWidth = false;
            row.Size(124f).flexibleHeight = 0f;
            LocButton(row, left.key, left.primary, left.click).Size(124f, 0f, 1f);
            CheeseUi.Label(row, $"{number} / {rulesPages.Length}", 34f, CheeseArt.InkDim, TextAlignmentOptions.Center, true)
                .Size(124f, 110f, 0f);
            LocButton(row, right.key, right.primary, right.click).Size(124f, 0f, 1f);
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

        /// <summary>Shows this level's hints again, even if they were already shown (the "shown" marks stay as they are).</summary>
        void CheatLevelHints()
        {
            Show(null);
            if (!playing) return;
            if (CheeseLevels.HasMouse(session.Level)) ShowMouseIntro(0);
            else if (session.Board.HasStone) StartCoroutine(Toast(loc["stone_hint"], art.Stone, null, 5f));
            else StartCoroutine(Toast(loc["no_level_hints"]));
        }

        /// <summary>Resets every level as for a new player and opens the map (the game in progress is dropped).</summary>
        void CheatResetAll()
        {
            ShowMap();
            storage.ResetAllProgress();
            RefreshMap();
            sound.Play(CheeseSound.Beep);
            StartCoroutine(Toast(loc["progress_reset"], null, mapScreen));
        }

        /// <summary>
        /// The last open level becomes just opened (see <see cref="CheeseStorage.ResetLastLevel"/>) and the map opens,
        /// so its hints can be seen again from its start; a game of a lower level is saved and can be continued.
        /// </summary>
        void CheatResetLastLevel()
        {
            ShowMap();
            int level = storage.ResetLastLevel();
            RefreshMap();
            sound.Play(CheeseSound.Beep);
            StartCoroutine(Toast(string.Format(loc["level_reset"], level), null, mapScreen));
        }

        /// <summary>The next level opens as just opened (see <see cref="CheeseStorage.OpenNextLevel"/>); the map opens.</summary>
        void CheatOpenNextLevel()
        {
            ShowMap();
            int level = storage.OpenNextLevel();
            RefreshMap();
            sound.Play(level > 0 ? CheeseSound.Chime : CheeseSound.Beep, 2);
            StartCoroutine(Toast(level > 0 ? string.Format(loc["level_opened"], level) : loc["all_levels_open"], null, mapScreen));
        }

        /// <summary>The last open level is locked, the one before it is just opened (see <see cref="CheeseStorage.CloseLastLevel"/>).</summary>
        void CheatCloseLastLevel()
        {
            ShowMap();
            int level = storage.CloseLastLevel();
            RefreshMap();
            sound.Play(CheeseSound.Beep);
            StartCoroutine(Toast(level > 0 ? string.Format(loc["level_closed"], level) : loc["first_level_stays"], art.Lock, mapScreen));
        }

        void CheatFillCat()
        {
            Show(null);
            if (!playing || boardView.Busy) return;
            if (!session.CheatFillCat())
            {
                if (session.CatHere) StartCoroutine(Toast(string.Format(loc["cat_guarding"], session.CatMovesLeft), art.Cat));
                return;
            }
            sound.Play(CheeseSound.Chime, 6);
            RenderHud();
            storage.SaveGame(session);
        }

        void CheatEmptyCat()
        {
            Show(null);
            if (!playing || boardView.Busy || !session.CheatEmptyCat()) return;
            sound.Play(CheeseSound.Beep);
            lastScore = session.Score;
            RenderHud();
            storage.SaveGame(session);
        }

        void CheatAddPoints()
        {
            Show(null);
            if (!playing || boardView.Busy || !session.CheatAddPoints(CheeseRules.CatCost)) return;
            sound.Play(CheeseSound.Chime, 6);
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
            // Rules and Settings show only their icons (no text to squeeze in); Lobby keeps its text, as rule 9 asks
            CheeseUi.RowGroup(row.gameObject, 24f).childForceExpandWidth = false;
            IconButton(row, "rules", () => OpenRules(null)).Size(124f, 200f, 0f);
            IconButton(row, "settings", () => OpenSettings(null)).Size(124f, 200f, 0f);
            LocButton(row, "lobby", false, () => AskQuit(null)).Size(124f, -1f, 1f);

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
            LocButton(row, "main_menu", false, ShowTitle, 40f);
            LocButton(row, "lobby", false, () => AskQuit(null), 40f);
            if (DebugTools)
            {
                // the level cheats (open, close, reset) work here too; the game cheats need a game in progress
                var debug = LocButton(s, "debug", false, () => Show(MapCheats), 28f);
                ((RectTransform)debug.transform).Place(0.06f, 0.962f, 0.31f, 0.993f);
            }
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
            if (mapGlow != null && mapScreen.gameObject.activeSelf) Pulse(mapGlow);
            if (catGlow != null && catGlow.gameObject.activeSelf && gameScreen.gameObject.activeSelf) Pulse(catGlow);
        }

        static void Pulse(Image glow)
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
            glow.rectTransform.localScale = Vector3.one * (0.9f + 0.15f * k);
            var c = glow.color;
            c.a = 0.55f + 0.35f * k;
            glow.color = c;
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

            BuildCat(s);

            var area = fieldArea = CheeseUi.Rect("FieldArea", s).Place(0.04f, FieldTopWithCat, 0.96f, 0.875f);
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
            Btn(pause, "lobby", false, () => AskQuit(Pause));

            var settings = Sheet(o, Settings, "settings");
            soundButton = SettingRow(settings, "sound", () => loc[sound.Enabled ? "on" : "off"], ToggleSound, SoundIcon());
            SettingRow(settings, "language", () => loc["language_name"], SwitchLanguage, art.Icon("language"));
            Btn(settings, "rules", false, () => OpenRules(Settings));
            Btn(settings, "close", true, () => Show(settingsReturn));
            Bind(CheeseUi.Label(settings, "", 30f, CheeseArt.InkDim, TextAlignmentOptions.Center),
                () => $"{loc["version"]} {CheeseVersion.Display}");

            // four pages: 1 — rules 1–5 and the swipe picture; 2 — rules 6–9 and the items with their points; 3 — the stone; 4 — the mouse and the cat
            var rules = Sheet(o, Rules, "rules");
            var page1 = RulesPage(rules, 0, "rules_text", 36f);
            // how items slide: a small field with grass and hay, arrows left / right / up / down
            CheeseUi.Picture(page1, "Swipe", art.RulesSwipe).Size(600f);
            RulesButtons(page1, 1, ("got_it", false, () => Show(rulesReturn)), ("rules_next", true, () => ShowRulesPage(1)));

            var page2 = RulesPage(rules, 1, "rules_text_2", 34f);
            var chain = CheeseUi.Rect("Chain", page2);
            CheeseUi.Column(chain.gameObject, 4f);
            for (int i = 1; i <= CheeseRules.CheeseLevel; i++)
            {
                int level = i;
                var line = CheeseUi.Rect("Item" + level, chain);
                var lh = CheeseUi.RowGroup(line.gameObject, 18f);
                lh.childForceExpandWidth = false;
                line.Size(72f);
                CheeseUi.Picture(line, "Icon", art.Item(level)).Size(72f, 72f, 0f);
                Bind(CheeseUi.Label(line, "", 32f, CheeseArt.Ink, TextAlignmentOptions.Left), () =>
                {
                    string from = level == 1 ? loc["chain_first"]
                        : $"2 × {loc.ItemName(level - 1).ToLower()}{(level == CheeseRules.CheeseLevel ? loc["chain_last"] : "")}";
                    return $"<b>{loc.ItemName(level)}</b>\n<size=24><color=#6e5a45>{from}</color></size>";
                }).Size(72f, -1f, 1f);
                CheeseUi.Label(line, level > 1 ? "+" + CheeseRules.PointsForMerge(level - 1) : "", 34f,
                    CheeseArt.CheeseDeep, TextAlignmentOptions.Right, true).Size(72f, 150f, 0f);
            }
            RulesButtons(page2, 2, ("rules_back", false, () => ShowRulesPage(0)), ("rules_next", true, () => ShowRulesPage(2)));

            var page3 = PicturePage(rules, 2, "rules_text_3", art.Stone);
            RulesButtons(page3, 3, ("rules_back", false, () => ShowRulesPage(1)), ("rules_next", true, () => ShowRulesPage(3)));
            var page4 = PicturePage(rules, 3, "rules_text_4", art.MouseRun, art.Cat);
            RulesButtons(page4, 4, ("rules_back", false, () => ShowRulesPage(2)), ("got_it", true, () => Show(rulesReturn)));

            var confirm = Sheet(o, Confirm, "confirm_title");
            Bind(CheeseUi.Label(confirm, "", 40f, CheeseArt.InkDim, TextAlignmentOptions.Left), "confirm_text");
            Btn(confirm, "confirm_yes", true, () => confirmAction?.Invoke());
            Btn(confirm, "cancel", false, () => Show(confirmReturn));

            // asked by every Lobby button before leaving for the GC26 menu
            var quit = Sheet(o, Quit, "quit_title");
            Btn(quit, "yes", true, () =>
            {
                Show(null);
                ExitToMenu(lastScore);
            });
            Btn(quit, "no", false, () => Show(quitReturn));

            var replay = Sheet(o, Replay, null);
            replayTitle = replay.GetChild(0).GetComponent<TextMeshProUGUI>(); // filled in FillReplay
            replayText = CheeseUi.Label(replay, "", 40f, CheeseArt.InkDim, TextAlignmentOptions.Left);
            Btn(replay, "play_again", true, () => StartLevel(replayLevel));
            Btn(replay, "cancel", false, () => Show(null));

            // after a won level, over the finished field
            var win = Sheet(o, Win, "win_title");
            win.GetChild(0).GetComponent<TextMeshProUGUI>().alignment = TextAlignmentOptions.Center;
            CheeseUi.Picture(win, "Cheese", art.Item(CheeseRules.CheeseLevel)).Size(200f);
            winText = CheeseUi.Label(win, "", 40f, CheeseArt.InkDim, TextAlignmentOptions.Center);
            Btn(win, "continue", true, ContinueAfterWin);
            Btn(win, "to_menu", false, ShowTitle);

            // hints at the start of the first level with the mouse (ShowMouseIntro fills them)
            var intro = Sheet(o, MouseIntro, null);
            intro.GetChild(0).gameObject.SetActive(false); // no title: the hint itself is the message
            mouseIntroPicture = CheeseUi.Picture(intro, "Picture", art.MouseRun);
            mouseIntroPicture.Size(220f);
            mouseIntroText = CheeseUi.Label(intro, "", 52f, CheeseArt.Ink, TextAlignmentOptions.Center);
            mouseIntroCount = CheeseUi.Label(intro, "", 34f, CheeseArt.InkDim, TextAlignmentOptions.Center, true);
            mouseIntroNext = LocButton(intro, "rules_next", true, () => ShowMouseIntro(mouseIntroPage + 1));
            mouseIntroNext.Size(124f);
            mouseIntroDone = LocButton(intro, "got_it", true, CloseMouseIntro);
            mouseIntroDone.Size(124f);

            if (DebugTools)
            {
                var cheats = Sheet(o, Cheats, "debug_title");
                Btn(cheats, "cheat_cheese", true, CheatAddCheese);
                Btn(cheats, "cheat_last_move", false, CheatLastMove);
                Btn(cheats, "cheat_points", false, CheatAddPoints);
                Btn(cheats, "cheat_fill_cat", false, CheatFillCat);
                Btn(cheats, "cheat_empty_cat", false, CheatEmptyCat);
                Btn(cheats, "cheat_level_hints", false, CheatLevelHints);
                Btn(cheats, "cheat_open_next", false, CheatOpenNextLevel);
                Btn(cheats, "cheat_close_last", false, CheatCloseLastLevel);
                Btn(cheats, "cheat_reset_last", false, CheatResetLastLevel);
                Btn(cheats, "cheat_reset_all", false, CheatResetAll);
                Btn(cheats, "close", false, () => Show(null));

                // on the level map: only the cheats that change the levels
                var mapCheats = Sheet(o, MapCheats, "debug_title");
                Btn(mapCheats, "cheat_open_next", false, CheatOpenNextLevel);
                Btn(mapCheats, "cheat_close_last", false, CheatCloseLastLevel);
                Btn(mapCheats, "cheat_reset_last", false, CheatResetLastLevel);
                Btn(mapCheats, "cheat_reset_all", false, CheatResetAll);
                Btn(mapCheats, "close", true, () => Show(null));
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
