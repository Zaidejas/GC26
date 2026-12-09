package com.gc26.colours;

/**
 * Rune colours, chosen in the Themes screen apart from the game theme (port of RuneThemes2048). Per rune
 * (I completion, II transformation, III movement): a tile for a part, a tile for the whole rune and the stroke ink.
 * The first theme is free; the others cost gems.
 */
final class RuneThemes {
    private RuneThemes() {}

    static final String[] NAMES = {"Pastel Runes", "Sun Runes", "Neon Runes"};

    // [theme][rune]
    private static final int[][] PART = {
            {0xFFDCD3F5, 0xFFCDEEE6, 0xFFF5DEC8},
            {0xFF3A2A06, 0xFF0F3016, 0xFF0A2A40},
            {0xFF3A0A35, 0xFF052F38, 0xFF1E3305},
    };
    private static final int[][] FULL = {
            {0xFFB9A8F0, 0xFF9FD9C9, 0xFFEBB98E},
            {0xFF9A6A0E, 0xFF2E7A33, 0xFF1F6FA0},
            {0xFF9A1C8C, 0xFF0E7F8F, 0xFF4F7F12},
    };
    private static final int[][] INK = {
            {0xFF3C1F8A, 0xFF0B4F45, 0xFF6B3410},
            {0xFFFFE38A, 0xFFC5F27A, 0xFF9EE7FF},
            {0xFFFF8BF2, 0xFF7FFFF0, 0xFFD9FF6B},
    };

    /** The rune theme in use, an index into NAMES. */
    static int current;

    static void use(int index) { current = Math.max(0, Math.min(NAMES.length - 1, index)); }

    static int part(int rune) { return PART[current][rune]; }
    static int full(int rune) { return FULL[current][rune]; }
    static int ink(int rune) { return INK[current][rune]; }

    /** The lighter of the whole tile and the ink: the big rune glows in it over the dark screen. */
    static int glow(int rune) {
        int full = full(rune), ink = ink(rune);
        return gray(full) > gray(ink) ? full : ink;
    }

    private static float gray(int c) {
        return 0.299f * ((c >> 16) & 0xFF) + 0.587f * ((c >> 8) & 0xFF) + 0.114f * (c & 0xFF);
    }

    /** The theme's button in the Themes screen: rune I's whole tile with its ink. */
    static int buttonColor(int index) { return FULL[index][0]; }
    static int buttonText(int index) { return INK[index][0]; }

    /**
     * Stroke i (part i + 1) of a rune, in a square of side 1 centred at 0 with y up: centre x, centre y, length,
     * angle in degrees counter-clockwise (the same strokes as TileView2048.PlaceStroke).
     */
    static final float[][][] STROKES = {
            {{0f, 0f, 0.85f, 0f}, {-0.15f, 0.2f, 0.45f, 40f}, {0.15f, -0.12f, 0.45f, 40f}},
            {{-0.15f, 0f, 0.85f, 0f}, {0.025f, 0.125f, 0.45f, 54.5f}, {0.025f, -0.125f, 0.45f, -54.5f}},
            {{0f, -0.05f, 0.85f, 0f}, {-0.125f, 0.25f, 0.36f, -44f}, {0.125f, 0.25f, 0.36f, 44f}},
    };
}
