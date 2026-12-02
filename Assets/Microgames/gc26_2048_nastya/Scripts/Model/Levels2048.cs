namespace GC26._2048Nastya
{
    /// <summary>
    /// The Levels screen: board sizes and the tile each one asks for. A bigger board has more room,
    /// so its goal is higher: 4×4 → 2048 (the classic, level 1), 6×6 → 4096, 8×8 → 8192.
    /// The alternative level Zodiac (5×5) plays the same rules, but a tile shows a zodiac sign instead of
    /// its number: 2 = Aries, 4 = Taurus ... 4096 = Pisces, the goal (Docs~/Zodiac.md).
    /// A level is its board size, so saves and best scores need nothing new.
    /// </summary>
    public static class Levels2048
    {
        public const int ZodiacSize = 5;

        public static readonly int[] Sizes = { 4, 6, 8, ZodiacSize };

        /// <summary>The 12 signs from the March equinox on; sign k is the tile 2^(k+1).</summary>
        public static readonly string[] Signs =
        {
            "Aries", "Taurus", "Gemini", "Cancer", "Leo", "Virgo",
            "Libra", "Scorpio", "Sagittarius", "Capricorn", "Aquarius", "Pisces",
        };

        /// <summary>Three-letter captions: test names and the fallback when a tile has no sign icons.</summary>
        static readonly string[] Abbreviations =
            { "ARI", "TAU", "GEM", "CAN", "LEO", "VIR", "LIB", "SCO", "SAG", "CAP", "AQU", "PIS" };

        public static bool IsZodiac(int size) => size == ZodiacSize;

        /// <summary>
        /// The hard levels (classic 4×4 and Zodiac) get help from the spawner, the goal stays the same
        /// (<see cref="TileSpawner2048.Helpful"/>). The big boards are easy enough without it.
        /// </summary>
        public static bool GetsHelp(int size) => size == 4 || IsZodiac(size);

        /// <summary>The tile that wins a game on a <paramref name="size"/>×<paramref name="size"/> board.</summary>
        public static int GoalFor(int size) => size >= 8 ? 8192 : size >= 6 || IsZodiac(size) ? 4096 : 2048;

        /// <summary>The goal as the player reads it: "2048", or "Pisces" on the Zodiac level.</summary>
        public static string GoalName(int size) => IsZodiac(size) ? Signs[11] : GoalFor(size).ToString();

        /// <summary>Button caption, for example "6 x 6  (4096)". ASCII only: the game font may lack × and ·.</summary>
        public static string Caption(int size) =>
            IsZodiac(size) ? $"Zodiac {size} x {size}  ({GoalName(size)})" : $"{size} x {size}  ({GoalFor(size)})";

        /// <summary>
        /// The tile caption on the Zodiac level: 2 → "ARI" ... 4096 → "PIS". After Pisces a new year begins,
        /// so 8192 → "2ARI", 16384 → "2TAU" and so on.
        /// </summary>
        public static string SignCaption(int value)
        {
            int year = SignYear(value);
            return year == 1 ? Abbreviations[SignIndex(value)] : year + Abbreviations[SignIndex(value)];
        }

        /// <summary>The sign of a tile: 2 → 0 (Aries) ... 4096 → 11 (Pisces), 8192 → 0 again.</summary>
        public static int SignIndex(int value) => Step(value) % 12;

        /// <summary>1 for 2 ... 4096 (Aries to Pisces), 2 for the next twelve tiles, and so on.</summary>
        public static int SignYear(int value) => Step(value) / 12 + 1;

        static int Step(int value) // value = 2^(step+1)
        {
            int k = 0;
            while ((2 << k) < value) k++;
            return k;
        }
    }
}
