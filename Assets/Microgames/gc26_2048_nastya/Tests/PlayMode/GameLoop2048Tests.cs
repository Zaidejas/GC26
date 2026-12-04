using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GC26._2048Nastya.Tests
{
    /// <summary>Opens the entry scene standalone and plays moves through Game2048Nastya.</summary>
    public class GameLoop2048Tests
    {
        const string ScenePath = "Assets/Microgames/gc26_2048_nastya/Scenes/gc26_2048_nastya_Main.unity";

        Scene _scene;
        string _saveFolder;
        SaveStore2048 _store;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            // A save of our own: the player's real game and best score are never touched.
            _saveFolder = Path.Combine(Path.GetTempPath(), "gc26_2048_nastya_playtests_" + Guid.NewGuid().ToString("N"));
            _store = new SaveStore2048(_saveFolder, "gc26_2048_nastya_playtest_");
            _store.DeleteAll();
            Game2048Nastya.TestSaveStore = _store;
            Game2048Nastya.TestSkipSplash = true; // tests play at once; the splash has its own test
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            _scene = SceneManager.GetSceneByPath(ScenePath);
            yield return null; // Start() → Begin()
            yield return null;
#else
            Assert.Ignore("Editor only");
            yield break;
#endif
        }

        [UnityTearDown]
        public IEnumerator UnloadScene()
        {
            if (_scene.IsValid() && _scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(_scene);
            Game2048Nastya.TestSaveStore = null;
            Game2048Nastya.TestSkipSplash = false;
            _store?.DeleteAll();
            if (_saveFolder != null && Directory.Exists(_saveFolder)) Directory.Delete(_saveFolder, true);
        }

        static Overlays2048 Overlays() => UnityEngine.Object.FindAnyObjectByType<Overlays2048>();

        static int ActiveTileViews() =>
            UnityEngine.Object.FindObjectsByType<TileView2048>(FindObjectsInactive.Exclude).Length;

        static int ModelTiles(GameState2048 s) => s.Board.ToValues().Count(v => v != 0);

        static BoardView2048 View() => UnityEngine.Object.FindAnyObjectByType<BoardView2048>();

        /// <summary>Same number of tiles, and every model tile has a view at its cell with its value and scale 1.</summary>
        static void AssertViewMatchesModel(Game2048Nastya game, string when)
        {
            var view = View();
            var tiles = UnityEngine.Object.FindObjectsByType<TileView2048>(FindObjectsInactive.Exclude);
            Assert.AreEqual(ModelTiles(game.State), tiles.Length, when);
            var board = game.State.Board;
            for (int y = 0; y < board.Size; y++)
            {
                for (int x = 0; x < board.Size; x++)
                {
                    if (!(board.Get(x, y) is Tile2048 tile)) continue;
                    var pos = view.CellPosition(x, y);
                    Assert.IsTrue(tiles.Any(t => t.Value == tile.Value
                                                 && (t.Rect.anchoredPosition - pos).sqrMagnitude < 0.01f
                                                 && t.Rect.localScale == Vector3.one),
                        $"{when}: tile {tile.Value} at ({x},{y})");
                }
            }
        }

        /// <summary>Replaces the board with a known one (row-major values, 0 = empty).</summary>
        static void SetBoard(Game2048Nastya game, params int[] values)
        {
            game.FinishAnimation();
            game.State.Board = Board2048.FromValues(4, values);
            game.State.IsOver = !game.State.Board.HasMoves();
            game.State.RuneStep = 3; // no rune part takes the place of the 2 or 4 the tests expect
            View().Render(game.State.Board);
        }

        static IEnumerator WaitRune(Game2048Nastya game, float timeout)
        {
            float start = Time.realtimeSinceStartup;
            while (game.IsRunePlaying && Time.realtimeSinceStartup - start < timeout)
                yield return null;
        }

        static IEnumerator WaitIdle(float timeout)
        {
            float start = Time.realtimeSinceStartup;
            while (View().IsAnimating && Time.realtimeSinceStartup - start < timeout)
                yield return null;
        }

        [UnityTest]
        public IEnumerator Standalone_StartsGameWithTwoTiles()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            Assert.IsNotNull(game, "Game2048Nastya in the scene");
            Assert.IsNotNull(game.State, "Begin() ran in standalone mode");
            Assert.AreEqual(2, ModelTiles(game.State));
            Assert.AreEqual(2, ActiveTileViews());
            Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude).Length);
            yield break;
        }

        [UnityTest]
        public IEnumerator Moves_KeepViewInSyncWithModel()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            var dirs = new[] { Direction2048.Left, Direction2048.Down, Direction2048.Right, Direction2048.Up };
            int valid = 0;
            for (int i = 0; i < 200 && !game.State.IsOver; i++)
            {
                if (game.Move(dirs[i % 4])) valid++;
                game.FinishAnimation();
                AssertViewMatchesModel(game, $"after move {i}");
                if (i % 20 == 0) yield return null;
            }
            Assert.Greater(valid, 10);
            Assert.AreEqual(valid, game.State.Moves);
        }

        [UnityTest]
        public IEnumerator NewGame_ResetsScoreKeepsBest()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            for (int i = 0; i < 60 && game.State.Score == 0; i++)
                game.Move((Direction2048)(i % 4));
            game.FinishAnimation();
            int best = game.State.Best;
            game.StartNewGame();
            Assert.AreEqual(0, game.State.Score);
            Assert.AreEqual(best, game.State.Best);
            Assert.AreEqual(2, ActiveTileViews());
            yield break;
        }

        [UnityTest]
        public IEnumerator ValidMove_Animates_AndFinishesWithinQuarterSecond()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            SetBoard(game,
                0, 0, 2, 2,
                0, 0, 0, 0,
                0, 0, 0, 4,
                0, 0, 0, 0);
            Assert.IsTrue(game.Move(Direction2048.Left));
            Assert.IsTrue(View().IsAnimating, "animation started");

            // Only "it ends": a background editor draws fewer frames, so wall-clock time is not reliable here.
            // The 0.25 s budget is checked from the theme in the EditMode test Theme_WholeMoveFitsInQuarterSecond.
            yield return WaitIdle(1f);
            Assert.IsFalse(View().IsAnimating);
            AssertViewMatchesModel(game, "after the animation");
        }

        [UnityTest]
        public IEnumerator InputDuringAnimation_BuffersOneMove()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            SetBoard(game,
                0, 0, 0, 2,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0);
            int moves = game.State.Moves;

            game.OnMoveInput(Direction2048.Left);  // plays at once
            Assert.AreEqual(moves + 1, game.State.Moves);
            Assert.IsTrue(View().IsAnimating);

            game.OnMoveInput(Direction2048.Right); // waits in the buffer
            Assert.AreEqual(moves + 1, game.State.Moves, "buffered, not played yet");

            game.OnMoveInput(Direction2048.Up);    // finishes the animation, plays Right, Up waits
            Assert.AreEqual(moves + 2, game.State.Moves, "the buffered move ran");
            Assert.IsTrue(View().IsAnimating);

            yield return WaitIdle(2f);
            Assert.IsFalse(View().IsAnimating, "the queue drains");
            AssertViewMatchesModel(game, "after the queue drained");
        }

        [UnityTest]
        public IEnumerator KeyMashing_NeverDesyncsTheView()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            for (int i = 0; i < 300 && !game.State.IsOver; i++)
            {
                game.OnMoveInput((Direction2048)((i * 7 + i / 3) % 4));
                if (i % 3 == 0) yield return null; // several inputs per frame, some frames apart
            }
            yield return WaitIdle(2f);
            Assert.IsFalse(View().IsAnimating);
            Assert.Greater(game.State.Moves, 10);
            AssertViewMatchesModel(game, "after mashing");
        }

        [UnityTest]
        public IEnumerator InvalidMove_BumpsBoardAndReturns()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            SetBoard(game,
                2, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0);
            var area = (RectTransform)View().transform.parent;
            var basePos = area.anchoredPosition;
            int moves = game.State.Moves;

            Assert.IsFalse(game.Move(Direction2048.Left));
            Assert.AreEqual(moves, game.State.Moves, "nothing changes");
            Assert.AreEqual(1, ActiveTileViews(), "nothing spawns");
            Assert.IsTrue(View().IsBumping);

            yield return new WaitForSecondsRealtime(0.2f);
            Assert.IsFalse(View().IsBumping);
            Assert.AreEqual(basePos, area.anchoredPosition, "the board comes back");
        }

        // ---------- M4: overlays, saves, exit ----------

        [UnityTest]
        public IEnumerator Win_ShowsOverlayOncePerGame()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            SetBoard(game,
                1024, 1024, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0);
            game.State.RuneDone = true; // level 1 is passed with 2048 and the rune
            Assert.IsTrue(game.Move(Direction2048.Left));
            yield return WaitIdle(1f);
            Assert.AreEqual(Overlays2048.Kind.Win, Overlays().Open);
            Assert.AreEqual(2, _store.UnlockedLevels, "passing 4x4 opens 6x6");
            Assert.IsFalse(game.Move(Direction2048.Right), "the overlay blocks moves");

            game.KeepGoing();
            Assert.IsFalse(Overlays().IsOpen);

            SetBoard(game,
                1024, 1024, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0);
            Assert.IsTrue(game.Move(Direction2048.Left));
            yield return WaitIdle(1f);
            Assert.IsFalse(Overlays().IsOpen, "never twice in one game");
        }

        [UnityTest]
        public IEnumerator NoMoves_ShowsGameOver_AndRemovesTheSave()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            // Left fills the last cell; with a 2 or a 4 there, no move is possible.
            SetBoard(game,
                0, 8, 16, 8,
                32, 64, 32, 64,
                128, 256, 128, 256,
                512, 1024, 512, 1024);
            Assert.IsTrue(game.Move(Direction2048.Left));
            Assert.IsTrue(game.State.IsOver);
            yield return WaitIdle(1f);

            Assert.AreEqual(Overlays2048.Kind.GameOver, Overlays().Open);
            Assert.IsFalse(_store.HasGame, "a finished game is not resumed");
        }

        [UnityTest]
        public IEnumerator Pause_BlocksMoves_ResumeUnblocks_TimeScaleUntouched()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            SetBoard(game,
                0, 0, 0, 2,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0);
            game.Pause();
            Assert.AreEqual(Overlays2048.Kind.Pause, Overlays().Open);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(game.Move(Direction2048.Left));
            Assert.AreEqual(0, game.State.Moves);

            game.Pause(); // Esc again closes it
            Assert.IsFalse(Overlays().IsOpen);
            Assert.IsTrue(game.Move(Direction2048.Left));
            yield break;
        }

        [UnityTest]
        public IEnumerator ToMenu_SavesAndRelaunchRestoresBoardAndScore()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            for (int i = 0; i < 40 && game.State.Score == 0; i++)
            {
                game.Move((Direction2048)(i % 4));
                game.FinishAnimation();
            }
            var values = game.State.Board.ToValues();
            int score = game.State.Score, moves = game.State.Moves;

            // Standalone, "To menu" saves and then launches the game again from the save.
            game.ExitToMenu();
            yield return null;

            CollectionAssert.AreEqual(values, game.State.Board.ToValues());
            Assert.AreEqual(score, game.State.Score);
            Assert.AreEqual(moves, game.State.Moves);
            AssertViewMatchesModel(game, "after the relaunch");
        }

        /// <summary>Plays the board until the tutorial comment changes (real moves, real spawns).</summary>
        IEnumerator PlayUntilCommentChanges(Game2048Nastya game)
        {
            var step = game.Tutorial.Current;
            for (int i = 0; i < 40 && game.Tutorial != null && game.Tutorial.Current == step; i++)
            {
                game.OnMoveInput((Direction2048)(i % 4));
                yield return WaitIdle(1f);
            }
        }

        [UnityTest]
        public IEnumerator FirstLaunch_TheFirstGameStartsWithComments_ThenMake2048()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            var hud = UnityEngine.Object.FindAnyObjectByType<Hud2048>();
            Assert.IsFalse(_store.TutorialDone, "fresh save: the very first launch");

            Game2048Nastya.TestSkipSplash = false;
            game.ExitToMenu(); // standalone: launching again, still the first launch
            yield return null;
            Assert.IsNotNull(game.Tutorial, "the first game starts with comments");
            Assert.IsFalse(Overlays().IsOpen, "no start menu on the first launch");

            // Keys pressed to skip the splash do nothing: Esc does not pause, a move does not count.
            var splash = UnityEngine.Object.FindAnyObjectByType<Splash2048>(FindObjectsInactive.Include);
            Assert.IsTrue(splash.IsBlocking);
            game.Pause();
            game.OnMoveInput(Direction2048.Left);
            Assert.AreEqual(0, game.State.Moves);
            Assert.IsFalse(Overlays().IsOpen);
            splash.Skip();

            Assert.AreEqual(Tutorial2048.Step.Move, game.Tutorial.Current);
            Assert.AreEqual(Tutorial2048.TextFor(Tutorial2048.Step.Move), hud.HintText);

            // It is the real game: every move counts and new tiles appear.
            SetBoard(game, // a known board, so the tile count does not depend on the random start
                0, 0, 0, 2,
                0, 0, 0, 0,
                0, 0, 4, 0,
                0, 0, 0, 0);
            game.OnMoveInput(Direction2048.Left);
            yield return WaitIdle(1f);
            Assert.AreEqual(Tutorial2048.Step.NewTile, game.Tutorial.Current);
            Assert.AreEqual(1, game.State.Moves, "the tutorial move is a real move");
            Assert.AreEqual(3, ModelTiles(game.State), "two start tiles + one new tile");

            // A ready merge, so the test does not depend on random spawns.
            SetBoard(game,
                2, 2, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0);
            game.OnMoveInput(Direction2048.Left);
            yield return WaitIdle(1f);
            Assert.AreEqual(Tutorial2048.Step.Score, game.Tutorial.Current, "a merge skips the merge comment");
            Assert.AreEqual(4, game.State.Score);

            yield return PlayUntilCommentChanges(game);
            Assert.AreEqual(Overlays2048.Kind.Goal, Overlays().Open, "\"Make 2048!\" closes the tutorial");
            Assert.IsFalse(game.CanPlay);
            int moves = game.State.Moves;

            game.FinishTutorial(); // "Let's Go"
            Assert.IsNull(game.Tutorial);
            Assert.IsFalse(Overlays().IsOpen);
            Assert.IsFalse(hud.IsHintVisible);
            Assert.IsTrue(game.CanPlay, "the same game goes on, now on their own");
            Assert.AreEqual(moves, game.State.Moves);
            Assert.IsTrue(_store.TutorialDone);

            game.ExitToMenu(); // the next launch opens the start menu
            yield return null;
            Assert.IsNull(game.Tutorial);
            Assert.AreEqual(Overlays2048.Kind.Menu, Overlays().Open);
        }

        [UnityTest]
        public IEnumerator FirstLaunch_EscPausesLikeInAnyGame()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            Game2048Nastya.TestSkipSplash = false;
            game.ExitToMenu();
            yield return null;
            SkipSplash();

            game.Pause();
            Assert.AreEqual(Overlays2048.Kind.Pause, Overlays().Open);
            Assert.IsNotNull(game.Tutorial, "pausing does not end the tutorial");
            game.Pause();
            Assert.IsTrue(game.CanPlay);
        }

        [UnityTest]
        public IEnumerator UndoButton_FollowsUndoAvailability()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            var hud = UnityEngine.Object.FindAnyObjectByType<Hud2048>();
            Assert.IsFalse(hud.IsUndoAvailable, "nothing to undo in a new game");

            SetBoard(game,
                0, 0, 0, 2,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0);
            var before = game.State.Board.ToValues();
            Assert.IsTrue(game.Move(Direction2048.Left));
            Assert.IsTrue(hud.IsUndoAvailable);

            game.Undo();
            CollectionAssert.AreEqual(before, game.State.Board.ToValues());
            Assert.IsFalse(hud.IsUndoAvailable, "one step only");
            AssertViewMatchesModel(game, "after undo");

            game.StartNewGame();
            Assert.IsFalse(hud.IsUndoAvailable, "a new game cannot be undone");
            yield break;
        }

        [UnityTest]
        public IEnumerator HighTiles_Glow_And2048Pulses()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            SetBoard(game,
                2, 128, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 2048);
            yield return null;
            var tiles = UnityEngine.Object.FindObjectsByType<TileView2048>(FindObjectsInactive.Exclude);
            var two = tiles.Single(t => t.Value == 2);
            var big = tiles.Single(t => t.Value == 128);
            var win = tiles.Single(t => t.Value == 2048);

            Assert.AreEqual(0f, two.Glow, "low tiles have no glow");
            Assert.Greater(big.Glow, 0f);
            Assert.IsFalse(big.IsPulsing);
            Assert.IsTrue(win.IsPulsing);
            Assert.IsFalse(two.IsPulsing);
        }

        [UnityTest]
        public IEnumerator FrameRate_Is60WhilePlaying_RestoredAfterUnload()
        {
            Assert.AreEqual(Game2048Nastya.TargetFrameRate, Application.targetFrameRate);
            yield return SceneManager.UnloadSceneAsync(_scene);
            Assert.AreNotEqual(Game2048Nastya.TargetFrameRate, Application.targetFrameRate,
                "the previous value (usually -1, the platform default) comes back");
        }

        [UnityTest]
        public IEnumerator SafeArea_WrapsHudAndBoard()
        {
            // The start menu has its own safe area for the quit door, so take the one around the board.
            var safe = View().GetComponentInParent<SafeArea2048>();
            Assert.IsNotNull(safe);
            Assert.IsTrue(View().transform.IsChildOf(safe.transform), "the board is inside the safe area");
            Assert.IsTrue(UnityEngine.Object.FindAnyObjectByType<Hud2048>().transform.IsChildOf(safe.transform));
            yield break;
        }

        // ---------- M5: sound ----------

        [UnityTest]
        public IEnumerator Sounds_MatchWhatHappened()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            var sfx = UnityEngine.Object.FindAnyObjectByType<Sfx2048>();
            Assert.IsNotNull(sfx, "Sfx2048 in the scene");

            SetBoard(game,
                2, 2, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0);
            Assert.IsTrue(game.Move(Direction2048.Left));
            StringAssert.Contains("Merge", sfx.LastPlayed.name);

            SetBoard(game,
                2, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0);
            Assert.IsFalse(game.Move(Direction2048.Left));
            StringAssert.Contains("Invalid", sfx.LastPlayed.name);

            Assert.IsTrue(game.Move(Direction2048.Right));
            StringAssert.Contains("Slide", sfx.LastPlayed.name);
            yield break;
        }

        [UnityTest]
        public IEnumerator SoundToggle_MutesAndIsSaved()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            var sfx = UnityEngine.Object.FindAnyObjectByType<Sfx2048>();
            Assert.IsFalse(sfx.Muted, "sound is on by default");
            Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude).Length,
                "exactly one listener standalone");

            game.ToggleSound();
            Assert.IsTrue(sfx.Muted);
            Assert.IsFalse(_store.SoundOn, "saved");

            game.ExitToMenu(); // launching again keeps the setting
            yield return null;
            Assert.IsTrue(sfx.Muted);

            game.ToggleSound();
            Assert.IsFalse(sfx.Muted);
            Assert.IsTrue(_store.SoundOn);
        }

        [UnityTest]
        public IEnumerator HeadphonesButton_OnTheBoard_TogglesSoundAndIcon()
        {
            var hud = UnityEngine.Object.FindAnyObjectByType<Hud2048>();
            var sfx = UnityEngine.Object.FindAnyObjectByType<Sfx2048>();
            Assert.IsTrue(hud.ShowsSoundOn, "headphones while the sound is on");

            hud.ClickSound();
            yield return null;
            Assert.IsTrue(sfx.Muted);
            Assert.IsFalse(_store.SoundOn, "saved");
            Assert.IsFalse(hud.ShowsSoundOn, "crossed-out headphones while the sound is off");

            hud.ClickSound();
            Assert.IsFalse(sfx.Muted);
            Assert.IsTrue(hud.ShowsSoundOn);
        }

        // ---------- splash and title ----------

        /// <summary>Launches the game again (standalone "To menu"), this time with the splash and the start menu.</summary>
        static void SkipSplash() =>
            UnityEngine.Object.FindAnyObjectByType<Splash2048>(FindObjectsInactive.Include).Skip();

        IEnumerator RelaunchWithMenu(Game2048Nastya game)
        {
            _store.TutorialDone = true; // not the first launch
            Game2048Nastya.TestSkipSplash = false;
            game.ExitToMenu();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Splash_CoversTheStartMenu_SkipRevealsIt()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            var splash = UnityEngine.Object.FindAnyObjectByType<Splash2048>(FindObjectsInactive.Include);
            Assert.IsFalse(splash.IsVisible, "tests start without it");

            yield return RelaunchWithMenu(game);
            Assert.IsTrue(splash.IsBlocking);
            Assert.AreEqual(Overlays2048.Kind.Menu, Overlays().Open, "the menu waits under the splash");
            Assert.IsFalse(game.CanPlay);

            splash.Skip();
            Assert.IsFalse(splash.IsVisible);
            Assert.AreEqual(Overlays2048.Kind.Menu, Overlays().Open);
        }

        [UnityTest]
        public IEnumerator Splash_GoesAwayByItself()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            var splash = UnityEngine.Object.FindAnyObjectByType<Splash2048>(FindObjectsInactive.Include);
            yield return RelaunchWithMenu(game);
            Assert.IsTrue(splash.IsVisible);

            yield return new WaitForSecondsRealtime(1.2f + 0.4f + 0.3f);
            Assert.IsFalse(splash.IsVisible);
            Assert.AreEqual(Overlays2048.Kind.Menu, Overlays().Open);
        }

        [UnityTest]
        public IEnumerator Menu_Continue_ResumesTheSavedGame()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            SetBoard(game,
                0, 0, 0, 2,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0);
            Assert.IsTrue(game.Move(Direction2048.Left));
            game.FinishAnimation();
            var values = game.State.Board.ToValues();

            yield return RelaunchWithMenu(game);
            Assert.IsTrue(Overlays().CanContinue);
            Assert.AreEqual("v" + Game2048Nastya.Version, Overlays().VersionLabel);

            game.Continue();
            Assert.IsFalse(Overlays().IsOpen);
            Assert.IsTrue(game.CanPlay);
            CollectionAssert.AreEqual(values, game.State.Board.ToValues());
        }

        [UnityTest]
        public IEnumerator Menu_NoSave_ContinueDisabled_NewGameStartsAtOnce()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            SetBoard(game, // no moves: the finished game is not saved
                2, 4, 2, 4,
                4, 2, 4, 2,
                2, 4, 2, 4,
                4, 2, 4, 2);
            yield return RelaunchWithMenu(game);
            Assert.IsFalse(Overlays().CanContinue);

            game.Continue(); // ignored
            Assert.AreEqual(Overlays2048.Kind.Menu, Overlays().Open);

            game.MenuNewGame();
            Assert.IsFalse(Overlays().IsOpen);
            Assert.IsTrue(game.CanPlay);
            Assert.AreEqual(0, game.State.Moves);
        }

        [UnityTest]
        public IEnumerator Menu_NewGame_AsksBeforeReplacingASavedGame()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            var hud = UnityEngine.Object.FindAnyObjectByType<Hud2048>();
            SetBoard(game,
                0, 0, 0, 2,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0);
            Assert.IsTrue(game.Move(Direction2048.Left));
            game.FinishAnimation();
            yield return RelaunchWithMenu(game);

            game.MenuNewGame();
            Assert.IsTrue(hud.IsConfirmOpen, "a saved game would be lost");
            Assert.AreEqual(Overlays2048.Kind.Menu, Overlays().Open);
        }

        [UnityTest]
        public IEnumerator Settings_ToggleSound_BackToMenu()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            yield return RelaunchWithMenu(game);
            var overlays = Overlays();

            overlays.ShowSettings();
            Assert.AreEqual(Overlays2048.Kind.Settings, overlays.Open);
            game.ToggleSound();
            Assert.IsFalse(_store.SoundOn, "sound effects can be switched off in the settings");
            game.ToggleSound();
            Assert.IsTrue(_store.SoundOn);
            overlays.BackToMenu();
            Assert.AreEqual(Overlays2048.Kind.Menu, overlays.Open);
        }

        [UnityTest]
        public IEnumerator MenuTutorial_AsksFirst_ThenANewGameWithComments()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            var hud = UnityEngine.Object.FindAnyObjectByType<Hud2048>();
            SetBoard(game,
                0, 0, 0, 2,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0);
            Assert.IsTrue(game.Move(Direction2048.Left));
            game.FinishAnimation();
            yield return RelaunchWithMenu(game);
            SkipSplash();

            game.StartTutorial();
            Assert.IsTrue(hud.IsConfirmOpen, "a saved game would be lost");
            Assert.IsNull(game.Tutorial);

            hud.ConfirmYes();
            Assert.IsNotNull(game.Tutorial);
            Assert.IsFalse(Overlays().IsOpen);
            Assert.AreEqual(0, game.State.Moves, "a new game");
            Assert.AreEqual(2, ModelTiles(game.State));
            Assert.IsTrue(hud.IsHintVisible);
        }

        [UnityTest]
        public IEnumerator AllWindowButtons_HaveTheSameSize()
        {
            var overlays = Overlays();
            var confirm = overlays.transform.parent.Find("ConfirmPanel");
            Assert.IsNotNull(confirm);
            var buttons = overlays.GetComponentsInChildren<Button>(true)
                .Concat(confirm.GetComponentsInChildren<Button>(true)).ToArray();
            Assert.GreaterOrEqual(buttons.Length, 15);
            // Buttons with a caption are one size; the corner icons (gear, door) are another, all alike.
            foreach (var group in buttons.GroupBy(b => b.GetComponentInChildren<TMPro.TMP_Text>(true) != null))
            {
                var size = ((RectTransform)group.First().transform).sizeDelta;
                foreach (var b in group)
                    Assert.AreEqual(size, ((RectTransform)b.transform).sizeDelta, b.name);
            }
            yield break;
        }

        [UnityTest]
        public IEnumerator SplashTitle_2048UnderColours_RightAligned_SameFontAndSize()
        {
            // The two-line title lives on the splash screen (the HUD has none). The splash is hidden in tests,
            // so check the structure that lines it up: one vertical layout giving both lines the same width.
            var splash = UnityEngine.Object.FindAnyObjectByType<Splash2048>(FindObjectsInactive.Include);
            var texts = splash.GetComponentsInChildren<TMPro.TMP_Text>(true);
            var name = texts.Single(t => t.text == "Runes of");
            var number = texts.Single(t => t.text == "2048" && t.transform.parent == name.transform.parent);

            Assert.AreEqual(name.font, number.font);
            Assert.AreEqual(name.fontSize, number.fontSize);
            Assert.AreEqual(name.fontStyle, number.fontStyle);
            Assert.AreEqual(TMPro.TextAlignmentOptions.Right, number.alignment);
            Assert.Greater(number.transform.GetSiblingIndex(), name.transform.GetSiblingIndex(), "2048 is below Runes of");
            var layout = name.transform.parent.GetComponent<VerticalLayoutGroup>();
            Assert.IsNotNull(layout, "the lines are stacked by a vertical layout");
            Assert.IsTrue(layout.childControlWidth && layout.childForceExpandWidth,
                "same width, so the right edges line up");
            yield break;
        }

        // ---------- exam requirements: "Are you sure?" on leaving, debug menu ----------

        [UnityTest]
        public IEnumerator Quit_AsksFirst_CancelKeepsTheMenu()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            var hud = UnityEngine.Object.FindAnyObjectByType<Hud2048>();
            yield return RelaunchWithMenu(game);
            SkipSplash();

            game.AskQuit();
            Assert.IsTrue(hud.IsConfirmOpen);
            Assert.AreEqual("Quit the game?", hud.ConfirmTitle);

            hud.CloseConfirm(); // "Cancel"
            Assert.AreEqual(Overlays2048.Kind.Menu, Overlays().Open, "nothing happened");
        }

        [UnityTest]
        public IEnumerator PauseToMenu_AsksFirst_YesLeavesWithTheGameSaved()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            var hud = UnityEngine.Object.FindAnyObjectByType<Hud2048>();
            SetBoard(game,
                0, 0, 0, 2,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0);
            Assert.IsTrue(game.Move(Direction2048.Left));
            game.FinishAnimation();
            var values = game.State.Board.ToValues();

            game.Pause();
            game.OnToMenuClicked();
            Assert.IsTrue(hud.IsConfirmOpen, "leaving asks first");
            Assert.AreEqual("Leave the game?", hud.ConfirmTitle);
            Assert.AreEqual(Overlays2048.Kind.Pause, Overlays().Open, "still paused until yes");

            hud.ConfirmYes(); // standalone: leaves and launches again from the save
            yield return null;
            CollectionAssert.AreEqual(values, game.State.Board.ToValues());
        }

        [UnityTest]
        public IEnumerator DebugMenu_BoardOneMoveFrom2048_Wins()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            yield return RelaunchWithMenu(game);
            SkipSplash();
            Overlays().ShowSettings();
            Overlays().ShowDebug();
            Assert.AreEqual(Overlays2048.Kind.Debug, Overlays().Open);

            game.DebugAlmostWin();
            Assert.IsFalse(Overlays().IsOpen, "the debug board is ready to play");
            Assert.IsTrue(game.Move(Direction2048.Left));
            yield return WaitIdle(1f);
            Assert.IsTrue(game.IsRunePlaying, "the whole rune glows over the screen");
            Assert.IsFalse(game.State.Board.Contains(Rune2048.Full), "the used rune leaves the board");
            yield return WaitRune(game, 10f);
            Assert.AreEqual(Overlays2048.Kind.Win, Overlays().Open);
        }

        [UnityTest]
        public IEnumerator Rune_WithoutTheGoal_PlaysTheGameItselfTo2048()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            game.DebugAlmostRune();
            Assert.IsTrue(game.Move(Direction2048.Left));
            yield return WaitIdle(1f);
            yield return WaitRune(game, 10f);
            Assert.IsTrue(game.State.AutoplayDue);
            int moves = game.State.Moves;
            game.OnMoveInput(Direction2048.Right);
            Assert.AreEqual(moves, game.State.Moves, "the player only watches");

            float start = Time.realtimeSinceStartup;
            while (!Overlays().IsOpen && Time.realtimeSinceStartup - start < 60f)
                yield return null;
            Assert.AreEqual(Overlays2048.Kind.Win, Overlays().Open);
            Assert.GreaterOrEqual(game.State.Board.MaxValue(), 2048);
        }

        [UnityTest]
        public IEnumerator Level2_TransformRuneThenCompletionRune()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            var hud = UnityEngine.Object.FindAnyObjectByType<Hud2048>();
            game.DebugAlmostSecondRune();
            Assert.IsTrue(game.Move(Direction2048.Left));
            yield return WaitIdle(1f);
            yield return WaitRune(game, 10f);
            Assert.AreEqual("Use the rune of transformation?", hud.ConfirmTitle);
            hud.ConfirmYes();
            Assert.IsFalse(game.CanPlay, "first a tile is picked");

            game.PickTile(0, 1); // the cell the rune left is empty: nothing happens
            Assert.IsFalse(game.CanPlay);
            game.PickTile(0, 0);
            Assert.AreEqual(2048, game.State.Board.Get(0, 0)?.Value, "1024 becomes 2048");
            yield return WaitIdle(1f);

            Assert.AreEqual("Use the rune of completion?", hud.ConfirmTitle);
            hud.ConfirmYes();
            Assert.IsTrue(game.State.AutoplayDue, "the game plays itself to 4096");
        }

        /// <summary>Level 3, every rune used: III moves a tile, II raises it, I plays the game to 8192.</summary>
        [UnityTest]
        public IEnumerator Level3_MovementThenTransformationThenCompletion()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            var hud = UnityEngine.Object.FindAnyObjectByType<Hud2048>();
            game.DebugAlmostThirdRune();
            Assert.IsTrue(game.Move(Direction2048.Left));
            yield return WaitIdle(1f);
            yield return WaitRune(game, 10f);

            Assert.AreEqual("Use the rune of movement?", hud.ConfirmTitle);
            hud.ConfirmYes();
            game.PickTile(1, 0);    // the 1024
            game.PickTile(0, 0);    // a taken cell picks that tile instead
            game.PickTile(0, 1);    // the cell the rune left is empty: the 2048 jumps there
            Assert.AreEqual(2048, game.State.Board.Get(0, 1)?.Value);
            Assert.IsTrue(game.State.Board.IsEmpty(0, 0));
            yield return WaitIdle(1f);

            Assert.AreEqual("Use the rune of transformation?", hud.ConfirmTitle);
            hud.ConfirmYes();
            game.PickTile(0, 1);
            Assert.AreEqual(4096, game.State.Board.Get(0, 1)?.Value, "II + III: the moved tile is raised");
            yield return WaitIdle(1f);

            Assert.AreEqual("Use the rune of completion?", hud.ConfirmTitle);
            hud.ConfirmYes();
            Assert.IsTrue(game.State.AutoplayDue, "the game plays itself to 8192");
        }

        /// <summary>Level 3, saying no to II: III is used, then I is offered straight after II.</summary>
        [UnityTest]
        public IEnumerator Level3_NoToTransformation_GoesOnToCompletion()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            var hud = UnityEngine.Object.FindAnyObjectByType<Hud2048>();
            game.DebugAlmostThirdRune();
            Assert.IsTrue(game.Move(Direction2048.Left));
            yield return WaitIdle(1f);
            yield return WaitRune(game, 10f);

            hud.Decline(); // no movement
            Assert.AreEqual("Use the rune of transformation?", hud.ConfirmTitle);
            hud.Decline(); // no transformation
            Assert.AreEqual("Use the rune of completion?", hud.ConfirmTitle);
            hud.Decline(); // the player finishes the game alone
            Assert.IsFalse(hud.IsConfirmOpen);
            Assert.IsFalse(game.State.AutoplayDue);
            Assert.IsTrue(game.CanPlay);
        }

        [UnityTest]
        public IEnumerator Levels_OnlyTheOpenOnesAreShown()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            yield return RelaunchWithMenu(game);
            SkipSplash();
            var overlays = Overlays();
            overlays.ShowLevels();
            var buttons = overlays.GetComponentsInChildren<Button>(true).Where(b => b.name.StartsWith("Level") && b.name != "LevelsButton").ToArray();
            Assert.AreEqual(1, buttons.Count(b => b.gameObject.activeSelf), "only 4x4 at first");
            game.ChooseLevel(1);
            Assert.AreEqual(4, game.State.Board.Size, "6x6 is still closed");

            game.DebugUnlockLevels();
            Assert.AreEqual(Levels2048.Sizes.Length, buttons.Count(b => b.gameObject.activeSelf), "shown at once");
        }

        [UnityTest]
        public IEnumerator DebugMenu_ResetProgress_StartsLikeTheFirstLaunch()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            _store.SaveBest(500);
            _store.TutorialDone = true;
            Game2048Nastya.TestSkipSplash = false;

            game.ResetProgress();
            yield return null;
            Assert.AreEqual(0, _store.LoadBest(), "best score deleted");
            Assert.AreEqual(0, game.State.Best);
            Assert.IsNotNull(game.Tutorial, "first launch again: the tutorial starts");
        }

        [UnityTest]
        public IEnumerator BackButton_StepsBackThroughTheScreens()
        {
            // The phone's Back button arrives as Esc, which calls Pause().
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            var hud = UnityEngine.Object.FindAnyObjectByType<Hud2048>();
            yield return RelaunchWithMenu(game);
            SkipSplash();
            var overlays = Overlays();

            overlays.ShowSettings();
            overlays.ShowDebug();
            game.Pause();
            Assert.AreEqual(Overlays2048.Kind.Settings, overlays.Open, "Back: debug menu -> settings");
            game.Pause();
            Assert.AreEqual(Overlays2048.Kind.Menu, overlays.Open, "Back: settings -> menu");
            game.Pause();
            Assert.IsTrue(hud.IsConfirmOpen, "Back in the menu asks to quit");
            Assert.AreEqual("Quit the game?", hud.ConfirmTitle);
            game.Pause();
            Assert.IsFalse(hud.IsConfirmOpen, "Back again closes the question");
            Assert.AreEqual(Overlays2048.Kind.Menu, overlays.Open);
        }

        [UnityTest]
        public IEnumerator Themes_BackAndTheBackButton_ReturnToTheSettings()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            yield return RelaunchWithMenu(game);
            SkipSplash();
            var overlays = Overlays();

            overlays.ShowSettings();
            overlays.ShowThemes();
            Assert.AreEqual(Overlays2048.Kind.Themes, overlays.Open);
            game.Pause(); // the phone's Back button
            Assert.AreEqual(Overlays2048.Kind.Settings, overlays.Open, "Back: themes -> settings");
        }

        [UnityTest]
        public IEnumerator ChooseTheme_RecoloursEverything_AndIsRemembered()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            var hud = UnityEngine.Object.FindAnyObjectByType<Hud2048>();
            int price = Gems2048.ThemePrice("Synthwave");
            _store.Gems = price; // Synthwave is a paid theme: exactly enough gems to buy it
            yield return RelaunchWithMenu(game);
            SkipSplash();
            var overlays = Overlays();
            Assert.AreEqual("Basic Theme", game.Theme.displayName, "the default theme");
            Assert.AreEqual(0, overlays.SelectedTheme);

            overlays.ShowSettings();
            overlays.ShowThemes();
            game.ChooseTheme(1);
            Assert.IsTrue(hud.IsConfirmOpen, "a paid theme asks to buy it first");
            Assert.AreEqual("Basic Theme", game.Theme.displayName, "nothing changes before the purchase");
            hud.ConfirmYes();
            Assert.AreEqual(0, _store.Gems, "the price is paid");
            Assert.AreEqual("Synthwave", game.Theme.displayName);
            Assert.AreEqual(1, overlays.SelectedTheme, "the chosen button gets the frame");
            Assert.AreEqual("Synthwave", _store.ThemeName, "the choice is saved");
            Assert.AreEqual(Overlays2048.Kind.Menu, overlays.Open, "choosing a theme goes back to the start menu");
            foreach (var tag in game.GetComponentsInChildren<ThemeColorTag2048>(true))
            {
                var c = tag.GetComponent<UnityEngine.UI.Graphic>().color;
                var expected = game.Theme.ColorFor(tag.role);
                Assert.AreEqual((Vector3)(Vector4)expected, (Vector3)(Vector4)c, tag.name + " takes the theme colour");
            }

            yield return RelaunchWithMenu(game);
            Assert.AreEqual("Synthwave", game.Theme.displayName, "the next launch keeps the theme");
        }

        [UnityTest]
        public IEnumerator ExitDoor_AsksFirst_YesLeavesWithTheGameSaved()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            var hud = UnityEngine.Object.FindAnyObjectByType<Hud2048>();
            SetBoard(game,
                0, 0, 0, 2,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0);
            Assert.IsTrue(game.Move(Direction2048.Left));
            game.FinishAnimation();
            var values = game.State.Board.ToValues();

            game.AskLeave();
            Assert.IsTrue(hud.IsConfirmOpen, "leaving asks first");
            Assert.AreEqual("Leave the game?", hud.ConfirmTitle);
            hud.CloseConfirm(); // "Cancel"
            Assert.IsFalse(Overlays().IsOpen, "cancel keeps playing");

            game.AskLeave();
            hud.ConfirmYes(); // standalone: leaves and launches again from the save
            yield return null;
            CollectionAssert.AreEqual(values, game.State.Board.ToValues());
        }

        [UnityTest]
        public IEnumerator MenuTutorial_WithoutSavedProgress_StartsAtOnce()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            yield return RelaunchWithMenu(game);
            SkipSplash();
            Assert.AreEqual(Overlays2048.Kind.Menu, Overlays().Open, "Tutorial is a start menu button");
            game.StartTutorial(); // no saved progress yet: starts at once
            Assert.IsNotNull(game.Tutorial);
            Assert.IsFalse(Overlays().IsOpen);
        }

        [UnityTest]
        public IEnumerator Levels_EveryBoardPlays_AndTheLevelIsRemembered()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<Game2048Nastya>();
            var hud = UnityEngine.Object.FindAnyObjectByType<Hud2048>();
            _store.UnlockedLevels = Levels2048.Sizes.Length;
            yield return RelaunchWithMenu(game);
            SkipSplash();
            var overlays = Overlays();

            for (int i = 0; i < Levels2048.Sizes.Length; i++)
            {
                int size = Levels2048.Sizes[i];
                overlays.ShowLevels();
                game.ChooseLevel(i);
                if (hud.IsConfirmOpen) hud.ConfirmYes(); // the previous level's game had moves
                yield return null; // the old cells are destroyed at the end of the frame
                Assert.IsFalse(overlays.IsOpen, $"{size}x{size}: the game starts at once");
                Assert.AreEqual(size, game.State.Board.Size);
                Assert.AreEqual(Levels2048.GoalFor(size), game.State.Goal);
                Assert.AreEqual(size, _store.Level);
                Assert.AreEqual(size * size, View().GetComponentsInChildren<Image>(true)
                    .Count(img => img.name.StartsWith("Cell")), $"{size}x{size} cells on screen");
                AssertViewMatchesModel(game, $"{size}x{size} new game");

                for (int m = 0; m < 20 && !game.State.IsOver; m++)
                    game.Move((Direction2048)(m % 4));
                game.FinishAnimation();
                yield return null;
                AssertViewMatchesModel(game, $"{size}x{size} after moves");
            }

            yield return RelaunchWithMenu(game);
            Assert.AreEqual(8, game.State.Board.Size, "Continue brings back the 8x8 game");
        }
    }
}
