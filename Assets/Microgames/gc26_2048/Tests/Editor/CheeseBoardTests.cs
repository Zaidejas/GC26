using System.Linq;
using NUnit.Framework;

namespace GC26._2048.Tests
{
    public class CheeseBoardTests
    {
        static Board Row(params int[] row)
        {
            var board = new Board();
            var cells = new int[16];
            row.CopyTo(cells, 0);
            board.Load(cells);
            return board;
        }

        static int[] FirstRow(Board b) => Enumerable.Range(0, 4).Select(c => b.LevelAt(0, c)).ToArray();

        [Test]
        public void FourEqualMergeIntoTwo()
        {
            var b = Row(1, 1, 1, 1);
            var r = b.Move(Direction.Left);
            Assert.AreEqual(new[] { 2, 2, 0, 0 }, FirstRow(b));
            Assert.AreEqual(32, r.Points);
        }

        [Test]
        public void MergedItemDoesNotMergeAgainInSameMove()
        {
            var b = Row(1, 1, 2, 0);
            var r = b.Move(Direction.Left);
            Assert.AreEqual(new[] { 2, 2, 0, 0 }, FirstRow(b));
            Assert.AreEqual(16, r.Points);
        }

        [Test]
        public void MergeStartsFromTheMoveSide()
        {
            var b = Row(1, 1, 1, 0);
            b.Move(Direction.Right);
            Assert.AreEqual(new[] { 0, 0, 1, 2 }, FirstRow(b));
        }

        [Test]
        public void GapsCloseBeforeMerging()
        {
            var b = Row(3, 0, 3, 0);
            var r = b.Move(Direction.Left);
            Assert.AreEqual(new[] { 4, 0, 0, 0 }, FirstRow(b));
            Assert.AreEqual(64, r.Points);
        }

        [Test]
        public void TwoCurdsMakeCheeseThatStaysOnTheField()
        {
            var b = Row(7, 7, 1, 0);
            var r = b.Move(Direction.Left);
            Assert.AreEqual(new[] { 8, 1, 0, 0 }, FirstRow(b));
            Assert.AreEqual(1024, r.Points);
            Assert.AreEqual(1, r.Cheeses);
            Assert.IsTrue(r.Events.Any(e => e.Kind == TileEventKind.Merged && e.Level == CheeseRules.CheeseLevel));
        }

        [Test]
        public void ItemsAroundTheCheeseStayApart()
        {
            var b = Row(1, 7, 7, 1);
            b.Move(Direction.Left);
            Assert.AreEqual(new[] { 1, 8, 1, 0 }, FirstRow(b));
        }

        [Test]
        public void TwoCheesesNeverMerge()
        {
            var b = Row(8, 8, 0, 0);
            var r = b.Move(Direction.Left);
            Assert.IsFalse(r.Changed);
            Assert.AreEqual(new[] { 8, 8, 0, 0 }, FirstRow(b));
            b = Row(0, 8, 0, 8);
            r = b.Move(Direction.Left);
            Assert.AreEqual(new[] { 8, 8, 0, 0 }, FirstRow(b));
            Assert.AreEqual(0, r.Points);
            Assert.AreEqual(0, r.Cheeses);
        }

        [Test]
        public void FullFieldWithNeighbouringCheesesHasNoMoves()
        {
            // checkerboard of cheese and grass/hay, plus two cheeses side by side: still no move
            var cells = new int[16];
            for (int i = 0; i < 16; i++) cells[i] = (i / 4 + i % 4) % 2 == 0 ? 8 : (i / 4) % 2 == 0 ? 1 : 2;
            cells[1] = 8;
            var b = new Board();
            b.Load(cells);
            Assert.AreEqual(8, b.LevelAt(0, 0));
            Assert.AreEqual(8, b.LevelAt(0, 1));
            Assert.IsFalse(b.HasMoves());
        }

        [Test]
        public void SavedCheeseLoadsBackOntoTheField()
        {
            Assert.AreEqual(new[] { 8, 3, 0, 0 }, FirstRow(Row(8, 3, 0, 0)));
        }

        [TestCase(1, 16)]
        [TestCase(2, 32)]
        [TestCase(3, 64)]
        [TestCase(4, 128)]
        [TestCase(5, 256)]
        [TestCase(6, 512)]
        [TestCase(7, 1024)]
        public void PointsForEachOfTheSevenMerges(int level, int points)
        {
            var r = Row(level, level, 0, 0).Move(Direction.Left);
            Assert.AreEqual(points, r.Points);
        }

        [Test]
        public void MoveThatChangesNothingIsNotCounted()
        {
            var b = Row(1, 2, 0, 0);
            var r = b.Move(Direction.Left);
            Assert.IsFalse(r.Changed);
            Assert.AreEqual(0, r.Events.Count);
        }

        [Test]
        public void FullBoardWithoutEqualNeighboursHasNoMoves()
        {
            var b = new Board();
            b.Load(new[] { 1, 2, 1, 2, 2, 1, 2, 1, 1, 2, 1, 2, 2, 1, 2, 1 });
            Assert.IsFalse(b.HasMoves());
        }

        [Test]
        public void FullBoardWithEqualNeighboursHasMoves()
        {
            var b = new Board();
            b.Load(new[] { 1, 1, 1, 2, 2, 1, 2, 1, 1, 2, 1, 2, 2, 1, 2, 1 });
            Assert.IsTrue(b.HasMoves());
        }

        [Test]
        public void SessionSpendsAMoveAndSpawnsOnlyOnChange()
        {
            var s = new CheeseSession(1);
            s.Restore(new[] { 1, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, 0, 150, false, 2);
            s.Move(Direction.Left);
            Assert.AreEqual(150, s.MovesLeft);
            s.Move(Direction.Right);
            Assert.AreEqual(149, s.MovesLeft);
            Assert.AreEqual(3, s.Board.ToArray().Count(l => l > 0));
        }

        [Test]
        public void SessionCountsCheeseAndFlagsTheFirstOne()
        {
            var s = new CheeseSession(1);
            s.Restore(new[] { 7, 7, 0, 0, 7, 7, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, 0, 150, false, 7);
            var r = s.Move(Direction.Left);
            Assert.AreEqual(2, s.Cheeses);
            Assert.AreEqual(2048, s.Score);
            Assert.IsTrue(r.FirstCheese);
            Assert.AreEqual(CheeseRules.CheeseLevel, s.BestLevel);
        }

        [Test]
        public void CheeseCounterIsTheCheeseOnTheField()
        {
            var s = new CheeseSession(1);
            s.Restore(new[] { 8, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 8 }, 0, 100, true, 8);
            Assert.AreEqual(2, s.Cheeses, "a loaded game counts the cheese it has");
        }

        [Test]
        public void CheatAddsOneCheeseToAnEmptyCellAndNothingElse()
        {
            var s = new CheeseSession(1);
            s.Restore(new[] { 1, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, 100, 50, false, 2, CheeseRules.MoveLimit, 4); // a level with the mouse
            var e = s.CheatAddCheese();
            Assert.IsTrue(e.HasValue);
            Assert.AreEqual(CheeseRules.CheeseLevel, e.Value.Level);
            Assert.AreEqual(CheeseRules.CheeseLevel, s.Board.LevelAt(e.Value.Row, e.Value.Col));
            Assert.AreEqual(e.Value.Id, s.Board.IdAt(e.Value.Row, e.Value.Col));
            Assert.AreEqual(1, s.Cheeses);
            Assert.AreEqual(1, s.Board.LevelAt(0, 0), "items already there stay");
            Assert.AreEqual(2, s.Board.LevelAt(0, 1));
            Assert.AreEqual(100, s.Score);
            Assert.AreEqual(50, s.MovesLeft);
            Assert.AreEqual(2, s.BestLevel, "a cheat is not a record");
            Assert.AreEqual(MouseState.Coming, s.Mouse.State, "the mouse reacts like to any new cheese");
        }

        [Test]
        public void CheatDoesNothingOnAFullField()
        {
            var s = new CheeseSession(1);
            s.Restore(new[] { 1, 2, 1, 2, 2, 1, 2, 1, 1, 2, 1, 2, 2, 1, 2, 1 }, 0, 50, false, 2);
            Assert.IsFalse(s.CheatAddCheese().HasValue);
            Assert.AreEqual(0, s.Cheeses);
        }

        [Test]
        public void CheatThatLeavesNoMovesEndsTheGame()
        {
            var s = new CheeseSession(1);
            s.Restore(new[] { 1, 2, 1, 2, 2, 1, 2, 1, 1, 2, 1, 2, 2, 1, 2, 0 }, 0, 50, false, 2);
            Assert.IsTrue(s.CheatAddCheese().HasValue);
            Assert.AreEqual(EndReason.BoardFull, s.Ended);
        }

        [Test]
        public void CheatThatFillsTheFieldButLeavesAMergeKeepsTheGameGoing()
        {
            var s = new CheeseSession(1);
            s.Restore(new[] { 1, 1, 2, 1, 2, 3, 1, 2, 1, 2, 3, 1, 2, 1, 2, 0 }, 0, 50, false, 3);
            Assert.IsTrue(s.CheatAddCheese().HasValue);
            Assert.IsFalse(s.IsOver);
        }

        [Test]
        public void SessionEndsWhenMovesRunOut()
        {
            var s = new CheeseSession(1);
            s.Restore(new[] { 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, 0, 1, false, 1);
            s.Move(Direction.Right);
            Assert.AreEqual(EndReason.OutOfMoves, s.Ended);
        }

        [Test]
        public void NewGameStartsWithTwoGrassAnd180Moves()
        {
            Assert.AreEqual(180, CheeseRules.MoveLimit);
            var s = new CheeseSession(7);
            s.StartNew();
            var cells = s.Board.ToArray();
            Assert.AreEqual(2, cells.Count(l => l == 1));
            Assert.AreEqual(14, cells.Count(l => l == 0));
            Assert.AreEqual(CheeseRules.MoveLimit, s.MovesLeft);
        }

        [Test]
        public void GameSavedUnderTheOldLimitCountsMovesMadeFromIt()
        {
            var s = new CheeseSession(7);
            s.Restore(new[] { 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, 0, 40, false, 1,
                CheeseSaveData.LegacyMoveLimit);
            Assert.AreEqual(150, s.MoveLimit);
            Assert.AreEqual(110, s.MovesMade);
        }

        [Test]
        public void SaveWithoutLimitIsTheOld150MoveGame()
        {
            Assert.AreEqual(150, new CheeseSaveData { moves = 40 }.MoveLimit);
            Assert.AreEqual(300, new CheeseSaveData { moves = 40, limit = 300 }.MoveLimit);
        }

        // ---- bumps: items that slid into each other without merging (jelly squash in the view) ----

        static int Id(Board b, int col) => b.IdAt(0, col);

        [Test]
        public void SlidingIntoAnotherItemBumpsBoth()
        {
            var b = Row(1, 0, 2, 0);
            int grass = Id(b, 0), hay = Id(b, 2);
            var r = b.Move(Direction.Left);
            Assert.AreEqual(Direction.Left, r.Direction);
            CollectionAssert.AreEquivalent(new[] { grass, hay }, r.Bumped);
        }

        [Test]
        public void SlidingToTheWallIsNotABump()
        {
            var b = Row(0, 0, 3, 0);
            var r = b.Move(Direction.Left);
            Assert.IsTrue(r.Changed);
            CollectionAssert.IsEmpty(r.Bumped);
        }

        [Test]
        public void ItemsAlreadyTouchingDoNotBump()
        {
            var b = Row(1, 2, 0, 0);
            var r = b.Move(Direction.Right);
            Assert.AreEqual(new[] { 0, 0, 1, 2 }, FirstRow(b));
            CollectionAssert.IsEmpty(r.Bumped, "they slid together, nothing hit them");
        }

        [Test]
        public void MergedItemGlowsInsteadOfBumping()
        {
            var b = Row(1, 1, 0, 2);
            int hay = Id(b, 3);
            var r = b.Move(Direction.Left);
            Assert.AreEqual(new[] { 2, 2, 0, 0 }, FirstRow(b));
            CollectionAssert.AreEquivalent(new[] { hay }, r.Bumped);
        }

        [Test]
        public void TrainOfItemsAllBumpWhenTheFrontOneHits()
        {
            var b = Row(1, 0, 2, 3);
            int a = Id(b, 0), c = Id(b, 2), d = Id(b, 3);
            var r = b.Move(Direction.Left);
            Assert.AreEqual(new[] { 1, 2, 3, 0 }, FirstRow(b));
            CollectionAssert.AreEquivalent(new[] { a, c, d }, r.Bumped);
        }
    }
}
