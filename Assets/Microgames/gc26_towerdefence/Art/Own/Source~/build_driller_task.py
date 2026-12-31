"""Builds ../32px/Enemy_Driller_Task.png, the Driller of the simulation (Level 3.1): the usual Driller
(Enemy_Driller.png, build_driller.py) in the colours of the tutorial's cube, with the cube's death window.
Layout for EnemyUnit: walking down, up, side (2 each), death down, up, side (9 each, the same), the digging frame.
Usage: python build_driller_task.py   (standard library only; run build_driller.py first)
"""
import json, os, sys
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from piskel2png import layer_frames, write_png

BODY, LINE, LIGHT, CLEAR = (32, 32, 32, 255), (180, 0, 0, 255), (255, 0, 0, 255), (0, 0, 0, 0)


def load(name):
    p = json.load(open(os.path.join(HERE, name), encoding="utf-8"))["piskel"]
    frames = layer_frames(json.loads(p["layers"][0]), p["width"], p["height"])
    return [[[tuple(c) for c in row] for row in frames[i]] for i in sorted(frames)]


def recolour(f):
    """Petals and tentacles dark, the lines between the petals and the outline red, the shading and eyes bright red."""
    def at(x, y): return f[y][x] if 0 <= x < 32 and 0 <= y < 32 else CLEAR
    petals = max(y for y in range(32) for x in range(32) if f[y][x][:3] == (255, 203, 203))
    out = []
    for y in range(32):
        row = []
        for x in range(32):
            c = f[y][x]
            if c[3] == 0: row.append(CLEAR)
            elif c[:3] == (255, 203, 203): row.append(BODY)
            elif max(c[:3]) > 100: row.append(LIGHT)
            elif y <= petals: row.append(LINE)
            else:
                edge = any(at(x + dx, y + dy)[3] == 0 for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
                row.append(LINE if edge else BODY)
        out.append(row)
    return out


driller = load("Enemy_Driller.piskel")
side = [f[3:] + [[CLEAR] * 32 for _ in range(3)] for f in driller[2:4]]  # as in build_driller.py
frames = [recolour(f) for f in driller[0:2] * 2 + side]
frames += load("Enemy_Task.piskel")[6:15] * 3
frames.append(recolour(load("Sign_Danger.piskel")[2]))
COLS = 12  # rows, or the strip would be wider than 1024 pixels (see build_enemy_task.py)
while len(frames) % COLS:
    frames.append([[CLEAR] * 32 for _ in range(32)])
rows = [sum((f[y] for f in frames[r:r + COLS]), []) for r in range(0, len(frames), COLS) for y in range(32)]
if __name__ == "__main__":
    write_png(os.path.join(HERE, "..", "32px", "Enemy_Driller_Task.png"), 32 * COLS, len(rows), rows)
    print(32 * COLS, "x", len(rows))
