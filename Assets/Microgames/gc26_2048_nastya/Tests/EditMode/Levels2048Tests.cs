using System;
using System.IO;
using NUnit.Framework;

namespace GC26._2048Nastya.Tests
{
    /// <summary>Levels: 4×4 → 2048, 6×6 → 4096, 8×8 → 8192. Every level must be playable, winnable and saved.</summary>
    public class Levels2048Tests
    {
        [TestCase(4, 2048)]
        [TestCase(6, 4096)]
        [TestCase(5, 4096)] // Zodiac: Pisces
        [TestCase(8, 8192)]
        public void Goal_GrowsWithTheBoard(int size, int goal)
        {
            Assert.AreEqual(goal, Levels2048.GoalFor(size));
            Assert.AreEqual(goal, GameState2048.NewGame(new TileSpawner2048(new Random(1)), 0, size).Goal);
        }

        [Test]
        public void EveryLevel_IsAValidBoardSize()
        {
            Assert.AreEqual(Board2048.DefaultSize, Levels2048.Sizes[0], "level 1 is the classic 4x4");
            foreach (int size in Levels2048.Sizes)
                Assert.DoesNotThrow(() => new Board2048(size), $"{size}x{size}");
        }

        [TestCase(6)]
        [TestCase(8)]
        public void BigBoard_MovesAndMergesAcrossTheWholeRow(int size)
        {
            var values = new int[size * size];
            values[size - 2] = 2;
            values[size - 1] = 2; // the two right cells of the top row
            var board = Board2048.FromValues(size, values);

            var r = board.Move(Direction2048.Left);

            Assert.IsTrue(r.Moved);
            Assert.AreEqual(4, board.Get(0, 0)?.Value);
            Assert.AreEqual(1, size * size - board.EmptyCount());
        }

        /// <summary>On a bigger board 2048 is not the win any more: only the level's own goal is.</summary>
        [TestCase(4, 1024, true)]
        [TestCase(6, 1024, false)]
        [TestCase(6, 2048, true)]
        [TestCase(8, 2048, false)]
        [TestCase(8, 4096, true)]
        [TestCase(5, 1024, false)]
        [TestCase(5, 2048, true)] // Aquarius + Aquarius = Pisces
        public void Win_OnlyAtTheLevelGoal(int size, int half, bool wins)
        {
            var values = new int[size * size];
            values[0] = half;
            values[1] = half;
            var s = new GameState2048(Board2048.FromValues(size, values));
            var r = new MoveResult2048();

            Assert.IsTrue(s.TryMove(Direction2048.Left, new TileSpawner2048(new Random(3)), r, out _));
            Assert.AreEqual(wins, s.ShouldShowWin(r));
        }

        [TestCase(6)]
        [TestCase(8)]
        public void BigBoard_LongRandomGame_StaysValid(int size)
        {
            // Random play rarely ends on a big board (lots of room), so play a long stretch and check the model.
            var rng = new Random(size);
            var spawner = new TileSpawner2048(rng);
            var s = GameState2048.NewGame(spawner, 0, size);
            var r = new MoveResult2048();
            for (int i = 0; i < 2000 && !s.IsOver; i++)
                s.TryMove((Direction2048)rng.Next(4), spawner, r, out _);
            Assert.Greater(s.Moves, 500);
            Assert.Greater(s.Score, 0);
            foreach (int v in s.Board.ToValues())
                Assert.IsTrue(v == 0 || Board2048.IsPowerOfTwo(v));
        }

        [TestCase(6)]
        [TestCase(8)]
        public void BigBoard_FullWithoutPairs_IsGameOver(int size)
        {
            var values = new int[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    values[y * size + x] = (x + y) % 2 == 0 ? 2 : 4; // checkerboard: no equal neighbours
            Assert.IsTrue(new GameState2048(Board2048.FromValues(size, values)).IsOver);
        }

        [Test]
        public void Save_KeepsLevelAndBestPerLevel()
        {
            string folder = Path.Combine(Path.GetTempPath(), "gc26_2048_nastya_levels_" + Guid.NewGuid().ToString("N"));
            var store = new SaveStore2048(folder, "gc26_2048_nastya_levels_test_");
            store.DeleteAll();
            try
            {
                Assert.AreEqual(4, store.Level, "level 1 by default");
                store.SaveBest(300);        // 4x4
                store.SaveBest(900, 8);     // 8x8
                Assert.AreEqual(300, store.LoadBest());
                Assert.AreEqual(900, store.LoadBest(8));
                Assert.AreEqual(0, store.LoadBest(6));

                var values = new int[64];
                values[0] = 4096;
                values[63] = 2;
                store.SaveGame(new GameState2048(Board2048.FromValues(8, values), score: 50, moves: 3));
                var loaded = store.LoadGame(0);
                Assert.AreEqual(8, loaded.Board.Size);
                Assert.AreEqual(900, loaded.Best, "the 8x8 best, not the 4x4 one");

                store.Level = 6;
                Assert.AreEqual(6, store.Level);
                store.Level = 7; // not a level
                Assert.AreEqual(4, store.Level);
            }
            finally
            {
                store.DeleteAll();
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [TestCase(2, "ARI")]
        [TestCase(4, "TAU")]
        [TestCase(32, "LEO")]
        [TestCase(64, "VIR")]
        [TestCase(2048, "AQU")]
        [TestCase(4096, "PIS")]
        [TestCase(8192, "2ARI")] // after Pisces a new year begins
        [TestCase(16384, "2TAU")]
        public void Zodiac_TileShowsItsSign(int value, string caption)
        {
            Assert.AreEqual(caption, Levels2048.SignCaption(value));
        }

        [TestCase(2, 0, 1)]       // Aries
        [TestCase(4096, 11, 1)]   // Pisces
        [TestCase(8192, 0, 2)]    // Aries of the second year
        [TestCase(16384, 1, 2)]   // Taurus of the second year
        public void Zodiac_SignIconAndYear(int value, int index, int year)
        {
            Assert.AreEqual(index, Levels2048.SignIndex(value));
            Assert.AreEqual(year, Levels2048.SignYear(value));
        }

        [Test]
        public void Zodiac_IsAnAlternativeLevel_WithPiscesAsTheGoal()
        {
            Assert.AreEqual(Levels2048.ZodiacSize, Levels2048.Sizes[Levels2048.Sizes.Length - 1], "after the classic levels");
            Assert.IsTrue(Levels2048.IsZodiac(5));
            Assert.IsFalse(Levels2048.IsZodiac(4));
            Assert.AreEqual(12, Levels2048.Signs.Length);
            Assert.AreEqual("Pisces", Levels2048.GoalName(5));
            Assert.AreEqual("2048", Levels2048.GoalName(4));
            Assert.AreEqual("Zodiac 5 x 5  (Pisces)", Levels2048.Caption(5));
            Assert.AreEqual("6 x 6  (4096)", Levels2048.Caption(6));
        }

        // ---------- help on the hard levels: same goal, kinder spawns ----------

        [TestCase(4, true)]
        [TestCase(5, true)]
        [TestCase(6, false)]
        [TestCase(8, false)]
        public void Help_OnlyOnTheHardLevels(int size, bool help)
        {
            Assert.AreEqual(help, Levels2048.GetsHelp(size));
        }

        [TestCase(4)]
        [TestCase(5)]
        public void Help_NewTileLandsNextToAnEqualTile(int size)
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var values = new int[size * size];
                values[0] = 2; // the only tile, top-left
                var board = Board2048.FromValues(size, values);
                var spawner = new TileSpawner2048(new Random(seed), fourChance: 0f) { Helpful = true };

                var s = spawner.Spawn(board).Value;

                Assert.IsTrue((s.X, s.Y) == (1, 0) || (s.X, s.Y) == (0, 1), $"seed {seed}: ({s.X}, {s.Y})");
            }
        }

        [Test]
        public void Help_SometimesNoTileAfterAMerge_NeverOtherwise()
        {
            var spawner = new TileSpawner2048(new Random(7)) { Helpful = true };
            int skipped = 0, games = 400;
            for (int i = 0; i < games; i++)
            {
                Assert.IsNotNull(spawner.Spawn(new Board2048(4)), "a move without a merge always brings a tile");
                if (spawner.Spawn(new Board2048(4), afterMerge: true) == null) skipped++;
            }
            Assert.That(skipped, Is.InRange(games * 0.15, games * 0.35), "about 25% after a merge");
        }

        [Test]
        public void Help_OffOnTheBigBoards_AndWhenNotHelpful()
        {
            var big = new TileSpawner2048(new Random(1)) { Helpful = true };
            var classic = new TileSpawner2048(new Random(1)); // Helpful is off by default
            for (int i = 0; i < 200; i++)
            {
                Assert.IsNotNull(big.Spawn(new Board2048(6), afterMerge: true), "6x6 plays the classic rules");
                Assert.IsNotNull(classic.Spawn(new Board2048(4), afterMerge: true), "no help unless asked");
            }
        }

        [Test]
        public void Help_KeepsTheGoal()
        {
            Assert.AreEqual(2048, Levels2048.GoalFor(4));
            Assert.AreEqual(4096, Levels2048.GoalFor(Levels2048.ZodiacSize));
        }
    }
}
