using System;

namespace GC26._2048Nastya
{
    /// <summary>A tile the spawner placed, with its cell (for the spawn animation).</summary>
    public readonly struct TileSpawn2048
    {
        public readonly Tile2048 Tile;
        public readonly int X, Y;

        public TileSpawn2048(Tile2048 tile, int x, int y)
        {
            Tile = tile;
            X = x;
            Y = y;
        }
    }

    /// <summary>
    /// Places new tiles (GDD 2.2): a uniformly random empty cell, value 4 with <see cref="FourChance"/>, otherwise 2.
    /// Uses System.Random, so it shares no global random state and can be seeded in tests.
    /// With <see cref="Helpful"/> on the hard level, 4×4 (<see cref="Levels2048.GetsHelp"/>), it helps the player,
    /// without lowering the goal: the new tile lands next to an equal tile when it can, and after a move
    /// that merged, no tile comes with <see cref="SkipAfterMergeChance"/>.
    /// </summary>
    public sealed class TileSpawner2048
    {
        public const float DefaultFourChance = 0.1f;
        public const double SkipAfterMergeChance = 0.25;

        readonly Random _rng;

        public float FourChance { get; }

        /// <summary>Help on the easy levels. Off by default, so seeded tests keep the classic rules.</summary>
        public bool Helpful { get; set; }

        public TileSpawner2048(Random rng, float fourChance = DefaultFourChance)
        {
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            if (fourChance < 0f || fourChance > 1f)
                throw new ArgumentOutOfRangeException(nameof(fourChance), fourChance, "Must be 0..1");
            FourChance = fourChance;
        }

        /// <summary>
        /// Places one tile. Returns null if the board is full, or when the help skips the tile after a merge
        /// (<paramref name="afterMerge"/>: the move just made merged tiles).
        /// </summary>
        public TileSpawn2048? Spawn(Board2048 board, bool afterMerge = false)
        {
            int empty = board.EmptyCount();
            if (empty == 0) return null;
            bool help = Helpful && Levels2048.GetsHelp(board.Size);
            if (help && afterMerge && _rng.NextDouble() < SkipAfterMergeChance) return null;

            int pick = _rng.Next(empty);
            int value = _rng.NextDouble() < FourChance ? 4 : 2;

            if (help)
            {
                // Prefer the empty cells that touch an equal tile: pick among them instead.
                int paired = 0;
                for (int y = 0; y < board.Size; y++)
                    for (int x = 0; x < board.Size; x++)
                        if (board.IsEmpty(x, y) && TouchesValue(board, x, y, value)) paired++;
                if (paired > 0)
                {
                    pick = _rng.Next(paired);
                    for (int y = 0; y < board.Size; y++)
                        for (int x = 0; x < board.Size; x++)
                            if (board.IsEmpty(x, y) && TouchesValue(board, x, y, value) && pick-- == 0)
                                return new TileSpawn2048(board.Place(x, y, value), x, y);
                }
            }

            for (int y = 0; y < board.Size; y++)
            {
                for (int x = 0; x < board.Size; x++)
                {
                    if (!board.IsEmpty(x, y)) continue;
                    if (pick-- == 0)
                        return new TileSpawn2048(board.Place(x, y, value), x, y);
                }
            }
            return null; // unreachable: empty > 0
        }

        /// <summary>Places <paramref name="value"/> (a rune part) in a random empty cell; null if the board is full.</summary>
        public TileSpawn2048? SpawnValue(Board2048 board, int value)
        {
            int pick = _rng.Next(Math.Max(1, board.EmptyCount()));
            for (int y = 0; y < board.Size; y++)
                for (int x = 0; x < board.Size; x++)
                    if (board.IsEmpty(x, y) && pick-- == 0)
                        return new TileSpawn2048(board.Place(x, y, value), x, y);
            return null;
        }

        /// <summary>
        /// A thaw: places parts <paramref name="a"/> and <paramref name="b"/> in a random pair of empty cells in different
        /// rows and columns, with at least one cell between them, so the next move cannot join them. False (nothing
        /// placed) when there is no such pair.
        /// </summary>
        public bool SpawnApart(Board2048 board, int a, int b, out TileSpawn2048 first, out TileSpawn2048 second)
        {
            first = second = default;
            int cells = board.Size * board.Size, pairs = 0;
            for (int i = 0; i < cells; i++)
                for (int j = 0; j < cells; j++)
                    if (Apart(board, i, j)) pairs++;
            if (pairs == 0) return false;

            int pick = _rng.Next(pairs), n = board.Size;
            for (int i = 0; i < cells; i++)
            {
                for (int j = 0; j < cells; j++)
                {
                    if (!Apart(board, i, j) || pick-- != 0) continue;
                    first = new TileSpawn2048(board.Place(i % n, i / n, a), i % n, i / n);
                    second = new TileSpawn2048(board.Place(j % n, j / n, b), j % n, j / n);
                    return true;
                }
            }
            return false; // unreachable: pairs > 0
        }

        static bool Apart(Board2048 board, int i, int j)
        {
            int n = board.Size, x1 = i % n, y1 = i / n, x2 = j % n, y2 = j / n;
            return x1 != x2 && y1 != y2 && (Math.Abs(x1 - x2) >= 2 || Math.Abs(y1 - y2) >= 2)
                   && board.IsEmpty(x1, y1) && board.IsEmpty(x2, y2);
        }

        /// <summary>
        /// While the rune plays: a copy of the smallest number that touches an empty cell, next to it. The new tile
        /// always has an equal neighbour, so the game can never end before the goal, and the tiles keep growing.
        /// </summary>
        public TileSpawn2048? SpawnBlessed(Board2048 board)
        {
            int value = int.MaxValue, count = 0;
            for (int y = 0; y < board.Size; y++)
            {
                for (int x = 0; x < board.Size; x++)
                {
                    if (!board.IsEmpty(x, y)) continue;
                    int v = SmallestNeighbour(board, x, y);
                    if (v < value) { value = v; count = 0; }
                    if (v == value) count++;
                }
            }
            if (count == 0) return null; // full board
            if (value == int.MaxValue) return SpawnValue(board, 2); // no numbers on the board at all

            int pick = _rng.Next(count);
            for (int y = 0; y < board.Size; y++)
                for (int x = 0; x < board.Size; x++)
                    if (board.IsEmpty(x, y) && SmallestNeighbour(board, x, y) == value && pick-- == 0)
                        return new TileSpawn2048(board.Place(x, y, value), x, y);
            return null; // unreachable: count > 0
        }

        static int SmallestNeighbour(Board2048 board, int x, int y) =>
            Math.Min(Math.Min(NumberAt(board, x - 1, y), NumberAt(board, x + 1, y)),
                Math.Min(NumberAt(board, x, y - 1), NumberAt(board, x, y + 1)));

        static int NumberAt(Board2048 board, int x, int y) =>
            x >= 0 && y >= 0 && x < board.Size && y < board.Size && board.Get(x, y) is Tile2048 t && t.Value > 0
                ? t.Value : int.MaxValue;

        static bool TouchesValue(Board2048 board, int x, int y, int value) =>
            Is(board, x - 1, y, value) || Is(board, x + 1, y, value) || Is(board, x, y - 1, value) || Is(board, x, y + 1, value);

        static bool Is(Board2048 board, int x, int y, int value) =>
            x >= 0 && y >= 0 && x < board.Size && y < board.Size && board.Get(x, y) is Tile2048 t && t.Value == value;
    }
}
