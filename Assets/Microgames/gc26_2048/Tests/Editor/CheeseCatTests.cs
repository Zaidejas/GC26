using NUnit.Framework;

namespace GC26._2048.Tests
{
    public class CheeseCatTests
    {
        // a cheese in the top-right corner (it never moves right) and a grass in the bottom-left corner
        static int[] Cells(bool cheese)
        {
            var cells = new int[16];
            if (cheese) cells[3] = CheeseRules.CheeseLevel;
            cells[12] = 1;
            return cells;
        }

        static CheeseSession Game(int score, bool hole = true)
        {
            var s = new CheeseSession(1);
            s.Restore(Cells(true), score, 150, true, CheeseRules.CheeseLevel, CheeseRules.MoveLimit, 4); // only level 4 has the cat
            if (hole) s.Mouse.Restore(MouseState.Here, CheeseRules.MouseRunEvery, 3, 3);
            return s;
        }

        // plain moves: the field is set back each time, so the grass slides right and nothing merges or fills up
        static MoveResult Move(CheeseSession s, bool cheese = true)
        {
            s.Board.Load(Cells(cheese));
            var r = s.Move(Direction.Right);
            Assert.IsTrue(r.Changed);
            return r;
        }

        static void Moves(CheeseSession s, int count, bool cheese = true)
        {
            for (int i = 0; i < count; i++) Move(s, cheese);
        }

        [Test]
        public void TheBarFillsWithTheScoreUpTo3000()
        {
            Assert.AreEqual(3000, CheeseRules.CatCost);
            Assert.AreEqual(0.5f, Game(1500).CatProgress, 1e-4);
            Assert.AreEqual(1f, Game(9000).CatProgress, 1e-4);
        }

        [Test]
        public void CallingTheCatCosts3000AndScaresTheMouseAway()
        {
            var s = Game(7000);
            Assert.AreEqual(CatStatus.Ready, s.CatStatus);
            Assert.AreEqual(CatStatus.Ready, s.CallCat());
            Assert.AreEqual(4000, s.Score);
            Assert.AreEqual(MouseState.None, s.Mouse.State, "the hole is gone");
            Assert.AreEqual(CheeseRules.CatMoves, s.CatMovesLeft);
            Assert.AreEqual(0f, s.CatProgress, "the bar is reset and stays empty");
        }

        [Test]
        public void TheCatNeedsPointsAndAHole()
        {
            Assert.AreEqual(CatStatus.NeedPoints, Game(2999).CallCat());
            var s = Game(6000, hole: false);
            Assert.AreEqual(CatStatus.NoMouse, s.CallCat());
            Assert.AreEqual(6000, s.Score, "nothing is taken when the cat does not come");
        }

        [Test]
        public void TheCatComesOncePerLevel()
        {
            var s = Game(12000);
            s.CallCat();
            s.Mouse.Restore(MouseState.Here, CheeseRules.MouseRunEvery, 3, 3);
            Assert.AreEqual(CatStatus.Sleeping, s.CallCat());
            Assert.AreEqual(9000, s.Score);
            s.StartNew(2);
            Assert.IsFalse(s.CatUsed, "a new game has its cat again");
        }

        [Test]
        public void NoMouseForTwentyMovesThenItComesBackFiveMovesLater()
        {
            var s = Game(5000);
            s.CallCat();
            Moves(s, CheeseRules.CatMoves - 1);
            Assert.AreEqual(1, s.CatMovesLeft);
            Assert.AreEqual(MouseState.None, s.Mouse.State, "no mouse while the cat is here");
            var last = Move(s);
            Assert.IsTrue(last.CatLeft, "the cat leaves after 20 moves");
            Assert.IsFalse(s.CatHere);
            Assert.AreEqual(MouseState.Coming, s.Mouse.State, "cheese on the field: the mouse is coming");
            Moves(s, CheeseRules.MouseDelayMoves - 1);
            Assert.AreEqual(MouseState.Coming, s.Mouse.State);
            Moves(s, 1);
            Assert.AreEqual(MouseState.Here, s.Mouse.State, "the hole is back 5 moves after the cat left");
        }

        [Test]
        public void NewCheeseWhileTheCatIsHereDoesNotBringTheMouse()
        {
            var s = Game(5000);
            s.CallCat();
            Assert.IsTrue(s.CheatAddCheese().HasValue);
            Assert.AreEqual(MouseState.None, s.Mouse.State);
        }

        [Test]
        public void NoCheeseWhenTheCatLeavesMeansNoMouseYet()
        {
            var s = Game(5000);
            s.CallCat();
            Moves(s, CheeseRules.CatMoves, cheese: false);
            Assert.IsFalse(s.CatHere);
            Assert.AreEqual(MouseState.None, s.Mouse.State);
        }

        [Test]
        public void TheCheatFillsTheBarAndWakesTheCat()
        {
            var s = Game(1200);
            Assert.IsTrue(s.CheatFillCat());
            Assert.AreEqual(CheeseRules.CatCost, s.Score);
            Assert.AreEqual(1f, s.CatProgress, 1e-4);
            Assert.AreEqual(CatStatus.Ready, s.CallCat());
            Assert.IsFalse(s.CheatFillCat(), "not while the cat is guarding");
            s.RestoreCat(true, 0); // the cat left
            s.Mouse.Restore(MouseState.Here, CheeseRules.MouseRunEvery, 3, 3);
            Assert.IsTrue(s.CheatFillCat());
            Assert.AreEqual(CatStatus.Ready, s.CatStatus, "awake again, with a full bar");
            var rich = Game(9000);
            rich.CheatFillCat();
            Assert.AreEqual(9000, rich.Score, "a higher score is kept");
        }

        [Test]
        public void TheEmptyCheatEmptiesTheBar()
        {
            var s = Game(7000);
            Assert.IsTrue(s.CheatEmptyCat());
            Assert.AreEqual(0, s.Score);
            Assert.AreEqual(0f, s.CatProgress, 1e-4);
            Assert.AreEqual(CatStatus.NeedPoints, s.CatStatus);
            Assert.IsFalse(s.CatUsed, "the cat can still come once the bar fills again");
        }

        [Test]
        public void LevelOneHasNoMouseAndNoCat()
        {
            Assert.IsFalse(CheeseLevels.HasMouse(1));
            Assert.IsFalse(CheeseLevels.HasCat(1));
            Assert.IsFalse(CheeseLevels.HasMouse(2), "level 2 has the stone, not the mouse");
            Assert.IsFalse(CheeseLevels.HasCat(2));
            Assert.IsFalse(CheeseLevels.HasMouse(3), "level 3 has neither");
            Assert.IsFalse(CheeseLevels.HasCat(3));
            Assert.IsTrue(CheeseLevels.HasMouse(4));
            Assert.IsTrue(CheeseLevels.HasCat(4));
            Assert.IsFalse(CheeseLevels.HasMouse(5), "level 5 is like level 1");
            Assert.IsFalse(CheeseLevels.HasCat(5));

            var s = new CheeseSession(1);
            s.Restore(Cells(true), 9000, 150, true, CheeseRules.CheeseLevel, CheeseRules.MoveLimit, 1);
            Assert.AreEqual(CatStatus.NotOnThisLevel, s.CatStatus);
            Assert.AreEqual(CatStatus.NotOnThisLevel, s.CallCat());
            Assert.AreEqual(9000, s.Score, "nothing is taken");
            Assert.IsTrue(s.CheatAddCheese().HasValue);
            Moves(s, CheeseRules.MouseDelayMoves + CheeseRules.MouseRunEvery * 3);
            Assert.AreEqual(MouseState.None, s.Mouse.State, "no hole on level 1, however long the cheese stays");
        }

        [Test]
        public void ASavedCatIsPutBack()
        {
            var s = Game(100);
            s.RestoreCat(true, 7);
            Assert.AreEqual(7, s.CatMovesLeft);
            Assert.AreEqual(CatStatus.Sleeping, s.CatStatus);
            s.RestoreCat(false, 7);
            Assert.AreEqual(0, s.CatMovesLeft, "no cat without a call");
        }
    }
}
