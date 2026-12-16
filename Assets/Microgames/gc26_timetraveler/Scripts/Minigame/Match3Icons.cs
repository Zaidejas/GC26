using UnityEngine;

namespace GC26.Timetraveler
{
    /// <summary>
    /// The tiles of match-3 for each timeline: 8x8 placeholder icons drawn in code on a coloured box.
    /// Art slots match_1_1 .. match_3_5 (timeline, tile) replace a whole tile.
    /// </summary>
    public static class Match3Icons
    {
        public static readonly Color[] Colors =
        {
            new Color(0.95f, 0.55f, 0.25f), new Color(0.35f, 0.62f, 0.95f), new Color(0.4f, 0.76f, 0.42f),
            new Color(0.7f, 0.5f, 0.92f), new Color(0.95f, 0.82f, 0.32f),
        };

        // [timeline][tile]: 8 rows of 8 characters one after another, X = ink.
        static readonly string[][] Patterns =
        {
            new[]   // Age of Dinosaurs: bone, egg, leaf, footprint, tooth
            {
                "........XX....XXXXX..XXX.XXXXXX..XXXXXX.XXX..XXXXX....XX........",
                "...XX.....XXXX...XXXXXX..XX.XXX.XXXXXX.XXX.XXXXX.XXXXXX...XXXX..",
                "......XX...XXXXX..XXX.XX.XXX.XX..XX.XXX..X.XXX....XXX...X.......",
                "...XX....X.XX.X.XX.XX.XXXX.XX.XX.XXXXXX...XXXX....XXXX.....XX...",
                "XXXXXXXXXXXXXXXX.XXXXXX..XXXXXX...XXXX....XXXX.....XX......XX...",
            },
            new[]   // Age of Exploration: anchor, coin, compass, ship, chest
            {
                "...XX.....X..X.....XX....XXXXXX....XX...X..XX..XXX.XX.XX.XXXXXX.",
                "..XXXX...XXXXXX.XXX..XXXXX.XXXXXXX.XXXXXXXX..XXX.XXXXXX...XXXX..",
                "...XX......XX.....XXXX..XXX..XXXXXX..XXX..XXXX.....XX......XX...",
                "...X.......XX......XXX.....XXXX....X....XXXXXXXX.XXXXXX...XXXX..",
                ".XXXXXX.XXXXXXXXXXXXXXXX........XXX..XXXXXX..XXXXXXXXXXXXXXXXXXX",
            },
            new[]   // Renaissance: gear, key, crown, book, painting
            {
                "...XX....XXXXXX..XX..XX.XX....XXXX....XX.XX..XX..XXXXXX....XX...",
                ".........XXX....XX.XX...X...XXXXXX.XXXXX.XXX.X.X.....X.X........",
                "........X..XX..XXX.XX.XXXXXXXXXXXXXXXXXXXXXXXXXX........XXXXXXXX",
                "........XXX..XXXXX.XX.XXXXXXXXXXXX.XX.XXXXXXXXXXXXX..XXX........",
                "XXXXXXXXX......XX.X..X.XX.XXXX.XX..XX..XX.XXXX.XX......XXXXXXXXX",
            },
        };

        /// <summary>The artist's tile, or null.</summary>
        public static Texture2D Art(int era, int kind) => TimetravelerArt.Texture($"match_{era + 1}_{kind + 1}");

        /// <summary>A white-on-clear icon. The caller destroys it.</summary>
        public static Texture2D Draw(int era, int kind)
        {
            var pattern = Patterns[era][kind];
            var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (var i = 0; i < 64; i++)
                tex.SetPixel(i % 8, 7 - i / 8, pattern[i] == 'X' ? Color.white : Color.clear);
            tex.Apply();
            return tex;
        }
    }
}
