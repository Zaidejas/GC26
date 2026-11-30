using System.Collections;
using GC26.Lines.Game;
using GC26.Lines.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GC26.Lines.Tests
{
    /// <summary>GDD → Screens: the blur behind pop-ups, with the real camera.</summary>
    public class PopupBlurPlayModeTests : PlayModeTestBase
    {
        static IEnumerator Launch()
        {
            yield return LoadGameScene();
            yield return null;
        }

        // The picture's colours, averaged.
        static Color Average(RenderTexture picture)
        {
            var small = RenderTexture.GetTemporary(picture.width, picture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(picture, small);
            var active = RenderTexture.active;
            RenderTexture.active = small;
            var copy = new Texture2D(small.width, small.height, TextureFormat.RGB24, false);
            copy.ReadPixels(new Rect(0, 0, small.width, small.height), 0, 0);
            copy.Apply();
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(small);
            var sum = Color.black;
            var pixels = copy.GetPixels();
            foreach (var p in pixels) sum += p;
            Object.Destroy(copy);
            return sum / pixels.Length;
        }

        [UnityTest]
        public IEnumerator OnePicturePerPopUp_WithoutThePopUpItself()
        {
            yield return Launch();
            var game = Object.FindAnyObjectByType<GameBootstrap>();
            var backdrop = game.Hud.Backdrop;
            Assert.AreEqual(0, backdrop.Captures, "Nothing is drawn twice while no pop-up is open");
            game.OpenSettings();
            yield return null;
            yield return null;
            Assert.AreEqual(1, backdrop.Captures);
            Assert.IsTrue(backdrop.HasPicture);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1, backdrop.Captures, "One picture, not one every frame");
            var normal = Average(backdrop.Picture);
            Assert.Greater(normal.grayscale, 0.01f, "The screen is in the picture");
            Assert.Less(normal.grayscale, 0.5f, "...a dark forest");

            // A white sheet over the whole pop-ups' canvas: it must not be in the picture.
            var sheet = new GameObject("White sheet", typeof(RectTransform)).AddComponent<Image>();
            sheet.rectTransform.SetParent(backdrop.transform, false);
            sheet.rectTransform.anchorMin = Vector2.zero;
            sheet.rectTransform.anchorMax = Vector2.one;
            yield return null;
            backdrop.Capture();
            Assert.Less(Mathf.Abs(Average(backdrop.Picture).grayscale - normal.grayscale), 0.05f, "Pop-ups are left out");
            Assert.AreEqual(-1, Camera.main != null ? Camera.main.cullingMask : -1, "The camera draws everything again");
            Assert.IsNull(Object.FindAnyObjectByType<Camera>().targetTexture, "...on the screen");
            Object.Destroy(sheet.gameObject);

            game.Hud.Settings.Close();
            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(backdrop.HasPicture, "Gone with the pop-up");
        }

        [UnityTest]
        public IEnumerator Timed_TheMushroomsAreHiddenBeforeThePictureIsTaken()
        {
            yield return Launch();
            var game = Object.FindAnyObjectByType<GameBootstrap>();
            game.Menu.Modes.TimedButton.onClick.Invoke();
            game.Menu.NewGameButton.Click();
            SkipTutorials(game);
            yield return new WaitForSeconds(0.3f);
            var board = Object.FindAnyObjectByType<GC26.Lines.View.BoardView>();

            int before = game.Hud.Backdrop.Captures;
            game.OpenSettings();
            Assert.AreEqual(before, game.Hud.Backdrop.Captures, "Not taken yet...");
            Assert.IsTrue(board.PiecesHidden, "...when the mushrooms hide: no free thinking time behind the blur");
            yield return null;
            yield return null;
            Assert.AreEqual(before + 1, game.Hud.Backdrop.Captures);
            game.Hud.Settings.Close();
            yield return new WaitForSeconds(0.4f);

            before = game.Hud.Backdrop.Captures;
            game.Pause();
            Assert.IsTrue(game.Paused);
            Assert.AreEqual(before, game.Hud.Backdrop.Captures);
            Assert.IsTrue(board.PiecesHidden);
            yield return null;
            yield return null;
            Assert.AreEqual(before + 1, game.Hud.Backdrop.Captures);
            game.Resume();
        }

        [UnityTest]
        public IEnumerator LanguageSwitchedInSettings_TheScreenIsBlurredAgain()
        {
            yield return Launch();
            var game = Object.FindAnyObjectByType<GameBootstrap>();
            game.OpenSettings();
            yield return null;
            yield return null;
            int before = game.Hud.Backdrop.Captures;
            Texts.Set(Language.Russian);
            yield return null;
            yield return null;
            Assert.AreEqual(before + 1, game.Hud.Backdrop.Captures);
            Texts.Set(Language.English);
            game.Hud.Settings.Close();
        }
    }
}
