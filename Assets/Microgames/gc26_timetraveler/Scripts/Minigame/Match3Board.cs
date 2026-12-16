using UnityEngine;

namespace GC26.Timetraveler
{
    /// <summary>
    /// The rules of match-3, without any drawing: a grid of tile kinds, swapping, finding lines of 3+,
    /// clearing, falling, and making sure there is always a move. Row 0 is the top.
    /// </summary>
    public class Match3Board
    {
        public const int Columns = 7, Rows = 8, Kinds = 5;

        readonly int[,] _cells = new int[Columns, Rows];
        readonly System.Random _rng;

        public Match3Board(int seed)
        {
            _rng = new System.Random(seed);
            Shuffle();
        }

        public int this[int column, int row] => _cells[column, row];

        /// <summary>A fresh board with no line on it yet and at least one possible move.</summary>
        public void Shuffle()
        {
            do
            {
                for (var r = 0; r < Rows; r++)
                    for (var c = 0; c < Columns; c++)
                        do _cells[c, r] = _rng.Next(Kinds);
                        while ((c > 1 && _cells[c - 1, r] == _cells[c, r] && _cells[c - 2, r] == _cells[c, r]) ||
                               (r > 1 && _cells[c, r - 1] == _cells[c, r] && _cells[c, r - 2] == _cells[c, r]));
            } while (!FindMove(out _, out _));
        }

        public static bool Inside(Vector2Int p) => p.x >= 0 && p.x < Columns && p.y >= 0 && p.y < Rows;

        public static bool Adjacent(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y) == 1;

        public void Swap(Vector2Int a, Vector2Int b) =>
            (_cells[a.x, a.y], _cells[b.x, b.y]) = (_cells[b.x, b.y], _cells[a.x, a.y]);

        /// <summary>Marks every tile in a line of 3 or more.</summary>
        /// <returns>How many tiles are marked.</returns>
        public int Matches(bool[,] marked, out int longest)
        {
            System.Array.Clear(marked, 0, marked.Length);
            longest = 0;
            for (var r = 0; r < Rows; r++)
                for (var c = 0; c < Columns; c++)
                {
                    Line(marked, c, r, 1, 0, ref longest);
                    Line(marked, c, r, 0, 1, ref longest);
                }
            var count = 0;
            foreach (var m in marked) if (m) count++;
            return count;
        }

        void Line(bool[,] marked, int c, int r, int dc, int dr, ref int longest)
        {
            var length = LineLength(c, r, dc, dr);
            if (length < 3) return;
            longest = Mathf.Max(longest, length);
            for (var i = 0; i < length; i++) marked[c + dc * i, r + dr * i] = true;
        }

        /// <summary>Equal tiles from here on in one direction (counting this one).</summary>
        int LineLength(int c, int r, int dc, int dr)
        {
            var n = 1;
            while (Inside(new Vector2Int(c + dc * n, r + dr * n)) && _cells[c + dc * n, r + dr * n] == _cells[c, r]) n++;
            return n;
        }

        /// <summary>Removes the marked tiles; the ones above fall, new ones come in at the top.</summary>
        /// <param name="fell">For each cell: how many rows its tile has just fallen.</param>
        public void ClearAndDrop(bool[,] marked, int[,] fell)
        {
            for (var c = 0; c < Columns; c++)
            {
                var gaps = 0;
                for (var r = Rows - 1; r >= 0; r--)
                {
                    if (marked[c, r]) { gaps++; continue; }
                    _cells[c, r + gaps] = _cells[c, r];
                    fell[c, r + gaps] = gaps;
                }
                for (var r = 0; r < gaps; r++)
                {
                    _cells[c, r] = _rng.Next(Kinds);
                    fell[c, r] = gaps;
                }
            }
        }

        /// <summary>Any swap that makes a line (for the hint, and to know when to shuffle).</summary>
        public bool FindMove(out Vector2Int a, out Vector2Int b)
        {
            for (var r = 0; r < Rows; r++)
                for (var c = 0; c < Columns; c++)
                    for (var d = 0; d < 2; d++)
                    {
                        a = new Vector2Int(c, r);
                        b = d == 0 ? new Vector2Int(c + 1, r) : new Vector2Int(c, r + 1);
                        if (!Inside(b)) continue;
                        Swap(a, b);
                        var works = InLine(a) || InLine(b);
                        Swap(a, b);
                        if (works) return true;
                    }
            a = b = default;
            return false;
        }

        bool InLine(Vector2Int p) =>
            LineLength(p.x, p.y, 1, 0) + LineLength(p.x, p.y, -1, 0) - 1 >= 3 ||
            LineLength(p.x, p.y, 0, 1) + LineLength(p.x, p.y, 0, -1) - 1 >= 3;
    }
}
