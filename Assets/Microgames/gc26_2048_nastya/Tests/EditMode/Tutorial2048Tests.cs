using NUnit.Framework;

namespace GC26._2048Nastya.Tests
{
    /// <summary>The hands-on tutorial: every step's asked move works on its board, other moves are refused.</summary>
    public class Tutorial2048Tests
    {
        [Test]
        public void EveryStep_AskedMoveIsValid_AndTheLastEndsTheTutorial()
        {
            var tutorial = new Tutorial2048();
            var result = new MoveResult2048();
            int guard = 0;
            while (!tutorial.IsLastStep && guard++ < 20)
            {
                var asked = tutorial.Current.Expected.Value;
                Assert.IsTrue(tutorial.TryMove(asked, result), $"step {tutorial.Index}: {asked} must move tiles");
                tutorial.Advance();
            }
            Assert.IsTrue(tutorial.IsLastStep);
            Assert.AreEqual(Tutorial2048.Steps.Count - 1, tutorial.Index);
            Assert.AreEqual(2048, tutorial.Board.MaxValue(), "the tutorial ends with a 2048 tile");
        }

        [Test]
        public void WrongDirection_ChangesNothing()
        {
            var tutorial = new Tutorial2048(); // step 0 asks for Left
            var before = tutorial.Board.ToValues();
            Assert.IsFalse(tutorial.TryMove(Direction2048.Right, new MoveResult2048()));
            CollectionAssert.AreEqual(before, tutorial.Board.ToValues());
            Assert.AreEqual(0, tutorial.Index);
        }

        [Test]
        public void MergeOncePerMove_Step()
        {
            var tutorial = new Tutorial2048();
            var result = new MoveResult2048();
            while (!tutorial.Current.Text.Contains("once")) // the "merges only once per move" step
            {
                tutorial.TryMove(tutorial.Current.Expected.Value, result);
                tutorial.Advance();
            }
            tutorial.TryMove(Direction2048.Left, result); // 2 2 2 2
            CollectionAssert.AreEqual(new[] { 4, 4, 0, 0 }, new[]
            {
                tutorial.Board.ToValues()[0], tutorial.Board.ToValues()[1],
                tutorial.Board.ToValues()[2], tutorial.Board.ToValues()[3],
            });
        }
    }
}
