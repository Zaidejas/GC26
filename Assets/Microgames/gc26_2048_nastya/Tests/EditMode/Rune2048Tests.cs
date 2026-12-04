using System;
using System.IO;
using NUnit.Framework;

namespace GC26._2048Nastya.Tests
{
    /// <summary>The rune of level 1: parts appear one by one, join only in order, and the whole rune wins the game.</summary>
    public class Rune2048Tests
    {
        const int P1 = Rune2048.Part1, P2 = Rune2048.Part2, P12 = Rune2048.Part12, P3 = Rune2048.Part3;

        static GameState2048 State(int score, params int[] values) =>
            new GameState2048(Board2048.FromValues(4, values), score);

        static TileSpawn2048? Play(GameState2048 s, Direction2048 dir, int seed = 1)
        {
            Assert.IsTrue(s.TryMove(dir, new TileSpawner2048(new Random(seed)), new MoveResult2048(), out var spawned));
            return spawned;
        }

        [Test]
        public void Parts_JoinOnlyInTheOrderTheyAppear()
        {
            Assert.AreEqual(P12, Rune2048.Merge(P1, P2));
            Assert.AreEqual(P12, Rune2048.Merge(P2, P1));
            Assert.AreEqual(Rune2048.Full, Rune2048.Merge(P12, P3));
            Assert.AreEqual(Rune2048.Full, Rune2048.Merge(P3, P12));
            Assert.AreEqual(0, Rune2048.Merge(P1, P3));
            Assert.AreEqual(0, Rune2048.Merge(P2, P3));
            Assert.AreEqual(0, Rune2048.Merge(P1, P1));
            Assert.AreEqual(0, Rune2048.Merge(P1, 2), "a rune part never joins a number");
            Assert.AreEqual(8, Rune2048.Merge(4, 4));
        }

        [Test]
        public void Part1_ComesWithTile128()
        {
            var s = State(0, 64, 64, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            Assert.AreEqual(P1, Play(s, Direction2048.Left)?.Tile.Value);
            Assert.AreEqual(1, s.RuneParts);
        }

        [Test]
        public void Part1_ComesWithScoreOver800_AndNotBefore()
        {
            var s = State(790, 2, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            Assert.AreNotEqual(P1, Play(s, Direction2048.Left)?.Tile.Value, "794 is not enough");
            s = State(799, 2, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            Assert.AreEqual(P1, Play(s, Direction2048.Left)?.Tile.Value);
        }

        [Test]
        public void Part2_ComesWithTile256()
        {
            var s = State(0, 128, 128, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, P1);
            s.RuneParts = 1;
            Assert.AreEqual(P2, Play(s, Direction2048.Left)?.Tile.Value);
        }

        [Test]
        public void Part2_ComesWithScoreOver3000()
        {
            var s = State(2999, 2, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, P1);
            s.RuneParts = 1;
            Assert.AreEqual(P2, Play(s, Direction2048.Left)?.Tile.Value);
        }

        [Test]
        public void Part3_ComesAfter15MovesApart()
        {
            var s = State(0, P1, 0, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, P2);
            s.RuneParts = 2;
            Assert.AreNotEqual(P3, Play(s, Direction2048.Down)?.Tile.Value);
            Assert.AreEqual(1, s.RuneTimer);
            s.RuneTimer = Rune2048.Part3AfterMoves - 1;
            Assert.AreEqual(P3, Play(s, Direction2048.Up)?.Tile.Value, "the 15th move");
        }

        [Test]
        public void Part3_ComesAtOnceWhenTheFirstTwoJoin()
        {
            var s = State(0, P1, P2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            s.RuneParts = 2;
            Assert.AreEqual(P3, Play(s, Direction2048.Left)?.Tile.Value);
            Assert.IsTrue(s.Board.Contains(P12));
        }

        [Test]
        public void Level1_IsPassedWith2048AndTheRune()
        {
            var s = State(0, 1024, 1024, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            s.RuneParts = 3;
            var r = new MoveResult2048();
            Assert.IsTrue(s.TryMove(Direction2048.Left, new TileSpawner2048(new Random(1)), r, out _));
            Assert.IsFalse(s.ShouldShowWin(r), "2048 without the rune");

            s = State(0, 1024, 1024, 0, 0, P12, P3, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            s.RuneParts = 3;
            Assert.IsTrue(s.TryMove(Direction2048.Left, new TileSpawner2048(new Random(1)), r, out _));
            Assert.IsTrue(Rune2048.Assembled(r));
            Assert.IsTrue(s.RuneDone);
            Assert.IsTrue(s.ShouldShowWin(r));
        }

        [Test]
        public void TheRune_PlaysToTheGoal_AndNeverLoses([Range(0, 19)] int seed)
        {
            var s = State(5000, 512, 256, 128, 64, 0, 0, 0, 0, 8, 4, 2, 0, 2, 0, 0, 0);
            s.RuneParts = 3;
            s.RuneDone = true;
            var spawner = new TileSpawner2048(new Random(seed)) { Helpful = true };
            var r = new MoveResult2048();
            int moves = 0;
            while (s.AutoplayDue)
            {
                var dir = Rune2048.AutoMove(s.Board);
                Assert.IsTrue(dir.HasValue, "stuck after " + moves);
                Assert.IsTrue(s.TryMove(dir.Value, spawner, r, out _));
                Assert.IsFalse(s.IsOver);
                Assert.Less(++moves, 300, "too long to watch");
            }
            Assert.GreaterOrEqual(s.Board.MaxValue(), 2048);
            Assert.IsTrue(s.ShouldShowWin(r));
        }

        [Test]
        public void Undo_BringsTheRuneBack()
        {
            var s = State(0, P1, P2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            s.RuneParts = 2;
            Play(s, Direction2048.Left);
            Assert.IsTrue(s.TryUndo());
            Assert.AreEqual(2, s.RuneParts);
            Assert.IsTrue(s.Board.Contains(P1) && s.Board.Contains(P2));
        }

        [Test]
        public void Save_KeepsTheRuneAndTheOpenLevels()
        {
            string folder = Path.Combine(Path.GetTempPath(), "gc26_2048_nastya_rune_" + Guid.NewGuid().ToString("N"));
            var store = new SaveStore2048(folder, "gc26_2048_nastya_rune_test_");
            store.DeleteAll();
            try
            {
                Assert.AreEqual(1, store.UnlockedLevels, "only 4x4 at first");
                Assert.IsFalse(store.IsUnlocked(6));
                Assert.IsTrue(store.UnlockAfter(4));
                Assert.IsTrue(store.IsUnlocked(6));
                Assert.IsFalse(store.IsUnlocked(8));
                Assert.IsFalse(store.UnlockAfter(4), "already open");

                var s = State(10, P12, P3, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2);
                s.RuneParts = 3;
                s.RuneTimer = 7;
                store.SaveGame(s);
                var loaded = store.LoadGame(0);
                Assert.AreEqual(3, loaded.RuneParts);
                Assert.AreEqual(7, loaded.RuneTimer);
                Assert.IsTrue(loaded.Board.Contains(P12) && loaded.Board.Contains(P3));
            }
            finally
            {
                store.DeleteAll();
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }
    }
}
