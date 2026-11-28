using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static GC26._2048Nastya.Theme2048;

namespace GC26._2048Nastya.EditorTools
{
    /// <summary>
    /// The four themes of the Themes screen (GDD 5.4): Basic Theme (the original palette) and three music styles.
    /// A theme asset is created from its preset only when it is missing, so tweaks made in the Inspector stay;
    /// delete an asset to get its preset back. Sounds are always (re)linked from Audio/.
    /// </summary>
    static class ColoursThemes2048
    {
        const string Art = "Assets/Microgames/gc26_2048_nastya/Art/";

        /// <summary>The themes in button order; the first one (Basic Theme) is the default.</summary>
        public static Theme2048[] EnsureAll(Theme2048 coast) => new[]
        {
            Link(coast, ""),
            Link(Ensure("Synthwave", Synthwave), "Synthwave_"),
            Link(Ensure("Darksynth", Darksynth), "Darksynth_"),
            Link(Ensure("NuDisco", NuDisco), "NuDisco_"),
        };

        static Theme2048 Ensure(string file, System.Action<Theme2048> preset)
        {
            string path = Art + "gc26_2048_nastya_Theme_" + file + ".asset";
            var theme = AssetDatabase.LoadAssetAtPath<Theme2048>(path);
            if (theme != null) return theme;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            theme = ScriptableObject.CreateInstance<Theme2048>();
            preset(theme);
            AssetDatabase.CreateAsset(theme, path);
            return theme;
        }

        /// <summary>The theme's six sounds: gc26_2048_nastya_[prefix]Slide.wav and so on.</summary>
        static Theme2048 Link(Theme2048 theme, string prefix)
        {
            theme.slideSound = ColoursBuilder2048.Clip(prefix + "Slide");
            theme.mergeSound = ColoursBuilder2048.Clip(prefix + "Merge");
            theme.invalidSound = ColoursBuilder2048.Clip(prefix + "Invalid");
            theme.winSound = ColoursBuilder2048.Clip(prefix + "Win");
            theme.loseSound = ColoursBuilder2048.Clip(prefix + "Lose");
            theme.clickSound = ColoursBuilder2048.Clip(prefix + "Click");
            EditorUtility.SetDirty(theme);
            return theme;
        }

        // ---------- presets ----------

        /// <summary>Synthwave: an 80s outrun night. Deep indigo, neon purple → cyan → hot pink → sunset gold; glowing.</summary>
        static void Synthwave(Theme2048 t)
        {
            t.displayName = "Synthwave";
            t.background = Hex(0x14082A);
            t.board = Hex(0x24104A);
            t.emptyCell = Hex(0x33195E);
            t.hudText = Hex(0xF8F0FF);
            t.hudMutedText = Hex(0xB98CFF);
            t.button = Hex(0x7B2CBF);
            t.menuNewGame = Hex(0xFF2E97);
            t.menuNewGameText = Hex(0xFFFFFF);
            t.menuContinue = Hex(0x00E5FF);
            t.menuContinueText = Hex(0x14082A);
            t.menuTutorial = Hex(0xB967FF);
            t.menuTutorialText = Hex(0xFFFFFF);
            t.titleStart = Hex(0xFF2E97);
            t.titleMiddle = Hex(0xFF8C42);
            t.titleEnd = Hex(0xFFE066);
            t.tiles = new List<TileStyle>
            {
                new TileStyle(2, 0xC9B8FF, 0x14082A, 0.0f),
                new TileStyle(4, 0x8FE3FF, 0x14082A, 0.0f),
                new TileStyle(8, 0x7B2CBF, 0xF8F0FF, 0.15f),
                new TileStyle(16, 0x9D4EDD, 0xFFFFFF, 0.2f),
                new TileStyle(32, 0xC77DFF, 0x14082A, 0.25f),
                new TileStyle(64, 0x0096C7, 0xFFFFFF, 0.3f),
                new TileStyle(128, 0x00E5FF, 0x14082A, 0.45f),
                new TileStyle(256, 0xFF6EC7, 0x14082A, 0.5f),
                new TileStyle(512, 0xFF2E97, 0xFFFFFF, 0.6f),
                new TileStyle(1024, 0xFF8C42, 0x14082A, 0.7f),
                new TileStyle(2048, 0xFFE066, 0x14082A, 0.9f),
                new TileStyle(4096, 0xFFFFFF, 0xFF2E97, 0.9f),
            };
        }

        /// <summary>Darksynth: the darker, heavier side of synthwave. Near-black, steel and violet, then blood red; hard glow.</summary>
        static void Darksynth(Theme2048 t)
        {
            t.displayName = "Darksynth";
            t.background = Hex(0x09080B);
            t.board = Hex(0x15131A);
            t.emptyCell = Hex(0x221E27);
            t.hudText = Hex(0xF2E9E9);
            t.hudMutedText = Hex(0x9A7178);
            t.button = Hex(0x8E0E2C);
            t.menuNewGame = Hex(0xD7263D);
            t.menuNewGameText = Hex(0xFFFFFF);
            t.menuContinue = Hex(0x3A3A48);
            t.menuContinueText = Hex(0xF2E9E9);
            t.menuTutorial = Hex(0x5B1A8C);
            t.menuTutorialText = Hex(0xFFFFFF);
            t.titleStart = Hex(0x5E0B15);
            t.titleMiddle = Hex(0xD7263D);
            t.titleEnd = Hex(0xFF8FA3);
            t.tiles = new List<TileStyle>
            {
                new TileStyle(2, 0xC9C3CC, 0x15131A, 0.0f),
                new TileStyle(4, 0x9A93A6, 0x09080B, 0.0f),
                new TileStyle(8, 0x4A1D40, 0xF2E9E9, 0.0f),
                new TileStyle(16, 0x5B1A8C, 0xF2E9E9, 0.15f),
                new TileStyle(32, 0x76206A, 0xF2E9E9, 0.2f),
                new TileStyle(64, 0x8E0E2C, 0xF2E9E9, 0.3f),
                new TileStyle(128, 0xB3001B, 0xFFFFFF, 0.4f),
                new TileStyle(256, 0xD7263D, 0xFFFFFF, 0.5f),
                new TileStyle(512, 0xE63946, 0xFFFFFF, 0.6f),
                new TileStyle(1024, 0xFF4D6D, 0x09080B, 0.7f),
                new TileStyle(2048, 0xFF003C, 0xFFFFFF, 0.95f),
                new TileStyle(4096, 0xFFFFFF, 0xB3001B, 0.95f),
            };
        }

        /// <summary>Nu Disco: warm funk under a mirror ball. Plum night, cream and peach, coral, teal, gold; soft glow up top.</summary>
        static void NuDisco(Theme2048 t)
        {
            t.displayName = "Nu Disco";
            t.background = Hex(0x1F1530);
            t.board = Hex(0x2E2042);
            t.emptyCell = Hex(0x3C2C55);
            t.hudText = Hex(0xFFF4E0);
            t.hudMutedText = Hex(0xF2B880);
            t.button = Hex(0xE85D2A);
            t.menuNewGame = Hex(0xF9C80E);
            t.menuNewGameText = Hex(0x1F1530);
            t.menuContinue = Hex(0x43BCCD);
            t.menuContinueText = Hex(0x1F1530);
            t.menuTutorial = Hex(0xEA3546);
            t.menuTutorialText = Hex(0xFFFFFF);
            t.titleStart = Hex(0xF9C80E);
            t.titleMiddle = Hex(0xF86624);
            t.titleEnd = Hex(0xEA3546);
            t.tiles = new List<TileStyle>
            {
                new TileStyle(2, 0xFFF4E0, 0x1F1530, 0.0f),
                new TileStyle(4, 0xF2D7B6, 0x1F1530, 0.0f),
                new TileStyle(8, 0xF2B880, 0x1F1530, 0.0f),
                new TileStyle(16, 0xF79D5C, 0x1F1530, 0.0f),
                new TileStyle(32, 0xF86624, 0xFFFFFF, 0.0f),
                new TileStyle(64, 0xEA3546, 0xFFFFFF, 0.15f),
                new TileStyle(128, 0x43BCCD, 0x1F1530, 0.25f),
                new TileStyle(256, 0x2E86AB, 0xFFFFFF, 0.35f),
                new TileStyle(512, 0x662E9B, 0xFFFFFF, 0.45f),
                new TileStyle(1024, 0xF9C80E, 0x1F1530, 0.6f),
                new TileStyle(2048, 0xFFD700, 0x662E9B, 0.85f),
                new TileStyle(4096, 0xFFFFFF, 0xEA3546, 0.9f),
            };
        }
    }
}
