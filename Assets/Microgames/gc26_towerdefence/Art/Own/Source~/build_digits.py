"""Builds ../16px/Digits.png from Digits.piskel (16x16 frames, drawn as 1 2 3 4 5 6 7 8 9 0):
the digits 0..9 (each cut to its 6x10 cell, columns 5..10, rows 3..12 of the frame) and the signs + - / . x,
in 8x12 cells: the top row plain, the bottom row outlined in black. The game (PixelFont) draws every number with them.
Usage: python build_digits.py   (standard library only)
"""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piskel2png as p

here = os.path.dirname(os.path.abspath(__file__))
doc = json.load(open(os.path.join(here, "Digits.piskel"), encoding="utf-8"))["piskel"]
merged = None
for raw in doc["layers"]:
    layer = json.loads(raw)
    fr = p.layer_frames(layer, 16, 16)
    fr = [fr[i] for i in range(len(fr))]
    merged = fr if merged is None else [[[p.over(merged[i][y][x], fr[i][y][x], layer.get("opacity", 1))
                                          for x in range(16)] for y in range(16)] for i in range(len(fr))]
order = [9, 0, 1, 2, 3, 4, 5, 6, 7, 8]  # drawn 1..9,0 -> 0..9
cells = [[row[5:11] for row in merged[i][3:13]] for i in order]

# Signs the game also needs ("+25", "-1", "3/10", "v0.5.0", "2x"), drawn here in the same 2-pixel style
# until they are drawn in Digits.piskel. Each is 6 wide; the game knows their real width (PixelFont.Widths).
W, K = (255, 255, 255, 255), (0, 0, 0, 0)
def sign(rows):
    return [[W if ch == "#" else K for ch in r.ljust(6, ".")] for r in rows]
cells.append(sign(["", "", "..##", "..##", "######", "######", "..##", "..##", "", ""]))  # +
cells.append(sign(["", "", "", "", "####", "####", "", "", "", ""]))                      # -
cells.append(sign(["....##", "....##", "...##", "...##", "..##", "..##", ".##", ".##", "##", "##"]))  # /
cells.append(sign(["", "", "", "", "", "", "", "", "##", "##"]))                          # .
cells.append(sign(["", "", "", "", "", "##..##", ".####", "..##", ".####", "##..##"]))   # x

# Two rows of 8x12 cells, the glyph at (1, 1): plain, then with a black outline (8 neighbours),
# so numbers read on any background without a font outline.
B = (0, 0, 0, 255)
n = len(cells)
img = [[K] * (8 * n) for _ in range(24)]
for i, c in enumerate(cells):
    for y in range(10):
        for x in range(6):
            if c[y][x][3]:
                img[1 + y][8 * i + 1 + x] = c[y][x]
                for dy in (-1, 0, 1):
                    for dx in (-1, 0, 1):
                        img[13 + y + dy][8 * i + 1 + x + dx] = B
    for y in range(10):
        for x in range(6):
            if c[y][x][3]:
                img[13 + y][8 * i + 1 + x] = c[y][x]
p.write_png(os.path.join(here, "..", "16px", "Digits.png"), 8 * n, 24, img)
