"""Builds ../32px/Shot_Cannon.png from Shot_Cannon.piskel (15 frames of 64x64, the centre is pixel 31,31).
8 frames per row: 0-3 the shell gathers inside the gun; 4-9 it leaves and grows in flight (4, narrow enough for the
gap between the rails, and 6 are made here, the others are drawn frames 5, 7, 8, 9); 10-15 the explosion (its outer
ring reaches 1 tile, the splash radius); 16-17 made here: the last drawn frame falls apart into dots;
18-22 one puff of smoke, Smoke.piskel (32x32, its last frame is empty) in the middle of the frame.
Usage: python build_shot_cannon.py   (standard library only)
"""
import json, os, sys
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piskel2png as p

here = os.path.dirname(os.path.abspath(__file__))
S, COLUMNS, NONE = 64, 8, (0, 0, 0, 0)
doc = json.load(open(os.path.join(here, "Shot_Cannon.piskel"), encoding="utf-8"))["piskel"]
layer = p.layer_frames(json.loads(doc["layers"][0]), S, S)
frames = [[[tuple(c) for c in row] for row in layer[i]] for i in range(len(layer))]
# The dark core wanders by a pixel while the shell gathers: every frame is moved so that it stays in the centre.
for i, (dx, dy) in {1: (0, 1), 2: (1, 0), 3: (1, 1)}.items():
    frames[i] = [[frames[i][y - dy][x - dx] if x >= dx and y >= dy else NONE for x in range(S)] for y in range(S)]


def shell(*rows):
    """A small picture around the centre: D dark rim, o body, * bright core."""
    colors = {"D": (0x6E, 0x20, 0x10, 255), "o": (0xE1, 0x56, 0x3C, 255), "*": (0xFF, 0x54, 0x54, 255)}
    f = [[NONE] * S for _ in range(S)]
    for y, row in enumerate(rows):
        for x, c in enumerate(row):
            if c in colors: f[31 - len(rows) // 2 + y][31 - len(row) // 2 + x] = colors[c]
    return f


narrow = shell(" D ", " * ", "***", " * ", " D ")
middle = shell("   D   ", "  DoD  ", " Do*oD ", "Do***oD", " Do*oD ", "  DoD  ", "   D   ")
frames[4:9] = [narrow, frames[4], middle, frames[6], frames[7], frames[8]]
last = frames[-1]
frames.append([[last[y][x] if (x + y) % 2 == 0 else NONE for x in range(S)] for y in range(S)])
frames.append([[last[y][x] if (x + y) % 2 == 0 and (x // 2 + y) % 3 == 0 else NONE for x in range(S)] for y in range(S)])
doc = json.load(open(os.path.join(here, "Smoke.piskel"), encoding="utf-8"))["piskel"]
smoke = p.layer_frames(json.loads(doc["layers"][0]), 32, 32)
for i in range(5):
    frames.append([[tuple(smoke[i][y - 16][x - 16]) if 16 <= x < 48 and 16 <= y < 48 else NONE for x in range(S)] for y in range(S)])
while len(frames) % COLUMNS: frames.append([[NONE] * S for _ in range(S)])
rows = [sum((f[y] for f in frames[r:r + COLUMNS]), []) for r in range(0, len(frames), COLUMNS) for y in range(S)]
p.write_png(os.path.join(here, "..", "32px", "Shot_Cannon.png"), S * COLUMNS, len(rows), rows)
print(S * COLUMNS, "x", len(rows))
