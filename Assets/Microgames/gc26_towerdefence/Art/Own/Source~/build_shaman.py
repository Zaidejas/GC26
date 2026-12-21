"""
Builds the Shaman's sheet and its healing aura from the drawings (run it in this folder: python -I build_shaman.py).

Enemy_Shaman.piskel (31x31): 0..5 the slime jumping towards us, its eyes close in the air.
Enemy_Shaman_Death.piskel (31x31): 0..5 it melts from the inside.
  -> ../32px/Enemy_Shaman.png: frames of 23x23, 6 columns, in the order EnemyUnit reads: walking down, up, side,
     death down, up, side (6 each).
     From the side only one eye is seen (it moves to the left edge), from the back none; the eyes are one shade lighter
     than drawn, to be seen on the road.
  -> ../32px/Heal_Aura.png: 8 frames of 96x96 (1.5 tiles around it, EnemyData.healRadius), 4 columns: a dim red circle,
     a wave going out and small crosses rising. Drawn here.
"""
import json, os, sys
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from piskel2png import layer_frames, write_png

SIZE, LEFT, TOP, COLUMNS = 23, 4, 8, 6
EMPTY = (0, 0, 0, 0)
EYES, LIGHTER = (97, 1, 1, 255), (136, 0, 0, 255)
MELTING_EYES = ((130, 67, 67, 255), (113, 67, 67, 255))
SIDE_MOVE = -4


def load(name):
    p = json.load(open(os.path.join(HERE, name), encoding="utf-8"))["piskel"]
    frames = layer_frames(json.loads(p["layers"][0]), p["width"], p["height"])
    return [[[tuple(px) for px in row[LEFT:LEFT + SIZE]] for row in frames[i][TOP:TOP + SIZE]] for i in sorted(frames)]


def seen(frame, view):
    pixels = [px for row in frame for px in row if px[3]]
    body = max(set(pixels), key=pixels.count)
    eyes = [(x, y, px) for y, row in enumerate(frame) for x, px in enumerate(row) if px == EYES or px in MELTING_EYES]
    out = [list(row) for row in frame]
    if view != "down":
        for x, y, _ in eyes:
            out[y][x] = body
    if view != "up":
        for x, y, px in eyes:
            if view == "side":
                if x > SIZE // 2:
                    continue
                x += SIDE_MOVE
            if frame[y][x][3]:
                out[y][x] = LIGHTER if px == EYES else px
    return out


def write_sheet(name, frames, size, columns):
    rows = []
    for start in range(0, len(frames), columns):
        rows += [[px for f in frames[start:start + columns] for px in f[y]] for y in range(size)]
    write_png(os.path.join(HERE, "..", "32px", name), size * columns, len(rows), rows)


walk, death = load("Enemy_Shaman.piskel"), load("Enemy_Shaman_Death.piskel")
write_sheet("Enemy_Shaman.png", [seen(f, v) for part in (walk, death) for v in ("down", "up", "side") for f in part],
            SIZE, COLUMNS)

AURA, STEPS = 96, 8
LIGHT, CROSS = (196, 84, 84), (236, 150, 146)
CROSSES = ((22, 40, 0), (70, 34, 3), (34, 76, 5), (64, 72, 1), (48, 26, 6), (80, 56, 4), (14, 60, 2))  # x, y, first step


def aura(step):
    c, r = AURA / 2 - 0.5, AURA / 2 - 0.5
    wave = 14 + (r - 14) * step / STEPS
    out = [[EMPTY] * AURA for _ in range(AURA)]
    for y in range(AURA):
        for x in range(AURA):
            d = ((x - c) ** 2 + (y - c) ** 2) ** 0.5
            if d > r:
                continue
            a = 18
            if d > r - 9 and (x + y) % 2 == 0:
                a = 36   # it gets thicker towards the edge
            if d > r - 4:
                a = 36
            if abs(d - wave) < 1:
                a = max(a, 100 - 7 * step)
            if d > r - 1.1:
                a = 130
            out[y][x] = LIGHT + (a,)
    for x, y, first in CROSSES:
        age = (step - first) % STEPS
        if age < 6:
            a = (150, 230, 255, 230, 160, 80)[age]
            for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
                out[y - age + dy][x + dx] = CROSS + (a,)
    return out


write_sheet("Heal_Aura.png", [aura(i) for i in range(STEPS)], AURA, 4)
