"""
Builds the Beetle's sheet, the boss of Level 1 (needs Pillow; run it here: python build_beetle.py).

Enemy_Beetle.piskel (64x64, 4 frames): the beetle seen from above, going down; its abdomen sways. Drawn over the
Clampbeetle by Baldur (CC0); the four positions of the wings (spread, almost folded, folded, raised) come from there, in
the drawing's colours. The colours are made calmer here, and it is made smaller by taking out single lines of pixels
where they are missed least (the same ones in every frame).
  -> ../32px/Enemy_Beetle.png: 72x72 frames, 14 columns, in the order EnemyUnit reads: walking down, up, side (8 each),
     death down, up, side (8 each). Seen from above, the other sides are the same picture turned.
Rage_Marks.piskel (32x32, 2 frames) -> ../32px/Rage_Marks.png: over an enemy that runs faster than usual.
"""
import json, math, os, random, sys
from PIL import Image
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from piskel2png import layer_frames

W, N, COLUMNS, O = 64, 72, 14, 4
NARROWER, SHORTER = 8, 13       # lines taken out: columns of each half, rows
COLOURS = {(255, 14, 14): (172, 34, 34), (194, 0, 0): (124, 22, 24), (149, 0, 0): (104, 18, 20), (131, 17, 17): (92, 18, 20),
           (239, 129, 129): (212, 78, 78), (249, 199, 199): (241, 145, 145), (47, 5, 5): (34, 12, 14)}
EDGE = (34, 12, 14, 255)
SICKLES_IN = 1
CLAMP = os.path.join(HERE, "..", "..", "ThirdParty", "FoozleSpire", "Enemies", "Clampbeetle.png")
EYES = ((227, 48, 48), (241, 145, 145))


def read(name, size):
    piskel = json.load(open(os.path.join(HERE, name), encoding="utf-8"))["piskel"]
    frames = layer_frames(json.loads(piskel["layers"][0]), size, size)
    return [{(x, y): tuple(c) for y, row in enumerate(frames[i]) for x, c in enumerate(row) if c[3]} for i in sorted(frames)]


AROUND = ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1))
RED = ((255, 14, 14), (194, 0, 0), (239, 129, 129), (249, 199, 199))


def is_tail(x, y, c):
    return 27 < x < 36 and y < 30 and c[:3] in ((149, 0, 0), (194, 0, 0), (47, 5, 5))


def is_sickle(x, y):
    """In the left half."""
    return y > 33 and x < (22 if y < 40 else 24)


def old_wings():
    """The Clampbeetle's wings and back in their four positions, over the same place as the drawing."""
    sheet, wings = Image.open(CLAMP).convert("RGBA"), []
    for f, down in enumerate((0, 1, 0, -1)):   # it bobs a little there
        im = {}
        for y in range(W):
            for x in range(W):
                c = sheet.getpixel((f * W + x, y))
                blue = c[2] > c[0] and c[:3] != (31, 24, 51)
                if c[3] and min(c[:3]) < 240 and not blue and y - down < 31:
                    im[x, y - down] = c
        soft = {p for p, c in im.items() if c[:3] != (31, 24, 51)}   # not the outline of its blue shell
        wings.append({(x, y): c for (x, y), c in im.items() if (x, y) in soft or any((x + i, y + j) in soft for i, j in AROUND[:4])})
    return wings


WARM = ((62, 34, 34), (104, 70, 62), (124, 87, 75), (168, 125, 111), (204, 179, 171))   # the drawing's colours of the back


def warm(c):
    """The orange back and the olive wings in the drawing's colours."""
    if c[:3] == (31, 24, 51):
        return EDGE
    if c[3] < 255:
        return (222, 200, 194, 165) if c[3] < 130 else (190, 150, 138, 190) if c[3] < 160 else (204, 179, 171, 215)
    light = sum(c[:3])
    return WARM[0 if light < 180 else 1 if light < 240 else 2 if light < 300 else 3 if light < 380 else 4] + (255,)


def beetle(drawn, wings):
    """One frame: the wings of that position, the drawing's body over them, then its abdomen."""
    drawn = {p: c for p, c in drawn.items() if p[1] < 59}
    body = {p for p, c in drawn.items() if p[1] > 30 or (c[:3] in RED and not is_tail(*p, c))}
    body |= {(x, y) for (x, y), c in drawn.items() if c[:3] == (47, 5, 5) and not is_tail(x, y, c)
             and any(drawn.get((x + i, y + j), (0,))[:3] in RED for i, j in AROUND)}
    im = {p: warm(c) for p, c in wings.items()}
    for p, c in drawn.items():
        if p in body or is_tail(*p, c):
            im[p] = COLOURS.get(c[:3], c[:3]) + (255,)
    return im


def lines_to_keep(frames):
    """For the left half: which pixel of the drawing stands where after the lines are taken out."""
    none = (0, 0, 0, 0)
    grid = [[(x, y) for x in range(6, 32)] for y in range(1, 58)]
    looks = lambda p: [f.get(p, none) for f in frames] if p else [none] * len(frames)

    def differ(a, b):
        return len(frames) * max(260 if (p[3] == 0) != (q[3] == 0) else sum(abs(m - n) for m, n in zip(p, q)) for p, q in zip(looks(a), looks(b)))

    def seam(g, ends):
        high, wide = len(g), len(g[0])
        cost, back = [[0] * wide for _ in g], [[0] * wide for _ in g]
        for y in range(high):
            for x in range(wide):
                left, right = g[y][x - 1] if x else None, g[y][x + 1] if x < wide - 1 else g[y][x - 1]
                here = looks(g[y][x])
                c = len(frames) * max(0 if not p[3] else 160 if p == EDGE else 25 for p in here)
                if differ(g[y][x], left) and differ(g[y][x], right):
                    c += differ(left, right)
                if not any(p[3] for p in here) and (x == 0 or not any(p[3] for p in looks(left))):
                    c = 30 * len(frames)
                a, b = g[y][x]
                if (a > 18 and 32 < b < 53) or (a < 15 and 17 < b < 32):   # the head and the round ends of the shell stay
                    c += 500 * len(frames)
                if (not ends and x >= wide - 3) or (ends and (x < ends or x >= wide - ends)):
                    c += 90000
                if y:
                    best = min((cost[y - 1][k] + 60 * len(frames) * (k != x), k) for k in (x - 1, x, x + 1) if 0 <= k < wide)
                    c, back[y][x] = c + best[0], best[1]
                cost[y][x] = c
        x, rows = min(range(wide), key=lambda k: cost[-1][k]), [None] * high
        for y in range(high - 1, -1, -1):
            rows[y], x = g[y][:x] + g[y][x + 1:], back[y][x]
        return rows

    turned = lambda g: [list(row) for row in zip(*g)]
    for i in range(max(NARROWER, SHORTER)):
        if i < NARROWER:
            grid = seam(grid, 0)
        if i < SHORTER:
            grid = turned(seam(turned(grid), 6))
    return grid


def smaller(im, grid, wings, drawn):
    out, wide, top = {}, len(grid[0]), 32 - len(grid) // 2
    # The wings go first and whole: scaled, with a new outline; the lines would be taken out of them only.
    size = wide / 25
    glass = {(x, y) for x in range(W) for y in range(W) if wings.get(
        (round(31.5 + (x - 31.5) / size), round(21 + (y - 21) / size)), (0,) * 4)[3] and y < 24}
    glass -= {(x, y) for x, y in glass if y < 14 and (x, y - 1) not in glass and ((x - 1, y) not in glass or (x + 1, y) not in glass)}
    for x, y in sorted(glass):
        c = warm(wings[round(31.5 + (x - 31.5) / size), round(21 + (y - 21) / size)])
        bare = any((x + i, y + j) not in glass for i, j in AROUND[:4]) and y < 23
        near = [out[n] for n in ((x - 1, y), (x, y - 1)) if n in out and out[n] != EDGE]
        out[x, y] = EDGE if bare else (near[0] if near else (204, 179, 171, 215)) if c == EDGE else c
    im = {p: c for p, c in im.items() if p[1] > 20 or p not in wings or c != warm(wings[p])}
    for y, row in enumerate(grid):
        for x, (a, b) in enumerate(row):
            if (b < 22 and a > 27) or is_sickle(a, b):
                continue
            if (a, b) in im:
                out[32 - wide + x, top + y] = im[a, b]
            if (63 - a, b) in im:
                out[31 + wide - x, top + y] = im[63 - a, b]
    # The sickles are the drawing's own, as thick as there; only moved to the smaller body.
    lower = top + next(y for y, row in enumerate(grid) if row[-1][1] >= 45) - 45
    for (x, y), c in drawn.items():
        if y < 59 and is_sickle(min(x, 63 - x), y):
            out[x + (SICKLES_IN if x < 32 else -SICKLES_IN), y + lower] = COLOURS.get(c[:3], c[:3]) + (255,)
    # The abdomen loses whole segments (rows 12-21), not single lines: its stripes stay.
    root = top + next(y for y, row in enumerate(grid) if row[-1][1] >= 22)
    for (x, y), c in drawn.items():
        if y < 12 and is_tail(x, y, c):
            out[x, root - 12 + y] = COLOURS.get(c[:3], c[:3]) + (255,)
    return out


def walk(im, k):
    """The sickles reach forward in turn; it sways from side to side."""
    aside = (0, 1, 2, 1, 0, -1, -2, -1)[k]
    left, right = (0, 1, 2, 1, 0, 0, 0, 0)[k], (0, 0, 0, 0, 0, 1, 2, 1)[k]
    out = {}
    for (x, y), c in sorted(im.items()):
        reach = (left if x < 26 else right if x > 37 else 0) if y >= 42 else 0
        out[x + aside, y + reach] = c
        if y == 42:   # no tooth in this row
            for i in range(reach):
                out[x + aside, y + i] = c
    return out


def death(im):
    """The eyes go out, it cracks and bursts apart to all sides."""
    dark = {p: (EDGE if c[:3] in EYES and p[1] > 38 else c) for p, c in im.items()}
    rnd, solid = random.Random(8), sorted(dark)
    seeds = []
    while len(seeds) < 26:
        s = rnd.choice(solid)
        if all(abs(s[0] - a) + abs(s[1] - b) > 6 for a, b in seeds):
            seeds.append(s)
    piece = {p: min(range(len(seeds)), key=lambda i: (seeds[i][0] - p[0]) ** 2 + (seeds[i][1] - p[1]) ** 2) for p in solid}
    cracked = dict(dark)
    for x, y in solid:
        if any(piece.get(n, piece[x, y]) != piece[x, y] for n in ((x + 1, y), (x, y + 1))):
            cracked[x, y] = EDGE
    ways = [(rnd.uniform(.7, 1.3), rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.random()) for _ in seeds]
    frames = [dark, cracked]
    for step, left in ((1, 1), (2, 1), (3, .85), (4, .6), (5, .35), (6, .15)):
        out = {}
        for (x, y), i in piece.items():
            speed, dx, dy, life = ways[i]
            if life > left:
                continue
            far = 1.6 * math.sqrt(step) - 1.2
            out[x + round((seeds[i][0] - 31.5) * .16 * far * speed + dx * step * .5),
                y + round((seeds[i][1] - 31.5) * .16 * far * speed + dy * step * .5)] = cracked[x, y]
        frames.append(out)
    return frames


def picture(im):
    f = Image.new("RGBA", (N, N))
    for (x, y), c in im.items():
        if 0 <= x + O < N and 0 <= y + O < N:
            f.putpixel((x + O, y + O), c)
    return f


if __name__ == "__main__":
    drawn, wings = read("Enemy_Beetle.piskel", W), old_wings()
    grid = lines_to_keep([beetle(drawn[0], w) for w in wings])
    steps = [picture(walk(smaller(beetle(drawn[k // 2], wings[k % 4]), grid, wings[k % 4], drawn[k // 2]), k)) for k in range(8)]
    end = [picture(f) for f in death(smaller(beetle(drawn[0], wings[0]), grid, wings[0], drawn[0]))]
    turns = (None, Image.Transpose.ROTATE_180, Image.Transpose.ROTATE_270)   # down, up, to the left
    frames = [f if t is None else f.transpose(t) for part in (steps, end) for t in turns for f in part]
    sheet = Image.new("RGBA", (N * COLUMNS, N * -(-len(frames) // COLUMNS)))
    for i, f in enumerate(frames):
        sheet.paste(f, (i % COLUMNS * N, i // COLUMNS * N))
    sheet.save(os.path.join(HERE, "..", "32px", "Enemy_Beetle.png"))
    print(steps[0].getbbox())
    marks = Image.new("RGBA", (64, 32))
    for i, f in enumerate(read("Rage_Marks.piskel", 32)):
        for (x, y), c in f.items():
            marks.putpixel((i * 32 + x, y), c)
    marks.save(os.path.join(HERE, "..", "32px", "Rage_Marks.png"))
    print(sheet.size, len(frames))
