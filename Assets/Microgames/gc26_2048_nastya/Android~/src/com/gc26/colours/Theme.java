package com.gc26.colours;

/** The four themes of the Themes screen, with the colours of the Unity theme assets (Art/*Theme*.asset). */
final class Theme {
    final String name, soundPrefix;
    final int background, board, emptyCell, hudText, hudMuted, button;
    final int menuNewGame, menuNewGameText, menuContinue, menuContinueText, menuTutorial, menuTutorialText;
    final int titleStart, titleMiddle, titleEnd;
    final int[] tileValue, tileColor, tileText;
    final float[] tileGlow;

    // Animation, seconds (the same in every theme)
    static final float SLIDE = 0.10f, POP = 0.12f, SPAWN = 0.12f, BUMP = 0.08f;

    private Theme(String name, String soundPrefix, int[] c, int[][] tiles, float[] glow) {
        this.name = name;
        this.soundPrefix = soundPrefix;
        background = argb(c[0]); board = argb(c[1]); emptyCell = argb(c[2]);
        hudText = argb(c[3]); hudMuted = argb(c[4]); button = argb(c[5]);
        menuNewGame = argb(c[6]); menuNewGameText = argb(c[7]);
        menuContinue = argb(c[8]); menuContinueText = argb(c[9]);
        menuTutorial = argb(c[10]); menuTutorialText = argb(c[11]);
        titleStart = argb(c[12]); titleMiddle = argb(c[13]); titleEnd = argb(c[14]);
        int n = tiles.length;
        tileValue = new int[n]; tileColor = new int[n]; tileText = new int[n];
        for (int i = 0; i < n; i++) {
            tileValue[i] = 2 << i;
            tileColor[i] = argb(tiles[i][0]);
            tileText[i] = argb(tiles[i][1]);
        }
        tileGlow = glow;
    }

    private static int argb(int rgb) { return 0xFF000000 | rgb; }

    /** Index of the style for a value: the exact entry, or the last one for larger values. */
    int styleIndex(int value) {
        for (int i = 0; i < tileValue.length; i++) if (tileValue[i] >= value) return i;
        return tileValue.length - 1;
    }

    /** The title gradient at t = 0 (left) .. 1 (right). */
    int titleColor(float t) {
        return t < 0.5f ? lerp(titleStart, titleMiddle, t * 2f) : lerp(titleMiddle, titleEnd, t * 2f - 1f);
    }

    static int lerp(int a, int b, float t) {
        int ar = (a >> 16) & 0xFF, ag = (a >> 8) & 0xFF, ab = a & 0xFF;
        int br = (b >> 16) & 0xFF, bg = (b >> 8) & 0xFF, bb = b & 0xFF;
        return 0xFF000000 | (Math.round(ar + (br - ar) * t) << 16) | (Math.round(ag + (bg - ag) * t) << 8)
                | Math.round(ab + (bb - ab) * t);
    }

    static final Theme[] ALL = {
        new Theme("Basic Theme", "",
            new int[]{0x231C20, 0x31272D, 0x42353C, 0xFFF9F2, 0xC28A8E, 0x933B5B,
                0xC44569, 0xFFF9F2, 0xAABAAE, 0x1D2420, 0x9F9679, 0xFFF9F2, 0x933B5B, 0xB5728A, 0xE3D6BF},
            new int[][]{{0xE3D6BF, 0x231C20}, {0xAABAAE, 0x1D2420}, {0x9F9679, 0xFFF9F2}, {0x848C7A, 0xFFF9F2},
                {0xC28A8E, 0x231C20}, {0xB5728A, 0xFFF9F2}, {0xA45372, 0xFFF9F2}, {0x933B5B, 0xFFF9F2},
                {0xAC3662, 0xFFF9F2}, {0xC44569, 0xFFF9F2}, {0xE3D6BF, 0x933B5B}, {0xFFF9F2, 0x933B5B}},
            new float[]{0, 0, 0, 0, 0, 0, 0.25f, 0.35f, 0.45f, 0.6f, 0.8f, 0.8f}),
        new Theme("Synthwave", "Synthwave_",
            new int[]{0x14082A, 0x24104A, 0x33195E, 0xF8F0FF, 0xB98CFF, 0x7B2CBF,
                0xFF2E97, 0xFFFFFF, 0x00E5FF, 0x14082A, 0xB967FF, 0xFFFFFF, 0xFF2E97, 0xFF8C42, 0xFFE066},
            new int[][]{{0xC9B8FF, 0x14082A}, {0x8FE3FF, 0x14082A}, {0x7B2CBF, 0xF8F0FF}, {0x9D4EDD, 0xFFFFFF},
                {0xC77DFF, 0x14082A}, {0x0096C7, 0xFFFFFF}, {0x00E5FF, 0x14082A}, {0xFF6EC7, 0x14082A},
                {0xFF2E97, 0xFFFFFF}, {0xFF8C42, 0x14082A}, {0xFFE066, 0x14082A}, {0xFFFFFF, 0xFF2E97}},
            new float[]{0, 0, 0.15f, 0.2f, 0.25f, 0.3f, 0.45f, 0.5f, 0.6f, 0.7f, 0.9f, 0.9f}),
        new Theme("Darksynth", "Darksynth_",
            new int[]{0x09080B, 0x15131A, 0x221E27, 0xF2E9E9, 0x9A7178, 0x8E0E2C,
                0xD7263D, 0xFFFFFF, 0x3A3A48, 0xF2E9E9, 0x5B1A8C, 0xFFFFFF, 0x5E0B15, 0xD7263D, 0xFF8FA3},
            new int[][]{{0xC9C3CC, 0x15131A}, {0x9A93A6, 0x09080B}, {0x4A1D40, 0xF2E9E9}, {0x5B1A8C, 0xF2E9E9},
                {0x76206A, 0xF2E9E9}, {0x8E0E2C, 0xF2E9E9}, {0xB3001B, 0xFFFFFF}, {0xD7263D, 0xFFFFFF},
                {0xE63946, 0xFFFFFF}, {0xFF4D6D, 0x09080B}, {0xFF003C, 0xFFFFFF}, {0xFFFFFF, 0xB3001B}},
            new float[]{0, 0, 0, 0.15f, 0.2f, 0.3f, 0.4f, 0.5f, 0.6f, 0.7f, 0.95f, 0.95f}),
        new Theme("Nu Disco", "NuDisco_",
            new int[]{0x1F1530, 0x2E2042, 0x3C2C55, 0xFFF4E0, 0xF2B880, 0xE85D2A,
                0xF9C80E, 0x1F1530, 0x43BCCD, 0x1F1530, 0xEA3546, 0xFFFFFF, 0xF9C80E, 0xF86624, 0xEA3546},
            new int[][]{{0xFFF4E0, 0x1F1530}, {0xF2D7B6, 0x1F1530}, {0xF2B880, 0x1F1530}, {0xF79D5C, 0x1F1530},
                {0xF86624, 0xFFFFFF}, {0xEA3546, 0xFFFFFF}, {0x43BCCD, 0x1F1530}, {0x2E86AB, 0xFFFFFF},
                {0x662E9B, 0xFFFFFF}, {0xF9C80E, 0x1F1530}, {0xFFD700, 0x662E9B}, {0xFFFFFF, 0xEA3546}},
            new float[]{0, 0, 0, 0, 0, 0.15f, 0.25f, 0.35f, 0.45f, 0.6f, 0.85f, 0.9f}),
    };
}
