using GC26.Lines.Core;
using GC26.Lines.UI;
using GC26.Lines.View;
using NUnit.Framework;
using UnityEngine;

namespace GC26.Lines.Tests
{
    /// <summary>GDD → Art → The witch: 6 paths, always left to right, the mushrooms sown along her trail.</summary>
    public class WitchFlightTests
    {
        [Test]
        public void SixPaths_NeverTheSameTwiceInARow()
        {
            Assert.AreEqual(6, WitchFlight.Paths.Length);
            var go = new GameObject("Canvas", typeof(RectTransform));
            var witch = WitchFlight.Create((RectTransform)go.transform);
            witch.ApplyLayout(new Rect(43, 300, 994, 994), 10.8f);
            int last = witch.Fly();
            for (int i = 0; i < 40; i++)
            {
                int next = witch.Fly();
                Assert.AreNotEqual(last, next);
                last = next;
            }
            Object.DestroyImmediate(go);
        }

        [Test]
        public void MushroomsAppearLeftToRight_AfterSheIsOverThem()
        {
            for (int c = 1; c < GameConfig.BoardSize; c++)
                Assert.Greater(WitchFlight.SowDelay(c), WitchFlight.SowDelay(c - 1), "Column " + c + " after column " + (c - 1));
            Assert.Greater(WitchFlight.SowDelay(0), WitchFlight.StartSeconds, "Not before she arrives");
            Assert.Less(WitchFlight.SowDelay(GameConfig.BoardSize - 1), WitchFlight.StartSeconds + WitchFlight.FlySeconds);
            Assert.Greater(WitchFlight.DotsDelay, WitchFlight.SowDelay(GameConfig.BoardSize - 1), "The next ghosts last");
        }

        [Test]
        public void ThePicture_IsInTheGame()
        {
            Assert.AreEqual("witch", SpecialArt.Witch().name, "Resources/gc26_lines/Specials/witch.png (Git LFS)");
        }
    }
}
