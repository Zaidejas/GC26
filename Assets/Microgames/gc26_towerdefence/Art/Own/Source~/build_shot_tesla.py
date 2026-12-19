"""Builds ../32px/Shot_Tesla.png (9 frames of 32x56 side by side) from Shot_Tesla.piskel (8 frames of 32x64).
0 the ball the lightning starts from (cut from the bottom of drawn frame 1, moved to the middle); 1-3 the lightning
without its ball (the rows above it, so the pieces join end to end) and 4 how it falls into dots; 5-8 the spark on
the enemy, its middle pixel at (16, 28).
Usage: python build_shot_tesla.py   (standard library only)
"""
import json, os, sys
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piskel2png as p

here = os.path.dirname(os.path.abspath(__file__))
W, H, NONE = 32, 56, (0, 0, 0, 0)
doc = json.load(open(os.path.join(here, "Shot_Tesla.piskel"), encoding="utf-8"))["piskel"]
layer = p.layer_frames(json.loads(doc["layers"][0]), W, 64)


def moved(frame, rows, dx, dy):
    """The given rows of a drawn frame, moved by (dx, dy)."""
    out = [[NONE] * W for _ in range(H)]
    for y in rows:
        for x in range(W):
            if frame[y][x][3] and 0 <= x + dx < W and 0 <= y + dy < H:
                out[y + dy][x + dx] = tuple(frame[y][x])
    return out


frames = [moved(layer[0], range(56, 60), 1, -30)]
frames += [moved(layer[i], range(H), 0, 0) for i in range(4)]
frames += [moved(layer[i], range(64), dx, dy) for i, dx, dy in ((4, 1, -3), (5, 1, -3), (6, 0, -4), (7, 0, -4))]
rows = [sum((f[y] for f in frames), []) for y in range(H)]
p.write_png(os.path.join(here, "..", "32px", "Shot_Tesla.png"), len(rows[0]), H, rows)
print(len(rows[0]), "x", H)
