"""
Builds the Stump's sheet, the boss of Level 2 (needs Pillow; run it here: python build_stump.py).

Enemy_Stump.piskel (48x48, 5 frames): a dead stump from the front, whole and after 20, 40, 60 and 80% of damage. Something
in it breaks its "mouth" open; the eyes in the dark belong to the Grunts inside, five pairs at the end.
  -> ../32px/Enemy_Stump.png: frames of 64x64, 16 columns, in the order EnemyUnit reads: walking down, up, side (4 each),
     death down, up, side (8 each), then walking down, up, side again for each of the four damaged looks
     (EnemyData.stageFrames).
The colours are changed here, to go with the Brute's log. The cut is flat in the drawing; here the stump is tilted: its
top is nearly round, as the Archer tower's, because the towers are seen from above. The side is the front turned around, the back has no face.
"""
import json, math, os, random, sys
from PIL import Image
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from piskel2png import layer_frames

W, N, COLUMNS, OX, OY = 48, 64, 16, 8, 4
BARK, EDGE, SIDE, CUT, RING, VINE = (92, 68, 46), (34, 22, 14), (74, 54, 36), (178, 134, 78), (150, 108, 60), (12, 62, 8)
RED, PINK, TORN, DIM, DARK = (227, 48, 48), (241, 145, 145), (52, 36, 24), (190, 80, 80), (0, 0, 0)
SHADE_RED, SHADE_PINK = (160, 36, 36), (241, 120, 120)   # the flower in the middle crack
COLOURS = {(113, 48, 0): BARK, (83, 35, 0): EDGE, (98, 41, 0): SIDE, (255, 174, 0): CUT, (255, 184, 30): RING,
           (25, 106, 4): VINE, (22, 91, 3): VINE, (202, 56, 56): RED, (220, 128, 128): PINK, (38, 16, 0): TORN,
           (132, 36, 36): DIM, (211, 92, 92): PINK, (108, 30, 30): SHADE_RED, (156, 42, 42): SHADE_PINK, (0, 0, 0): DARK}
RINGS = ((.24, ((200, 290),)), (.5, ((20, 60), (160, 185), (300, 325))), (.76, ((95, 130), (215, 250), (340, 355))))   # how far, gaps
DIM_EYES, BRIGHT_EYES = (132, 36, 36), (211, 92, 92)
CX, R = 23.5, 14.6          # the trunk: its middle and half its width
CUT_Y, CUT_W, CUT_H = 18, 14.1, 13.5   # the cut with its outline: as wide as the trunk
DRAWN_H, ROOTS = 7.6, 2     # half the height of the cut in the drawing; how far the roots go down when it is tilted

piskel = json.load(open(os.path.join(HERE, "Enemy_Stump.piskel"), encoding="utf-8"))["piskel"]
drawn = []
for _, rows in sorted(layer_frames(json.loads(piskel["layers"][0]), W, W).items()):
    drawn.append({(x, y): tuple(px[:3]) for y, row in enumerate(rows) for x, px in enumerate(row) if px[3]})


def rim(x):
    """The lower edge of the cut above this column."""
    return CUT_Y + CUT_H * math.sqrt(max(0, 1 - ((x - CX) / CUT_W) ** 2))


def on_cut(x, y):
    return ((x - CX) / CUT_W) ** 2 + ((y - CUT_Y) / CUT_H) ** 2 < 1


def slide(x):
    """How far this column of the wall goes down when the stump is tilted: with the edge of the cut."""
    return max(ROOTS, round((CUT_H - DRAWN_H) * math.sqrt(max(0, 1 - ((x - CX) / CUT_W) ** 2))))


def drawn_cut(x, y):
    return ((x - CX) / CUT_W) ** 2 + ((y - CUT_Y - .5) / (DRAWN_H + .5)) ** 2 < 1


def tilted(x, y):
    return (x, round(CUT_Y + (y - CUT_Y) * CUT_H / DRAWN_H)) if drawn_cut(x, y) else (x, y + slide(x))


def eyes_of(stage):
    """Pairs of eyes in the drawing: ((x, y), ...), bright."""
    pairs = []
    for colour in (BRIGHT_EYES, DIM_EYES):
        points = sorted((y, x) for (x, y), c in drawn[stage].items() if c == colour)
        while points:
            y, x = points.pop(0)
            pair = [(x, y)]
            if (y, x + 2) in points:
                points.remove((y, x + 2))
                pair.append((x + 2, y))
            pairs.append((pair, colour == BRIGHT_EYES))
    if stage == 2:
        pairs.append(([(25, 36), (27, 36)], False))   # one more than drawn: the look differs from the one before
    return pairs


def front(stage):
    flat = {p: COLOURS[c] for p, c in drawn[stage].items()}
    eyes = eyes_of(stage)
    for pair, _ in eyes:
        for p in pair:
            flat[p] = DARK
    around = ((1, 0), (-1, 0), (0, 1), (0, -1))
    flowers = [p for p, c in flat.items() if c == PINK and all(flat.get((p[0] + i, p[1] + j)) == RED for i, j in around)]
    for x, y in flowers:
        for i, j in around + ((0, 0),):
            flat[x + i, y + j] = CUT if drawn_cut(x, y) else BARK
    # The wall and the roots.
    im, first = {}, {}
    for (x, y), c in sorted(flat.items()):
        if not drawn_cut(x, y):
            im[x, y + slide(x)] = c
            first.setdefault(x, y)
    for x in range(10, 38):
        top = first[x]
        torn = flat.get((x, top)) == DARK and flat.get((x, top - 1)) == DARK
        for y in range(CUT_Y, top + slide(x)):
            im[x, y] = EDGE if x in (10, 37) else DARK if torn else BARK
        y = top + slide(x)
        while x not in (10, 37) and im.get((x, y)) == EDGE and y < 34:   # the rim of the drawing
            im[x, y] = BARK
            y += 1
    # The cut: a round one, its rings are drawn anew.
    for y in range(CUT_Y - 15, CUT_Y + 16):
        for x in range(9, 39):
            if not on_cut(x, y):
                continue
            was = flat.get((x, round(CUT_Y + (y - CUT_Y) * DRAWN_H / CUT_H)))
            far = math.hypot((x - CX) / CUT_W, (y - CUT_Y) / CUT_H)
            turn = math.degrees(math.atan2(y - CUT_Y, x - CX)) % 360
            if was == DARK and y > CUT_Y:
                im[x, y] = DARK
            elif not all(on_cut(x + i, y + j) for i, j in around):
                im[x, y] = EDGE
            else:
                ring = any(abs(far - f) < .037 and not any(a <= turn < b for a, b in gaps) for f, gaps in RINGS)
                im[x, y] = RING if ring else CUT
    for x, y in flowers:
        x, y = tilted(x, y)
        for i, j in around:
            im[x + i, y + j] = RED
        im[x, y] = PINK
    # The outline has no gaps where the columns went down differently.
    for x, y in [p for p, c in im.items() if c not in (EDGE, VINE, RED, PINK) and p[1] > CUT_Y]:
        if any((x + i, y + j) not in im for i, j in around):
            im[x, y] = EDGE
    # Every pair of eyes stays together and in the dark.
    moved, taken = [], set()
    for pair, bright in eyes:
        x0, y0 = tilted(*pair[0])
        spots = [(x, y) for (x, y), c in im.items() if all(
            im.get((x + p[0] - pair[0][0], y)) == DARK and not any(abs(x + p[0] - pair[0][0] - a) < 2 and abs(y - b) < 3 for a, b in taken)
            for p in pair)]
        x, y = min(spots, key=lambda p: ((p[0] - x0) ** 2 + (p[1] - y0) ** 2, p))
        two = [(x + p[0] - pair[0][0], y) for p in pair]
        taken.update(two)
        moved.append((two, bright))
    return im, moved


def bare():
    """The whole stump without its cracks."""
    im, _ = front(0)
    for p, c in im.items():
        if c in (DARK, SHADE_RED, SHADE_PINK):
            im[p] = BARK
    return im


def turned(stage, angle, mirrored):
    """The front turned around the trunk: angle 52 = it looks to the left, 180 = away from us."""
    face, eyes = front(stage)
    im = bare()
    if mirrored:
        im = {(W - 1 - x, y): c for (x, y), c in im.items()}
    a = math.radians(angle)
    hole = lambda p: face.get(p) in (DARK, TORN, SHADE_RED, SHADE_PINK)
    for x, y in list(im):
        if on_cut(x, y):
            dx, dy = (x - CX) / CUT_W, (y - CUT_Y) / CUT_H
            sx, sy = dx * math.cos(a) + dy * math.sin(a), -dx * math.sin(a) + dy * math.cos(a)
            p = round(CX + sx * CUT_W), round(CUT_Y + sy * CUT_H)
            if hole(p) and (on_cut(*p) or sy > .9):
                im[x, y] = DARK
        elif abs(x - CX) < R and angle < 90:
            t = math.asin((x - CX) / R) + a
            if abs(t) > 1.35:
                continue
            fx = CX + R * math.sin(t)
            p = round(fx), round(y - rim(x) + rim(fx))
            if hole(p) and not on_cut(*p) and im[x, y] != VINE:
                im[x, y] = TORN if face[p] == TORN else DARK
    seen = []
    if angle < 90:
        for pair, bright in eyes:
            fx = sum(x for x, _ in pair) / len(pair)
            t = math.asin(max(-1, min(1, (fx - CX) / R))) - a
            if t < -1.3:
                continue
            x = CX + R * math.sin(t)
            y = round(pair[0][1] - rim(fx) + rim(x))
            # One eye of each is seen in the narrow gap, like a swarm of insects.
            near = [p for p, c in im.items() if c == DARK and not on_cut(*p) and all(
                abs(p[0] - q[0]) + abs(p[1] - q[1]) > 2 for one, _ in seen for q in one)
                and sum(im.get((p[0] + i, p[1] + j)) == DARK for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1))) > 2]
            if near:
                seen.append(([min(near, key=lambda p: (p[0] - x) ** 2 + (p[1] - y) ** 2)], bright))
    # Old lines in the bark where there is no face.
    for x, y0, y1 in ((29, 34, 39), (30, 40, 43), (20, 36, 40)) if angle < 90 else ((19, 34, 40), (20, 41, 44), (28, 35, 38), (27, 39, 43)):
        for y in range(y0, y1):
            if im.get((x, y)) == BARK:
                im[x, y] = SIDE
    return im, seen


def view(v, stage):
    return front(stage) if v == 0 else turned(stage, 180, True) if v == 1 else turned(stage, 52, False)


def picture(im):
    f = Image.new("RGBA", (N, N))
    for (x, y), c in im.items():
        if 0 <= x + OX < N and 0 <= y + OY < N:
            f.putpixel((x + OX, y + OY), c + (255,))
    return f


def walk(v, stage, k):
    """It drags itself along: the left roots, a heave of the trunk, the right roots. The eyes inside blink in turn."""
    im, eyes = view(v, stage)
    im = dict(im)
    for i, (pair, bright) in enumerate(eyes):
        if len(eyes) > 1 and (i + 1) % 4 == k and k:
            continue
        for p in pair:
            im[p] = PINK if bright else DIM
    out = {}
    for (x, y), c in im.items():
        up = (k == 1 and x <= 11 and y > 32) or (k == 3 and x >= 36 and y > 32) or (k == 3 and x <= 20 and y >= 46)
        if k == 2 and y <= 37:
            out[x, y - 1] = c
            if y == 37:
                out.setdefault((x, y), c)
        elif up:
            out[x, y - 1] = c
        else:
            out[x, y] = c
    return picture(out)


def death(v):
    """The eyes open wide, then they are gone: the shell was dead all the time. It cracks and falls apart."""
    im, eyes = view(v, 4)
    wide = dict(im)
    for pair, _ in eyes:
        for x, y in pair:
            wide[x, y] = PINK
            if im.get((x, y - 1)) == DARK:
                wide[x, y - 1] = PINK
    rnd = random.Random(5)
    solid = sorted(im)
    seeds = []
    while len(seeds) < 26:
        s = rnd.choice(solid)
        if all(abs(s[0] - a) + abs(s[1] - b) > 5 for a, b in seeds):
            seeds.append(s)
    piece = {(x, y): min(range(len(seeds)), key=lambda i: (seeds[i][0] - x) ** 2 + (seeds[i][1] - y) ** 2) for x, y in solid}
    cracked = dict(im)
    for x, y in solid:
        if any(piece.get(n, piece[x, y]) != piece[x, y] for n in ((x + 1, y), (x, y + 1))):
            cracked[x, y] = EDGE
    mx, my = sum(x for x, _ in solid) / len(solid), sum(y for _, y in solid) / len(solid)
    ways = [(rnd.uniform(.7, 1.3), rnd.uniform(-1.5, 1.5), rnd.uniform(1, 3.5), rnd.random()) for _ in seeds]
    frames = [picture(wide), picture(cracked)]
    for step, left in ((1, 1), (2, 1), (3, .9), (4, .65), (5, .4), (6, .2)):
        out = {}
        for (x, y), i in piece.items():
            speed, aside, jump, life = ways[i]
            if life > left or im[x, y] == DARK:   # the dark inside is only a hole
                continue
            dx = (seeds[i][0] - mx) * .09 * step * speed + aside * step * .4
            dy = (seeds[i][1] - my) * .05 * step * speed - jump * step * .35 + .6 * step * step
            out[x + round(dx), y + round(dy)] = cracked[x, y]
        frames.append(picture(out))
    return frames


if __name__ == "__main__":
    frames = [walk(v, 0, k) for v in range(3) for k in range(4)] + [f for v in range(3) for f in death(v)]
    frames += [walk(v, s, k) for s in range(1, 5) for v in range(3) for k in range(4)]
    sheet = Image.new("RGBA", (N * COLUMNS, N * -(-len(frames) // COLUMNS)))
    for i, f in enumerate(frames):
        sheet.paste(f, (i % COLUMNS * N, i // COLUMNS * N))
    sheet.save(os.path.join(HERE, "..", "32px", "Enemy_Stump.png"))
    print(sheet.size, len(frames))
