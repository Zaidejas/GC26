using System.Collections.Generic;
using GC26.Lines.Game;
using NUnit.Framework;
using UnityEngine;

namespace GC26.Lines.Tests
{
    /// <summary>The phone's screen is asked again to turn upright when it stays sideways.</summary>
    public class UprightKeeperTests
    {
        const float Frame = 0.1f;
        List<ScreenOrientation> asked;
        UprightKeeper keeper;

        [SetUp]
        public void SetUp()
        {
            asked = new List<ScreenOrientation>();
            keeper = new UprightKeeper(asked.Add);
        }

        void Run(float seconds, bool sideways)
        {
            for (float t = 0; t < seconds; t += Frame)
                keeper.Tick(Frame, sideways ? 1920 : 1080, sideways ? 1080 : 1920);
        }

        [Test]
        public void AnUprightScreenIsLeftAlone()
        {
            Run(60, sideways: false);
            Assert.IsEmpty(asked);
        }

        [Test]
        public void ANormalTurnIsNotDisturbed()
        {
            Run(1, sideways: true);
            Run(10, sideways: false);
            Run(1, sideways: true);
            Assert.IsEmpty(asked);
        }

        [Test]
        public void AScreenStuckSidewaysIsAskedAgain()
        {
            Run(2, sideways: true);
            CollectionAssert.AreEqual(new[] { ScreenOrientation.Portrait }, asked);
        }

        [Test]
        public void TheSecondTryGoesThroughSidewaysAndEndsUpright()
        {
            Run(3.5f, sideways: true);
            CollectionAssert.AreEqual(
                new[] { ScreenOrientation.Portrait, ScreenOrientation.LandscapeLeft, ScreenOrientation.Portrait }, asked);
        }

        [Test]
        public void TheFlipIsFinishedEvenIfTheScreenTurnedMeanwhile()
        {
            while (asked.Count < 2) keeper.Tick(Frame, 1920, 1080);
            keeper.Tick(Frame, 1080, 1920);
            Assert.AreEqual(ScreenOrientation.Portrait, asked[asked.Count - 1]);
        }

        [Test]
        public void ItGivesUpInAWideWindowAndStartsAfreshOnceUpright()
        {
            Run(120, sideways: true);
            int most = asked.Count;
            Assert.AreEqual(ScreenOrientation.Portrait, asked[most - 1]);
            Run(120, sideways: true);
            Assert.AreEqual(most, asked.Count);
            Run(1, sideways: false);
            Run(2, sideways: true);
            Assert.AreEqual(most + 1, asked.Count);
        }
    }
}
