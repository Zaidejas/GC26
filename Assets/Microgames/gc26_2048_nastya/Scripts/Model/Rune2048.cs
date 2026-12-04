namespace GC26._2048Nastya
{
    /// <summary>
    /// The runes of the levels. Pure C#. Level 1 (4×4) has the rune of completion; level 2 (6×6) has it and a second rune.
    /// Each rune has three parts that appear step by step (<see cref="Due"/>) and join only in the order they appeared:
    /// part 1 + part 2, then (1+2) + part 3. Parts of different runes do join, but that clash ends the game.
    /// Rune tiles live on the board as negative values: minus a bit mask of the parts they hold,
    /// bits 0-2 for the rune of completion, bits 3-5 for the second rune.
    /// </summary>
    public static class Rune2048
    {
        // The rune of completion: it plays the game to the goal for the player.
        public const int Part1 = -1, Part2 = -2, Part12 = -3, Part3 = -4, Full = -7;

        // The second rune (level 2).
        public const int Rune2Part1 = -8, Rune2Part2 = -16, Rune2Part12 = -24, Rune2Part3 = -32, Rune2Full = -56;

        /// <summary>Two parts of different runes joined: game over.</summary>
        public const int Clash = -64;

        /// <summary>Moves after a step's parts appear: if the pair is still apart by then, the next part comes anyway.</summary>
        public const int Part3AfterMoves = 15;

        /// <summary>Runes on the level of this board size: 1 on 4×4, 2 on 6×6, none on 8×8.</summary>
        public static int Count(int size) => size == 4 ? 1 : size == 6 ? 2 : 0;

        /// <summary>Steps of the level's schedule; after the last one no more parts come.</summary>
        public static int Steps(int size) => size == 4 ? 3 : size == 6 ? 4 : 0;

        public static bool IsRune(int value)
        {
            if (value == Clash) return true;
            if (value >= 0 || value < Rune2Full) return false;
            if ((-value & 7) != 0 && (-value & 0x38) != 0) return false; // pieces of both runes in one tile
            int p = Parts(value);
            return p == 1 || p == 2 || p == 3 || p == 4 || p == 7;
        }

        /// <summary>0 for the rune of completion, 1 for the second rune (for a rune value that is not <see cref="Clash"/>).</summary>
        public static int Which(int value) => -value >= 8 ? 1 : 0;

        /// <summary>The parts a rune tile holds, as bits 0-2 (part 1, 2, 3) of its own rune.</summary>
        public static int Parts(int value) => value == Clash ? 0 : (-value) >> (3 * Which(value));

        /// <summary>
        /// The tile that two tiles in a line merge into, or 0 when they do not merge. Numbers: equal ones double.
        /// One rune: two parts with no common piece that make 1+2 or 1+2+3, so 1+3 and 2+3 never join.
        /// Different runes: they clash. Nothing joins a clash.
        /// </summary>
        public static int Merge(int a, int b)
        {
            if (a > 0 || b > 0) return a == b ? a * 2 : 0;
            if (a == Clash || b == Clash) return 0;
            if (Which(a) != Which(b)) return Clash;
            int pa = Parts(a), pb = Parts(b), p = pa | pb;
            return (pa & pb) == 0 && (p == 3 || p == 7) ? -(p << (3 * Which(a))) : 0;
        }

        /// <summary>The move made a tile of <paramref name="value"/> by a merge (a whole rune, a clash).</summary>
        public static bool Made(MoveResult2048 result, int value)
        {
            foreach (var merge in result.Merges)
                if (merge.NewTile.Value == value) return true;
            return false;
        }

        static readonly int[] OnlyPart1 = { Part1 }, OnlyPart2 = { Part2 }, OnlyPart3 = { Part3 };
        static readonly int[] Part2AndRune2Part1 = { Part2, Rune2Part1 }, Part3AndRune2Part2 = { Part3, Rune2Part2 };
        static readonly int[] OnlyRune2Part3 = { Rune2Part3 };

        /// <summary>
        /// The parts that the next step (<paramref name="step"/>) of the level's schedule brings with this move, or null.
        /// <paramref name="timer"/> counts the moves since the last step.
        /// Level 1: part 1 at tile 128 or score over 800; part 2 at 256 or over 3000; part 3 after 15 moves or as soon
        /// as 1 and 2 join. Level 2: part 1 at 32 or over 500; part 2 with the second rune's part 1 at 128 or over 1500;
        /// part 3 with the second rune's part 2 after 15 moves or once 1 and 2 join; the second rune's part 3 the same way.
        /// </summary>
        public static int[] Due(int size, int step, int max, int score, int timer, Board2048 board)
        {
            bool late = timer >= Part3AfterMoves;
            if (size == 4)
            {
                switch (step)
                {
                    case 0: return max >= 128 || score > 800 ? OnlyPart1 : null;
                    case 1: return max >= 256 || score > 3000 ? OnlyPart2 : null;
                    case 2: return late || board.Contains(Part12) ? OnlyPart3 : null;
                }
            }
            else if (size == 6)
            {
                switch (step)
                {
                    case 0: return max >= 32 || score > 500 ? OnlyPart1 : null;
                    case 1: return max >= 128 || score > 1500 ? Part2AndRune2Part1 : null;
                    case 2: return late || board.Contains(Part12) ? Part3AndRune2Part2 : null;
                    case 3: return late || board.Contains(Rune2Part12) ? OnlyRune2Part3 : null;
                }
            }
            return null;
        }

        /// <summary>
        /// The move the rune of completion plays: the most empty cells, then the most points, the biggest tile in a corner.
        /// Null when no move is possible.
        /// </summary>
        public static Direction2048? AutoMove(Board2048 board)
        {
            Direction2048? best = null;
            float bestScore = float.MinValue;
            var result = new MoveResult2048();
            for (int d = 0; d < 4; d++)
            {
                var copy = board.Clone();
                copy.Move((Direction2048)d, result);
                if (!result.Moved) continue;
                int n = copy.Size - 1, max = copy.MaxValue();
                bool corner = Is(copy, 0, 0, max) || Is(copy, n, 0, max) || Is(copy, 0, n, max) || Is(copy, n, n, max);
                float score = copy.EmptyCount() * 10f + result.ScoreGained / 4f + (corner ? 50f : 0f);
                if (score > bestScore) { bestScore = score; best = (Direction2048)d; }
            }
            return best;
        }

        static bool Is(Board2048 board, int x, int y, int value) => board.Get(x, y) is Tile2048 t && t.Value == value;
    }
}
