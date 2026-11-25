using System.Collections;
using GC26.Lines.Game;
using GC26.Lines.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GC26.Lines.Tests
{
    /// <summary>GDD → Art → The witch: a new game opens with her flight; Continue doesn't; Timed waits for her.</summary>
    public class WitchPlayModeTests : PlayModeTestBase
    {
        [UnityTest]
        public IEnumerator NewGame_TheWitchFlies_ContinueDoesNot()
        {
            yield return LoadGameScene();
            yield return null;
            var game = Object.FindAnyObjectByType<GameBootstrap>();
            game.Menu.NewGameButton.Click();
            yield return null;
            Assert.IsTrue(game.Hud.Witch.Flying, "A new game: the witch flies");
            yield return new WaitForSeconds(WitchFlight.StartSeconds + WitchFlight.FlySeconds / 2f);
            Assert.IsTrue(game.Hud.Witch.Visible, "...and is seen over the board");
            yield return new WaitForSeconds(WitchFlight.FlySeconds / 2f + 0.3f);
            Assert.IsFalse(game.Hud.Witch.Flying, "Gone after about 2.4 s");
            Assert.IsFalse(game.Hud.Witch.Visible);
            game.Hud.BackButton.Click();
            game.Menu.ContinueButton.Click();
            yield return null;
            Assert.IsFalse(game.Hud.Witch.Flying, "Continue keeps the plain entrance");
        }

        [UnityTest]
        public IEnumerator Timed_TheClockWaitsForTheWitch()
        {
            yield return LoadGameScene();
            yield return null;
            var game = Object.FindAnyObjectByType<GameBootstrap>();
            game.Menu.Modes.TimedButton.onClick.Invoke();
            game.Menu.NewGameButton.Click();
            yield return null;
            Assert.IsTrue(game.Hud.Witch.Flying);
            float before = game.Controller.Game.TimeLeft;
            game.TickClock(1f);
            Assert.AreEqual(before, game.Controller.Game.TimeLeft, 1e-4f, "3:00 while she flies");
            game.Hud.Witch.Stop();
            game.TickClock(1f);
            Assert.AreEqual(before - 1f, game.Controller.Game.TimeLeft, 1e-3f, "...then it counts");
        }
    }
}
