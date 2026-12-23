using System;

namespace GC26._2048Classic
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

        static bool TouchesValue(Board2048 board, int x, int y, int value) =>
            Is(board, x - 1, y, value) || Is(board, x + 1, y, value) || Is(board, x, y - 1, value) || Is(board, x, y + 1, value);

        static bool Is(Board2048 board, int x, int y, int value) =>
            x >= 0 && y >= 0 && x < board.Size && y < board.Size && board.Get(x, y) is Tile2048 t && t.Value == value;
    }
}
