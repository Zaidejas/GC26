namespace GC26._2048Nastya
{
    /// <summary>
    /// The runes of the levels. Pure C#. Level 1 (4×4): rune I, completion. Level 2 (6×6): I and II, transformation.
    /// Level 3 (8×8): I, II and III, movement. Each rune has three parts that appear step by step (<see cref="Due"/>)
    /// and join only in the order they appeared: part 1 + part 2, then (1+2) + part 3. Parts of different runes do
    /// join into a frozen tile (a clash) that joins nothing; tapping it thaws it for <see cref="ThawPrice"/> points. Rune tiles live on the board as negative values: minus a bit mask of the
    /// parts they hold, bits 0-2 for rune I, 3-5 for rune II, 6-8 for rune III.
    /// </summary>
    public static class Rune2048
    {
        // Rune I, completion: it plays the game to the goal for the player.
        public const int Part1 = -1, Part2 = -2, Part12 = -3, Part3 = -4, Full = -7;

        // Rune II, transformation (levels 2 and 3): a chosen tile becomes the next number.
        public const int Rune2Part1 = -8, Rune2Part2 = -16, Rune2Part12 = -24, Rune2Part3 = -32, Rune2Full = -56;

        // Rune III, movement (level 3): a chosen tile goes to any empty cell.
        public const int Rune3Part1 = -64, Rune3Part2 = -128, Rune3Part12 = -192, Rune3Part3 = -256, Rune3Full = -448;

        /// <summary>
        /// The flag of a frozen tile: two parts of different runes joined. The tile is minus (512 | both parts' bits),
        /// so thawing (<see cref="Unfreeze"/>) gives both parts back.
        /// </summary>
        public const int Clash = -512;

        /// <summary>Points a thaw of a frozen tile costs.</summary>
        public const int ThawPrice = 100;

        /// <summary>A frozen tile: the clash flag and the parts of exactly two different runes.</summary>
        public static bool IsClash(int value)
        {
            if (value >= 0 || value <= -1024 || (-value & 512) == 0) return false;
            int m = -value;
            return ((m & 7) != 0 ? 1 : 0) + ((m & 0x38) != 0 ? 1 : 0) + ((m & 0x1C0) != 0 ? 1 : 0) == 2;
        }

        /// <summary>The two parts a frozen tile holds, rune I before II before III.</summary>
        public static (int, int) Unfreeze(int value)
        {
            int m = -value, a = 0, b = 0;
            foreach (int group in new[] { 7, 0x38, 0x1C0 })
            {
                if ((m & group) == 0) continue;
                if (a == 0) a = -(m & group);
                else b = -(m & group);
            }
            return (a, b);
        }

        /// <summary>Moves after a step's parts appear: if the pair is still apart by then, the next part comes anyway.</summary>
        public const int Part3AfterMoves = 15;

        /// <summary>The same on level 3 for runes I and II, which come faster there.</summary>
        public const int FastAfterMoves = 10;

        /// <summary>Runes on the level of this board size: 1 on 4×4, 2 on 6×6, 3 on 8×8.</summary>
        public static int Count(int size) => size == 4 ? 1 : size == 6 ? 2 : size == 8 ? 3 : 0;

        /// <summary>Steps of the level's schedule; after the last one no more parts come.</summary>
        public static int Steps(int size) => size == 4 ? 3 : size == 6 ? 4 : size == 8 ? 6 : 0;

        /// <summary>The whole rune of rune index 0, 1 or 2.</summary>
        public static int FullOf(int rune) => -(7 << (3 * rune));

        public static bool IsRune(int value)
        {
            if (IsClash(value)) return true;
            if (value >= 0 || value < Rune3Full) return false;
            int m = -value, groups = ((m & 7) != 0 ? 1 : 0) + ((m & 0x38) != 0 ? 1 : 0) + ((m & 0x1C0) != 0 ? 1 : 0);
            if (groups != 1) return false; // pieces of two runes never make one tile
            int p = Parts(value);
            return p == 1 || p == 2 || p == 3 || p == 4 || p == 7;
        }

        /// <summary>0 for rune I, 1 for rune II, 2 for rune III (for a rune value that is not <see cref="Clash"/>).</summary>
        public static int Which(int value) => IsClash(value) ? 0 : -value >= 64 ? 2 : -value >= 8 ? 1 : 0;

        /// <summary>The parts a rune tile holds, as bits 0-2 (part 1, 2, 3) of its own rune.</summary>
        public static int Parts(int value) => IsClash(value) ? 0 : (-value) >> (3 * Which(value));

        /// <summary>
        /// The tile that two tiles in a line merge into, or 0 when they do not merge. Numbers: equal ones double.
        /// One rune: two parts with no common piece that make 1+2 or 1+2+3, so 1+3 and 2+3 never join.
        /// Different runes: they freeze into a clash tile that keeps both. Nothing joins a clash.
        /// </summary>
        public static int Merge(int a, int b)
        {
            if (a > 0 || b > 0) return a == b ? a * 2 : 0;
            if (IsClash(a) || IsClash(b)) return 0;
            if (Which(a) != Which(b)) return -(512 | -a | -b);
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

        /// <summary>The move froze two parts of different runes.</summary>
        public static bool MadeClash(MoveResult2048 result)
        {
            foreach (var merge in result.Merges)
                if (IsClash(merge.NewTile.Value)) return true;
            return false;
        }

        static readonly int[] OnlyPart1 = { Part1 }, OnlyPart2 = { Part2 }, OnlyPart3 = { Part3 };
        static readonly int[] Part2AndRune2Part1 = { Part2, Rune2Part1 }, Part3AndRune2Part2 = { Part3, Rune2Part2 };
        static readonly int[] OnlyRune2Part3 = { Rune2Part3 }, Rune2Part3AndRune3Part1 = { Rune2Part3, Rune3Part1 };
        static readonly int[] OnlyRune3Part2 = { Rune3Part2 }, OnlyRune3Part3 = { Rune3Part3 };

        /// <summary>
        /// The parts that the next step (<paramref name="step"/>) of the level's schedule brings with this move, or null.
        /// <paramref name="timer"/> counts the moves since the last step.
        /// Level 1: I-1 at tile 128 or score over 800; I-2 at 256 or over 3000; I-3 after 15 moves or as soon as I-1
        /// and I-2 join. Level 2: I-1 at 32 or over 500; I-2 with II-1 at 128 or over 1500; I-3 with II-2 after 15 moves
        /// or once I-1 and I-2 join; II-3 the same way. Level 3, faster: I-1 at 16 or over 200; I-2 with II-1 at 64 or
        /// over 600; I-3 with II-2 after 10 moves or once I-1 and I-2 join; II-3 with III-1 the same way for rune II;
        /// III-2 at 256 or over 3000; III-3 after 15 moves or once III-1 and III-2 join.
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
            else if (size == 8)
            {
                bool soon = timer >= FastAfterMoves;
                switch (step)
                {
                    case 0: return max >= 16 || score > 200 ? OnlyPart1 : null;
                    case 1: return max >= 64 || score > 600 ? Part2AndRune2Part1 : null;
                    case 2: return soon || board.Contains(Part12) ? Part3AndRune2Part2 : null;
                    case 3: return soon || board.Contains(Rune2Part12) ? Rune2Part3AndRune3Part1 : null;
                    case 4: return max >= 256 || score > 3000 ? OnlyRune3Part2 : null;
                    case 5: return late || board.Contains(Rune3Part12) ? OnlyRune3Part3 : null;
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
