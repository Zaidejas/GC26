using System.Collections;
using GC26.Lines.Game;
using GC26.Lines.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GC26.Lines.Tests
{
    /// <summary>
    /// Team rule 9 (GDD → Lobby): a "Lobby" button on the menu, in Settings opened from a game (Classic's pause),
    /// in Pause and on game over; each one saves and hands the score to the shared menu once.
    /// </summary>
    public class LobbyPlayModeTests : PlayModeTestBase
    {
        int exits;
        int lastScore;

        IEnumerator Launch()
        {
            yield return LoadGameScene();
            yield return null;
        }

        // Stands in for the shared menu: records what the game hands back.
        void Listen()
        {
            exits = 0; // NUnit keeps one instance for all the tests
            Object.FindAnyObjectByType<LinesMicrogame>().Begin(score => { exits++; lastScore = score; });
        }

        static void CheckButton(PillButton button, float unit)
        {
            Assert.IsTrue(button.gameObject.activeInHierarchy, button.name + " is shown");
            Assert.AreEqual("Lobby", button.Text);
            Assert.IsTrue(button.HasLeadingIcon, "With the tiles icon");
            var size = ((RectTransform)button.transform).sizeDelta;
            Assert.GreaterOrEqual(size.y, 12f * unit - 0.01f, "At least 12 units tall (rule: 120 px on 1080)");
        }

        [UnityTest]
        public IEnumerator Menu_LobbyInTheTopLeft_SendsTheScore()
        {
            yield return Launch();
            var game = Object.FindAnyObjectByType<GameBootstrap>();
            CheckButton(game.Menu.LobbyButton, LayoutUnit(game));
            var lobby = (RectTransform)game.Menu.LobbyButton.transform;
            var gear = (RectTransform)game.Menu.SettingsButton.transform;
            Assert.AreEqual(gear.anchoredPosition.y, lobby.anchoredPosition.y, 0.5f, "On the gear's line");
            Assert.Less(lobby.anchoredPosition.x, gear.anchoredPosition.x, "Opposite it, on the left");

            Listen();
            game.Menu.LobbyButton.Click();
            Assert.AreEqual(1, exits);
            Assert.AreEqual(0, lastScore, "No game yet: 0");
            game.Menu.LobbyButton.Click();
            Assert.AreEqual(1, exits, "The shared menu is told only once");
        }

        [UnityTest]
        public IEnumerator Settings_LobbyOnlyFromAGame()
        {
            yield return Launch();
            var game = Object.FindAnyObjectByType<GameBootstrap>();
            game.OpenSettings();
            yield return null;
            Assert.IsFalse(game.Hud.Settings.LobbyShown, "From the menu: no (the menu has its own)");
            game.Hud.Settings.Close();
            yield return new WaitForSeconds(0.4f);

            game.Menu.NewGameButton.Click();
            SkipTutorials(game);
            yield return new WaitForSeconds(0.3f);
            game.OpenSettings();
            yield return null;
            Assert.IsTrue(game.Hud.Settings.LobbyShown, "From a game: Settings is Classic's pause");
            CheckButton(game.Hud.Settings.LobbyButton, LayoutUnit(game));

            Listen();
            game.Hud.Settings.LobbyButton.Click();
            Assert.AreEqual(1, exits);
            Assert.AreEqual(game.Controller.Game.Score, lastScore);
        }

        [UnityTest]
        public IEnumerator Pause_LobbyUnderResume()
        {
            yield return Launch();
            var game = Object.FindAnyObjectByType<GameBootstrap>();
            game.Menu.Modes.TimedButton.onClick.Invoke();
            game.Menu.NewGameButton.Click();
            SkipTutorials(game);
            yield return new WaitForSeconds(0.3f);
            game.Pause();
            yield return null;
            Assert.IsTrue(game.Hud.Dialog.IsSingle, "Paused");
            CheckButton(game.Hud.Dialog.LobbyButton, LayoutUnit(game));
            var resume = (RectTransform)game.Hud.Dialog.ConfirmButton.transform;
            var lobby = (RectTransform)game.Hud.Dialog.LobbyButton.transform;
            Assert.Less(lobby.anchoredPosition.y, resume.anchoredPosition.y, "Under Resume");

            Listen();
            game.Hud.Dialog.LobbyButton.Click();
            Assert.AreEqual(1, exits);
            game.Resume();
        }

        [UnityTest]
        public IEnumerator GameOver_LobbyAtTheBottom_InEveryVersion()
        {
            yield return Launch();
            var game = Object.FindAnyObjectByType<GameBootstrap>();
            float u = LayoutUnit(game);
            var dialog = game.Hud.GameOver;

            dialog.Show(90, "Player1");
            yield return null;
            CheckButton(dialog.LobbyButton, u);
            Assert.Less(((RectTransform)dialog.LobbyButton.transform).anchoredPosition.y,
                ((RectTransform)dialog.NameField.transform).anchoredPosition.y, "Under the name field");
            dialog.Close();
            yield return new WaitForSeconds(0.4f);

            dialog.Show(0, "Player1");
            yield return null;
            CheckButton(dialog.LobbyButton, u);
            Assert.Less(((RectTransform)dialog.LobbyButton.transform).anchoredPosition.y,
                ((RectTransform)dialog.MenuButton.transform).anchoredPosition.y, "Under Menu / Play again");

            Listen();
            dialog.LobbyButton.Click();
            Assert.AreEqual(1, exits);
            dialog.Close();
        }

        static float LayoutUnit(GameBootstrap game) => game.Layout.Unit;
    }
}
