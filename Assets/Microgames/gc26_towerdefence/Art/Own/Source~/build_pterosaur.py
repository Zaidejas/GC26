"""
Builds the pterosaur's sheet (the flying enemy, Data/Enemies/Bat) from the raptor's one (needs Pillow; run it here after
build_raptor.py: python build_pterosaur.py). The raptor's body is darkened, its eyes turn black, the legs are pulled up,
the raised tail makes way for a long thin one, and wings are drawn on.
  ../32px/Enemy_Raptor.png -> ../32px/Enemy_Pterosaur.png: frames of 47x47, 21 columns, in the order EnemyUnit reads:
     flying down, up, side (to the left; 6 each), death down, up, side (8 each).
Death: it withers, the wings fold, it drops, and the bones lie in a heap and are gone.
"""
import os, random
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
SIZE, COLUMNS, RAPTOR = 47, 21, 27
OX, OY = 10, 9  # where the raptor's frame lies in ours
GROUND = 44     # the row the bones fall on
DARK = 0.62
OUTLINE, VEIN, WITHERED = (14, 11, 16, 255), (178, 40, 44, 255), (70, 60, 64, 255)
BONE, SKIN = (158, 151, 162, 255), (74, 14, 24, 255)
FAR_BONE, FAR_SKIN = (102, 98, 105, 255), (48, 10, 20, 255)

# Points of a wing from the shoulder: wrist, three finger tips, root on the body. Wings up, level, down.
FRONT = [[(6, -8), (14, -12), (15, -5), (10, 0), (1, 5)], [(7, -4), (18, -4), (15, 3), (9, 6), (1, 5)],
         [(7, 1), (15, 8), (10, 10), (5, 9), (1, 5)]]
SIDE = [[(2, -8), (9, -15), (13, -9), (13, -3), (9, 1)], [(4, -5), (16, -8), (17, -2), (13, 3), (8, 2)],
        [(3, 5), (10, 14), (13, 10), (13, 5), (8, 1)]]
FLAP = [0, .5, 1.25, 2, 1.4, .6]   # 0 = up, 1 = level, 2 = down
SWAY = [-1, -1, 0, 1, 1, 0]        # of the tail

sheet = Image.open(os.path.join(HERE, "..", "32px", "Enemy_Raptor.png")).convert("RGBA")


def raptor(i):
    x, y = i % 11 * RAPTOR, i // 11 * RAPTOR
    return sheet.crop((x, y, x + RAPTOR, y + RAPTOR))


def is_red(c):
    return c[3] and c[0] > c[1] + 40


def darkened(im):
    p = im.load()
    for y in range(im.height):
        for x in range(im.width):
            c = p[x, y]
            if not c[3] or (c[0] > 200 and c[1] < 60):
                continue
            if is_red(c):
                p[x, y] = (int(c[0] * .72), int(c[1] * .5), int(c[2] * .5), 255)
            elif max(c[:3]) < 60:
                p[x, y] = OUTLINE
            else:
                p[x, y] = (int(c[0] * DARK), int(c[1] * DARK * .96), int(c[2] * DARK * 1.06), 255)
    return im


def tucked(im, rows):
    """The legs pulled up: some rows between the hips and the feet are left out."""
    cut = im.getbbox()[3] - 3 - rows
    out = Image.new("RGBA", im.size)
    out.paste(im.crop((0, 0, RAPTOR, cut)), (0, 0))
    out.paste(im.crop((0, cut + rows, RAPTOR, RAPTOR)), (0, cut))
    return out


def black_eyes(im, right, bottom):
    p = im.load()
    for y in range(bottom):
        for x in range(right):
            if is_red(p[x, y]):
                p[x, y] = OUTLINE
    return im


def wide_head(im):
    """Black eyes run into the outline from the front: one more pixel of bone on each side of them."""
    p = im.load()
    bone = p[13, 6]
    for y in range(4, 9):
        xs = [x for x in range(RAPTOR) if p[x, y][3]]
        if len(xs) >= 5:
            p[xs[0] - 1, y] = p[xs[-1] + 1, y] = OUTLINE
            p[xs[0], y] = p[xs[-1], y] = bone
    return im


def without_tail(im):
    im.paste((0, 0, 0, 0), (18, 0, RAPTOR, 9))
    im.paste((0, 0, 0, 0), (21, 9, RAPTOR, 12))
    return im


def outlined(layer):
    out = Image.new("RGBA", layer.size)
    a, b = layer.load(), out.load()
    for y in range(SIZE):
        for x in range(SIZE):
            if not a[x, y][3] and any(0 <= x + i < SIZE and 0 <= y + j < SIZE and a[x + i, y + j][3]
                                      for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                b[x, y] = OUTLINE
    out.alpha_composite(layer)
    return out


def tail(points, bone):
    layer = Image.new("RGBA", (SIZE, SIZE))
    d = ImageDraw.Draw(layer)
    d.line(points, fill=bone)
    d.point(points[1], fill=VEIN)
    return outlined(layer)


def wing(points, at, mirrored, bone, skin):
    layer = Image.new("RGBA", (SIZE, SIZE))
    d = ImageDraw.Draw(layer)
    w, a, b, c, root = points

    def q(p):
        return round(at[0] + (-p[0] if mirrored else p[0])), round(at[1] + p[1])

    def dip(p, s):  # the skin hangs in between two fingers
        return (p[0] + s[0]) * .4 + w[0] * .2, (p[1] + s[1]) * .4 + w[1] * .2

    d.polygon([q(p) for p in ((0, 0), w, a, dip(a, b), b, dip(b, c), c, dip(c, root), root)], fill=skin)
    for tip in (b, c):
        d.line([q(w), q(tip)], fill=bone)
    d.line([q((0, 0)), q(w), q(a)], fill=bone)
    return outlined(layer)


def between(keys, v):
    i = min(1, int(v))
    return [(p[0] + (q[0] - p[0]) * (v - i), p[1] + (q[1] - p[1]) * (v - i)) for p, q in zip(keys[i], keys[i + 1])]


BODY = {
    "down": wide_head(black_eyes(darkened(tucked(raptor(2), 2)), RAPTOR, 9)),
    "up": darkened(tucked(raptor(8), 2)),
    "side": without_tail(black_eyes(darkened(tucked(raptor(17), 1)), 9, 11)),
}


def pose(view, flap, sway, lower=0, fold=1.0):
    """One frame: `flap` 0..2, `lower` pixels further down, `fold` how wide the wings are open."""
    f = Image.new("RGBA", (SIZE, SIZE))
    y = OY + 1 - round(flap) + lower
    body = BODY[view]
    points = [(p[0] * fold, p[1]) for p in between(SIDE if view == "side" else FRONT, flap)]
    if view == "side":
        f.alpha_composite(wing(points, (OX + 9, y + 7), False, FAR_BONE, FAR_SKIN))
        f.alpha_composite(tail([(OX + 18, y + 10), (OX + 22, y + 11), (OX + 27, y + 11 + (sway > 0)),
                                (OX + 33, y + 11 + sway)], BONE))
        f.alpha_composite(body, (OX, y))
        f.alpha_composite(wing(points, (OX + 12, y + 8), False, BONE, SKIN))
        return f
    end = min(SIZE - 2, y + 26)
    hanging = tail([(OX + 13, y + 17), (OX + 13, y + 19), (OX + 13 + sway, y + 22), (OX + 13 + 2 * sway, end)],
                   FAR_BONE if view == "down" else BONE)
    wings = [wing(points, (OX + 13 + s * 3, y + 9), s < 0, BONE, SKIN) for s in (-1, 1)]
    for layer in [hanging] + wings if view == "down" else []:
        f.alpha_composite(layer)
    f.alpha_composite(body, (OX, y))
    for layer in wings + [hanging] if view == "up" else []:
        f.alpha_composite(layer)
    return f


def withered(im):
    p = im.load()
    for y in range(SIZE):
        for x in range(SIZE):
            if is_red(p[x, y]) or p[x, y] in (SKIN, FAR_SKIN):
                p[x, y] = WITHERED
    return im


def death(view):
    frames = [withered(pose(view, 0, 0)), withered(pose(view, 0, 0, 4, .75)), withered(pose(view, .1, 0, 11, .5))]
    p = frames[-1].load()
    loose = [(x, y, p[x, y]) for y in range(SIZE) for x in range(SIZE) if p[x, y][3] and max(p[x, y][:3]) > 60]
    for height, left in ((.35, .8), (.16, .7), (.16, .7), (.08, .4), (.04, .15)):
        rnd = random.Random(5)  # the same bones in every step
        layer = Image.new("RGBA", (SIZE, SIZE))
        for x, y, c in loose:
            jump, side, life = rnd.uniform(.7, 1.3), rnd.uniform(-3, 3), rnd.random()
            nx = round(x + side * (1 - height))
            if life <= left and 1 <= nx < SIZE - 1:
                layer.putpixel((nx, GROUND - round(max(0, GROUND - y) * height * jump)), c)
        frames.append(outlined(layer))
    return frames


VIEWS = ("down", "up", "side")
frames = [pose(v, FLAP[i], SWAY[i]) for v in VIEWS for i in range(6)] + [f for v in VIEWS for f in death(v)]
out = Image.new("RGBA", (SIZE * COLUMNS, SIZE * -(-len(frames) // COLUMNS)))
for i, f in enumerate(frames):
    out.paste(f, (i % COLUMNS * SIZE, i // COLUMNS * SIZE))
out.save(os.path.join(HERE, "..", "32px", "Enemy_Pterosaur.png"))
