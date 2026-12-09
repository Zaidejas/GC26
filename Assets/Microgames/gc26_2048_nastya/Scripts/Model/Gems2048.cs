namespace GC26._2048Nastya
{
    /// <summary>Gem prices and rewards. Pure C#.</summary>
    public static class Gems2048
    {
        public const int UndoPrice = 1;
        public const int NewBestReward = 1;

        /// <summary>Game and rune themes that cost gems, by display name; any other theme is free.</summary>
        public static readonly string[] PaidThemes = { "Synthwave", "Darksynth", "Nu Disco", "Sun Runes", "Neon Runes" };
        static readonly int[] Prices = { 5, 10, 15, 5, 5 };

        public static int ThemePrice(string name)
        {
            int i = System.Array.IndexOf(PaidThemes, name);
            return i < 0 ? 0 : Prices[i];
        }

        /// <summary>Reaching the goal tile: smaller boards are harder, so they pay more.</summary>
        public static int WinReward(int size) => size switch
        {
            4 => 15,
            6 => 10,
            8 => 5,
            _ => 0,
        };
    }
}
