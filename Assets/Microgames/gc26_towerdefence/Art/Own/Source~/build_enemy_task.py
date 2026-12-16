"""Builds ../32px/Enemy_Task.png (the tutorial's enemy) from Enemy_Task.piskel, 15 frames of 32x32:
0-2 appears, 3 going straight (any direction), 4 / 5 turning at a corner, 6-14 death window.
The game (EnemyData) wants: move down, up, side; death down, up, side; then the appearing frames,
then the turning frames (a left turn; the game plays them backwards for a right turn).
Usage: python build_enemy_task.py   (standard library only)
"""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piskel2png as p

here = os.path.dirname(os.path.abspath(__file__))
doc = json.load(open(os.path.join(here, "Enemy_Task.piskel"), encoding="utf-8"))["piskel"]
assert len(doc["layers"]) == 1, "one layer expected"
fr = p.layer_frames(json.loads(doc["layers"][0]), 32, 32)
death = list(range(6, 15))
order = [3, 3, 3] + death * 3 + [0, 1, 2] + [4, 5]
# Rows of 12: one long strip would be wider than 1024 pixels, and Unity shrinks such a texture on import,
# so the frames would be cut in the wrong places. The game reads the rows left to right, top to bottom.
COLS = 12
empty = [[(0, 0, 0, 0)] * 32 for _ in range(32)]
cells = [fr[i] for i in order]
while len(cells) % COLS:
    cells.append(empty)
rows = [sum((list(c[y]) for c in cells[r:r + COLS]), []) for r in range(0, len(cells), COLS) for y in range(32)]
p.write_png(os.path.join(here, "..", "32px", "Enemy_Task.png"), 32 * COLS, len(rows), rows)
print(len(order), "frames,", 32 * COLS, "x", len(rows))
