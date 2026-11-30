using GC26.Lines.Core;
using GC26.Lines.UI;
using GC26.Lines.View;
using NUnit.Framework;
using UnityEngine;

namespace GC26.Lines.Tests
{
    /// <summary>GDD → Screens: one blurred, dimmed background behind every pop-up; "Time's up!"; tapped previews shake.</summary>
    public class PopupBackdropTests
    {
        Camera camera;
        HudView hud;

        [SetUp]
        public void SetUp()
        {
            camera = new GameObject("Camera").AddComponent<Camera>();
            hud = HudView.Create(camera);
            hud.ApplyLayout(BoardLayout.Compute(new Vector2(1080, 1920), new Rect(0, 0, 1080, 1920)));
        }

        [TearDown]
        public void TearDown()
        {
            Tween.KillAll();
            Texts.Set(Language.English);
            Object.DestroyImmediate(hud.gameObject);
            Object.DestroyImmediate(camera.gameObject);
        }

        static void Run(float seconds) { for (float t = 0f; t < seconds; t += 0.01f) Tween.Tick(0.01f); }

        [Test]
        public void EveryPopUp_HasTheBackground()
        {
            Assert.IsFalse(hud.Backdrop.IsShown);
            void Check(string name, System.Action open, System.Action close)
            {
                open();
                Assert.IsTrue(hud.Backdrop.IsShown, name);
                Run(0.4f);
                Assert.AreEqual(1f, hud.Backdrop.Alpha, 1e-3f, name);
                close();
                Assert.IsFalse(hud.Backdrop.IsShown, name + " closed");
                Run(0.4f);
                Assert.AreEqual(0f, hud.Backdrop.Alpha, 1e-3f, name + " closed");
            }
            Check("The new game question", () => hud.Dialog.Show("?", "", "Yes", null), hud.Dialog.Close);
            Check("Pause", () => hud.Dialog.ShowSingle("Paused", "", "Resume", null), hud.Dialog.Close);
            Check("Settings", () => hud.Settings.Show(new GameSettings()), hud.Settings.Close);
            Check("Game over", () => hud.GameOver.Show(10, "Player1"), hud.GameOver.Close);
            Check("Debug", hud.DebugTools.Open, hud.DebugTools.Close);
            Check("Time's up", hud.TimeUp.Show, hud.TimeUp.Close);
        }

        [Test]
        public void MessagesAndHints_LeaveTheBoardSharp()
        {
            hud.ShowAlert("No path");
            hud.Bubble.Show("Where to burst?", "", overBoard: true);
            hud.ShowNewBest();
            Assert.IsFalse(hud.Backdrop.IsShown);
        }

        [Test]
        public void TimesUp_ThenGameOver_TheBackgroundStays()
        {
            hud.TimeUp.Show();
            Run(0.5f);
            hud.TimeUp.Close();
            hud.GameOver.Show(10, "Player1");
            for (int i = 0; i < 40; i++)
            {
                Tween.Tick(0.01f);
                Assert.AreEqual(1f, hud.Backdrop.Alpha, 1e-3f, "No flicker between the two");
            }
        }

        [Test]
        public void TimesUp_FitsTheScreen_InBothLanguages()
        {
            Assert.AreEqual("Time's up!", hud.TimeUp.Text);
            Assert.Less(hud.TimeUp.TextWidth, 0.94f * 1080f);
            Texts.Set(Language.Russian);
            hud.RefreshTexts();
            Assert.AreEqual("Время вышло!", hud.TimeUp.Text);
            Assert.Less(hud.TimeUp.TextWidth, 0.94f * 1080f);
        }

        [Test]
        public void TappedPreview_Shakes_AndEndsInItsCell()
        {
            var view = BoardView.Create();
            view.SetPieces(PieceSet.Balls());
            var cell = new Cell(3, 4);
            view.ShowPreviewDots(new Preview(new[] { BallColor.Red }, new[] { cell }), new Board());
            var home = BoardView.CellToLocal(cell);
            view.ShakeDotAt(cell, 0.14f, 0.32f);
            Tween.Tick(0.03f);
            Assert.Greater(Vector3.Distance(home, view.DotPositionAt(cell).Value), 0.01f, "It moves");
            view.ShakeDotAt(cell, 0.14f, 0.32f); // a second tap in the middle of the shake
            Run(0.5f);
            Assert.Less(Vector3.Distance(home, view.DotPositionAt(cell).Value), 1e-4f, "...and ends in its cell");
            view.ShakeDotAt(new Cell(0, 0), 0.14f, 0.32f); // no preview there: nothing happens
            Object.DestroyImmediate(view.gameObject);
        }
    }
}
