using UnityEngine;

namespace GC26._2048Nastya
{
    /// <summary>
    /// Rune colours, chosen in the Themes screen apart from the game theme. Each rune theme has, per rune
    /// (I completion, II transformation, III movement), a tile for a part, a tile for the whole rune and the stroke ink.
    /// The first one is free; the others cost gems (<see cref="Gems2048"/>).
    /// </summary>
    public static class RuneThemes2048
    {
        public static readonly string[] Names = { "Pastel Runes", "Sun Runes", "Neon Runes" };

        // [theme][rune]
        static readonly Color[][] PartColor =
        {
            new[] { Theme2048.Hex(0xDCD3F5), Theme2048.Hex(0xCDEEE6), Theme2048.Hex(0xF5DEC8) },
            new[] { Theme2048.Hex(0x3A2A06), Theme2048.Hex(0x0F3016), Theme2048.Hex(0x0A2A40) },
            new[] { Theme2048.Hex(0x3A0A35), Theme2048.Hex(0x052F38), Theme2048.Hex(0x1E3305) },
        };
        static readonly Color[][] FullColor =
        {
            new[] { Theme2048.Hex(0xB9A8F0), Theme2048.Hex(0x9FD9C9), Theme2048.Hex(0xEBB98E) },
            new[] { Theme2048.Hex(0x9A6A0E), Theme2048.Hex(0x2E7A33), Theme2048.Hex(0x1F6FA0) },
            new[] { Theme2048.Hex(0x9A1C8C), Theme2048.Hex(0x0E7F8F), Theme2048.Hex(0x4F7F12) },
        };
        static readonly Color[][] InkColor =
        {
            new[] { Theme2048.Hex(0x3C1F8A), Theme2048.Hex(0x0B4F45), Theme2048.Hex(0x6B3410) },
            new[] { Theme2048.Hex(0xFFE38A), Theme2048.Hex(0xC5F27A), Theme2048.Hex(0x9EE7FF) },
            new[] { Theme2048.Hex(0xFF8BF2), Theme2048.Hex(0x7FFFF0), Theme2048.Hex(0xD9FF6B) },
        };

        /// <summary>The rune theme in use, an index into <see cref="Names"/>.</summary>
        public static int Current { get; private set; }

        public static void Use(int index) => Current = Mathf.Clamp(index, 0, Names.Length - 1);

        public static Color Part(int rune) => PartColor[Current][rune];
        public static Color Full(int rune) => FullColor[Current][rune];
        public static Color Ink(int rune) => InkColor[Current][rune];

        /// <summary>The lighter of the whole tile and the ink: the big rune glows in it over the dark screen.</summary>
        public static Color Glow(int rune)
        {
            Color full = Full(rune), ink = Ink(rune);
            return full.grayscale > ink.grayscale ? full : ink;
        }

        /// <summary>The theme's button in the Themes screen: rune I's whole tile with its ink.</summary>
        public static Color ButtonColor(int index) => FullColor[index][0];
        public static Color ButtonText(int index) => InkColor[index][0];
    }
}
