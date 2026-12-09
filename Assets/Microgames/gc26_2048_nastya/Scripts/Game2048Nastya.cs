using System;
using GC26.Core;
using UnityEngine;

namespace GC26._2048Nastya
{
    /// <summary>
    /// Entry point (IMicrogame) and game loop (TDD 5): input → model → view, plus overlays and saves.
    /// The only class that talks to both the model and the view.
    /// </summary>
    public class Game2048Nastya : MonoBehaviour, IMicrogame
    {
        public const string Id = "gc26_2048_nastya";
        public const int BoardSize = Board2048.DefaultSize;

        /// <summary>
        /// Layout version of the entry scene. ColoursBuilder2048 stamps it into the scene; bump it whenever the
        /// builder adds or rewires objects, and the editor rebuilds an older scene by itself.
        /// </summary>
        public const int SceneVersion = 24;

        /// <summary>Shown in the start menu: major.minor.build, the build being <see cref="SceneVersion"/>.</summary>
        public static readonly string Version = "1.0." + SceneVersion;

        /// <summary>T59: phones default to 30 FPS; the game asks for 60 while it runs and restores the old value.</summary>
        public const int TargetFrameRate = 60;

        /// <summary>Tests only: set before the scene loads so the player's real save is never touched.</summary>
        public static SaveStore2048 TestSaveStore;

        /// <summary>Tests only: start playing at once, without the splash screen and the start menu.</summary>
        public static bool TestSkipSplash;

        [SerializeField] Theme2048 theme;
        [Tooltip("The Themes screen, button by button; the first one is the default")]
        [SerializeField] Theme2048[] themes;
        [SerializeField] BoardView2048 boardView;
        [SerializeField] Hud2048 hud;
        [SerializeField] Overlays2048 overlays;
        [SerializeField] Input2048 input;
        [SerializeField] Sfx2048 sfx;
        [SerializeField] Splash2048 splash;

        [Header("Standalone only (disabled when the shell has its own camera)")]
        [SerializeField] Camera ownCamera;
        [SerializeField] Canvas canvas;

        [SerializeField, HideInInspector] int sceneVersion; // written by ColoursBuilder2048

        Action<int> _exit;
        bool _started;
        bool _exited;
        GameState2048 _state;
        TileSpawner2048 _spawner;
        SaveStore2048 _save;
        readonly MoveResult2048 _result = new MoveResult2048();
        Direction2048? _buffered;
        Action _onMoveShown;
        int _previousFrameRate;
        bool _frameRateSet;
        RuneFx2048 _runeFx;
        float _autoplayWait;

        /// <summary>What a tap on the board does now: a rune waits for the player to pick a tile or a cell; moves wait too.</summary>
        enum Pick { None, Transform, MoveTile, MoveTarget }
        Pick _pick;
        int _moveFromX, _moveFromY;
        readonly MoveResult2048 _runeResult = new MoveResult2048(); // the raised tile pops like a merge

        /// <summary>Seconds between the moves the rune plays by itself (after each move's animation).</summary>
        public const float AutoplayPause = 0.1f;

        public GameState2048 State => _state;

        /// <summary>The game is on screen and accepts moves: no overlay, no dialog, not exited.</summary>
        public bool CanPlay => _state != null && !_exited && !overlays.IsOpen && !hud.IsConfirmOpen && !IsRunePlaying && _pick == Pick.None;

        /// <summary>The big rune animation is on screen.</summary>
        public bool IsRunePlaying => _runeFx != null && _runeFx.IsPlaying;

        // The key that skips the splash must not also play the first-launch tutorial (or skip it with Esc).
        bool SplashBlocking => splash != null && splash.IsBlocking;

        /// <summary>A saved game was loaded at this launch, so the start menu offers "Continue".</summary>
        bool _canContinue;

        /// <summary>Non-null while the hands-on tutorial runs; the real game waits untouched.</summary>
        Tutorial2048 _tutorial;
        public Tutorial2048 Tutorial => _tutorial;

        public void Begin(Action<int> exit)
        {
            if (overlays == null || boardView == null || hud == null || input == null)
            {
                Debug.LogError($"[{Id}] the scene is out of date. Stop Play mode, then in the top menu click " +
                               "GC26 → Colours (nastya) → Rebuild assets and scene, and press Play again.");
                enabled = false;
                return;
            }

            _started = true;
            _exit = exit;
            _onMoveShown = OnMoveShown; // one delegate for every move, no allocation per move
            UseShellCamera();
            SetFrameRate();

            _spawner = new TileSpawner2048(new System.Random()) { Helpful = true }; // the classic 4x4 gets help
            _save = TestSaveStore ?? SaveStore2048.ForGame();
            boardView.Build(_save.Level, theme);
            _runeFx = RuneFx2048.Create(overlays.transform.parent);
            ApplySound();

            hud.PauseClicked += Pause;
            hud.NewGameClicked += OnNewGameRequested;
            hud.UndoClicked += Undo;
            hud.ExitClicked += AskLeave;
            hud.SoundClicked += ToggleSound;
            boardView.CellClicked += PickTile;
            overlays.KeepGoingClicked += KeepGoing;
            overlays.TryAgainClicked += StartNewGame;
            overlays.ResumeClicked += Resume;
            overlays.NewGameClicked += OnOverlayNewGame;
            overlays.ToMenuClicked += OnToMenuClicked;
            overlays.SoundClicked += ToggleSound;
            overlays.MenuNewGameClicked += MenuNewGame;
            overlays.ContinueClicked += Continue;
            overlays.TutorialClicked += StartTutorial;
            overlays.GoalClosed += FinishTutorial;
            overlays.ThemeClicked += ChooseTheme;
            overlays.RuneThemeClicked += ChooseRuneTheme;
            overlays.LevelClicked += ChooseLevel;
            overlays.QuitClicked += AskQuit;
            overlays.DebugAlmostWinClicked += DebugAlmostWin;
            overlays.DebugAlmostOverClicked += DebugAlmostGameOver;
            overlays.DebugResetClicked += AskResetProgress;
            input.Moved += OnMoveInput;
            input.PausePressed += Pause;
            input.NewGamePressed += OnNewGameRequested;
            input.UndoPressed += Undo;

            LoadOrStartGame();
        }

        void Start()
        {
            // Scene opened on its own (no shell): run for testing.
            if (!_started && !MicrogameRunner.IsRunning)
                Begin(StandaloneExit);
        }

        /// <summary>
        /// Without the shell, "To menu" acts like closing and launching the game again:
        /// the saved game is loaded back, so resuming (T44) can be checked in the editor.
        /// </summary>
        void StandaloneExit(int score)
        {
            Debug.Log($"[{Id}] exit, score = {score} (standalone: launching again from the save)");
            _exit = StandaloneExit;
            _exited = false;
            LoadOrStartGame();
        }

        void OnDisable() => RestoreFrameRate();

        void OnDestroy()
        {
            RestoreFrameRate();
            if (!_started) return;
            // Any of these may already be gone (or never assigned in an old scene): never throw here.
            if (hud != null)
            {
                hud.PauseClicked -= Pause;
                hud.NewGameClicked -= OnNewGameRequested;
                hud.UndoClicked -= Undo;
                hud.ExitClicked -= AskLeave;
                hud.SoundClicked -= ToggleSound;
            }
            if (boardView != null) boardView.CellClicked -= PickTile;
            if (overlays != null)
            {
                overlays.KeepGoingClicked -= KeepGoing;
                overlays.TryAgainClicked -= StartNewGame;
                overlays.ResumeClicked -= Resume;
                overlays.NewGameClicked -= OnOverlayNewGame;
                overlays.ToMenuClicked -= OnToMenuClicked;
                overlays.SoundClicked -= ToggleSound;
                overlays.MenuNewGameClicked -= MenuNewGame;
                overlays.ContinueClicked -= Continue;
                overlays.TutorialClicked -= StartTutorial;
                overlays.GoalClosed -= FinishTutorial;
                overlays.ThemeClicked -= ChooseTheme;
                overlays.RuneThemeClicked -= ChooseRuneTheme;
                overlays.LevelClicked -= ChooseLevel;
                overlays.QuitClicked -= AskQuit;
                overlays.DebugAlmostWinClicked -= DebugAlmostWin;
                overlays.DebugAlmostOverClicked -= DebugAlmostGameOver;
                overlays.DebugResetClicked -= AskResetProgress;
            }
            if (input != null)
            {
                input.Moved -= OnMoveInput;
                input.PausePressed -= Pause;
                input.NewGamePressed -= OnNewGameRequested;
                input.UndoPressed -= Undo;
            }
        }

        // ---------- start ----------

        /// <summary>T44: continue the saved game, or start a new one when there is none (or it had ended).</summary>
        void LoadOrStartGame()
        {
            _tutorial = null;
            hud.ShowHint(false);
            overlays.HideAll();
            hud.CloseConfirm();
            _buffered = null;

            ApplyRuneTheme(SavedRuneTheme());
            ApplyTheme(SavedTheme());
            RefreshGems();
            overlays.SetUnlockedLevels(_save.UnlockedLevels);
            if (!_save.IsUnlocked(_save.Level)) _save.Level = Board2048.DefaultSize;
            var saved = _save.LoadGame(0); // with the best score of its own level
            if (saved != null && !_save.IsUnlocked(saved.Board.Size)) saved = null; // a level that is closed now
            _canContinue = saved != null;
            if (saved != null) Show(saved);
            else StartNewGame();

            if (TestSkipSplash) return;
            // GDD 4.0: the very first launch goes from the splash straight into the tutorial and then into the
            // first game; later launches open the start menu. Either waits under the splash, which fades out.
            if (_save.TutorialDone) overlays.ShowMenu(_canContinue, "v" + Version);
            else BeginTutorial(); // the very first launch: the first game starts with comments
            UpdateInput();
            if (splash != null) splash.Show();
        }

        /// <summary>"New Game" in the start menu: asks first when it would replace a saved game.</summary>
        public void MenuNewGame()
        {
            if (_canContinue && _state.Moves > 0) AskNewGame();
            else StartNewGame();
        }

        // ---------- hands-on tutorial (GDD 4.0.1) ----------

        /// <summary>
        /// "Tutorial" in the start menu: a new game with comments (it replaces a saved game, so it asks first).
        /// </summary>
        public void StartTutorial()
        {
            if (overlays.Open != Overlays2048.Kind.Menu && overlays.Open != Overlays2048.Kind.Settings) return;
            if (_canContinue && _state.Moves > 0)
                hud.ShowConfirm("Start the tutorial?", "It starts a new game. The current game will be lost.", "Start",
                    StartTutorialGame);
            else
                StartTutorialGame();
        }

        void StartTutorialGame()
        {
            _save.Level = Board2048.DefaultSize; // the tutorial always teaches the classic 4×4
            StartNewGame();
            BeginTutorial();
        }

        /// <summary>The game on the board goes on as usual; only the comments under the board are added.</summary>
        void BeginTutorial()
        {
            overlays.HideAll();
            _tutorial = new Tutorial2048();
            hud.ShowHint(true, _tutorial.Text);
            UpdateInput();
        }

        /// <summary>After each valid move: the next comment, and at the end the "Make 2048!" window.</summary>
        void AdvanceTutorial()
        {
            if (_tutorial == null || !_tutorial.OnValidMove(_result)) return;
            if (!_tutorial.ReachedGoal)
            {
                hud.ShowHint(true, _tutorial.Text);
                return;
            }
            _buffered = null;
            hud.ShowHint(false);
            overlays.ShowGoal();
            UpdateInput();
        }

        /// <summary>"Let's Go" on the "Make 2048!" window: the tutorial is over, the player is on their own.</summary>
        public void FinishTutorial()
        {
            if (_tutorial == null) return;
            _tutorial = null;
            hud.ShowHint(false);
            _save.TutorialDone = true;
            if (overlays.Open == Overlays2048.Kind.Goal) overlays.HideAll();
            UpdateInput();
        }

        /// <summary>"Continue" in the start menu: the saved game is already on the board.</summary>
        public void Continue()
        {
            if (overlays.Open != Overlays2048.Kind.Menu || !_canContinue) return;
            overlays.HideAll();
            UpdateInput();
        }

        /// <summary>A new game on the board size of the chosen level (<see cref="SaveStore2048.Level"/>).</summary>
        public void StartNewGame()
        {
            int size = _save.Level;
            int best = _save.LoadBest(size);
            if (_state != null && _state.Board.Size == size) best = Math.Max(best, _state.Best);
            Show(GameState2048.NewGame(_spawner, best, size));
            _save.SaveGame(_state);
        }

        void Show(GameState2048 state)
        {
            overlays.HideAll();
            hud.CloseConfirm();
            _buffered = null;
            _state = state;
            _pick = Pick.None;
            if (_tutorial == null) hud.ShowHint(false); // an old rune hint
            // The board on screen is the current level (a resumed 6×6 game makes 6×6 the level).
            int size = _state.Board.Size;
            _save.Level = size;
            overlays.SetSelectedLevel(Array.IndexOf(Levels2048.Sizes, size));
            boardView.Render(_state.Board); // drops a running animation first, so Build cannot finish it
            boardView.Build(size, theme);
            hud.SetScore(_state.Score, _state.Best);
            hud.SetUndoAvailable(_state.CanUndo);
            UpdateInput();
        }

        // ---------- moves ----------

        /// <summary>
        /// Input buffer (TDD 5.1, T32): during an animation one direction waits in <see cref="_buffered"/>.
        /// A second direction finishes the animation instantly, which plays the waiting one, and takes its place.
        /// So fast input never drops a move and the queue never holds more than one.
        /// </summary>
        public void OnMoveInput(Direction2048 dir)
        {
            if (!CanPlay || SplashBlocking || _state.AutoplayDue) return; // the rune plays, the player watches
            if (boardView.IsAnimating && _buffered.HasValue)
                boardView.FinishNow(); // plays the buffered move
            if (!CanPlay) return;      // that move may have opened the win or game over overlay
            if (boardView.IsAnimating) _buffered = dir;
            else Move(dir);
        }

        /// <summary>
        /// Plays one move right now (TDD 5.2): a running animation is finished first.
        /// Returns false for an invalid move (the board bumps). Public for tests.
        /// </summary>
        public bool Move(Direction2048 dir)
        {
            if (!CanPlay) return false;
            boardView.FinishNow();
            if (!CanPlay) return false;
            bool hadNewBest = _state.NewBest;
            if (!_state.TryMove(dir, _spawner, _result, out var spawned))
            {
                if (!_state.IsOver)
                {
                    boardView.Bump(dir);
                    if (sfx != null) sfx.Invalid();
                }
                return false;
            }

            hud.SetScore(_state.Score, _state.Best);
            hud.SetUndoAvailable(_state.CanUndo && !_state.IsOver && !_state.AutoplayDue);
            if (spawned is TileSpawn2048 s && Rune2048.IsRune(s.Tile.Value) && _tutorial == null)
                hud.ShowHint(true, RuneHint(s.Tile.Value, Rune2048.Count(_state.Board.Size)));
            if (Rune2048.MadeClash(_result) && _tutorial == null)
                hud.ShowHint(true, $"Different runes froze! Tap the ice to thaw it for {Rune2048.ThawPrice} points.");
            if (!hadNewBest && _state.NewBest) AddGems(Gems2048.NewBestReward); // once per game, play goes on
            _save.SaveGame(_state); // a finished game removes the save instead
            PlayMoveSound();
            boardView.Play(_result, spawned, _state.Board, _onMoveShown, _state.ExtraSpawn);
            return true;
        }

        /// <summary>Completes the current animation and drops the buffered move (pause, exit, tests).</summary>
        public void FinishAnimation()
        {
            _buffered = null;
            boardView.FinishNow();
        }

        /// <summary>TDD 5.2 step 7: runs after the move animation, then plays the buffered move, if any.</summary>
        void OnMoveShown()
        {
            AdvanceTutorial();
            if (overlays.Open == Overlays2048.Kind.Goal) return;
            if (Rune2048.Made(_result, Rune2048.Full) || Rune2048.Made(_result, Rune2048.Rune2Full) ||
                Rune2048.Made(_result, Rune2048.Rune3Full))
            {
                UseRune();
                return;
            }
            if (TryShowWin()) return;
            if (_state.IsOver)
            {
                ShowGameOver();
                return;
            }

            if (!_buffered.HasValue) return;
            var next = _buffered.Value;
            _buffered = null;
            Move(next);
        }

        /// <summary>
        /// The level is passed: T40 win overlay, once per game (game over, if it is also true, waits until
        /// "Keep going"), and the next level opens on the Levels screen.
        /// </summary>
        bool TryShowWin()
        {
            if (!_state.ShouldShowWin()) return false;
            _state.WonShown = true;
            _buffered = null;
            _save.SaveGame(_state);
            _save.UnlockAfter(_state.Board.Size);
            overlays.SetUnlockedLevels(_save.UnlockedLevels);
            if (_tutorial == null) hud.ShowHint(false);
            if (sfx != null) sfx.Win();
            overlays.ShowWin(_state.Goal);
            AddGems(Gems2048.WinReward(_state.Board.Size));
            UpdateInput();
            return true;
        }

        // ---------- the runes (levels 1 and 2, Rune2048) ----------

        /// <summary>The line under the board when rune parts appear; <paramref name="runes"/> is the level's rune count.</summary>
        static string RuneHint(int part, int runes) => (part, runes) switch
        {
            (Rune2048.Part1, 1) => "A rune part! Join the rune parts in the order they appear.",
            (Rune2048.Part2, 1) => "The second rune part! Join it with the first one.",
            (Rune2048.Part3, 1) => "The last rune part! Join it to the first two to finish the rune.",
            (Rune2048.Part1, _) => "A part of the rune of completion! Join rune parts in the order they appear.",
            (Rune2048.Part2, _) => "The rune of transformation comes too! Join parts only with their own rune: mixed runes freeze.",
            (Rune2048.Part3, _) => "The last part of the rune of completion, and a new part of the rune of transformation!",
            (Rune2048.Rune2Part3, 2) => "The last part of the rune of transformation!",
            (Rune2048.Rune2Part3, _) => "The last part of the rune of transformation, and the rune of movement comes!",
            (Rune2048.Rune3Part2, _) => "The second part of the rune of movement!",
            _ => "The last part of the rune of movement!",
        };

        /// <summary>A rune is whole: it leaves the board and glows over the whole screen (several: one after the other).</summary>
        void UseRune()
        {
            _buffered = null;
            Action next = AfterRune;
            for (int rune = 2; rune >= 0; rune--) // the big runes play I, II, III: build the chain from the end
            {
                if (!Rune2048.Made(_result, Rune2048.FullOf(rune))) continue;
                var after = next;
                int r = rune;
                next = () => _runeFx.Play(r, after);
            }
            _state.RemoveFullRunes();
            _state.Undo = null; // undo would bring the parts back
            hud.SetUndoAvailable(false);
            boardView.Render(_state.Board);
            _save.SaveGame(_state);
            hud.ShowHint(false);
            if (sfx != null) sfx.Win();
            next();
            UpdateInput();
        }

        /// <summary>
        /// After the big rune: the level may be passed now; level 1 plays itself to the goal (rune I, completion).
        /// Levels 2 and 3 wait until all their runes are whole, then offer them one by one, each with yes or no:
        /// III, movement (level 3) → II, transformation → I, completion. So every combination of the rune table can be
        /// played: for example I + III = move a tile and win, II + III = move and raise a tile.
        /// </summary>
        void AfterRune()
        {
            UpdateInput();
            if (TryShowWin()) return;
            if (_state.AutoplayDue) hud.ShowHint(true, $"The rune of completion plays to {_state.Goal} for you!");
            else if (_state.RuneMissing) hud.ShowHint(true, "A rune is whole! Now finish the others.");
            else if (!_state.RuneApplied && _state.Board.MaxValue() < _state.Goal)
            {
                if (Rune2048.Count(_state.Board.Size) >= 3) AskMove();
                else AskTransform();
            }
        }

        void AskMove() =>
            hud.ShowConfirm("Use the rune of movement?", "Tap a tile, then an empty cell: the tile jumps there.",
                "Use", () => StartPicking(Pick.MoveTile, "Tap the tile to move."), AskTransform);

        void AskTransform() =>
            hud.ShowConfirm("Use the rune of transformation?", "Tap a tile and it becomes the next number: 8 becomes 16, 32 becomes 64.",
                "Use", () => StartPicking(Pick.Transform, "Tap a tile to raise it to the next number."), AskCompletion);

        void StartPicking(Pick pick, string hint)
        {
            _pick = pick;
            hud.ShowHint(true, hint);
        }

        /// <summary>
        /// A tap on cell (x, y) while a rune waits. Transformation: that number becomes the next one and pops.
        /// Movement: first the tile (it is lifted; another tile changes the choice), then an empty cell (it slides there).
        /// Taps that fit nothing are ignored. Public for tests.
        /// </summary>
        public void PickTile(int x, int y)
        {
            if (_pick == Pick.None)
            {
                AskThaw(x, y);
                return;
            }
            if (_exited || overlays.IsOpen || hud.IsConfirmOpen || boardView.IsAnimating) return;
            bool empty = _state.Board.IsEmpty(x, y);
            switch (_pick)
            {
                case Pick.Transform:
                    var raised = _state.UseTransformRune(x, y);
                    if (raised == null) return;
                    if (sfx != null) sfx.Merge(raised.Value.Value);
                    _runeResult.Clear();
                    _runeResult.Merges.Add(new TileMerge2048(0, 0, raised.Value, x, y));
                    FinishPicking(AfterTransform);
                    return;

                case Pick.MoveTile:
                case Pick.MoveTarget when !empty:
                    if (empty) return;
                    boardView.Drop();
                    boardView.Lift(x, y);
                    _moveFromX = x;
                    _moveFromY = y;
                    StartPicking(Pick.MoveTarget, "Now tap an empty cell.");
                    return;

                case Pick.MoveTarget:
                    var id = _state.Board.Get(_moveFromX, _moveFromY)?.Id ?? 0;
                    if (!_state.UseMoveRune(_moveFromX, _moveFromY, x, y)) return;
                    if (sfx != null) sfx.Slide();
                    _runeResult.Clear();
                    _runeResult.Moves.Add(new TileMove2048(id, _moveFromX, _moveFromY, x, y));
                    FinishPicking(AskTransform);
                    return;
            }
        }

        /// <summary>A tap on a frozen tile (two runes clashed): offers to thaw it for <see cref="Rune2048.ThawPrice"/> points.</summary>
        void AskThaw(int x, int y)
        {
            if (!CanPlay || SplashBlocking || boardView.IsAnimating || _state.AutoplayDue) return;
            if (!(_state.Board.Get(x, y) is Tile2048 t) || !Rune2048.IsClash(t.Value)) return;
            if (_state.Score < Rune2048.ThawPrice)
                hud.ShowConfirm("Not enough points", $"A thaw costs {Rune2048.ThawPrice} points. You have {_state.Score}.", "OK", null);
            else
                hud.ShowConfirm("Thaw the runes?", $"It costs {Rune2048.ThawPrice} points. The two parts come back apart from each other.",
                    "Thaw", () => Thaw(x, y));
        }

        void Thaw(int x, int y)
        {
            if (!_state.Thaw(x, y, _spawner, out var first, out var second))
            {
                hud.ShowConfirm("No room", "The parts need two free cells apart from each other. Make some room first.", "OK", null);
                return;
            }
            hud.SetScore(_state.Score, _state.Best);
            hud.SetUndoAvailable(false);
            if (_tutorial == null) hud.ShowHint(false);
            _save.SaveGame(_state);
            if (sfx != null) sfx.Slide();
            _runeResult.Clear();
            _runeResult.Moved = true;
            boardView.Play(_runeResult, first, _state.Board, () => { if (_state.IsOver) ShowGameOver(); }, second);
        }

        /// <summary>The rune did its work on the board: save, animate, then <paramref name="next"/>.</summary>
        void FinishPicking(Action next)
        {
            _pick = Pick.None;
            hud.ShowHint(false);
            hud.SetUndoAvailable(false);
            _save.SaveGame(_state);
            _runeResult.Moved = true;
            boardView.Play(_runeResult, null, _state.Board, next);
        }

        /// <summary>Esc / Back while a tile is to be picked: that rune is not used, the next one is offered.</summary>
        void CancelPicking()
        {
            bool moving = _pick != Pick.Transform;
            _pick = Pick.None;
            boardView.Drop();
            hud.ShowHint(false);
            if (moving) AskTransform();
            else AskCompletion();
        }

        void AfterTransform()
        {
            if (TryShowWin()) return; // the raised tile may be the goal
            AskCompletion();
        }

        void AskCompletion()
        {
            if (_state.RuneApplied || _state.Board.MaxValue() >= _state.Goal) return;
            hud.ShowConfirm("Use the rune of completion?", $"It plays the game to {_state.Goal} for you. Or finish it yourself.",
                "Use", ApplyRune);
        }

        /// <summary>"Use" on the rune of completion: from now on the rune plays the moves (<see cref="Update"/>).</summary>
        void ApplyRune()
        {
            _state.RuneApplied = true;
            _save.SaveGame(_state);
            hud.SetUndoAvailable(false);
            hud.ShowHint(true, $"The rune of completion plays to {_state.Goal} for you!");
        }

        /// <summary>While the rune plays (<see cref="GameState2048.AutoplayDue"/>), one move after another by itself.</summary>
        void Update()
        {
            if (!_started || !CanPlay || SplashBlocking || boardView.IsAnimating || !_state.AutoplayDue) return;
            _autoplayWait += Time.unscaledDeltaTime;
            if (_autoplayWait < AutoplayPause) return;
            _autoplayWait = 0f;
            var dir = Rune2048.AutoMove(_state.Board);
            if (dir.HasValue) Move(dir.Value);
        }

        void ShowGameOver()
        {
            _buffered = null;
            _save.Flush();
            if (sfx != null) sfx.Lose();
            overlays.ShowGameOver(_state.Score, _state.Best);
            UpdateInput();
        }

        /// <summary>
        /// T54: U or the Undo button. One step only; a new game or a resumed game has nothing to undo.
        /// The first undo of a game is free; later ones cost <see cref="Gems2048.UndoPrice"/> and ask first.
        /// </summary>
        public void Undo()
        {
            if (!CanPlay || !_state.CanUndo || _state.AutoplayDue) return;
            if (_state.Undos == 0) { DoUndo(); return; }
            int gems = _save.Gems;
            if (gems < Gems2048.UndoPrice)
                hud.ShowConfirm("Not enough gems", $"An undo costs {Gems2048.UndoPrice} gem. You have {gems}.", "OK", null);
            else
                hud.ShowConfirm("Undo for 1 gem?", $"You have {gems} gems.", "Undo", PaidUndo);
        }

        void PaidUndo()
        {
            if (_save.Gems < Gems2048.UndoPrice) return;
            if (DoUndo()) _save.Gems -= Gems2048.UndoPrice;
        }

        bool DoUndo()
        {
            if (!CanPlay) return false;
            FinishAnimation();
            if (!CanPlay || !_state.TryUndo()) return false;
            _state.Undos++;
            boardView.Render(_state.Board);
            hud.SetScore(_state.Score, _state.Best);
            hud.SetUndoAvailable(false);
            _save.SaveGame(_state);
            return true;
        }

        // ---------- gems ----------

        /// <summary>Adds gems and floats "+N gems" up the screen (win, or the moment the best score is beaten).</summary>
        void AddGems(int amount)
        {
            if (amount <= 0) return;
            _save.Gems += amount;
            overlays.ShowGemsGained(amount);
            RefreshGems();
        }

        /// <summary>The counter in the start menu and the prices on the Themes screen.</summary>
        void RefreshGems()
        {
            overlays.SetGems(_save.Gems);
            if (themes == null) return;
            for (int i = 0; i < themes.Length; i++)
            {
                if (themes[i] == null) continue;
                string name = themes[i].displayName;
                int price = Gems2048.ThemePrice(name);
                overlays.SetThemePrice(i, name, IsOwned(name) ? 0 : price);
            }
            for (int i = 0; i < RuneThemes2048.Names.Length; i++)
            {
                string name = RuneThemes2048.Names[i];
                overlays.SetRuneThemePrice(i, name, IsOwned(name) ? 0 : Gems2048.ThemePrice(name));
            }
        }

        bool IsOwned(string themeName) => Gems2048.ThemePrice(themeName) == 0 || _save.OwnsTheme(themeName);

        // ---------- overlays and dialogs ----------

        void OnNewGameRequested()
        {
            if (_state == null || _exited || overlays.IsOpen) return;
            // Ask only when there is progress to lose (GDD 3).
            if (_state.Moves > 0 && !_state.IsOver)
                AskNewGame();
            else
                StartNewGame();
        }

        void OnOverlayNewGame()
        {
            var from = overlays.Open;
            overlays.HideAll();
            UpdateInput();
            if (from == Overlays2048.Kind.Win) StartNewGame(); // the overlay itself was the choice
            else OnNewGameRequested();                           // from pause: confirm if progress would be lost
        }

        /// <summary>T40: "Keep going" closes the win overlay; the game continues with no limit.</summary>
        public void KeepGoing()
        {
            if (overlays.Open != Overlays2048.Kind.Win) return;
            overlays.HideAll();
            if (_state.IsOver) ShowGameOver();
            else UpdateInput();
        }

        /// <summary>
        /// T42: Esc, the phone's Back button or the Pause button. Closes a dialog first, steps back from the settings
        /// and the debug menu, asks to quit in the start menu, and otherwise toggles the pause menu.
        /// </summary>
        public void Pause()
        {
            if (_state == null || _exited || SplashBlocking || IsRunePlaying) return;
            if (hud.IsConfirmOpen) { hud.Decline(); return; }
            if (_pick != Pick.None) { CancelPicking(); return; }
            if (overlays.Open == Overlays2048.Kind.Pause) { Resume(); return; }
            // Esc, and the phone's Back button (it arrives as Esc), step back through the screens.
            switch (overlays.Open)
            {
                case Overlays2048.Kind.Settings: overlays.BackToMenu(); return;
                case Overlays2048.Kind.Debug: overlays.ShowSettings(); return;
                case Overlays2048.Kind.Themes: overlays.ShowSettings(); return;
                case Overlays2048.Kind.Levels: overlays.BackToMenu(); return;
                case Overlays2048.Kind.Menu: AskQuit(); return;
            }
            if (overlays.IsOpen) return; // win / game over have their own buttons

            FinishAnimation();
            if (overlays.IsOpen) return; // the finished move opened the win or game over overlay
            overlays.ShowPause();
            _save.SaveGame(_state);
            _save.Flush();
            UpdateInput();
        }

        public void Resume()
        {
            if (overlays.Open != Overlays2048.Kind.Pause) return;
            overlays.HideAll();
            UpdateInput();
        }

        /// <summary>Moves, N and U are ignored while an overlay is open; Esc keeps working. Time.timeScale is never touched.</summary>
        void UpdateInput()
        {
            input.GameplayEnabled = !_exited && !overlays.IsOpen;
        }

        // ---------- sound (T52, T53) ----------

        void PlayMoveSound()
        {
            if (sfx == null) return;
            int biggest = 0;
            foreach (var merge in _result.Merges)
                if (merge.NewTile.Value > biggest) biggest = merge.NewTile.Value;
            if (biggest > 0) sfx.Merge(biggest);
            else sfx.Slide();
        }

        /// <summary>T53: the headphones in the bottom-right corner of the board, or the settings; saved at once.</summary>
        public void ToggleSound()
        {
            _save.SoundOn = !_save.SoundOn;
            ApplySound();
        }

        void ApplySound()
        {
            bool on = _save.SoundOn;
            if (sfx != null) sfx.Muted = !on;
            overlays.SetSound(on);
            hud.SetSound(on);
        }

        // ---------- "Are you sure?" (exam: leaving the game asks first) ----------

        void AskNewGame() =>
            hud.ShowConfirm("Start a new game?", "The current game will be lost.", "New Game", StartNewGame);

        /// <summary>The door icon in the start menu.</summary>
        public void AskQuit() =>
            hud.ShowConfirm("Quit the game?", "Are you sure? Your game is saved.", "Quit", Quit);

        /// <summary>"To Menu" in the pause menu asks first; on game over there is nothing to lose.</summary>
        public void OnToMenuClicked()
        {
            if (overlays.Open == Overlays2048.Kind.Pause) ConfirmLeave();
            else ExitToMenu();
        }

        /// <summary>The door icon in the bottom-left corner of the game screen: back to the menu, asking first.</summary>
        public void AskLeave()
        {
            if (_state == null || _exited || SplashBlocking || overlays.IsOpen || hud.IsConfirmOpen) return;
            ConfirmLeave();
        }

        void ConfirmLeave() =>
            hud.ShowConfirm("Leave the game?", "Are you sure? Your game is saved.", "To Menu", ExitToMenu);

        /// <summary>Inside the shell: back to the GC26 menu. Standalone build: closes the app.</summary>
        void Quit()
        {
            if (MicrogameRunner.IsRunning) { ExitToMenu(); return; }
            SaveNow();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- themes (GDD 5.4) ----------

        public Theme2048 Theme => theme;

        /// <summary>
        /// A button in the Themes screen: the whole game takes that theme at once, it is remembered, and the
        /// player goes back to the start menu to see it.
        /// </summary>
        public void ChooseTheme(int index)
        {
            if (themes == null || index < 0 || index >= themes.Length || themes[index] == null) return;
            string name = themes[index].displayName;
            if (!IsOwned(name))
            {
                int price = Gems2048.ThemePrice(name), gems = _save.Gems;
                if (gems < price)
                    hud.ShowConfirm("Not enough gems", $"{name} costs {price} gems. You have {gems}.", "OK", null);
                else
                    hud.ShowConfirm($"Buy {name}?", $"It costs {price} gems. You have {gems}.", "Buy", () => BuyTheme(index));
                return;
            }
            _save.ThemeName = name;
            ApplyTheme(themes[index]);
            overlays.BackToMenu();
        }

        void BuyTheme(int index)
        {
            string name = themes[index].displayName;
            int price = Gems2048.ThemePrice(name);
            if (_save.Gems < price) return;
            _save.Gems -= price;
            _save.SetOwnsTheme(name);
            RefreshGems();
            ChooseTheme(index);
        }

        /// <summary>A rune theme button in the Themes screen: bought first if it costs gems, then used and saved.</summary>
        public void ChooseRuneTheme(int index)
        {
            if (index < 0 || index >= RuneThemes2048.Names.Length) return;
            string name = RuneThemes2048.Names[index];
            if (!IsOwned(name))
            {
                int price = Gems2048.ThemePrice(name), gems = _save.Gems;
                if (gems < price)
                    hud.ShowConfirm("Not enough gems", $"{name} costs {price} gems. You have {gems}.", "OK", null);
                else
                    hud.ShowConfirm($"Buy {name}?", $"It costs {price} gems. You have {gems}.", "Buy", () => BuyRuneTheme(index));
                return;
            }
            _save.RuneThemeName = name;
            ApplyRuneTheme(index);
            overlays.BackToMenu();
        }

        void BuyRuneTheme(int index)
        {
            string name = RuneThemes2048.Names[index];
            int price = Gems2048.ThemePrice(name);
            if (_save.Gems < price) return;
            _save.Gems -= price;
            _save.SetOwnsTheme(name);
            RefreshGems();
            ChooseRuneTheme(index);
        }

        int SavedRuneTheme()
        {
            int i = Array.IndexOf(RuneThemes2048.Names, _save.RuneThemeName);
            return i >= 0 && IsOwned(RuneThemes2048.Names[i]) ? i : 0;
        }

        /// <summary>Rune tiles on the board take the rune theme's colours at once.</summary>
        void ApplyRuneTheme(int index)
        {
            RuneThemes2048.Use(index);
            if (theme != null) boardView.Retheme(theme);
            overlays.SetSelectedRuneTheme(RuneThemes2048.Current);
        }

        Theme2048 SavedTheme()
        {
            if (themes == null || themes.Length == 0) return theme;
            string name = _save.ThemeName;
            foreach (var t in themes)
                if (t != null && t.displayName == name && IsOwned(name)) return t;
            return themes[0];
        }

        /// <summary>
        /// Colours, glow and sounds of <paramref name="value"/>, everywhere: every tagged UI element, the camera,
        /// the board and its tiles, the title gradient, the sound effects and the frame on the chosen button.
        /// </summary>
        void ApplyTheme(Theme2048 value)
        {
            if (value == null) return;
            theme = value;
            if (ownCamera != null) ownCamera.backgroundColor = value.background;
            foreach (var tag in GetComponentsInChildren<ThemeColorTag2048>(true)) tag.Recolor(value);
            foreach (var gradient in GetComponentsInChildren<TextGradient2048>(true)) gradient.SetTheme(value);
            boardView.Retheme(value);
            if (sfx != null) sfx.Use(value);
            overlays.SetSelectedTheme(themes == null ? -1 : Array.IndexOf(themes, value));
        }

        // ---------- levels: 4×4, 6×6, 8×8 ----------

        /// <summary>
        /// A button in the Levels screen: a new game on that board starts at once. It replaces the game in
        /// progress, so it asks first when there is progress to lose.
        /// </summary>
        public void ChooseLevel(int index)
        {
            if (overlays.Open != Overlays2048.Kind.Levels || index < 0 || index >= Levels2048.Sizes.Length) return;
            if (!_save.IsUnlocked(Levels2048.Sizes[index])) return;
            int size = Levels2048.Sizes[index];
            if (_state != null && _state.Moves > 0 && !_state.IsOver)
                hud.ShowConfirm("Start a new game?", "The current game will be lost.", "New Game", () => PlayLevel(size));
            else
                PlayLevel(size);
        }

        void PlayLevel(int size)
        {
            _save.Level = size;
            StartNewGame();
        }

        // ---------- frame rate (rule 6: restore what we change) ----------

        void SetFrameRate()
        {
            if (_frameRateSet) return;
            _previousFrameRate = Application.targetFrameRate;
            Application.targetFrameRate = TargetFrameRate;
            _frameRateSet = true;
        }

        void RestoreFrameRate()
        {
            if (!_frameRateSet) return;
            Application.targetFrameRate = _previousFrameRate;
            _frameRateSet = false;
        }

        // ---------- debug menu (T55; Settings > Debug Menu, or right-click the component in Play mode) ----------

        /// <summary>Left makes 2048 and joins the last rune parts: the rune glows, then the level is passed.</summary>
        [ContextMenu("Debug: board one move from 2048 and the rune (press Left)")]
        public void DebugAlmostWin() => DebugSetBoard(new[]
        {
            1024, 1024, 0, 0,
            512, 256, 128, 64,
            Rune2048.Part12, Rune2048.Part3, 0, 0,
            2, 0, 0, 0,
        }, wonShown: false);

        /// <summary>Left joins the last rune parts with no 2048 yet: after the rune, the game plays itself to 2048.</summary>
        [ContextMenu("Debug: rune one move from whole, no 2048 (press Left)")]
        public void DebugAlmostRune() => DebugSetBoard(new[]
        {
            512, 256, 128, 64,
            Rune2048.Part12, Rune2048.Part3, 0, 0,
            8, 4, 2, 0,
            2, 0, 0, 0,
        }, wonShown: false);

        /// <summary>6×6, the rune of completion already whole: Left finishes the rune of transformation, then both are offered.</summary>
        [ContextMenu("Debug: 6x6, second rune one move from whole (press Left)")]
        public void DebugAlmostSecondRune()
        {
            DebugSetBoard(new[]
            {
                1024, 512, 256, 128, 64, 32,
                Rune2048.Rune2Part12, Rune2048.Rune2Part3, 0, 0, 0, 0,
                16, 8, 4, 2, 0, 0,
                0, 0, 0, 0, 0, 0,
                0, 0, 0, 0, 0, 0,
                2, 0, 0, 0, 0, 0,
            }, wonShown: false);
            _state.RuneDone = true;
            _save.SaveGame(_state);
        }

        /// <summary>8×8, runes I and II already whole: Left finishes rune III, then III, II and I are offered in turn.</summary>
        [ContextMenu("Debug: 8x8, rune of movement one move from whole (press Left)")]
        public void DebugAlmostThirdRune()
        {
            var values = new int[64];
            int[] top = { 2048, 1024, 512, 256, 128, 64, 32, 16 };
            Array.Copy(top, values, 8);
            values[8] = Rune2048.Rune3Part12;
            values[9] = Rune2048.Rune3Part3;
            values[16] = 8;
            values[17] = 4;
            values[56] = 2;
            DebugSetBoard(values, wonShown: false);
            _state.RuneDone = _state.Rune2Done = true;
            _save.SaveGame(_state);
        }

        /// <summary>6×6: Left joins parts of different runes, which ends the game.</summary>
        [ContextMenu("Debug: 6x6, runes one move from a clash (press Left)")]
        public void DebugAlmostClash() => DebugSetBoard(new[]
        {
            Rune2048.Part12, Rune2048.Rune2Part1, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0,
            2, 4, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0,
        }, wonShown: false);

        [ContextMenu("Debug: open every level")]
        public void DebugUnlockLevels()
        {
            _save.UnlockedLevels = Levels2048.Sizes.Length;
            overlays.SetUnlockedLevels(_save.UnlockedLevels);
        }

        [ContextMenu("Debug: board one move from game over (press Left)")]
        public void DebugAlmostGameOver() => DebugSetBoard(new[]
        {
            0, 8, 16, 8,
            32, 64, 32, 64,
            128, 256, 128, 256,
            512, 1024, 512, 1024,
        }, wonShown: _state != null && _state.WonShown);

        void DebugSetBoard(int[] values, bool wonShown)
        {
            if (!Application.isPlaying || _state == null) { Debug.LogWarning($"[{Id}] debug boards work in Play mode"); return; }
            FinishAnimation();
            int size = (int)Math.Round(Math.Sqrt(values.Length));
            // Every rune step done: no more parts come, and the runes are not whole yet.
            Show(new GameState2048(Board2048.FromValues(size, values), _state.Score, _state.Best, _state.Moves, wonShown)
                { RuneStep = Rune2048.Steps(size) });
            _save.SaveGame(_state);
        }

        /// <summary>Debug: deletes the saved game, best score and settings, then launches again (first launch).</summary>
        void AskResetProgress() =>
            hud.ShowConfirm("Reset all progress?", "The saved game, best score and settings will be deleted.", "Reset",
                ResetProgress);

        public void ResetProgress()
        {
            _save.DeleteAll();
            _state = null; // the best score must not come back from the old game
            ApplySound();
            LoadOrStartGame();
        }

        // ---------- shell ----------

        /// <summary>Inside the shell, render the canvas with the shell's camera and switch ours off (TDD 9).</summary>
        void UseShellCamera()
        {
            if (!MicrogameRunner.IsRunning || ownCamera == null) return;
            var shell = Camera.main;
            if (shell == null || shell == ownCamera) return;
            ownCamera.gameObject.SetActive(false);
            if (canvas != null) canvas.worldCamera = shell;
        }

        /// <summary>T46: "To menu" in the pause menu or on game over. Saves, then calls exit(score) exactly once.</summary>
        public void ExitToMenu()
        {
            if (_state == null || _exited) return;
            FinishAnimation();
            _exited = true;
            UpdateInput();
            _save.SaveGame(_state);
            _save.Flush();
            var exit = _exit;
            _exit = null;
            exit?.Invoke(_state.Score);
        }

        /// <summary>Phones may kill a game in the background without warning, so save when it goes there.</summary>
        void OnApplicationPause(bool paused)
        {
            if (paused) SaveNow();
        }

        void OnApplicationQuit() => SaveNow();

        void SaveNow()
        {
            if (!_started || _exited || _save == null) return;
            _save.SaveGame(_state);
            _save.Flush();
        }
    }
}
