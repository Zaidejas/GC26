using System;
using System.Collections.Generic;

namespace GC26._2048
{
    /// <summary>
    /// The field: item levels 0–8 per cell (0 = empty, 8 = cheese) and a stable id per item for the animations.
    /// It may also hold one stone: a cell that never moves, takes no item and stops items sliding into it.
    /// Plain C#, no Unity types, covered by edit-mode tests.
    /// </summary>
    public class Board
    {
        readonly int[] levels;
        readonly int[] ids;
        int nextId = 1;
        int stone = -1;

        public int Size { get; }

        /// <summary>Cell index of the stone (row × Size + col), or -1 when the field has none.</summary>
        public int Stone => stone;
        public bool HasStone => stone >= 0;
        public bool IsStone(int row, int col) => stone == row * Size + col;
        /// <summary>A cell away from the edge: the stone always lies there.</summary>
        public bool IsInner(int row, int col) => row > 0 && col > 0 && row < Size - 1 && col < Size - 1;

        public Board(int size = CheeseRules.Size)
        {
            Size = size;
            levels = new int[size * size];
            ids = new int[size * size];
        }

        public int LevelAt(int row, int col) => levels[row * Size + col];
        public int IdAt(int row, int col) => ids[row * Size + col];

        public void Clear()
        {
            Array.Clear(levels, 0, levels.Length);
            Array.Clear(ids, 0, ids.Length);
            stone = -1;
        }

        /// <summary>Puts the stone into an empty inner cell (-1 takes it away); false when that cell cannot hold it.</summary>
        public bool PlaceStone(int cell)
        {
            if (cell < 0) { stone = -1; return true; }
            if (cell >= levels.Length || !IsInner(cell / Size, cell % Size) || levels[cell] != 0) return false;
            stone = cell;
            return true;
        }

        /// <summary>The stone goes into a random empty cell that is not at the edge of the field.</summary>
        public void PlaceStoneRandom(Random rng)
        {
            var inner = new List<int>();
            for (int i = 0; i < levels.Length; i++)
                if (levels[i] == 0 && IsInner(i / Size, i % Size)) inner.Add(i);
            if (inner.Count > 0) stone = inner[rng.Next(inner.Count)];
        }

        /// <summary>Puts an item of <paramref name="level"/> into a cell and returns its new id (0 for an empty cell).</summary>
        public int Place(int row, int col, int level)
        {
            int i = row * Size + col;
            levels[i] = level;
            ids[i] = level > 0 ? nextId++ : 0;
            return ids[i];
        }

        public int[] ToArray() => (int[])levels.Clone();

        /// <summary>How many items of <paramref name="level"/> are on the field.</summary>
        public int Count(int level)
        {
            int n = 0;
            foreach (int l in levels)
                if (l == level) n++;
            return n;
        }

        public void Load(int[] cells)
        {
            Clear();
            for (int i = 0; i < levels.Length && i < cells.Length; i++)
                if (cells[i] > 0 && cells[i] <= CheeseRules.CheeseLevel)
                    Place(i / Size, i % Size, cells[i]);
        }

        public bool HasMoves()
        {
            for (int r = 0; r < Size; r++)
            for (int c = 0; c < Size; c++)
            {
                if (IsStone(r, c)) continue; // neighbours are compared directly, so nothing merges across the stone
                int level = LevelAt(r, c);
                if (level == 0) return true;
                if (level == CheeseRules.CheeseLevel) continue; // cheese never merges
                if (c < Size - 1 && LevelAt(r, c + 1) == level) return true;
                if (r < Size - 1 && LevelAt(r + 1, c) == level) return true;
            }
            return false;
        }

        /// <summary>
        /// Slides every item to the side of <paramref name="dir"/>. Two equal neighbours merge once per move,
        /// starting from that side; two level-7 items make cheese, the last item: it stays and never merges again.
        /// Does not spawn a new item and leaves the board untouched when nothing moved.
        /// </summary>
        public MoveResult Move(Direction dir)
        {
            var result = new MoveResult { Direction = dir };
            var newLevels = new int[levels.Length];
            var newIds = new int[ids.Length];
            var line = new (int r, int c)[Size];
            // final items of the current line, from the move side: id, where its front and back started (line index;
            // differ only for a merge), slid this move, made by a merge
            var slots = new (int id, int front, int back, bool moved, bool merged)[Size];

            for (int l = 0; l < Size; l++)
            {
                for (int k = 0; k < Size; k++)
                    line[k] = Cell(dir, l, k);

                // the stone splits the line: items behind it slide up to it and merge only among themselves
                int p = 0, lastId = 0, lastLevel = 0, start = 0;
                bool canMerge = false;
                for (int k = 0; k < Size; k++)
                {
                    var (r, c) = line[k];
                    int i = r * Size + c, level = levels[i], id = ids[i];
                    if (i == stone)
                    {
                        Bumps(result, slots, start, p, false);
                        p = start = k + 1;
                        canMerge = false;
                        continue;
                    }
                    if (level == 0) continue;

                    if (canMerge && lastLevel == level && level < CheeseRules.CheeseLevel)
                    {
                        var (tr, tc) = line[p - 1];
                        int t = tr * Size + tc;
                        result.Points += CheeseRules.PointsForMerge(level);
                        result.Changed = true;
                        result.Events.Add(TileEvent.Moved(id, tr, tc));
                        newLevels[t] = level + 1;
                        slots[p - 1].merged = true;
                        slots[p - 1].back = k;
                        if (level + 1 == CheeseRules.CheeseLevel) result.Cheeses++;
                        result.Events.Add(TileEvent.Merged(lastId, id, tr, tc, level + 1));
                        result.TopLevel = Math.Max(result.TopLevel, level + 1);
                        canMerge = false;
                    }
                    else
                    {
                        var (tr, tc) = line[p];
                        int t = tr * Size + tc;
                        if (t != i)
                        {
                            result.Changed = true;
                            result.Events.Add(TileEvent.Moved(id, tr, tc));
                        }
                        newLevels[t] = level;
                        newIds[t] = id;
                        slots[p] = (id, k, k, t != i, false);
                        p++;
                        lastId = id;
                        lastLevel = level;
                        canMerge = true;
                    }
                }

                Bumps(result, slots, start, p, start > 0);
            }

            if (result.Changed)
            {
                Array.Copy(newLevels, levels, levels.Length);
                Array.Copy(newIds, ids, ids.Length);
            }
            return result;
        }

        /// <summary>Puts grass (70%) or hay (30%, <see cref="CheeseRules.HayChance"/>) into a random empty cell; null when the field is full.</summary>
        public TileEvent? SpawnRandom(Random rng, int levelOverride = 0)
        {
            var empty = new List<int>();
            for (int i = 0; i < levels.Length; i++)
                if (levels[i] == 0 && i != stone) empty.Add(i);
            if (empty.Count == 0) return null;

            int cell = empty[rng.Next(empty.Count)];
            int level = levelOverride > 0 ? levelOverride : rng.NextDouble() < CheeseRules.HayChance ? 2 : 1;
            int row = cell / Size, col = cell % Size;
            int id = Place(row, col, level);
            return TileEvent.Spawned(id, row, col, level);
        }

        /// <summary>
        /// Bumps of one stretch of a line (slots <paramref name="from"/>..<paramref name="to"/>-1, from the move side).
        /// An item that slid and closed a gap to the one ahead of it hits it: both bump. Items that were already
        /// touching slide together and only bump when the one ahead of them hit something. With
        /// <paramref name="afterStone"/> the stretch starts at the stone, and the first item bumps when it slid into it.
        /// </summary>
        static void Bumps(MoveResult result, (int id, int front, int back, bool moved, bool merged)[] slots, int from, int to,
            bool afterStone)
        {
            bool aheadHit = false;
            if (afterStone && to > from && slots[from].moved)
            {
                aheadHit = true;
                if (!slots[from].merged) AddBump(result, slots[from].id);
            }
            for (int j = from + 1; j < to; j++)
            {
                aheadHit = slots[j].moved && (slots[j].front - slots[j - 1].back > 1 || aheadHit);
                if (!aheadHit) continue;
                if (!slots[j].merged) AddBump(result, slots[j].id);
                if (!slots[j - 1].merged) AddBump(result, slots[j - 1].id);
            }
        }

        static void AddBump(MoveResult result, int id)
        {
            if (!result.Bumped.Contains(id)) result.Bumped.Add(id);
        }

        (int r, int c) Cell(Direction dir, int line, int k)
        {
            switch (dir)
            {
                case Direction.Left: return (line, k);
                case Direction.Right: return (line, Size - 1 - k);
                case Direction.Up: return (k, line);
                default: return (Size - 1 - k, line);
            }
        }
    }
}
