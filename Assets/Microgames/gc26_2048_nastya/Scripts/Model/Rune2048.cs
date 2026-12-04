namespace GC26._2048Nastya
{
    /// <summary>
    /// The rune of level 1 (4×4). Pure C#. Three parts appear one by one and join only in the order they appeared:
    /// part 1 + part 2, then (1+2) + part 3. The whole rune plays the rest of the game by itself up to 2048.
    /// Rune tiles live on the board as negative values: minus a bit mask of the parts they hold.
    /// </summary>
    public static class Rune2048
    {
        public const int Part1 = -1, Part2 = -2, Part12 = -3, Part3 = -4, Full = -7;

        public const int Part1Tile = 128, Part1Score = 800;
        public const int Part2Tile = 256, Part2Score = 3000;

        /// <summary>Moves after part 2 appears: if 1 and 2 are still apart by then, part 3 comes anyway.</summary>
        public const int Part3AfterMoves = 15;

        /// <summary>Only level 1 has a rune.</summary>
        public static bool On(int size) => size == Board2048.DefaultSize;

        public static bool IsRune(int value) =>
            value == Part1 || value == Part2 || value == Part12 || value == Part3 || value == Full;

        /// <summary>
        /// The tile that two tiles in a line merge into, or 0 when they do not merge. Numbers: equal ones double.
        /// Runes: two parts with no common piece that make 1+2 or 1+2+3, so 1+3 and 2+3 never join.
        /// </summary>
        public static int Merge(int a, int b)
        {
            if (a > 0 || b > 0) return a == b ? a * 2 : 0;
            int ma = -a, mb = -b, m = ma | mb;
            return (ma & mb) == 0 && (m == -Part12 || m == -Full) ? -m : 0;
        }

        /// <summary>The move assembled the whole rune.</summary>
        public static bool Assembled(MoveResult2048 result)
        {
            foreach (var merge in result.Merges)
                if (merge.NewTile.Value == Full) return true;
            return false;
        }

        /// <summary>
        /// The move the rune plays: the most empty cells, then the most points, the biggest tile in a corner.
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
