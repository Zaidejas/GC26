using System.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace GC26.Minesweeper.Tests
{
    // Measures how often a careful player wins each level, on boards made exactly as the game makes them
    // (Beginner: no guessing; Intermediate and Expert: at most 4% of the moves are guesses).
    // The player (MinesweeperSolver.PlayLikePlayer) uses perfect logic and, when stuck, guesses the cell
    // least likely to hide a red flag, without peeking. First tap: a random cell, as a player would.
    // Slow, so it runs only when asked for by name:
    //   -testFilter GC26.Minesweeper.Tests.MinesweeperWinRateTests
    // It keeps playing until the 95% margin is within ±2.5 percentage points (or the level's time is up).
    public class MinesweeperWinRateTests
    {
        const double TargetMargin = 0.025;
        const int MinGames = 300;
        const int MaxGames = 5000;
        const double SecondsPerLevel = 240;

        [Test, Explicit("Slow: plays thousands of games")]
        public void WinRatePerLevel()
        {
            foreach (var level in MinesweeperDifficulty.All)
            {
                var rng = new System.Random(2026);
                int games = 0, wins = 0, guessGames = 0, guesses = 0, lossesOnFirstGuess = 0;
                double margin = 1;
                var clock = Stopwatch.StartNew();
                while (games < MaxGames)
                {
                    var board = new MinesweeperBoard(level.Width, level.Height, level.Mines, rng.Next());
                    int x = rng.Next(level.Width), y = rng.Next(level.Height);
                    if (level == MinesweeperDifficulty.Beginner) board.PlaceMinesNoGuess(x, y);
                    else board.PlaceMinesGuessShare(x, y);

                    MinesweeperSolver.Result r = MinesweeperSolver.PlayLikePlayer(board, x, y, new System.Random(rng.Next()));
                    Assert.IsFalse(r.SolverError, $"{level.Name}: the player's logic made a wrong deduction");
                    games++;
                    if (r.Won) wins++;
                    if (r.Guesses > 0) guessGames++;
                    guesses += r.Guesses;
                    if (r.Lost && r.Guesses == 1) lossesOnFirstGuess++;

                    // 95% margin, with the (wins + 1) / (games + 2) estimate so 100% doesn't give a margin of 0.
                    double p = (wins + 1.0) / (games + 2.0);
                    margin = 1.96 * System.Math.Sqrt(p * (1 - p) / games);
                    if (games >= MinGames && margin <= TargetMargin) break;
                    if (clock.Elapsed.TotalSeconds > SecondsPerLevel && games >= 50) break;
                }
                double rate = 100.0 * wins / games;
                UnityEngine.Debug.Log($"WINRATE {level.Name} {level.Width}x{level.Height}/{level.Mines}: {wins}/{games} won = {rate:F1}% ±{100 * margin:F1}, " +
                                      $"games that needed a guess {100.0 * guessGames / games:F1}%, guesses per game {(double)guesses / games:F2}, " +
                                      $"lost on the first guess {lossesOnFirstGuess}, {clock.Elapsed.TotalSeconds:F0}s");
            }
        }
    }
}
