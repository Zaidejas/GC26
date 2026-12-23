using NUnit.Framework;

namespace GC26._2048Classic.Tests
{
    /// <summary>The tutorial comments follow the real game: move, new tile, merge, score, then "Make 2048!".</summary>
    public class Tutorial2048Tests
    {
        static MoveResult2048 Move(bool merged)
        {
            var r = new MoveResult2048 { Moved = true };
            if (merged) r.Merges.Add(new TileMerge2048(1, 2, new Tile2048(3, 4), 0, 0));
            return r;
        }

        [Test]
        public void Comments_FollowTheMoves_ToTheGoal()
        {
            var t = new Tutorial2048();
            Assert.AreEqual(Tutorial2048.Step.Move, t.Current);

            Assert.IsTrue(t.OnValidMove(Move(merged: false)));
            Assert.AreEqual(Tutorial2048.Step.NewTile, t.Current);

            Assert.IsTrue(t.OnValidMove(Move(merged: false)));
            Assert.AreEqual(Tutorial2048.Step.Merge, t.Current);

            Assert.IsFalse(t.OnValidMove(Move(merged: false)), "waits until the player merges");
            Assert.AreEqual(Tutorial2048.Step.Merge, t.Current);

            Assert.IsTrue(t.OnValidMove(Move(merged: true)));
            Assert.AreEqual(Tutorial2048.Step.Score, t.Current);

            Assert.IsTrue(t.OnValidMove(Move(merged: false)));
            Assert.IsTrue(t.ReachedGoal);
        }

        [Test]
        public void EarlyMerge_SkipsTheMergeComment()
        {
            var t = new Tutorial2048();
            t.OnValidMove(Move(merged: false));     // → NewTile
            t.OnValidMove(Move(merged: true));      // already merged
            Assert.AreEqual(Tutorial2048.Step.Score, t.Current);
        }

        [Test]
        public void EveryStep_HasAComment()
        {
            foreach (Tutorial2048.Step step in System.Enum.GetValues(typeof(Tutorial2048.Step)))
                Assert.IsFalse(string.IsNullOrWhiteSpace(Tutorial2048.TextFor(step)), step.ToString());
        }
    }
}
