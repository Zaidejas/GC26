namespace GC26._2048Classic
{
    /// <summary>
    /// The Levels screen: board sizes and the tile each one asks for. A bigger board has more room,
    /// so its goal is higher: 4×4 → 2048 (the classic, level 1), 6×6 → 4096, 8×8 → 8192.
    /// </summary>
    public static class Levels2048
    {
        public static readonly int[] Sizes = { 4, 6, 8 };

        /// <summary>
        /// The hard level (the classic 4×4) gets help from the spawner, the goal stays the same
        /// (<see cref="TileSpawner2048.Helpful"/>). The big boards are easy enough without it.
        /// </summary>
        public static bool GetsHelp(int size) => size == 4;

        /// <summary>The tile that wins a game on a <paramref name="size"/>×<paramref name="size"/> board.</summary>
        public static int GoalFor(int size) => size >= 8 ? 8192 : size >= 6 ? 4096 : 2048;

        /// <summary>Button caption, for example "6 x 6  (4096)". ASCII only: the game font may lack × and ·.</summary>
        public static string Caption(int size) => $"{size} x {size}  ({GoalFor(size)})";
    }
}
