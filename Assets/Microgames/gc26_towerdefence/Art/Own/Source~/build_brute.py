"""
Builds the Brute's sheet: two Grunts carrying a broken half of a log on their backs (needs Pillow; run it here after
build_grunt.py: python build_brute.py).

Enemy_Brute.piskel (40x40): the log from the side, walking to the left. Its bark is used for the other views too.
../32px/Enemy_Grunt.png: the Grunts under it are its own frames, in its own size.
  -> ../32px/Enemy_Brute.png: frames of 47x47, 11 columns, in the order EnemyUnit reads: walking down, up, side (4 each),
     death down, up, side (7 each): only the log, it cracks and flies apart (the game puts two living Grunts there).
     Then the same for 45 degree roads and corners: walking down-left, up-left (4 each), death of both (7 each).
"""
import json, math, os, random, sys
from PIL import Image
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from piskel2png import layer_frames

N, COLUMNS, GRUNT = 47, 11, 21
OX, OY = 4, -5              # where the drawing lies in the frame of the side view
C, GY = 23, 27              # front and back: the middle of the log, the top of the Grunt's frame
WOOD, GRAIN, DARK, KNOT = (76, 49, 22, 255), (64, 41, 19, 255), (40, 25, 12, 255), (52, 33, 15, 255)
BROKEN = (104, 69, 34, 255)
RED, PINK, STEM = (227, 48, 48, 255), (241, 145, 145, 255), (233, 89, 89, 255)
NONE = (0, 0, 0, 0)
BARK, FLOWER = {WOOD, GRAIN}, {RED, PINK, STEM}
AROUND = ((1, 0), (-1, 0), (0, 1), (0, -1))

piskel = json.load(open(os.path.join(HERE, "Enemy_Brute.piskel"), encoding="utf-8"))["piskel"]
drawn = Image.new("RGBA", (40, 40))
for at, row in enumerate(layer_frames(json.loads(piskel["layers"][0]), 40, 40)[0]):
    for x, px in enumerate(row):
        drawn.putpixel((x, at), tuple(px))
grunts = Image.open(os.path.join(HERE, "..", "32px", "Enemy_Grunt.png")).convert("RGBA")


def grunt(i):
    return grunts.crop((i * GRUNT, 0, i * GRUNT + GRUNT, GRUNT))


def empty():
    return Image.new("RGBA", (N, N))


def side_log():
    """The drawing without the Grunts under it; the outline goes on along the top, under the flowers too."""
    im = drawn.copy()
    p = im.load()
    for y in range(40):
        for x in range(40):
            if (p[x, y] in FLOWER and x != 3) or p[x, y] in BARK | {DARK, KNOT} or (x, y) == (4, 30):
                continue
            p[x, y] = NONE
    for x in range(40):
        for y in range(1, 36):
            c = p[x, y]
            if not c[3] or c in FLOWER:
                continue
            if c in BARK:
                if not p[x, y - 1][3]:
                    p[x, y - 1] = DARK
                elif p[x, y - 1] in FLOWER:
                    p[x, y] = DARK
            break
    out = empty()
    out.paste(im, (OX, OY))
    return out


# The broken near end: the last row of bark in each of the 19 columns, with sharp corners over the bush.
FRONT_EDGE = (43, 41, 40, 37, 35, 36, 34, 35, 36, 34, 33, 34, 33, 35, 38, 37, 40, 42, 44)
BACK_EDGE = (42, 44, 41, 38, 40, 38, 36, 37, 39, 37, 36, 38, 37, 39, 40, 38, 39, 41, 43)
FAR_EDGE = (3, 2, 1, 0, 1, 1, 0, 0, 2, 1, 0, 0, 1, 0, 2, 1, 1, 3, 4)
FLOWERS = ((-4, 10), (4, 13), (-1, 17), (-6, 20), (5, 22), (0, 25), (9, 30), (-9, 34))


def end_log(back):
    """The log along the road, as long as from the side: its bark turned, lying on the back of the nearest Grunt."""
    im = empty()
    p, t = im.load(), drawn.load()
    edge = BACK_EDGE if back else FRONT_EDGE
    for i in range(19):
        x = C - 9 + i
        for y in range(5 + FAR_EDGE[i], edge[i] + 1):
            along = 38 - (42 - y) if back else 42 - y
            c = t[min(36, max(3, along)), 21 + min(14, i * 15 // 19)]
            p[x, y] = c if c in (WOOD, GRAIN, KNOT) else WOOD
    out = im.copy()
    q = out.load()
    for y in range(1, N - 1):
        for x in range(1, N - 1):
            if not p[x, y][3]:
                continue
            if any(not p[x + i, y + j][3] for i, j in AROUND):
                q[x, y] = DARK
            elif y > 30 and any(not p[x + i, y + 2 * j][3] for i, j in ((0, 1), (1, .5), (-1, .5)) if j != .5):
                q[x, y] = BROKEN
    for x, y in ((-4, 4), (-4, 5), (3, 4), (4, 3)):
        q[C + x, y] = DARK
    for x, y in FLOWERS:
        x = C + (-x if back else x)
        q[x, y] = PINK
        for i, j in AROUND:
            q[x + i, y + j] = RED
    return out


# The Grunt at 45 degrees, drawn pixel by pixel in the colours of the other views: going down-left (the face is turned to
# the lower left) and up-left (its back). Then the legs of the two steps, from row 14 of the frame.
SLANT_KEY = {"#": (0, 0, 0, 255), "l": (14, 14, 14, 255), "v": (6, 31, 3, 255), "L": (21, 115, 13, 255), "a": (18, 101, 11, 255),
             "b": (3, 17, 2, 255), "r": RED, "p": PINK}
SLANT_FACE = """
.........vvv.........
.......vvLravvv......
....vvvLLrprarvvv....
...vvLraarrprpraav...
..vvLrprLLarLraLaav..
..vavvrvvvLLLLrLLav..
..vb######bvLrprLav..
..v#pp##pp##vLrLaLv..
..r#pp##pp##bLLaaLv..
.rpr########bLLraLv..
..rb########vLrprLv..
...vb.#####bvLLrLv...
............vvvvv....
""".split()
SLANT_BACK = """
........vvv..........
......vvLravvv.......
....vvLLrprLaavv.....
...vLrLLLrLLaraavv...
..vLrprLLLLarpraav...
..vLLrLLrLLLaraaLav..
..vLLLLrprLLLLraLav..
..vrLaLLrLLaLrprLLv..
..rprLaaLLrLLLraaLv..
..vrLLLaLrprLaaLLLv..
...vLLLLLLrLLLLLLvv..
...vvLLLLLLLLLvvvv...
....vvvvvvvvvvv......
""".split()
SLANT_LEGS = (("......l#l..lll.......", "......l#l..lll.......", "......l#l............"),
              ("......l#l..lll.......", "......l#l..lll.......", "...........lll......."))


def grunt_slant(k, back):
    im = Image.new("RGBA", (GRUNT, GRUNT))
    legs = [(14 + i + (1 if back else 0), row) for i, row in enumerate(SLANT_LEGS[k % 2])]
    for y, row in legs + [(3 + i, row) for i, row in enumerate(SLANT_BACK if back else SLANT_FACE)]:
        for x, c in enumerate(row):
            if c != ".":
                im.putpixel((x, y), SLANT_KEY[c])
    return im


# The slanting log going down-left (up-left is the same turned over, with a Grunt's back in the opening). Its near end stands
# upright over the Grunt; the log goes from there to the upper right.
NEAR, WAY, LONG = (13, 39), (22, -20), 38   # the ground under the near end, the way to the far end, the bark's length
WIDE, HIGH, LOW, SKEW = 8.6, 15.5, 4, .3    # half the width, the top, the lower edges, how far one side is nearer
NEAR_TEETH = (2, 0, 3, 1, 4, 2, 0, 3, 1, 2, 4, 1, 3, 0, 2, 1, 3, 0)
FAR_TEETH = (4, 1, 0, 4, 2, 0, 2, 5, 1, 0, 4, 1, 0, 5, 2, 0, 3, 5)
SLANT_FLOWERS = ((5, .3), (9, .62), (14, .4), (18, .75), (23, .5), (27, .28), (31, .66), (35, .45), (28, .9), (10, .93))
INSIDE = (22, 13, 7, 255)
DEEP = 2                                    # how far into the log the near Grunt stands, to the side and up


def arch(s):
    """A point of the arch: s from 0 (left foot) over the top to 1 (right foot); across and above the ground."""
    t = math.pi * (1 - s)
    c, h = math.cos(t), math.sin(t)
    return WIDE * math.copysign(abs(c) ** .8, c), LOW + (HIGH - LOW) * abs(h) ** .75


def on_log(u, s):
    across, up = arch(s)
    return (round(NEAR[0] + across + WAY[0] * u / LONG), round(NEAR[1] + across * SKEW - up + WAY[1] * u / LONG))


def in_opening(x, y):
    across = x - NEAR[0]
    if abs(across) >= WIDE:
        return False
    up = NEAR[1] + across * SKEW - y
    return up <= LOW + (HIGH - LOW) * (1 - (abs(across) / WIDE) ** 2.4) ** .5


def slant_log(back):
    im = empty()
    p, t = im.load(), drawn.load()
    for step in range(4 * LONG, -1, -1):
        u = step / 4
        for i in range(181):
            s = i / 180
            tooth = min(17, int(s * 18))
            if u > LONG - FAR_TEETH[tooth]:
                continue
            c = t[min(36, max(3, int(LONG - u if back else u))), 21 + min(14, int(s * 15))]
            c = c if c in (WOOD, GRAIN, KNOT) else WOOD
            if s > .8:
                c = {WOOD: GRAIN, GRAIN: KNOT}.get(c, c)   # the side is in the shade
            p[on_log(u, s)] = c
    for u, s in SLANT_FLOWERS:
        x, y = on_log(u, s)
        for i, j in AROUND:
            p[x + i, y + j] = RED
        p[x, y] = PINK
    hole = {(x, y) for y in range(N) for x in range(N) if in_opening(x, y)}
    rim = {}
    for i in range(361):                                   # the broken edge of the near end, with teeth into the opening
        s = i / 360
        across, up = arch(s)
        for d in range(2 + NEAR_TEETH[min(17, int(s * 18))] // 2):
            k = 1 - d / 11
            x, y = round(NEAR[0] + across * k), round(NEAR[1] + across * SKEW - (LOW + (up - LOW) * k))
            rim.setdefault((x, y), d)
    for x, y in hole:
        p[x, y] = NONE
    for (x, y), d in rim.items():
        p[x, y] = BROKEN if d else WOOD
    out = im.copy()
    q = out.load()
    for y in range(N):
        for x in range(N):
            if p[x, y][3] and p[x, y] not in FLOWER:
                if any(not (0 <= x + i < N and 0 <= y + j < N) or not p[x + i, y + j][3] for i, j in AROUND):
                    q[x, y] = DARK
    return out, hole


def slant_walk(k, back):
    f, lift = empty(), k % 2
    log, hole = slant_log(back)
    g = grunt_slant(k, back)
    # The one at the far end is all under the log: a strip of its leaves and its feet show below the edge.
    edge = {x: max(y for y in range(N) if log.getpixel((x, y))[3]) for x in range(26, 39)}
    for x in range(27, 38):
        f.putpixel((x, edge[x]), SLANT_KEY["L"])
        f.putpixel((x, edge[x] + 1), SLANT_KEY["v"])
    for n, x in enumerate((28, 34)):
        for y in range(edge[x + 1] + 1, edge[x + 1] + (4 if (n + k) % 2 else 3)):
            for i in range(3):
                f.putpixel((x + i, y), SLANT_KEY["#" if i == 1 else "l"])
    up = empty()
    up.paste(log, (0, -lift))
    inside, shade = empty(), empty()
    inside.alpha_composite(g, (NEAR[0] - 10 + DEEP, NEAR[1] + 1 - 16 - DEEP))
    for x, y in hole:
        if y - lift < NEAR[1] + (x - NEAR[0]) * SKEW - LOW:
            shade.putpixel((x, y - lift), INSIDE)
    # Nothing of the near one shows above or beside the log.
    for y in range(N):
        for x in range(N):
            if inside.getpixel((x, y))[3] and (x, y + lift) not in hole:
                inside.putpixel((x, y), NONE)
    f.alpha_composite(shade)
    f.alpha_composite(inside)
    f.alpha_composite(up)
    return f.transpose(Image.FLIP_LEFT_RIGHT) if back else f


LOGS = (end_log(False), end_log(True), side_log(), slant_log(False)[0], slant_log(True)[0].transpose(Image.FLIP_LEFT_RIGHT))


def walk(view, k):
    """The log rises by a pixel on every other step; both Grunts step together."""
    if view > 2:
        return slant_walk(k, view == 4)
    f, lift = empty(), k % 2
    if view < 2:
        f.alpha_composite(grunt(view * 4 + k), (C - 10, GY))
    else:
        for at in (18, 0):
            g = grunt(8 + k)
            for y in range(GRUNT):
                for x in range(GRUNT):
                    if g.getpixel((x, y))[3] and (y + 21 >= 35 - lift or x + at <= 4):
                        f.putpixel((x + at + OX, y + 21 + OY), g.getpixel((x, y)))
    up = empty()
    up.paste(LOGS[view], (0, -lift))
    f.alpha_composite(up)
    return f


def death(view):
    """Cracks, then pieces that fly aside, fall and thin out."""
    log = LOGS[view]
    p = log.load()
    rnd = random.Random(7)
    solid = [(x, y) for y in range(N) for x in range(N) if p[x, y][3]]
    seeds = []
    while len(seeds) < 22:
        s = rnd.choice(solid)
        if all(abs(s[0] - a) + abs(s[1] - b) > 4 for a, b in seeds):
            seeds.append(s)
    piece = {(x, y): min(range(len(seeds)), key=lambda i: (seeds[i][0] - x) ** 2 + (seeds[i][1] - y) ** 2) for x, y in solid}
    cracked = log.copy()
    for x, y in solid:
        if any(piece.get(n, piece[x, y]) != piece[x, y] for n in ((x + 1, y), (x, y + 1))):
            cracked.putpixel((x, y), DARK)
    mx, my = sum(x for x, _ in solid) / len(solid), sum(y for _, y in solid) / len(solid)
    ways = [(rnd.uniform(.7, 1.3), rnd.uniform(-2, 2), rnd.uniform(2, 5), rnd.random()) for _ in seeds]
    frames = [cracked]
    for step, left in ((1, 1), (2, 1), (3, .85), (4, .6), (5, .4), (6, .2)):
        f = empty()
        for (x, y), i in piece.items():
            speed, aside, jump, life = ways[i]
            if life > left:
                continue
            dx = (seeds[i][0] - mx) * .11 * step * speed + aside * step * .4
            dy = (seeds[i][1] - my) * .05 * step * speed - jump * step * .55 + .32 * step * step
            nx, ny = x + round(dx), y + round(dy)
            if 0 <= nx < N and 0 <= ny < N and (step < 4 or p[x, y] not in FLOWER):
                f.putpixel((nx, ny), cracked.getpixel((x, y)))
        frames.append(f)
    return frames


frames = [walk(v, k) for v in range(3) for k in range(4)] + [f for v in range(3) for f in death(v)]
frames += [walk(v, k) for v in (3, 4) for k in range(4)] + [f for v in (3, 4) for f in death(v)]
sheet = Image.new("RGBA", (N * COLUMNS, N * -(-len(frames) // COLUMNS)))
for i, f in enumerate(frames):
    sheet.paste(f, (i % COLUMNS * N, i // COLUMNS * N))
sheet.save(os.path.join(HERE, "..", "32px", "Enemy_Brute.png"))
