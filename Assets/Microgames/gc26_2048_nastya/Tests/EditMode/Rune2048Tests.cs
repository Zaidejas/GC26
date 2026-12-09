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
            Assert.AreEqual(1, s.RuneStep);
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
            s.RuneStep = 1;
            Assert.AreEqual(P2, Play(s, Direction2048.Left)?.Tile.Value);
        }

        [Test]
        public void Part2_ComesWithScoreOver3000()
        {
            var s = State(2999, 2, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, P1);
            s.RuneStep = 1;
            Assert.AreEqual(P2, Play(s, Direction2048.Left)?.Tile.Value);
        }

        [Test]
        public void Part3_ComesAfter15MovesApart()
        {
            var s = State(0, P1, 0, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, P2);
            s.RuneStep = 2;
            Assert.AreNotEqual(P3, Play(s, Direction2048.Down)?.Tile.Value);
            Assert.AreEqual(1, s.RuneTimer);
            s.RuneTimer = Rune2048.Part3AfterMoves - 1;
            Assert.AreEqual(P3, Play(s, Direction2048.Up)?.Tile.Value, "the 15th move");
        }

        [Test]
        public void Part3_ComesAtOnceWhenTheFirstTwoJoin()
        {
            var s = State(0, P1, P2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            s.RuneStep = 2;
            Assert.AreEqual(P3, Play(s, Direction2048.Left)?.Tile.Value);
            Assert.IsTrue(s.Board.Contains(P12));
        }

        [Test]
        public void Level1_IsPassedWith2048AndTheRune()
        {
            var s = State(0, 1024, 1024, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            s.RuneStep = 3;
            var r = new MoveResult2048();
            Assert.IsTrue(s.TryMove(Direction2048.Left, new TileSpawner2048(new Random(1)), r, out _));
            Assert.IsFalse(s.ShouldShowWin(r), "2048 without the rune");

            s = State(0, 1024, 1024, 0, 0, P12, P3, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            s.RuneStep = 3;
            Assert.IsTrue(s.TryMove(Direction2048.Left, new TileSpawner2048(new Random(1)), r, out _));
            Assert.IsTrue(Rune2048.Made(r, Rune2048.Full));
            Assert.IsTrue(s.RuneDone);
            Assert.IsTrue(s.ShouldShowWin(r));
        }

        [Test]
        public void TheRune_PlaysToTheGoal_AndNeverLoses([Range(0, 19)] int seed)
        {
            var s = State(5000, 512, 256, 128, 64, 0, 0, 0, 0, 8, 4, 2, 0, 2, 0, 0, 0);
            s.RuneStep = 3;
            s.RuneDone = true;
            s.RuneApplied = true;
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

        // ---------- level 2 (6x6): two runes ----------

        const int Q1 = Rune2048.Rune2Part1, Q2 = Rune2048.Rune2Part2, Q12 = Rune2048.Rune2Part12, Q3 = Rune2048.Rune2Part3;

        static GameState2048 State6(int score, params (int x, int y, int v)[] tiles)
        {
            var values = new int[36];
            foreach (var t in tiles) values[t.y * 6 + t.x] = t.v;
            return new GameState2048(Board2048.FromValues(6, values), score);
        }

        [Test]
        public void SecondRune_JoinsInOrder_AndDifferentRunesClash()
        {
            Assert.AreEqual(Q12, Rune2048.Merge(Q1, Q2));
            Assert.AreEqual(Rune2048.Rune2Full, Rune2048.Merge(Q12, Q3));
            Assert.AreEqual(0, Rune2048.Merge(Q1, Q3));
            int ice = Rune2048.Merge(P1, Q1);
            Assert.IsTrue(Rune2048.IsClash(ice));
            Assert.AreEqual((P1, Q1), Rune2048.Unfreeze(ice));
            Assert.AreEqual((P12, Q12), Rune2048.Unfreeze(Rune2048.Merge(Q12, P12)));
            Assert.AreEqual(0, Rune2048.Merge(ice, P1));
            Assert.AreEqual(0, Rune2048.Merge(ice, ice));
            foreach (int v in new[] { P1, P2, P12, P3, Rune2048.Full, Q1, Q2, Q12, Q3, Rune2048.Rune2Full, ice })
                Assert.IsTrue(Rune2048.IsRune(v), v.ToString());
            Assert.IsFalse(Rune2048.IsRune(-5), "parts 1 and 3 never make one tile");
            Assert.IsFalse(Rune2048.IsRune(-9), "pieces of both runes never make one tile");
        }

        [Test]
        public void Clash_FreezesAndThawsApart()
        {
            var s = State6(150, (0, 0, P12), (1, 0, Q1), (0, 2, 2));
            s.RuneStep = 4;
            Play(s, Direction2048.Left);
            Assert.IsFalse(s.IsOver, "a clash no longer ends the game");
            var frozen = s.Board.Get(0, 0).Value.Value;
            Assert.IsTrue(Rune2048.IsClash(frozen));

            for (int seed = 0; seed < 20; seed++)
            {
                var copy = new GameState2048(s.Board.Clone(), s.Score);
                Assert.IsTrue(copy.Thaw(0, 0, new TileSpawner2048(new Random(seed)), out var a, out var b));
                Assert.AreEqual(50, copy.Score);
                Assert.AreEqual(P12, a.Tile.Value);
                Assert.AreEqual(Q1, b.Tile.Value);
                Assert.AreNotEqual(a.X, b.X);
                Assert.AreNotEqual(a.Y, b.Y);
                Assert.IsTrue(Math.Abs(a.X - b.X) >= 2 || Math.Abs(a.Y - b.Y) >= 2, "a cell between them");
                for (int d = 0; d < 4; d++)
                {
                    var next = copy.Board.Clone();
                    next.Move((Direction2048)d, new MoveResult2048());
                    Assert.IsFalse(ContainsClash(next), "the next move cannot refreeze them");
                }
            }

            var poor = new GameState2048(s.Board.Clone(), 99);
            Assert.IsFalse(poor.Thaw(0, 0, new TileSpawner2048(new Random(1)), out _, out _), "a thaw costs 100 points");
        }

        static bool ContainsClash(Board2048 board)
        {
            foreach (int v in board.ToValues()) if (Rune2048.IsClash(v)) return true;
            return false;
        }

        [Test]
        public void Level2_PartsComeOnItsOwnSchedule()
        {
            var s = State6(0, (0, 0, 16), (1, 0, 16));
            Assert.AreEqual(P1, Play(s, Direction2048.Left)?.Tile.Value, "tile 32");

            s = State6(0, (0, 0, 64), (1, 0, 64), (5, 5, P1));
            s.RuneStep = 1;
            Assert.AreEqual(P2, Play(s, Direction2048.Left)?.Tile.Value, "tile 128");
            Assert.AreEqual(Q1, s.ExtraSpawn?.Tile.Value, "the second rune starts with it");

            s = State6(0, (0, 0, P1), (1, 0, P2), (5, 5, Q1));
            s.RuneStep = 2;
            Assert.AreEqual(P3, Play(s, Direction2048.Left)?.Tile.Value, "1 and 2 joined");
            Assert.AreEqual(Q2, s.ExtraSpawn?.Tile.Value);

            s = State6(0, (0, 0, Q1), (0, 5, Q2), (3, 3, 2));
            s.RuneStep = 3;
            s.RuneTimer = Rune2048.Part3AfterMoves - 1;
            Assert.AreEqual(Q3, Play(s, Direction2048.Right)?.Tile.Value, "15 moves apart");
            Assert.AreEqual(4, s.RuneStep);
            Assert.IsNull(s.ExtraSpawn);
        }

        [Test]
        public void Level2_IsPassedWith4096AndBothRunes_TheRuneWaitsForYes()
        {
            var s = State6(0, (0, 0, 2048), (1, 0, 2048), (0, 1, P12), (1, 1, P3));
            s.RuneStep = 4;
            var r = new MoveResult2048();
            Assert.IsTrue(s.TryMove(Direction2048.Left, new TileSpawner2048(new Random(1)), r, out _));
            Assert.IsTrue(s.RuneDone);
            Assert.IsFalse(s.RuneApplied, "level 2 asks first");
            Assert.IsFalse(s.ShouldShowWin(r), "the second rune is missing");

            s.Rune2Done = true;
            Assert.IsTrue(s.ShouldShowWin(r));
        }

        [Test]
        public void TheRune_PlaysTo4096On6x6([Range(0, 9)] int seed)
        {
            var s = State6(20000, (0, 0, 1024), (1, 0, 512), (2, 0, 256), (3, 0, 128), (0, 2, 8), (1, 2, 4));
            s.RuneStep = 4;
            s.RuneDone = s.Rune2Done = s.RuneApplied = true;
            var spawner = new TileSpawner2048(new Random(seed));
            var r = new MoveResult2048();
            int moves = 0;
            while (s.AutoplayDue)
            {
                var dir = Rune2048.AutoMove(s.Board);
                Assert.IsTrue(dir.HasValue, "stuck after " + moves);
                Assert.IsTrue(s.TryMove(dir.Value, spawner, r, out _));
                Assert.IsFalse(s.IsOver);
                Assert.Less(++moves, 400, "too long to watch");
            }
            Console.WriteLine($"6x6 autoplay seed {seed}: {moves} moves");
            Assert.IsTrue(s.ShouldShowWin(r));
        }

        [Test]
        public void TransformRune_RaisesANumberToTheNextOne()
        {
            var s = State6(0, (0, 0, 8), (1, 0, 32), (2, 0, Q1));
            Play(s, Direction2048.Down); // leaves an undo step behind
            int x = 0, y = 5;
            Assert.AreEqual(8, s.Board.Get(x, y)?.Value);
            Assert.AreEqual(16, s.UseTransformRune(x, y)?.Value, "8 becomes 16");
            Assert.AreEqual(16, s.Board.Get(x, y)?.Value);
            Assert.IsFalse(s.CanUndo, "the used runes cannot come back");
            Assert.IsNull(s.UseTransformRune(2, 5), "a rune tile is not a number");
            Assert.IsNull(s.UseTransformRune(3, 0), "an empty cell");
        }

        [Test]
        public void TransformRune_ToTheGoal_PassesTheLevel()
        {
            var s = State6(0, (0, 0, 2048), (1, 0, 2));
            s.RuneDone = s.Rune2Done = true;
            Assert.IsFalse(s.ShouldShowWin());
            s.UseTransformRune(0, 0);
            Assert.IsTrue(s.ShouldShowWin(), "4096 and both runes");
        }

        // ---------- level 3 (8x8): three runes ----------

        const int R1 = Rune2048.Rune3Part1, R2 = Rune2048.Rune3Part2, R12 = Rune2048.Rune3Part12, R3 = Rune2048.Rune3Part3;

        static GameState2048 State8(int score, params (int x, int y, int v)[] tiles)
        {
            var values = new int[64];
            foreach (var t in tiles) values[t.y * 8 + t.x] = t.v;
            return new GameState2048(Board2048.FromValues(8, values), score);
        }

        [Test]
        public void ThirdRune_JoinsInOrder_AndClashesWithTheOthers()
        {
            Assert.AreEqual(R12, Rune2048.Merge(R1, R2));
            Assert.AreEqual(Rune2048.Rune3Full, Rune2048.Merge(R3, R12));
            Assert.AreEqual(0, Rune2048.Merge(R2, R3));
            Assert.AreEqual((P1, R1), Rune2048.Unfreeze(Rune2048.Merge(R1, P1)));
            Assert.AreEqual((Q12, R12), Rune2048.Unfreeze(Rune2048.Merge(Q12, R12)));
            Assert.AreEqual(0, Rune2048.Merge(Rune2048.Merge(R1, P1), R1));
            foreach (int v in new[] { R1, R2, R12, R3, Rune2048.Rune3Full })
                Assert.IsTrue(Rune2048.IsRune(v), v.ToString());
            Assert.IsFalse(Rune2048.IsRune(-(64 | 8)), "pieces of runes II and III never make one tile");
            for (int r = 0; r < 3; r++) Assert.AreEqual(r, Rune2048.Which(Rune2048.FullOf(r)));
        }

        [Test]
        public void Level3_PartsComeFaster()
        {
            var s = State8(0, (0, 0, 8), (1, 0, 8));
            Assert.AreEqual(P1, Play(s, Direction2048.Left)?.Tile.Value, "tile 16");

            s = State8(0, (0, 0, 32), (1, 0, 32), (7, 7, P1));
            s.RuneStep = 1;
            Assert.AreEqual(P2, Play(s, Direction2048.Left)?.Tile.Value, "tile 64");
            Assert.AreEqual(Q1, s.ExtraSpawn?.Tile.Value);

            s = State8(0, (0, 0, P1), (0, 7, P2), (3, 3, 2), (7, 5, Q1)); // Q1 in its own row: no clash
            s.RuneStep = 2;
            s.RuneTimer = Rune2048.FastAfterMoves - 1;
            Assert.AreEqual(P3, Play(s, Direction2048.Right)?.Tile.Value, "10 moves apart, not 15");
            Assert.AreEqual(Q2, s.ExtraSpawn?.Tile.Value);

            s = State8(0, (0, 0, Q1), (1, 0, Q2));
            s.RuneStep = 3;
            Assert.AreEqual(Q3, Play(s, Direction2048.Left)?.Tile.Value, "II-1 and II-2 joined");
            Assert.AreEqual(R1, s.ExtraSpawn?.Tile.Value, "rune III starts with it");

            s = State8(3000, (0, 0, 2), (1, 0, 2), (7, 7, R1));
            s.RuneStep = 4;
            Assert.AreEqual(R2, Play(s, Direction2048.Left)?.Tile.Value, "score over 3000");

            s = State8(0, (0, 0, R1), (1, 0, R2));
            s.RuneStep = 5;
            Assert.AreEqual(R3, Play(s, Direction2048.Left)?.Tile.Value, "III-1 and III-2 joined");
            Assert.AreEqual(6, s.RuneStep);
        }

        [Test]
        public void Level3_IsPassedWith8192AndAllThreeRunes()
        {
            var s = State8(0, (0, 0, 4096), (1, 0, 4096), (0, 1, R12), (1, 1, R3));
            s.RuneStep = 6;
            s.RuneDone = s.Rune2Done = true;
            var r = new MoveResult2048();
            Assert.IsTrue(s.TryMove(Direction2048.Left, new TileSpawner2048(new Random(1)), r, out _));
            Assert.IsTrue(Rune2048.Made(r, Rune2048.Rune3Full));
            Assert.IsTrue(s.Rune3Done);
            Assert.IsTrue(s.ShouldShowWin(r));
            s.WonShown = false;
            s.Rune2Done = false;
            Assert.IsFalse(s.ShouldShowWin(r), "every rune of the level is needed");
        }

        [Test]
        public void MoveRune_PutsATileInAnyEmptyCell()
        {
            var s = State8(0, (0, 0, 8), (7, 7, 2));
            Play(s, Direction2048.Up); // leaves an undo step behind
            int id = s.Board.Get(0, 0)?.Id ?? 0;
            Assert.IsTrue(s.UseMoveRune(0, 0, 4, 5));
            Assert.IsTrue(s.Board.IsEmpty(0, 0));
            Assert.AreEqual(8, s.Board.Get(4, 5)?.Value);
            Assert.AreEqual(id, s.Board.Get(4, 5)?.Id, "the same tile, so it slides");
            Assert.IsFalse(s.CanUndo);
            Assert.IsFalse(s.UseMoveRune(4, 5, 7, 0), "the cell is taken");
            Assert.IsFalse(s.UseMoveRune(3, 3, 3, 4), "no tile there");

            // II + III: move a tile, then raise the same tile
            Assert.AreEqual(16, s.UseTransformRune(4, 5)?.Value);
        }

        [Test]
        public void TheRune_PlaysTo8192On8x8([Range(0, 4)] int seed)
        {
            var s = State8(50000, (0, 0, 2048), (1, 0, 1024), (2, 0, 512), (3, 0, 256), (0, 2, 8), (1, 2, 4));
            s.RuneStep = 6;
            s.RuneDone = s.Rune2Done = s.Rune3Done = s.RuneApplied = true;
            var spawner = new TileSpawner2048(new Random(seed));
            var r = new MoveResult2048();
            int moves = 0;
            while (s.AutoplayDue)
            {
                var dir = Rune2048.AutoMove(s.Board);
                Assert.IsTrue(dir.HasValue, "stuck after " + moves);
                Assert.IsTrue(s.TryMove(dir.Value, spawner, r, out _));
                Assert.IsFalse(s.IsOver);
                Assert.Less(++moves, 400, "too long to watch");
            }
            Console.WriteLine($"8x8 autoplay seed {seed}: {moves} moves");
            Assert.IsTrue(s.ShouldShowWin(r));
        }

        [Test]
        public void Undo_BringsTheRuneBack()
        {
            var s = State(0, P1, P2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            s.RuneStep = 2;
            Play(s, Direction2048.Left);
            Assert.IsTrue(s.TryUndo());
            Assert.AreEqual(2, s.RuneStep);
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
                s.RuneStep = 3;
                s.RuneTimer = 7;
                store.SaveGame(s);
                var loaded = store.LoadGame(0);
                Assert.AreEqual(3, loaded.RuneStep);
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
