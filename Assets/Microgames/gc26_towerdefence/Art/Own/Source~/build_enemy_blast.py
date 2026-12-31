"""Builds ../32px/Enemy_Blast.png (the Blast Cube of Level 3.1) from Enemy_Blast.piskel, 18 frames of 32x32:
0-2 appears, 3 going straight (any direction), 4 / 5 turning at a corner, 6-14 death window (shining from 12 on),
15 the star it explodes from, 16 / 17 a piece of it.
The game (EnemyData) wants: move down, up, side; death down, up, side; the appearing frames; the turning frames;
then the pieces (CubeBlast).
Usage: python build_enemy_blast.py   (standard library only)
"""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piskel2png as p

here = os.path.dirname(os.path.abspath(__file__))
doc = json.load(open(os.path.join(here, "Enemy_Blast.piskel"), encoding="utf-8"))["piskel"]
assert len(doc["layers"]) == 1, "one layer expected"
fr = p.layer_frames(json.loads(doc["layers"][0]), 32, 32)
order = [3, 3, 3] + list(range(6, 16)) * 3 + [0, 1, 2] + [4, 5] + [16, 17]
COLS = 12  # rows, or the strip would be wider than 1024 pixels (see build_enemy_task.py)
cells = [fr[i] for i in order]
while len(cells) % COLS:
    cells.append([[(0, 0, 0, 0)] * 32 for _ in range(32)])
rows = [sum((list(c[y]) for c in cells[r:r + COLS]), []) for r in range(0, len(cells), COLS) for y in range(32)]
p.write_png(os.path.join(here, "..", "32px", "Enemy_Blast.png"), 32 * COLS, len(rows), rows)
print(len(order), "frames,", 32 * COLS, "x", len(rows))
