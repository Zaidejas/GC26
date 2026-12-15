using System;
using System.Linq;
using NUnit.Framework;

namespace GC26._2048.Tests
{
    /// <summary>The stone of level 2: it lies in an inner cell, never moves and stops items sliding into it.</summary>
    public class CheeseStoneTests
    {
        // stone in row 1, column 1 or 2: cell 5 or 6
        static Board WithStone(int stone, params (int cell, int level)[] items)
        {
            var b = new Board();
            var cells = new int[16];
            foreach (var (cell, level) in items) cells[cell] = level;
            b.Load(cells);
            Assert.IsTrue(b.PlaceStone(stone));
            return b;
        }

        static int[] Row(Board b, int r) => Enumerable.Range(0, 4).Select(c => b.LevelAt(r, c)).ToArray();
        static int[] Col(Board b, int c) => Enumerable.Range(0, 4).Select(r => b.LevelAt(r, c)).ToArray();

        [Test]
        public void ItemsStopInFrontOfTheStone()
        {
            // row 1: [1, S, 0, 2] → left: 1 stays at the wall, 2 slides up to the stone
            var b = WithStone(5, (4, 1), (7, 2));
            b.Move(Direction.Left);
            Assert.AreEqual(new[] { 1, 0, 2, 0 }, Row(b, 1));
            Assert.IsTrue(b.IsStone(1, 1), "the stone does not move");
        }

        [Test]
        public void ItemsDoNotMergeAcrossTheStone()
        {
            // row 1: [1, S, 1, 0] → left: nothing can move at all
            var b = WithStone(5, (4, 1), (6, 1));
            var r = b.Move(Direction.Left);
            Assert.IsFalse(r.Changed);
            Assert.AreEqual(new[] { 1, 0, 1, 0 }, Row(b, 1));
        }

        [Test]
        public void ItemsMergeOnTheirSideOfTheStone()
        {
            // row 1: [1, 1, S, 0] → right: the two before the stone merge at the stone
            var b = WithStone(6, (4, 1), (5, 1));
            var r = b.Move(Direction.Right);
            Assert.AreEqual(new[] { 0, 2, 0, 0 }, Row(b, 1));
            Assert.AreEqual(CheeseRules.PointsForMerge(1), r.Points);
            // column 2: [3, S, 0, 3] → down: nothing passes the stone
            b = WithStone(6, (2, 3), (14, 3));
            b.Move(Direction.Down);
            Assert.AreEqual(new[] { 3, 0, 0, 3 }, Col(b, 2));
            b.Move(Direction.Up);
            Assert.AreEqual(new[] { 3, 0, 3, 0 }, Col(b, 2), "up: the lower item stops under the stone");
        }

        [Test]
        public void AnItemThatSlidIntoTheStoneBumps()
        {
            var b = WithStone(5, (7, 2));
            var r = b.Move(Direction.Left);
            int id = b.IdAt(1, 2);
            CollectionAssert.Contains(r.Bumped, id);
        }

        [Test]
        public void NothingSpawnsOnTheStone()
        {
            // every cell but the stone is full: no free cell is left
            var items = Enumerable.Range(0, 16).Where(i => i != 5).Select(i => (i, 1 + i % 2 + (i / 4) % 2 * 2)).ToArray();
            var b = WithStone(5);
            foreach (var (i, l) in items) b.Place(i / 4, i % 4, l);
            Assert.IsNull(b.SpawnRandom(new Random(3)));
            Assert.AreEqual(0, b.LevelAt(1, 1));
        }

        [Test]
        public void AFullFieldWithAStoneHasNoMovesWhenNothingMatches()
        {
            var b = WithStone(5);
            int[] pattern = { 1, 2, 1, 2, 2, 0, 2, 1, 1, 2, 1, 2, 2, 1, 2, 1 };
            for (int i = 0; i < 16; i++) if (i != 5) b.Place(i / 4, i % 4, pattern[i]);
            Assert.IsFalse(b.HasMoves());
        }

        [Test]
        public void TheStoneOnlyGoesIntoAnInnerEmptyCell()
        {
            var b = new Board();
            Assert.IsFalse(b.PlaceStone(0), "a corner is at the edge");
            Assert.IsFalse(b.PlaceStone(4), "row 1, column 0 is at the edge");
            b.Place(1, 2, 1);
            Assert.IsFalse(b.PlaceStone(6), "the cell has an item");
            Assert.IsTrue(b.PlaceStone(9));
            for (int seed = 0; seed < 30; seed++)
            {
                var r = new Board();
                r.PlaceStoneRandom(new Random(seed));
                Assert.IsTrue(r.HasStone);
                Assert.IsTrue(r.IsInner(r.Stone / 4, r.Stone % 4));
            }
        }

        [Test]
        public void OnlyLevelTwoHasTheStone()
        {
            for (int level = 1; level <= CheeseLevels.Count; level++)
            {
                var s = new CheeseSession(level);
                s.StartNew(level);
                Assert.AreEqual(level == 2, s.Board.HasStone, $"level {level}");
                Assert.AreEqual(2, s.Board.ToArray().Count(l => l > 0), "two items at the start");
            }
        }

        [Test]
        public void ASavedStoneIsPutBack()
        {
            var s = new CheeseSession(1);
            var cells = new int[16];
            cells[0] = 1;
            s.Restore(cells, 0, 100, false, 1, CheeseRules.MoveLimit, 2, 10);
            Assert.AreEqual(10, s.Board.Stone);
            s.Restore(cells, 0, 100, false, 1, CheeseRules.MoveLimit, 2); // a save made before stones
            Assert.IsTrue(s.Board.HasStone, "level 2 always has a stone");
            s.Restore(cells, 0, 100, false, 1, CheeseRules.MoveLimit, 1, 10);
            Assert.IsFalse(s.Board.HasStone, "level 1 has no stone");
        }
    }
}
