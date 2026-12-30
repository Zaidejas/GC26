"""
Builds the Shaman's sheet and its healing aura from the drawings (run it in this folder: python -I build_shaman.py).

Enemy_Shaman.piskel (31x31): 0..5 the slime jumping towards us, its eyes close in the air.
Enemy_Shaman_Death.piskel (31x31): 0..5 it melts from the inside.
  -> ../32px/Enemy_Shaman.png: frames of 23x23, 6 columns, in the order EnemyUnit reads: walking down, up, side,
     death down, up, side (6 each).
     From the side only one eye is seen (it moves to the left edge), from the back none; the eyes are one shade lighter
     than drawn, to be seen on the road.
  -> ../32px/Heal_Aura.png: 8 frames of 96x96 (1.5 tiles around it, EnemyData.healRadius), 4 columns: a dim red circle
     (made here) and the small crosses of Heal_Aura_And_Flash.piskel (32x32, 1..6: three colours,
     each whole and dissolving), which rise and melt away.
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
LIGHT = (196, 84, 84)
p = json.load(open(os.path.join(HERE, "Heal_Aura_And_Flash.piskel"), encoding="utf-8"))["piskel"]
small = layer_frames(json.loads(p["layers"][0]), 32, 32)
# Middle where it appears, first step, colour (0..2: frames 1, 3, 5; the next frame is the same cross dissolving).
CROSSES = ((24, 44, 0, 0), (72, 40, 3, 1), (36, 80, 5, 2), (62, 82, 1, 0), (47, 26, 6, 1), (82, 58, 4, 2), (13, 62, 2, 1), (34, 24, 3, 2), (62, 22, 1, 2))
RISE, WHOLE, DISSOLVES = 2, 4, 2  # pixels up in a step, steps whole, steps dissolving


def aura(step):
    c = r = AURA / 2 - 0.5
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
            if d > r - 1.1:
                a = 130
            out[y][x] = LIGHT + (a,)
    for x, y, first, color in CROSSES:
        age = (step - first) % STEPS
        if age >= WHOLE + DISSOLVES:
            continue
        for dy, row in enumerate(small[1 + 2 * color + (age >= WHOLE)]):
            for dx, px in enumerate(row):
                if px[3]:
                    out[y - RISE * age + dy - 16][x + dx - 16] = tuple(px)
    return out


write_sheet("Heal_Aura.png", [aura(i) for i in range(STEPS)], AURA, 4)
