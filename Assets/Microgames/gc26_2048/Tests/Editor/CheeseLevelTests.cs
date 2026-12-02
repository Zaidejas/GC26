using NUnit.Framework;

namespace GC26._2048.Tests
{
    public class CheeseLevelTests
    {
        static readonly int[] Empty = new int[16];

        static int[] With(params (int index, int level)[] items)
        {
            var cells = new int[16];
            foreach (var (index, level) in items) cells[index] = level;
            return cells;
        }

        [Test]
        public void ThereAreFiveLevelsAndOnlyTheFirstIsOpenAtTheStart()
        {
            Assert.AreEqual(5, CheeseLevels.Count);
            Assert.IsTrue(CheeseLevels.IsUnlocked(1, 0));
            for (int level = 2; level <= CheeseLevels.Count; level++)
                Assert.IsFalse(CheeseLevels.IsUnlocked(level, 0), $"level {level}");
            Assert.IsFalse(CheeseLevels.IsDone(1, 0));
        }

        [Test]
        public void WinningALevelOpensTheNextOne()
        {
            int done = CheeseLevels.AfterWin(0, 1);
            Assert.AreEqual(1, done);
            Assert.IsTrue(CheeseLevels.IsDone(1, done));
            Assert.IsTrue(CheeseLevels.IsUnlocked(2, done));
            Assert.IsFalse(CheeseLevels.IsUnlocked(3, done));
        }

        [Test]
        public void ReplayingAnEarlierLevelChangesNothing()
        {
            Assert.AreEqual(3, CheeseLevels.AfterWin(3, 1));
        }

        [Test]
        public void ALockedLevelCannotBeWon()
        {
            Assert.AreEqual(1, CheeseLevels.AfterWin(1, 4));
        }

        [Test]
        public void ProgressStaysWithinTheLevels()
        {
            Assert.AreEqual(5, CheeseLevels.AfterWin(5, 5));
            Assert.AreEqual(0, CheeseLevels.ClampDone(-3));
            Assert.AreEqual(5, CheeseLevels.ClampDone(99));
            Assert.AreEqual(0, CheeseLevels.Next(5));
            Assert.AreEqual(3, CheeseLevels.Next(2));
            Assert.AreEqual(1, CheeseLevels.Clamp(0), "a save from before levels is level 1");
            Assert.AreEqual(1, CheeseLevels.Clamp(42));
        }

        [Test]
        public void OnlyAWinWithMorePointsBeatsTheLevelBest()
        {
            Assert.IsTrue(CheeseLevels.IsBetter(true, 500, 0), "the first win sets the best");
            Assert.IsTrue(CheeseLevels.IsBetter(true, 900, 800));
            Assert.IsFalse(CheeseLevels.IsBetter(true, 800, 800));
            Assert.IsFalse(CheeseLevels.IsBetter(false, 5000, 800), "a lost game does not count");
        }

        [Test]
        public void EveryLevelHasTheGameMoveLimit()
        {
            for (int level = 1; level <= CheeseLevels.Count; level++)
                Assert.AreEqual(CheeseRules.MoveLimit, CheeseLevels.Moves(level));
        }

        [Test]
        public void NewGameKeepsItsLevel()
        {
            var s = new CheeseSession(3);
            s.StartNew(4);
            Assert.AreEqual(4, s.Level);
            Assert.AreEqual(CheeseLevels.Moves(4), s.MovesLeft);
            s.StartNew(9);
            Assert.AreEqual(1, s.Level, "not a level: level 1");
        }

        [Test]
        public void CheeseOnTheFieldAfterTheLastMoveWinsTheLevel()
        {
            var s = new CheeseSession(1);
            s.Restore(With((0, 8), (15, 1)), 0, 1, true, 8, CheeseRules.MoveLimit, 2);
            s.Move(Direction.Left);
            Assert.AreEqual(EndReason.OutOfMoves, s.Ended);
            Assert.IsTrue(s.Won);
            Assert.AreEqual(2, s.Level);
        }

        [Test]
        public void NoCheeseAfterTheLastMoveLosesTheLevel()
        {
            var s = new CheeseSession(1);
            s.Restore(With((0, 7), (15, 1)), 0, 1, true, 7);
            s.Move(Direction.Left);
            Assert.AreEqual(EndReason.OutOfMoves, s.Ended);
            Assert.IsFalse(s.Won);
        }

        [Test]
        public void AFullFieldLosesTheLevelEvenWithCheese()
        {
            Assert.IsFalse(CheeseLevels.IsWon(EndReason.BoardFull, 3));
            Assert.IsFalse(CheeseLevels.IsWon(EndReason.None, 3));
            Assert.IsTrue(CheeseLevels.IsWon(EndReason.OutOfMoves, CheeseLevels.CheeseGoal));
        }

        [Test]
        public void TheGameIsNotWonBeforeItEnds()
        {
            var s = new CheeseSession(1);
            s.Restore(With((0, 8)), 0, 50, true, 8);
            Assert.IsFalse(s.Won);
        }

        [Test]
        public void CheatLeavesOneMoveAndTheNextMoveEndsTheLevel()
        {
            var s = new CheeseSession(1);
            s.Restore(With((0, 8), (15, 1)), 0, 120, true, 8);
            Assert.IsTrue(s.CheatLastMove());
            Assert.AreEqual(1, s.MovesLeft);
            s.Move(Direction.Left);
            Assert.IsTrue(s.Won);
            Assert.IsFalse(s.CheatLastMove(), "nothing to do after the end");
        }

        [Test]
        public void SaveKeepsTheLevelAndOldSavesAreLevelOne()
        {
            Assert.AreEqual(1, new CheeseSaveData { moves = 40 }.Level);
            Assert.AreEqual(3, new CheeseSaveData { moves = 40, level = 3 }.Level);
            var s = new CheeseSession(1);
            s.Restore(Empty, 0, 40, false, 0, CheeseRules.MoveLimit, 5);
            Assert.AreEqual(5, s.Level);
        }
    }
}
