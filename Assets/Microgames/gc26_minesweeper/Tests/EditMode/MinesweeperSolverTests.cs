using System.Diagnostics;
using NUnit.Framework;

namespace GC26.Minesweeper.Tests
{
    // Measures how often a board needs a guess, and checks the "no guessing" generator.
    // The numbers are printed to the test output (Test Runner → select the test → output pane).
    public class MinesweeperSolverTests
    {
        const int BoardsPerLevel = 400;

        static void FirstTap(MinesweeperDifficulty lv, int seed, out int x, out int y)
        {
            // Players tap anywhere, corners included.
            var r = new System.Random(seed * 7919 + 17);
            x = r.Next(lv.Width);
            y = r.Next(lv.Height);
        }

        [Test]
        public void Measure_RandomBoards_ThatNeedAGuess()
        {
            foreach (var lv in MinesweeperDifficulty.All)
            {
                int needGuess = 0, errors = 0;
                for (int i = 0; i < BoardsPerLevel; i++)
                {
                    FirstTap(lv, i, out int fx, out int fy);
                    var b = new MinesweeperBoard(lv.Width, lv.Height, lv.Mines, seed: i);
                    b.PlaceMines(fx, fy);                            // the old, purely random layout
                    var r = MinesweeperSolver.Solve(b, fx, fy);
                    if (r.SolverError) errors++;
                    if (!r.Solved) needGuess++;
                }
                TestContext.WriteLine($"RANDOM {lv.Name}: {needGuess}/{BoardsPerLevel} boards need a guess = {100f * needGuess / BoardsPerLevel:F1}%");
                Assert.AreEqual(0, errors, "the solver made a wrong deduction");
            }
        }

        [Test]
        public void NoGuessGenerator_AlwaysGivesSolvableBoards()
        {
            foreach (var lv in MinesweeperDifficulty.All)
            {
                int gaveUp = 0, notSolvable = 0, totalAttempts = 0, maxAttempts = 0;
                long maxMs = 0, totalMs = 0;
                for (int i = 0; i < BoardsPerLevel; i++)
                {
                    FirstTap(lv, 10000 + i, out int fx, out int fy);
                    var b = new MinesweeperBoard(lv.Width, lv.Height, lv.Mines, seed: 10000 + i);
                    var sw = Stopwatch.StartNew();
                    int attempts = b.PlaceMinesNoGuess(fx, fy);
                    sw.Stop();
                    totalMs += sw.ElapsedMilliseconds;
                    if (sw.ElapsedMilliseconds > maxMs) maxMs = sw.ElapsedMilliseconds;

                    if (attempts < 0) gaveUp++;
                    else { totalAttempts += attempts; if (attempts > maxAttempts) maxAttempts = attempts; }

                    var r = MinesweeperSolver.Solve(b, fx, fy);
                    Assert.IsFalse(r.SolverError, "the solver made a wrong deduction");
                    if (!r.Solved) notSolvable++;

                    // Still a fair board: right number of red flags, first tap area safe.
                    int mines = 0;
                    for (int x = 0; x < b.Width; x++)
                        for (int y = 0; y < b.Height; y++)
                            if (b.GetCell(x, y).IsMine) mines++;
                    Assert.AreEqual(lv.Mines, mines);
                    Assert.IsFalse(b.GetCell(fx, fy).IsMine);
                }
                int done = BoardsPerLevel - gaveUp;
                TestContext.WriteLine($"NOGUESS {lv.Name}: {notSolvable}/{BoardsPerLevel} need a guess = {100f * notSolvable / BoardsPerLevel:F1}%, " +
                                      $"gave up {gaveUp}, attempts avg {(done > 0 ? (float)totalAttempts / done : 0):F1} max {maxAttempts}, " +
                                      $"time avg {(float)totalMs / BoardsPerLevel:F1} ms max {maxMs} ms");
                Assert.LessOrEqual(100f * notSolvable / BoardsPerLevel, 1f, $"{lv.Name}: too many boards still need a guess");
            }
        }

        // The older rule (now only in the debug menu): about 4% of boards (3–5% is the target) need a guess.
        [Test]
        public void FairGenerator_LeavesAbout4PercentGuessBoards()
        {
            const int boards = 1000;
            foreach (var lv in MinesweeperDifficulty.All)
            {
                int needGuess = 0, gaveUp = 0;
                long maxMs = 0, totalMs = 0;
                for (int i = 0; i < boards; i++)
                {
                    FirstTap(lv, 50000 + i, out int fx, out int fy);
                    var b = new MinesweeperBoard(lv.Width, lv.Height, lv.Mines, seed: 50000 + i);
                    var sw = Stopwatch.StartNew();
                    if (b.PlaceMinesFair(fx, fy) < 0) gaveUp++;
                    sw.Stop();
                    totalMs += sw.ElapsedMilliseconds;
                    if (sw.ElapsedMilliseconds > maxMs) maxMs = sw.ElapsedMilliseconds;

                    var r = MinesweeperSolver.Solve(b, fx, fy);
                    Assert.IsFalse(r.SolverError, "the solver made a wrong deduction");
                    if (!r.Solved) needGuess++;
                }
                float pct = 100f * needGuess / boards;
                TestContext.WriteLine($"FAIR {lv.Name}: {needGuess}/{boards} need a guess = {pct:F1}%, gave up {gaveUp}, " +
                                      $"time avg {(float)totalMs / boards:F1} ms max {maxMs} ms");
                Assert.That(pct, Is.InRange(2.5f, 5.5f), $"{lv.Name}: guess boards should be about 3–5%");
            }
        }

        // Analyze plays the whole board (guessing luckily when stuck) and counts moves and guesses.
        [Test]
        public void Analyze_OpensEverySafeCell_AndCountsGuesses()
        {
            foreach (var lv in MinesweeperDifficulty.All)
                for (int i = 0; i < 60; i++)
                {
                    FirstTap(lv, 70000 + i, out int fx, out int fy);
                    var b = new MinesweeperBoard(lv.Width, lv.Height, lv.Mines, seed: 70000 + i);
                    b.PlaceMines(fx, fy);
                    var a = MinesweeperSolver.Analyze(b, fx, fy);
                    var s = MinesweeperSolver.Solve(b, fx, fy);
                    Assert.IsFalse(a.SolverError, "the solver made a wrong deduction");
                    Assert.AreEqual(a.SafeCells, a.OpenedCells, $"{lv.Name} board {i}: Analyze must open every safe cell");
                    Assert.AreEqual(s.Solved, a.Guesses == 0, $"{lv.Name} board {i}: no guesses exactly when solvable by logic");
                    Assert.GreaterOrEqual(a.Moves, a.Guesses + 1, "the first tap is a move, and every guess is a move");
                }
        }

        // What the game uses for Intermediate and Expert: at least one guess, at most 4% of the moves.
        [Test]
        public void GuessShareGenerator_OneGuessOrMore_AtMost4PercentOfMoves()
        {
            const int boards = 150;
            foreach (var lv in new[] { MinesweeperDifficulty.Intermediate, MinesweeperDifficulty.Expert })
            {
                int fits = 0, gaveUp = 0, movesSum = 0, guessSum = 0, maxGuesses = 0;
                long maxMs = 0, totalMs = 0;
                for (int i = 0; i < boards; i++)
                {
                    FirstTap(lv, 90000 + i, out int fx, out int fy);
                    var b = new MinesweeperBoard(lv.Width, lv.Height, lv.Mines, seed: 90000 + i);
                    var sw = Stopwatch.StartNew();
                    if (b.PlaceMinesGuessShare(fx, fy) < 0) gaveUp++;
                    sw.Stop();
                    totalMs += sw.ElapsedMilliseconds;
                    if (sw.ElapsedMilliseconds > maxMs) maxMs = sw.ElapsedMilliseconds;

                    var a = MinesweeperSolver.Analyze(b, fx, fy);
                    Assert.IsFalse(a.SolverError, "the solver made a wrong deduction");
                    Assert.IsFalse(b.GetCell(fx, fy).IsMine, "the first tap is safe");
                    if (MinesweeperBoard.FitsGuessShare(a)) fits++;
                    movesSum += a.Moves; guessSum += a.Guesses;
                    if (a.Guesses > maxGuesses) maxGuesses = a.Guesses;
                }
                TestContext.WriteLine($"GUESS SHARE {lv.Name}: {fits}/{boards} fit (1+ guess, ≤4% of moves), gave up {gaveUp}; " +
                                      $"moves avg {(float)movesSum / boards:F1}, guesses avg {(float)guessSum / boards:F2} max {maxGuesses}, " +
                                      $"guess share {100f * guessSum / movesSum:F1}% of moves; time avg {(float)totalMs / boards:F0} ms max {maxMs} ms");
                Assert.GreaterOrEqual(fits, boards * 97 / 100, $"{lv.Name}: almost every board must fit the rule");
            }
        }

        [Test]
        public void MaxGuesses_IsFourPercentOfMoves_ButAtLeastOne()
        {
            Assert.AreEqual(1, MinesweeperBoard.MaxGuessesFor(10));
            Assert.AreEqual(1, MinesweeperBoard.MaxGuessesFor(49));
            Assert.AreEqual(2, MinesweeperBoard.MaxGuessesFor(50));
            Assert.AreEqual(6, MinesweeperBoard.MaxGuessesFor(150));
        }

        [Test]
        public void Solver_SolvesAnObviousBoard()
        {
            // 9x9 with 10 red flags: the solver must open every safe cell of a board it reports as solved.
            var b = new MinesweeperBoard(9, 9, 10, seed: 2);
            b.PlaceMines(4, 4);
            var r = MinesweeperSolver.Solve(b, 4, 4);
            Assert.IsFalse(r.SolverError);
            if (r.Solved) Assert.AreEqual(r.SafeCells, r.OpenedCells);
        }
    }
}
