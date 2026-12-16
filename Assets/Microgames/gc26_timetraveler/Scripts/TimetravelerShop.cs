namespace GC26.Timetraveler
{
    /// <summary>One thing the shop sells, in levels: each level costs more and does more.</summary>
    public class TimetravelerUpgrade
    {
        public string Key;          // save key
        public string Name;
        public string About;        // what it is
        public int[] Prices;        // coins for level 1, 2, ...
        public string[] Effects;    // what the player has at level 0, 1, 2, ...
        public int MaxLevel => Prices.Length;
    }

    /// <summary>What the shop sells and what it does. Edit prices and effects here (read-only data, no state).</summary>
    public static class TimetravelerShop
    {
        public static readonly TimetravelerUpgrade Shield = new TimetravelerUpgrade
        {
            Key = "shield", Name = "Time shield", About = "Saves from hits, not pits",
            Prices = new[] { 60, 150 }, Effects = new[] { "none", "1 hit per run", "2 hits per run" },
        };
        public static readonly TimetravelerUpgrade Magnet = new TimetravelerUpgrade
        {
            Key = "magnet", Name = "Coin magnet", About = "Coins nearby fly to you",
            Prices = new[] { 40, 90, 160 }, Effects = new[] { "none", "short reach", "medium reach", "long reach" },
        };
        public static readonly TimetravelerUpgrade Watch = new TimetravelerUpgrade
        {
            Key = "watch", Name = "Watch spring", About = "Slow time lasts longer",
            Prices = new[] { 40, 90, 160 }, Effects = new[] { "3 s", "4 s", "5 s", "6 s" },
        };
        public static readonly TimetravelerUpgrade Heart = new TimetravelerUpgrade
        {
            Key = "heart", Name = "Brave heart", About = "More hearts against the T-Rex",
            Prices = new[] { 80, 180 }, Effects = new[] { "4 hearts", "5 hearts", "6 hearts" },
        };

        public static readonly TimetravelerUpgrade[] All = { Shield, Magnet, Watch, Heart };

        static readonly float[] MagnetReach = { 0f, 3.5f, 5f, 7f };

        public static int Shields(TimetravelerSave save) => save.UpgradeLevel(Shield);
        public static int ExtraHearts(TimetravelerSave save) => save.UpgradeLevel(Heart);
        /// <summary>Units around her from which coins come flying (0 = no magnet).</summary>
        public static float MagnetRadius(TimetravelerSave save) => MagnetReach[save.UpgradeLevel(Magnet)];
        /// <summary>Seconds of slow time from a full watch.</summary>
        public static float SlowSeconds(TimetravelerSave save) => 3f + save.UpgradeLevel(Watch);
    }
}
