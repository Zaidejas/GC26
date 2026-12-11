using System.Collections;
using GC26.Lines.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GC26.Lines.Tests
{
    /// <summary>
    /// Team rule 9 (GDD → Esc and Back): Esc / Android Back opens the pause in a game and works as Lobby on the
    /// menu; otherwise it closes the open pop-up or goes back a screen.
    /// </summary>
    public class BackKeyPlayModeTests : PlayModeTestBase
    {
        static IEnumerator Launch()
        {
            yield return LoadGameScene();
            yield return null;
        }

        static IEnumerator StartGame(GameBootstrap game, bool timed)
        {
            if (timed) game.Menu.Modes.TimedButton.onClick.Invoke();
            game.Menu.NewGameButton.Click();
            SkipTutorials(game);
            yield return new WaitForSeconds(0.3f);
        }

        [UnityTest]
        public IEnumerator Menu_WorksAsLobby_ButClosesAPopUpFirst()
        {
            yield return Launch();
            var game = Object.FindAnyObjectByType<GameBootstrap>();
            game.OpenSettings();
            yield return null;
            game.Back();
            Assert.IsFalse(game.Hud.Settings.IsOpen, "Settings closes");
            Assert.AreEqual(0, game.LobbyCount, "...and that's all");
            yield return new WaitForSeconds(0.4f);
            game.Back();
            Assert.AreEqual(1, game.LobbyCount, "On the menu: Lobby");
        }

        [UnityTest]
        public IEnumerator AndroidBack_PressedAndReleasedInOneFrame_IsNotMissed()
        {
            // Android hands the game Back's press and release together (seen on the emulator, Dec 11, 2026).
            yield return Launch();
            var game = Object.FindAnyObjectByType<GameBootstrap>();
            yield return new WaitForSeconds(0.5f);
            // Test runs have no focused game window, which would make the Input System drop keyboard input.
            var settings = UnityEngine.InputSystem.InputSystem.settings;
            var background = settings.backgroundBehavior;
            var editorInput = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
            try
            {
                yield return null;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Escape));
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState());
                yield return null;
                yield return null;
                Assert.AreEqual(1, game.LobbyCount, "Back on the menu worked as Lobby");
            }
            finally
            {
                UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = editorInput;
            }
        }

        [UnityTest]
        public IEnumerator HowToPlayAndLeaderboard_GoBackToTheMenu()
        {
            yield return Launch();
            var game = Object.FindAnyObjectByType<GameBootstrap>();
            game.Menu.HowToPlayButton.Click();
            yield return null;
            game.Back();
            yield return null;
            Assert.IsTrue(game.Menu.IsShowing, "How to play → menu");
            game.Menu.LeaderboardButton.Click();
            yield return null;
            game.Back();
            yield return null;
            Assert.IsTrue(game.Menu.IsShowing, "Leaderboard → menu");
            Assert.AreEqual(0, game.LobbyCount, "Not Lobby");
        }

        [UnityTest]
        public IEnumerator Classic_OpensSettingsWithLobby_ThenClosesIt()
        {
            yield return Launch();
            var game = Object.FindAnyObjectByType<GameBootstrap>();
            yield return StartGame(game, timed: false);
            game.Back();
            yield return null;
            Assert.IsTrue(game.Hud.Settings.LobbyShown, "Classic's pause: Settings with Lobby");
            game.Back();
            Assert.IsFalse(game.Hud.Settings.IsOpen, "Back again closes it");
            Assert.IsTrue(game.GameScreenShowing);
            yield return new WaitForSeconds(0.4f);

            game.Hud.ResetButton.Click();
            yield return null;
            Assert.IsTrue(game.Hud.Dialog.IsOpen, "Start a new game?");
            int score = game.Controller.Game.Score;
            game.Back();
            Assert.IsFalse(game.Hud.Dialog.IsOpen, "Cancelled");
            Assert.AreEqual(score, game.Controller.Game.Score, "The game goes on");
        }

        [UnityTest]
        public IEnumerator Timed_PausesThenResumes()
        {
            yield return Launch();
            var game = Object.FindAnyObjectByType<GameBootstrap>();
            yield return StartGame(game, timed: true);
            game.Back();
            yield return null;
            Assert.IsTrue(game.Paused, "Paused");
            Assert.IsTrue(game.Hud.Dialog.IsSingle);
            game.Back();
            Assert.IsFalse(game.Paused, "Resumed");
        }

        [UnityTest]
        public IEnumerator GameOver_IgnoresIt()
        {
            yield return Launch();
            var game = Object.FindAnyObjectByType<GameBootstrap>();
            yield return StartGame(game, timed: false);
            game.Hud.GameOver.Show(40, "Player1");
            yield return null;
            game.Back();
            Assert.IsTrue(game.Hud.GameOver.IsOpen, "Game over needs its own answer");
            Assert.AreEqual(0, game.LobbyCount);
            game.Hud.GameOver.Close();
        }
    }
}
