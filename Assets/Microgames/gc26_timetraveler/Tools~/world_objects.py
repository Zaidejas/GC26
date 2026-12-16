"""Everything solid in the pixel world: ground, obstacles, pickups, map, interface pictures and the T-Rex.
Timeline 1 (dinosaurs) uses the plain slot names; _era2 / _era3 replace what would be out of place later.
A picture with a "_b" twin is animated (the two take turns).
Writes Resources/gc26_timetraveler/Slots/*.png.
Run:  python Tools~/world_objects.py      (needs Pillow, numpy). Same run -> same bytes.
"""
import math, random
import numpy as np
from PIL import Image, ImageDraw
from shade import Sculpt
from world_backdrops import ROOT, SLOTS, crown, hexc, ramp, save

INK = hexc("#1a1220")
STONE = ramp("#3d3a4a", "#5d5a68", "#86828a", "#b7b1ac")
BONE = ramp("#7d6a5e", "#b39c82", "#dccaa6", "#f7ecd0")
BARK = ramp("#34232a", "#543a34", "#7a5640", "#a37a52")
MOSS = ramp("#234a38", "#33663f", "#4f8a45", "#86b858")
WOOD = ramp("#4a2c28", "#75462f", "#a0683c", "#cf9656")
IRON = ramp("#2c2f40", "#4a5064", "#747c8e", "#b4bcc4")
AMBER = ramp("#a8501e", "#e08a28", "#ffc04a", "#fff0a8")
REX = ramp("#3b1d26", "#6a2f30", "#9a4b38", "#c8764a")
BELLY = ramp("#7d4f42", "#b3805a", "#dbb17c", "#f2d7a2")
LEAF = ramp("#1d4a3c", "#2a6646", "#458a4c", "#84b858")


def blank(w, h):
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def outline(im, col=INK):
    """1 px outline inside the canvas, around everything opaque."""
    a = np.array(im)
    m = a[..., 3] > 0
    n = np.zeros_like(m)
    n[1:] |= m[:-1]; n[:-1] |= m[1:]; n[:, 1:] |= m[:, :-1]; n[:, :-1] |= m[:, 1:]
    a[n & ~m] = col
    return Image.fromarray(a)


def speckle(im, r, n, frm, to, size=1):
    """Turns some pixels of one tone into another, so flat fills get texture."""
    px = im.load()
    for _ in range(n):
        x, y = r.randrange(im.width), r.randrange(im.height)
        for k in range(size):
            if x + k < im.width and px[x + k, y] == frm:
                px[x + k, y] = to


# ---------- ground ----------

def spiral(d, x, y, rad, c):
    d.ellipse([x - rad, y - rad, x + rad, y + rad], fill=c[1])
    for i in range(int(rad * 14)):
        t = i / (rad * 14)
        a = t * 13
        q = rad * (1 - t)
        d.point((x + math.cos(a) * q, y + math.sin(a) * q), fill=c[3] if i % 5 else c[2])


def bone(d, x, y, l, c):
    d.rectangle([x, y, x + l, y + 1], fill=c[2])
    for e in (x - 1, x + l):
        d.rectangle([e, y - 1, e + 1, y], fill=c[3])
        d.rectangle([e, y + 1, e + 1, y + 2], fill=c[2])


def ground(name, grass, soil, seed, fossils):
    """256 x 480, drawn from the surface down; tiles sideways."""
    W, H = 256, 480
    r = random.Random(seed)
    im = Image.new("RGBA", (W, H), soil[1])
    px = im.load()
    d = ImageDraw.Draw(im)
    w = lambda x, k, p=0: math.sin(x * 2 * math.pi * k / W + p)
    edges = [34, 74, 128, 190]
    for x in range(W):
        for y in range(H):
            band = sum(y > e + 4 * w(x // 2 * 2, 2 + i, i) + 2 * w(x // 2 * 2, 7, i * 2) for i, e in enumerate(edges))
            c = [soil[2], soil[1], soil[1], soil[0], soil[0]][band]
            if band in (1, 3) and (x + y) % 2 == 0 and y < edges[band - 1 if band else 0] + 12:
                c = soil[2 if band == 1 else 1]
            px[x, y] = c
    for i in range(260):                             # pebbles and cracks
        x, y = r.randrange(W), r.randrange(16, 260)
        l = r.choice((2, 3, 5))
        d.rectangle([x, y, x + l, y + r.randint(0, 2)], fill=soil[r.choice((0, 0, 1, 3))] if y < 120 else soil[0])
    if fossils:
        for x, y, k in ((40, 60, 7), (176, 44, 5), (118, 100, 9)):
            spiral(d, x, y, k, ramp("#6b5145", "#8a6a52", "#a98863", "#c9aa7c"))
        for x, y, l in ((84, 40, 12), (214, 78, 16), (12, 104, 14)):
            bone(d, x, y, l, ramp("#6b5145", "#8a6a52", "#b79b76", "#d8c39a"))
        for i in range(6):                           # ribs
            d.arc([146 + i * 5, 76, 156 + i * 5, 92], 180, 320, fill=hexc("#b79b76"))
    # turf: bright lip, hanging blades, a dark seam under it
    for x in range(W):
        h = 6 + int(2 * w(x, 5) + 1.5 * w(x, 13, 1)) + (x * 7 % 5 == 0) * 3
        for y in range(h):
            px[x, y] = grass[3] if y < 2 else grass[2] if y < h - 3 else grass[1]
        px[x, h] = grass[0]
        px[x, h + 1] = soil[0]
    for i in range(50):
        x, y = r.randrange(W), r.randrange(2, 5)
        px[x, y] = grass[r.choice((1, 3))]
    save(im, name)


def ledge():
    """A fallen trunk overgrown with moss: the decks. 64 x 16, tiles sideways."""
    im = Image.new("RGBA", (64, 16), BARK[1])
    px = im.load()
    r = random.Random(3)
    for x in range(64):
        for y in range(16):
            px[x, y] = BARK[3] if y == 5 else BARK[2] if y < 9 else BARK[1] if y < 13 else BARK[0]
        h = 4 + int(1.6 * math.sin(x * 2 * math.pi * 3 / 64)) + (x % 7 == 0) * 2
        for y in range(h):
            px[x, y] = MOSS[3] if y < 2 else MOSS[2] if y < h - 1 else MOSS[0]
        px[x, 15] = INK
    d = ImageDraw.Draw(im)
    for _ in range(12):
        x, y = r.randrange(58), r.randrange(8, 14)
        d.line([(x, y), (x + r.randint(3, 6), y)], fill=BARK[0])
    d.ellipse([28, 7, 35, 13], fill=BARK[0]); d.ellipse([30, 8, 33, 11], fill=BARK[2])
    save(im, "ledge")


# ---------- obstacles ----------

def taller(im, h, period):
    """Repeats the first rows upwards, so the thing hangs down from beyond the top of the screen."""
    out = Image.new("RGBA", (im.width, h), (0, 0, 0, 0))
    top = h - im.height
    for y in range(top):
        row = (y - top) % period
        out.paste(im.crop((0, row, im.width, row + 1)), (0, y))
    out.paste(im, (0, top))
    return out


def boulder_shape(s, cx, cy, r, cols, seed):
    rr = random.Random(seed)
    s.ellipse(cx, cy, r, r * .92, cols)
    for _ in range(3):
        a = rr.random() * 6.28
        s.ellipse(cx + math.cos(a) * r * .45, cy + math.sin(a) * r * .4, r * .5, r * .45, cols)


def rocks():
    s = Sculpt(24, 24)
    boulder_shape(s, 12, 13.5, 10, STONE, 2)
    for x, y in ((6, 8), (7, 9), (8, 9), (9, 11), (15, 15), (16, 16), (16, 17), (18, 18)):
        s.dot(x, y, STONE[0])
    for x in range(5, 17):
        s.dot(x, 3 + abs(x - 11) // 3, MOSS[3]); s.dot(x, 4 + abs(x - 11) // 3, MOSS[2])
    save(s.selout(black=True).image(), "rock")

    s = Sculpt(24, 24)                                  # horned skull, facing her
    s.ellipse(15, 9, 8, 7.5, BONE)                      # frill
    s.ellipse(11, 14, 7, 6.5, BONE)
    s.capsule(8, 18, 4, 20, 3.4, 2, BONE)               # beak
    s.capsule(9, 9, 2, 2, 2, .8, BONE, 1)               # horns
    s.capsule(14, 7, 10, 1, 1.8, .7, BONE, 1)
    s.capsule(5, 15, 2, 11, 1.4, .6, BONE, 1)
    s.ellipse(11, 13, 2.2, 2.2, [INK] * 4)
    for x, y in ((19, 4), (21, 7), (22, 11), (20, 15)):
        s.dot(x, y, BONE[0])
    s.capsule(8, 22, 18, 22, 1, 1, BONE, -1)
    save(s.selout(black=True).image(), "rock_2")

    s = Sculpt(24, 24)                                  # a big ammonite in its stone
    boulder_shape(s, 12, 14, 9.5, STONE, 6)
    im = s.selout(black=True).image()
    d = ImageDraw.Draw(im)
    spiral(d, 12, 13, 8, ramp("#8a5a3a", "#b57a48", "#8a5a3a", "#f0c888"))
    save(outline(im), "rock_3")

    im, d = blank(24, 24)                               # ship's barrel
    for x in range(3, 21):
        t = (x - 3) / 17
        bulge = round(2 * math.sin(math.pi * t))
        d.line([(x, 3 - min(bulge, 2) + 0), (x, 21 + min(bulge, 1))], fill=WOOD[2 if t < .55 else 1] if x % 4 else WOOD[0])
    d.line([(5, 3), (5, 21)], fill=WOOD[3])
    for y in (6, 17):
        d.rectangle([2, y, 21, y + 1], fill=IRON[2]); d.rectangle([13, y, 21, y + 1], fill=IRON[1])
    save(outline(im), "rock_era2")

    im, d = blank(24, 24)                               # crate
    d.rectangle([1, 1, 22, 22], fill=WOOD[1])
    for y in range(4, 20, 5):
        d.rectangle([4, y, 19, y + 3], fill=WOOD[2]); d.line([(4, y), (19, y)], fill=WOOD[3])
    d.line([(4, 19), (19, 4)], fill=WOOD[0], width=4); d.line([(4, 19), (19, 4)], fill=WOOD[3], width=2)
    d.rectangle([1, 1, 22, 3], fill=WOOD[3]); d.rectangle([1, 20, 22, 22], fill=WOOD[0])
    d.rectangle([1, 1, 3, 22], fill=WOOD[2]); d.rectangle([20, 1, 22, 22], fill=WOOD[0])
    save(outline(im.crop((0, 0, 24, 24))), "rock_era3")


def hanging_trunk():
    """Slide under it. The bottom edge is at head height, the top is past the edge of the screen. 40 x 360."""
    W, H = 40, 360
    im, d = blank(W, H)
    r = random.Random(5)
    for y in range(H - 9):
        for x in range(3, W - 3):
            t = (x - 3) / (W - 7)
            c = BARK[3] if t < .12 else BARK[2] if t < .48 else BARK[1] if t < .84 else BARK[0]
            if (x * 3 + int(3 * math.sin(y * .09 + x))) % 11 == 0:
                c = BARK[0]
            im.putpixel((x, y), c)
    for x in range(3, W - 3):                            # splintered end
        l = [8, 5, 3, 6, 8, 4, 2, 5, 7][x % 9]
        d.line([(x, H - 10), (x, H - 10 + l)], fill=BARK[3] if x % 9 in (0, 4) else BARK[2])
    for y in (60, 130, 196, 250, 312):
        d.ellipse([14, y, 24, y + 14], fill=BARK[0]); d.ellipse([16, y + 2, 22, y + 11], fill=BARK[1]); d.ellipse([18, y + 4, 20, y + 8], fill=BARK[0])
    for _ in range(40):                                  # moss on the lit side
        y = r.randrange(H - 30); l = r.randint(6, 16)
        d.rectangle([3, y, 3 + r.randint(2, 7), y + l], fill=MOSS[2]); d.line([(3, y), (3, y + l)], fill=MOSS[3])
    for x, l in ((8, 270), (30, 332), (20, 230)):        # vines
        for y in range(l):
            xx = x + round(2 * math.sin(y * .08 + x))
            d.line([(xx, y), (xx + 1, y)], fill=MOSS[1])
            if y % 9 == 0:
                d.ellipse([xx - 3, y, xx, y + 2], fill=MOSS[3]); d.ellipse([xx + 2, y + 3, xx + 5, y + 5], fill=MOSS[2])
    save(outline(im), "log")


def pillar(w, h, name, seed, fossil):
    """A column of layered rock; too high for one jump."""
    im, d = blank(w, h)
    r = random.Random(seed)
    y, k = 6, 0
    while y < h:
        l = r.randint(9, 15)
        o0, o1 = r.randint(1, 3), r.randint(1, 3)
        y1 = min(h - 1, y + l)
        d.rectangle([o0, y, w - 1 - o1, y1], fill=STONE[1])
        d.rectangle([o0, y, o0 + w // 2, y1], fill=STONE[2])
        d.line([(o0, y), (w - 1 - o1, y)], fill=STONE[3])
        d.line([(o0, y), (o0, y1)], fill=STONE[3])
        d.line([(o0, y1), (w - 1 - o1, y1)], fill=STONE[0])
        for _ in range(3):
            x, yy = r.randint(o0 + 2, w - 6), r.randint(y + 2, max(y + 2, y1 - 2))
            d.line([(x, yy), (x + 2, yy)], fill=STONE[r.choice((0, 1))])
        y = y1 + 1; k += 1
    if fossil:
        for yy in range(30, h - 20, 54):
            spiral(d, w // 2, yy, 6, ramp("#8a5a3a", "#a9764c", "#8a5a3a", "#e6c08a"))
    for x in range(w):                                   # overgrown top
        l = 7 + r.randint(0, 5)
        d.line([(x, 2), (x, 2 + l)], fill=MOSS[2]); im.putpixel((x, 2), MOSS[3]); im.putpixel((x, 3), MOSS[3])
        im.putpixel((x, 2 + l), MOSS[0])
    save(outline(im), name)


def world_tiles():
    """Neutral: the game tints them orange (PAST) or blue (FUTURE)."""
    g = ramp("#8c8c8c", "#b8b8b8", "#dedede", "#ffffff")
    im = Image.new("RGBA", (32, 16), g[1])
    d = ImageDraw.Draw(im)
    for y, off in ((0, 0), (8, 8)):
        for x in (-8, 8, 24):
            d.rectangle([x + off, y, x + off + 14, y + 6], fill=g[2])
            d.line([(x + off, y), (x + off + 14, y)], fill=g[3])
        d.line([(0, y + 7), (31, y + 7)], fill=g[0])
    d.line([(0, 0), (31, 0)], fill=g[3])
    save(im, "bridge")
    im = Image.new("RGBA", (24, 32), g[0])              # crystal
    d = ImageDraw.Draw(im)
    for x, y, w, h in ((0, 0, 9, 18), (8, 6, 9, 20), (16, 0, 8, 15), (0, 18, 9, 14), (16, 16, 8, 16), (8, 25, 9, 7), (8, 0, 9, 6)):
        d.rectangle([x, y, x + w - 2, y + h - 2], fill=g[1])
        d.rectangle([x, y, x + w // 3, y + h - 2], fill=g[2])
        d.line([(x, y), (x + w - 2, y)], fill=g[3]); d.line([(x, y), (x, y + h - 2)], fill=g[3])
    save(im, "worldwall")


def dragonfly(b):
    s = Sculpt(24, 24)
    wing = ramp("#4a7a8a", "#7db4b8", "#b4e0d8", "#eafff6")
    ws = ((5, 2), (18, 2), (3, 8), (20, 8)) if not b else ((5, 20), (18, 20), (3, 15), (20, 15))
    for x, y in ws:
        s.capsule(11.5, 11, x, y, 1.4, 2.4, wing)
    body = ramp("#4a1c2c", "#8a2c34", "#c9483a", "#ff8a4a")
    s.capsule(13, 12, 22, 14, 2.2, 1, body)
    s.capsule(8, 11, 13, 12, 3, 2.8, body)
    s.ellipse(4.5, 11, 3.2, 3.2, body)
    s.ellipse(3.5, 9.8, 1.6, 1.8, ramp("#ffd24a", "#ffd24a", "#ffe98a", "#fff6c8"))
    s.dot(3, 10, INK)
    for x in (15, 17, 19):
        s.line(x, 11, x, 14, body[0])
    s.line(2, 14, 1, 16, body[0])
    return s.selout(black=True).image()


def gear(teeth, cols, spin=0.0, wheel=False):
    im, d = blank(24, 24)
    for i in range(teeth):
        a = spin + i * 2 * math.pi / teeth
        x, y = 11.5 + math.cos(a) * 9.6, 11.5 + math.sin(a) * 9.6
        d.ellipse([x - 1.8, y - 1.8, x + 1.8, y + 1.8], fill=cols[3 if y < 11 else 1])
    d.ellipse([3, 3, 20, 20], fill=cols[1]); d.ellipse([3, 3, 18, 18], fill=cols[2])
    d.ellipse([7, 7, 16, 16], fill=(0, 0, 0, 0))
    for i in range(teeth // 2):
        a = spin + i * 2 * math.pi / (teeth // 2)
        d.line([(11.5, 11.5), (11.5 + math.cos(a) * 7, 11.5 + math.sin(a) * 7)], fill=cols[2], width=2)
    d.ellipse([9, 9, 14, 14], fill=cols[3]); d.ellipse([11, 11, 12, 12], fill=INK)
    return outline(im)


def pteranodon(b):
    s = Sculpt(40, 24)
    skin = ramp("#4a2f4a", "#75486a", "#a86a7a", "#e0a08a")
    tip = (27, 2) if not b else (25, 22)
    far = (20, 4) if not b else (20, 21)
    s.capsule(19, 12, *far, 2, 1, skin, -1)
    s.poly([(17, 11), tip, (38, 8 if not b else 18), (26, 14)], skin)
    s.capsule(18, 12, *tip, 2, 1, skin)
    s.capsule(17, 12, 26, 14, 3.4, 2, skin)
    s.capsule(26, 14, 34, 16, 1.2, .6, skin, -1)
    s.capsule(16, 11, 11, 9, 2, 2.4, skin)
    s.capsule(11, 9, 1, 12, 2.4, .7, AMBER)             # beak, pointing at her
    s.capsule(11, 8, 19, 3, 2, .6, ramp("#8a2c34", "#c9483a", "#ff7a4a", "#ffb06a"))   # crest
    s.dot(10, 8, hexc("#fff6c8")); s.dot(9, 8, INK)
    return s.selout(black=True).image()


def gull(b):
    s = Sculpt(40, 24)
    c = ramp("#6d7c92", "#a3b2c0", "#dfe8ea", "#ffffff")
    y = 3 if not b else 21
    s.capsule(19, 12, 22, y, 2.6, 1.5, c); s.capsule(22, y, 33, y + (4 if not b else -3), 1.8, .8, c, -1)
    s.capsule(13, 12, 27, 13, 4, 2.4, c); s.ellipse(10, 10, 3.6, 3.4, c)
    s.capsule(7, 11, 2, 12, 1.4, .7, AMBER); s.dot(9, 9, INK)
    s.capsule(28, 13, 34, 14, 1.6, 1.4, c, -1)
    return s.selout(black=True).image()


def glider(b):
    im, d = blank(40, 24)
    cloth = ramp("#8a6a4a", "#c9a878", "#efdcae", "#fff4d4")
    y = 3 if not b else 8
    d.polygon([(6, y + 4), (20, y), (37, y + 5), (30, y + 8), (20, y + 5), (12, y + 9)], fill=cloth[2])
    d.line([(6, y + 4), (20, y), (37, y + 5)], fill=WOOD[1], width=2)
    for x in (13, 20, 27):
        d.line([(x, y + 2), (x + 1, y + 7)], fill=cloth[0])
    d.line([(16, y + 4), (14, 18)], fill=WOOD[2], width=2); d.line([(24, y + 4), (26, 18)], fill=WOOD[1], width=2)
    d.rectangle([7, 17, 33, 19], fill=WOOD[2]); d.line([(7, 17), (33, 17)], fill=WOOD[3])
    d.polygon([(7, 16), (1, 18), (7, 21)], fill=IRON[2]); d.polygon([(33, 18), (38, 13), (38, 21)], fill=cloth[1])
    return outline(im)


def meteor():
    s = Sculpt(29, 29)
    rock = ramp("#2a1822", "#43262c", "#68383a", "#95564a")
    boulder_shape(s, 14.5, 14.5, 12, rock, 9)
    hot, mid = hexc("#ffd873"), hexc("#ff7a2e")
    for pts in (((5, 12), (10, 14), (13, 11), (18, 13), (21, 9)), ((13, 11), (12, 6)), ((10, 14), (11, 20), (16, 23)), ((18, 13), (20, 19), (24, 20))):
        for (a, b), (c, e) in zip(pts, pts[1:]):
            s.line(a, b + 1, c, e + 1, mid); s.line(a, b, c, e, hot)
    save(s.selout(black=True).image(), "boulder")


def stomping_leg():
    """The crusher is a sauropod that does not look where it steps. 48 x 128."""
    s = Sculpt(48, 128)
    skin = ramp("#2c3a4a", "#43586a", "#64808a", "#93b0a8")
    s.capsule(24, -30, 24, 70, 18, 18, skin)
    s.capsule(24, 60, 24, 108, 18, 18, skin)
    s.ellipse(24, 112, 22, 14, skin)
    for y in range(127, 128):
        for x in range(48):
            s.px[y][x] = None
    for x in (9, 20, 32):                               # toenails
        s.ellipse(x + 1, 120, 5, 6, BONE)
    r = random.Random(3)
    for _ in range(38):                                 # wrinkles, spots
        x, y, l = r.randint(6, 36), r.randint(2, 100), r.randint(3, 7)
        s.line(x, y, x + l, y + r.choice((0, 1)), skin[r.choice((0, 1, 1))])
    for y in (92, 97, 101):
        for x in range(7, 42):
            if (x + y) % 9:
                s.dot(x, y + round(2 * math.sin((x - 7) / 35 * math.pi)), skin[0])
    save(taller(s.selout(black=True).image(), 360, 56), "crusher")


def cargo():
    im, d = blank(48, 128)                              # crates on a rope, over the ship's side
    for y in range(0, 76, 4):
        d.rectangle([22, y, 25, y + 3], fill=WOOD[3] if y % 8 else WOOD[2])
    d.rectangle([19, 70, 28, 77], fill=IRON[2])
    d.line([(24, 76), (4, 90)], fill=WOOD[2], width=2); d.line([(24, 76), (43, 90)], fill=WOOD[1], width=2)
    d.rectangle([2, 88, 45, 126], fill=WOOD[1])
    for y in range(90, 124, 7):
        d.rectangle([5, y, 42, y + 5], fill=WOOD[2]); d.line([(5, y), (42, y)], fill=WOOD[3])
    for x in (2, 22, 43):
        d.rectangle([x, 88, x + 3, 126], fill=IRON[1]); d.line([(x, 88), (x, 126)], fill=IRON[2])
    save(taller(outline(im), 360, 8), "crusher_era2")
    for name, w in (("crusher_era3", 48), ("press", 96)):   # the printing press
        im, d = blank(w, 128)
        c = w // 2
        d.rectangle([c - 7, 0, c + 6, 96], fill=IRON[1]); d.rectangle([c - 7, 0, c - 3, 96], fill=IRON[2])
        for y in range(2, 94, 7):
            d.line([(c - 8, y + 3), (c + 7, y)], fill=IRON[3], width=2)
        d.rectangle([5, 92, w - 6, 103], fill=WOOD[2]); d.line([(5, 92), (w - 6, 92)], fill=WOOD[3]); d.line([(5, 103), (w - 6, 103)], fill=WOOD[0])
        d.rectangle([1, 104, w - 2, 126], fill=IRON[1]); d.rectangle([1, 104, w - 2, 107], fill=IRON[3])
        d.rectangle([1, 122, w - 2, 126], fill=IRON[0])
        for x in range(6, w - 4, 10):
            d.rectangle([x, 112, x + 2, 114], fill=IRON[3])
        save(taller(outline(im).crop((0, 2, w, 128)), 360, 7), name)


def tunnel():
    """The low ceiling: piled boulders with stalactites along the bottom edge. 128 x 224, tiles sideways."""
    W, H = 128, 224
    im, d = blank(W, H)
    c = ramp("#2a2634", "#3c3744", "#544c56", "#7d7074")
    r = random.Random(4)
    stones = [(x * 25.6 + (y % 2) * 13 + r.uniform(-7, 7), y * 17 + r.uniform(-5, 5)) for y in range(14) for x in range(5)]
    stones = [(a % W, b) for a, b in stones]
    px = im.load()
    for y in range(H - 12):
        for x in range(W):
            near = sorted((math.hypot(min(abs(x - a), W - abs(x - a)), (y - b) * 1.35), a, b) for a, b in stones)[:2]
            (d1, a, b), d2 = near[0], near[1][0]        # boulders: dark joints, a lit upper left side
            side = ((x - a + W / 2) % W - W / 2) * .5 + (y - b)
            px[x, y] = c[0] if d2 - d1 < 2.2 else c[3] if d2 - d1 < 4 and side < -4 else c[2] if side < -2 or (side < 1 and (x + y) % 2) else c[1]
    for x0, w, l in ((0, 13, 11), (13, 9, 6), (22, 14, 10), (36, 8, 5), (44, 12, 11), (56, 8, 7),
                     (64, 10, 8), (74, 15, 11), (89, 7, 4), (96, 12, 9), (108, 8, 6), (116, 12, 11)):
        for i in range(w):
            h = round(l * (1 - abs(i - w / 2 + .5) / (w / 2)))
            for k in range(h):
                px[x0 + i, H - 12 + k] = c[3] if i < w * .4 else c[2] if i < w * .7 else c[1]
        d.line([(x0, H - 14), (x0 + w - 2, H - 14)], fill=c[3])
    for x in range(W):                                   # overgrown on top
        l = 7 + round(2 * math.sin(x * 2 * math.pi * 5 / W)) + (x % 7 == 0) * 3
        for y in range(l):
            px[x, y] = MOSS[3] if y < 2 else MOSS[2] if y < l - 2 else MOSS[0]
    save(im, "tunnel")


# ---------- pickups and marks ----------

def coin():
    """A drop of amber with a mosquito in it."""
    s = Sculpt(14, 14)
    s.ellipse(7, 7, 5.6, 5.8, AMBER)
    s.dot(5, 4, hexc("#ffffff")); s.dot(6, 4, hexc("#ffffff")); s.dot(5, 5, hexc("#ffffff"))
    for x, y in ((7, 7), (8, 8), (7, 9), (9, 6), (6, 8)):
        s.dot(x, y, AMBER[0])
    save(s.selout(black=True).image(), "coin")


def swirl(w, h, name, seed):
    """A time portal: an upright whirl of light in a bright rim."""
    im, _ = blank(w, h)
    px = im.load()
    c = ramp("#3a1a6a", "#6a34b8", "#a866f0", "#e2b8ff")
    for y in range(h):
        for x in range(w):
            u, v = (x + .5 - w / 2) / (w / 2), (y + .5 - h / 2) / (h / 2)
            q = math.hypot(u, v)
            if q > 1:
                continue
            a = math.atan2(v, u)
            n = math.sin(a * 3 + q * 9 + seed)
            if q > .9: k = 3
            elif q > .8: k = 2
            else: k = 2 if n > .55 else 1 if n > -.3 else 0
            if q < .2: k = 3
            px[x, y] = c[k] if q < .97 or (x + y) % 2 else hexc("#ffffff")
    save(im, name)


def marks():
    im, d = blank(48, 96)                                # finish: two tusks over a glow of time
    glow = ramp("#6a34b8", "#a866f0", "#e2b8ff", "#ffffff")
    for y in range(14, 96):
        half = 15 * math.sqrt(max(0, 1 - max(0, (46 - y) / 34) ** 2))
        for x in range(int(24 - half), int(24 + half)):
            n = math.sin(y * .22 + math.sin(x * .4) * 2)
            if (x + y) % 2 == 0 or n > .5:
                im.putpixel((x, y), glow[1] if n > .5 else glow[0])
    s = Sculpt(48, 96)
    for side in (-1, 1):
        prev = None
        for i in range(27):
            t = i / 26
            p = (24 + side * (18.5 * math.cos(t * 1.45) ** .8), 92 - 84 * math.sin(t * 1.5) ** 1.1)
            if prev: s.capsule(*prev, *p, 4.6 - 3 * t, 4.6 - 3 * t, BONE)
            prev = p
        s.ellipse(24 + side * 18, 93, 6, 5, STONE)
    im.alpha_composite(s.selout(black=True).image())
    save(im, "finish")

    im, d = blank(26, 80)                                # checkpoint: a bone pole with a cloth
    d.rectangle([4, 6, 7, 79], fill=BONE[2]); d.line([(4, 6), (4, 79)], fill=BONE[3]); d.line([(7, 6), (7, 79)], fill=BONE[0])
    d.ellipse([1, 2, 6, 8], fill=BONE[3]); d.ellipse([5, 2, 10, 8], fill=BONE[2])
    cy = ramp("#1f6a80", "#2f9aa8", "#58d0cc", "#b8f6e6")
    for x in range(8, 25):
        o = round(1.6 * math.sin(x * .5))
        l = 20 - abs(x - 24) % 2 * 2 - (4 if x > 20 else 0)
        d.line([(x, 11 + o), (x, 11 + o + l)], fill=cy[2 if math.sin(x * .5) > 0 else 1]); d.point((x, 11 + o), fill=cy[3])
    d.ellipse([12, 17, 18, 23], fill=cy[3]); d.line([(15, 18), (15, 20), (17, 20)], fill=cy[0])
    save(outline(im), "checkpoint")

    s = Sculpt(36, 14)                                   # spring: a bouncy mushroom
    cap = ramp("#8a2c34", "#c9483a", "#f0703f", "#ffac62")
    s.capsule(13, 12, 23, 12, 3, 3, BONE)
    s.ellipse(18, 7, 16, 6, cap)
    for x, y, r in ((9, 6, 2.2), (18, 4, 2.6), (27, 7, 2)):
        s.ellipse(x, y, r, r * .7, BONE, 1)
    save(s.selout(black=True).image(), "spring")


def decor():
    """Small plants and remains along the path. Looks only: green and low, so nobody takes them for a hazard."""
    im, d = blank(40, 26)
    crown(d, 20, 24, random.Random(1), 19, LEAF, n=8, leaf=6); save(im, "decor_1")
    im, d = blank(34, 22)
    crown(d, 17, 21, random.Random(5), 14, MOSS, n=7, leaf=5)
    d.ellipse([13, 16, 21, 21], fill=BARK[1]); save(im, "decor_2")
    im, d = blank(26, 30)
    for x, h in ((5, 18), (11, 28), (17, 22), (21, 13)):
        for y in range(h):
            d.line([(x - 1, 29 - y), (x + 1, 29 - y)], fill=LEAF[3] if y % 5 == 4 else LEAF[2])
            if y % 5 == 4 and y < h - 2:
                d.line([(x - 3, 27 - y), (x - 2, 28 - y)], fill=LEAF[1]); d.line([(x + 3, 27 - y), (x + 2, 28 - y)], fill=LEAF[1])
    save(im, "decor_3")
    dim = ramp("#5a4c4c", "#85705f", "#a8927a", "#c4b092")
    im, d = blank(44, 20)                                # old ribs
    for i, h in enumerate((9, 14, 17, 16, 12, 8)):         # ribs standing out of the soil
        for k in range(h):
            x = 5 + i * 6 + round(5 * (k / h) ** 2.2)
            d.line([(x, 19 - k), (x + (k < h - 3), 19 - k)], fill=dim[3 if k > h * .6 else 2 if k > 3 else 1])
    save(im, "decor_4")
    im, d = blank(26, 14)                                # nest
    for x, y in ((7, 3), (13, 1), (18, 3)):
        d.ellipse([x - 3, y, x + 3, y + 9], fill=hexc("#cfc3a4")); d.ellipse([x - 2, y + 1, x, y + 4], fill=hexc("#ece2c4")); d.point((x + 1, y + 5), fill=hexc("#8a7a64"))
    for i in range(24):
        d.line([(1 + i, 9 + i % 3), (3 + i, 13)], fill=BARK[1 + i % 3])
    save(im, "decor_5")


# ---------- the T-Rex ----------

FW, FH, FX, FY = 216, 156, 118, 152      # canvas, and where its feet are


def ik(hip, ankle, l1, l2):
    """Knee of a two-bone leg, bent forwards."""
    dx, dy = ankle[0] - hip[0], ankle[1] - hip[1]
    q = min(math.hypot(dx, dy), l1 + l2 - .1)
    a = math.atan2(dy, dx) - math.acos(max(-1, min(1, (l1 * l1 + q * q - l2 * l2) / (2 * l1 * q))))
    return hip[0] + math.cos(a) * l1, hip[1] + math.sin(a) * l1


def rex(phase, open_):
    s = Sculpt(FW, FH)
    X = lambda x: FX + x
    Y = lambda y: FY - y
    bob = 2.5 * abs(math.sin(phase * 2 * math.pi))

    def leg(p, shift, dx):
        t = p * 2 * math.pi
        fx = dx + 26 * math.cos(t)
        lift = max(0, math.sin(t)) * 16
        hip = (X(-14 + dx * .4), Y(62 + bob))
        toe = (X(fx - 4), Y(3 + lift))
        ankle = (X(fx - 14), Y(19 + lift * 1.15))
        knee = ik(hip, ankle, 31, 27)
        s.capsule(*hip, *knee, 17, 10.5, REX, shift)
        s.capsule(*knee, *ankle, 9.5, 5, REX, shift)
        s.capsule(*ankle, *toe, 5, 5, REX, shift)
        s.capsule(toe[0] - 3, toe[1], toe[0] + 14, toe[1] + 1, 4.4, 2.6, REX, shift)
        for k in (4, 10, 16):
            s.capsule(toe[0] + k, toe[1] + 1, toe[0] + k + 4, toe[1] + 2, 1.8, .8, BONE, min(0, shift + 1))

    def B(x, y):
        return X(x), Y(y + bob)

    leg(phase + .5, -1, 4)
    sway = 3 * math.sin(phase * 2 * math.pi)
    s.capsule(*B(-30, 70), *B(-66, 72 + sway * .4), 20, 11, REX)
    s.capsule(*B(-66, 72 + sway * .4), *B(-110, 84 + sway), 11, 2, REX)
    s.capsule(*B(-24, 68), *B(16, 78), 26, 22, REX)
    s.capsule(*B(-16, 55), *B(20, 66), 13, 12, BELLY, -1)
    s.capsule(*B(14, 82), *B(32, 102), 19, 15, REX)
    s.capsule(*B(26, 74), *B(38, 92), 8, 8, BELLY, -1)
    s.capsule(*B(22, 72), *B(33, 64), 4.5, 3.4, REX, 1)          # little arm
    s.capsule(*B(33, 64), *B(38, 68), 2.8, 2.2, REX, 1)
    s.capsule(*B(38, 68), *B(41, 66), 1.4, .7, BONE)
    # lower jaw, then the mouth, then the skull over it
    drop = 13 if open_ else 1
    s.capsule(*B(34, 99), *B(66, 97 - drop), 7, 4.2, REX, -1)
    if open_:
        s.poly([B(38, 108), B(68, 106), B(64, 101 - drop), B(40, 99)], ramp("#3a0f1c", "#5a1626", "#8a2434", "#8a2434"))
        s.capsule(*B(44, 98), *B(58, 99 - drop), 2.6, 2, ramp("#8a2c44", "#c04a5c", "#e8707a", "#f59a94"))
    for k in range(6):
        x = 43 + k * 4.4
        yy = 101 - drop * (x - 36) / 30
        s.capsule(*B(x, yy), *B(x, yy + 4), 1.5, .6, BONE)
    s.capsule(*B(34, 115), *B(44, 114), 15, 13, REX)
    s.capsule(*B(44, 114), *B(70, 110), 12, 8.5, REX)
    s.ellipse(*B(47, 124), 6, 3.6, REX, 1)                       # brow
    for k in range(7):
        x = 44 + k * 4.6
        s.capsule(*B(x, 103.5), *B(x + .5, 98.5 if k % 2 else 97), 1.8, .6, BONE)
    s.ellipse(*B(49, 118), 3.4, 2.8, ramp("#f2b02e", "#ffd24a", "#ffe98a", "#fff6c8"))
    s.dot(*B(50, 118), INK); s.dot(*B(50, 119), INK); s.dot(*B(50, 117), INK)
    s.dot(*B(74, 113), INK); s.dot(*B(75, 113), INK)
    leg(phase, 0, 0)

    # stripes down the back: the same ramp, a tone or two darker
    tone = {c: i for i, c in enumerate(REX)}
    for y in range(FH):
        for x in range(FW):
            c = s.px[y][x]
            if c in tone and Y(y) > 0:
                wx, wy = x - FX, FY - y - bob
                if wy > 66 + .2 * max(0, wx) and wx < 30 and math.sin(wx * .42 + wy * .16) > .62 + max(0, (84 - wy)) * .02:
                    s.px[y][x] = REX[max(0, tone[c] - 1)]
                elif (x * 7 + y * 13) % 41 == 0 and tone[c] > 0:
                    s.px[y][x] = REX[tone[c] - 1]
    return s.selout(black=True).image()


def boss():
    for i in range(6):
        save(rex(i / 6, False), f"boss_trex_{i}")
        save(rex(i / 6, True), f"boss_trex_open_{i}")
    s = Sculpt(256, 64)                                   # the striking paw: claw tips at the right edge
    s.capsule(0, 30, 214, 34, 15, 11, REX)
    s.ellipse(222, 34, 17, 20, REX)
    s.capsule(210, 46, 226, 50, 8, 8, BELLY, -1)
    for y, l in ((17, 0), (33, 3), (49, 0)):
        s.capsule(226, y, 240, y + 1, 7, 5, REX)
        s.capsule(240, y, 250 + l, y + 5, 4.4, 1, BONE, 1)
    tone = {c: i for i, c in enumerate(REX)}
    for y in range(64):
        for x in range(214):
            c = s.px[y][x]
            if c in tone and y < 34 and math.sin(x * .2 + y * .1) > .6 + max(0, y - 22) * .03:
                s.px[y][x] = REX[max(0, tone[c] - 1)]
    save(s.selout(black=True).image(), "boss_paw")


# ---------- map ----------

def map_ground(name, c, seed, dots):
    im = Image.new("RGBA", (128, 128), c[1])
    r = random.Random(seed)
    px = im.load()
    for y in range(128):
        for x in range(128):
            n = math.sin(x * 2 * math.pi * 2 / 128 + math.sin(y * 2 * math.pi / 128) * 2) + math.sin(y * 2 * math.pi * 3 / 128 + x * 2 * math.pi / 128)
            if n > 1.6 or (n > 1.4 and (x + y) % 2 == 0):
                px[x, y] = c[2]
            elif n < -1.6 or (n < -1.4 and (x + y) % 2 == 0):
                px[x, y] = c[0]
    d = ImageDraw.Draw(im)
    for _ in range(70):
        x, y = r.randrange(2, 122), r.randrange(4, 124)
        for k in (0, 2, 4):
            d.line([(x + k, y), (x + k + (k - 2) // 2, y - 3 + abs(k - 2) // 2)], fill=c[3])
    for _ in range(14):
        x, y = r.randrange(3, 122), r.randrange(3, 122)
        d.rectangle([x, y, x + 1, y + 1], fill=hexc(r.choice(dots)))
    save(im, name)


def node(name, stone, glyph):
    s = Sculpt(32, 32)
    s.ellipse(16, 19, 14, 11, [stone[0]] * 4)
    s.ellipse(16, 16, 14, 11, stone)
    s.ellipse(16, 15.5, 10.5, 8, [stone[1], stone[2], stone[2], stone[3]])
    im = s.selout(black=True).image()
    d = ImageDraw.Draw(im)
    if glyph == "foot":                                   # a three-toed print
        for x, y in ((10, 11), (16, 9), (22, 11)):
            d.line([(16, 18), (x, y)], fill=stone[0], width=3); d.point((x, y - 1), fill=stone[0])
        d.ellipse([13, 16, 19, 21], fill=stone[0])
    elif glyph == "star":
        pts = [(16 + math.cos(-math.pi / 2 + i * math.pi / 5) * (7.5 if i % 2 == 0 else 3.4),
                15.5 + math.sin(-math.pi / 2 + i * math.pi / 5) * (6.5 if i % 2 == 0 else 3)) for i in range(10)]
        d.polygon(pts, fill=hexc("#ffffff"), outline=stone[0])
    else:
        d.rectangle([11, 14, 20, 20], fill=stone[0]); d.arc([12, 8, 19, 18], 180, 360, fill=stone[0], width=2)
        d.rectangle([15, 16, 16, 18], fill=stone[3])
    save(im, name)


def map_things():
    map_ground("map_ground", ramp("#3f6b3a", "#4c7d41", "#5b8e48", "#7fb058"), 1, ("#f0c86a", "#e8845a", "#f4ead0"))
    map_ground("map_ground_era2", ramp("#b08e5e", "#c4a26c", "#d6b87e", "#8fae62"), 2, ("#f4ead0", "#e6a88a", "#7fb0a8"))
    map_ground("map_ground_era3", ramp("#7c7f46", "#8f9150", "#a3a35c", "#c2bd74"), 3, ("#d9604a", "#f4ead0", "#c98ac0"))
    for name, base, bits in (("map_path", "#c9a468", ("#a9844f", "#e2c48a", "#8c6c42")),
                             ("map_path_era2", "#8a6442", ("#6e4c34", "#a87f54", "#5a3d2c"))):   # wet sand
        im = Image.new("RGBA", (32, 32), hexc(base))
        r = random.Random(7)
        d = ImageDraw.Draw(im)
        for _ in range(40):
            x, y = r.randrange(30), r.randrange(31)
            d.rectangle([x, y, x + r.randint(0, 2), y + r.randint(0, 1)], fill=hexc(r.choice(bits)))
        save(im, name)
    im, d = blank(32, 16)
    for x in (0, 8, 16, 24):
        o = (x // 8) % 2
        d.rectangle([x + 1, 3 + o, x + 6, 15], fill=BARK[2]); d.line([(x + 1, 4 + o), (x + 1, 15)], fill=BARK[3])
        d.polygon([(x + 1, 3 + o), (x + 4, 0), (x + 6, 3 + o)], fill=BONE[2]); d.line([(x + 7, 4), (x + 7, 15)], fill=INK); d.line([(x, 4), (x, 15)], fill=INK)
    d.rectangle([0, 8, 31, 10], fill=BARK[1]); d.line([(0, 8), (31, 8)], fill=BARK[3])
    save(im, "map_gate")
    node("map_node", BONE, "foot")
    node("map_node_done", AMBER, "star")
    node("map_node_locked", STONE, "lock")
    node("map_node_endless", ramp("#4a2a7a", "#7a4ac0", "#a67af0", "#dcc0ff"), "foot")

    im, d = blank(34, 34)                                 # shop: a striped stall
    d.rectangle([5, 14, 28, 31], fill=WOOD[1]); d.rectangle([5, 23, 28, 26], fill=WOOD[3]); d.rectangle([7, 15, 26, 22], fill=BARK[0])
    for x, c in ((10, AMBER[2]), (16, hexc("#58d0cc")), (22, hexc("#f0705a"))):
        d.ellipse([x - 2, 18, x + 2, 22], fill=c)
    for i in range(7):
        c = hexc("#f4ead0") if i % 2 else hexc("#d9503f")
        d.rectangle([3 + i * 4, 5, 6 + i * 4, 12], fill=c); d.ellipse([3 + i * 4, 10, 6 + i * 4, 15], fill=c)
    d.line([(3, 5), (30, 5)], fill=hexc("#ffffff"))
    save(outline(im), "map_shop")
    im, d = blank(34, 34)                                 # mini-game: a dig with a skull and a spade
    d.ellipse([2, 18, 31, 32], fill=BARK[1]); d.ellipse([5, 20, 28, 30], fill=BARK[0])
    s = Sculpt(34, 34)
    s.ellipse(15, 20, 7, 6, BONE); s.capsule(17, 23, 24, 25, 4, 2.6, BONE); s.ellipse(17, 19, 2, 2, [INK] * 4)
    im.alpha_composite(s.selout(black=True).image())
    d.line([(27, 3), (23, 17)], fill=WOOD[2], width=2); d.polygon([(20, 16), (26, 18), (23, 24), (20, 22)], fill=IRON[2]); d.line([(24, 3), (30, 4)], fill=WOOD[3], width=2)
    save(outline(im), "map_minigame")
    s = Sculpt(28, 34)                                    # somebody to talk to
    robe = ramp("#2f4a6a", "#3f6a8a", "#5a94a8", "#92c8c4")
    s.capsule(14, 17, 14, 28, 6, 9, robe); s.ellipse(14, 10, 5.5, 5.5, ramp("#a8705a", "#d09a78", "#f0c49c", "#ffe0bc"))
    s.ellipse(14, 7, 6.5, 4, WOOD); s.capsule(6, 8, 22, 8, 1.2, 1.2, WOOD, 1)
    s.dot(12, 11, INK); s.dot(16, 11, INK)
    for y in range(33, 34):
        for x in range(28): s.px[y][x] = None
    save(s.selout(black=True).image(), "map_npc")

    r = random.Random(2)
    im, d = blank(56, 60)                                 # trees for the map, one per timeline
    for y in range(26):
        d.line([(26 - (y > 20), 57 - y), (30 + (y < 4), 57 - y)], fill=BARK[1 if y % 5 else 0]); d.point((26, 57 - y), fill=BARK[3])
    crown(d, 28, 32, r, 24, LEAF, n=11, leaf=8); save(im, "map_tree")
    im, d = blank(56, 60)
    for y in range(34):
        x = 26 + round(4 * math.sin(y / 22))
        d.line([(x - 1, 57 - y), (x + 2, 57 - y)], fill=WOOD[2 if y % 4 else 0])
    crown(d, 30, 24, r, 22, ramp("#24564a", "#2f6b50", "#418457", "#86bd66"), n=9, leaf=8); save(im, "map_tree_era2")
    im, d = blank(56, 60)
    c = ramp("#24382f", "#31503c", "#42683f", "#6f8f4e")
    d.rectangle([26, 50, 29, 58], fill=BARK[1])
    for i in range(50):
        w = 1 + 5 * math.sin(math.pi * min(1, (i / 50) ** .6 * .93 + .02))
        d.line([(28 - w, 3 + i), (28 + w, 3 + i)], fill=c[1 + (i // 2 + int(w)) % 2]); d.line([(28 - w, 3 + i), (28 - w + 2, 3 + i)], fill=c[3])
    save(outline(im, c[0]), "map_tree_era3")


# ---------- interface and menu ----------

def ui():
    k = 3
    im, d = blank(16, 16)                                 # 9-slice stone button: border 5 art px
    d.rectangle([1, 0, 14, 15], fill=INK); d.rectangle([0, 1, 15, 14], fill=INK)
    d.rectangle([1, 1, 14, 14], fill=hexc("#6d4a3a")); d.rectangle([2, 2, 13, 11], fill=hexc("#8f6244"))
    d.line([(2, 1), (13, 1)], fill=hexc("#d9a468")); d.line([(1, 2), (1, 12)], fill=hexc("#b98252")); d.line([(1, 13), (14, 13)], fill=hexc("#4a2f2c"))
    save(im.resize((16 * k, 16 * k), 0), "ui_button")
    px = im.load()
    for y in range(16):
        for x in range(16):
            if px[x, y][3]:
                px[x, y] = tuple(int(v * .72) for v in px[x, y][:3]) + (255,)
    save(im.resize((16 * k, 16 * k), 0), "ui_button_down")
    im, d = blank(14, 14)
    red = ramp("#8a1f3a", "#d93a4a", "#ff6a64", "#ffc0a8")
    d.ellipse([1, 2, 7, 8], fill=red[1]); d.ellipse([6, 2, 12, 8], fill=red[1]); d.polygon([(1, 6), (12, 6), (7, 12), (6, 12)], fill=red[1])
    d.rectangle([3, 3, 5, 4], fill=red[3]); d.line([(8, 10), (12, 6)], fill=red[0])
    save(outline(im), "ui_heart")
    im, d = blank(14, 14)
    c = ramp("#1f5a80", "#3a9ac8", "#78d8f0", "#e0ffff")
    d.polygon([(1, 2), (6, 1), (7, 1), (12, 2), (12, 7), (7, 12), (6, 12), (1, 7)], fill=c[1]); d.polygon([(2, 3), (6, 2), (6, 11), (2, 7)], fill=c[2]); d.line([(3, 3), (3, 6)], fill=c[3])
    save(outline(im), "ui_shield")


FONT = {"T": ("#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.."), "I": ("###", ".#.", ".#.", ".#.", ".#.", ".#.", "###"),
        "M": ("#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#"), "E": ("#####", "#....", "#....", "####.", "#....", "#....", "#####"),
        "R": ("####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#"), "A": (".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"),
        "V": ("#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.."), "L": ("#....", "#....", "#....", "#....", "#....", "#....", "#####"),
        "U": ("#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."), "N": ("#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#")}


def logo():
    im, d = blank(240, 92)
    grad = ["#fff6c8", "#ffe48a", "#ffc94a", "#ffac3a", "#f2862e", "#d9622c", "#b84428"]

    def word(text, y, k):
        w = sum(len(FONT[c][0]) + 1 for c in text) - 1
        x = (240 - w * k) // 2
        for c in text:
            for j, row in enumerate(FONT[c]):
                for i, v in enumerate(row):
                    if v == "#":
                        d.rectangle([x + i * k, y + j * k, x + i * k + k - 1, y + j * k + k - 1], fill=hexc(grad[j]))
            x += (len(FONT[c][0]) + 1) * k
    word("TIME", 2, 4); word("TRAVELER", 33, 4); word("RUNNER", 66, 3)
    a = outline(outline(im))
    sh = Image.new("RGBA", a.size, (0, 0, 0, 0))
    m = a.split()[3]
    sh.paste(hexc("#4a1f30"), (0, 2), m)
    sh.alpha_composite(a)
    save(sh, "menu_logo")


def menu():
    """The first picture of the game. The buttons cover the middle, so the story is below them: she runs out of the
    jungle and a T-Rex bursts through the ferns behind her."""
    L = lambda n: Image.open(f"{SLOTS}/{n}.png").convert("RGBA")
    im = L("runner_bg_past")
    for n, sx, bottom in (("far", 60, 452), ("mid", 110, 466), ("near", 40, 470)):
        s = L("runner_layer_" + n)
        im.alpha_composite(s.crop((sx, 0, sx + 270, s.height)), (0, bottom - s.height))
    g = L("ground").crop((0, 0, 256, 30))
    im.alpha_composite(g, (0, 450)); im.alpha_composite(g.crop((0, 0, 14, 30)), (256, 450))
    for n, x in (("decor_1", 226), ("decor_3", 148)):
        s = L(n); im.alpha_composite(s, (x, 452 - s.height))
    h = Image.open(f"{ROOT}/Resources/gc26_timetraveler/Traveler/gc26_timetraveler_traveler_run3.png").convert("RGBA")
    im.alpha_composite(h, (184, 452 - h.height))
    t = L("boss_trex_open_1")
    im.alpha_composite(t.crop((66, 0, t.width, 480 - 362)), (0, 362))
    d = ImageDraw.Draw(im)
    r = random.Random(3)
    near = ramp("#0f2b2b", "#163933", "#1f4d3c", "#347048")
    for x in range(-6, 140, 17):
        crown(d, x, 486, r, 34, near, n=8, leaf=9)
    save(im, "menu_background")


def icon():
    """The game's tile on the GC26 desktop (rule: PNG 256 x 256): drawn at 128 and doubled."""
    L = lambda n: Image.open(f"{SLOTS}/{n}.png").convert("RGBA")
    im = L("menu_background").crop((142, 190, 270, 318))        # sun and sky
    far = L("runner_layer_mid")
    im.alpha_composite(far.crop((40, far.height - 100, 168, far.height)), (0, 12))
    im.alpha_composite(L("ground").crop((0, 0, 128, 20)), (0, 108))
    t = L("boss_trex_open_1")
    im.alpha_composite(t.crop((t.width - 92, 0, t.width, 112)), (0, 14))
    h = Image.open(f"{ROOT}/Resources/gc26_timetraveler/Traveler/gc26_timetraveler_traveler_run3.png").convert("RGBA")
    im.alpha_composite(h, (128 - h.width + 6, 110 - h.height))
    im.resize((256, 256), Image.NEAREST).save(f"{ROOT}/Resources/gc26_timetraveler/gc26_timetraveler_icon.png")


if __name__ == "__main__":
    SOIL = ramp("#33232b", "#4c3433", "#67473a", "#8a6248")
    ground("ground", ramp("#24503a", "#357045", "#54944c", "#9cca62"), SOIL, 1, True)
    ground("ground_era2", ramp("#8a6a48", "#b8935c", "#dcbc80", "#f6e2ac"), ramp("#4a3a3c", "#6b5348", "#8f7056", "#b08f6a"), 2, False)
    ground("ground_era3", ramp("#4a5a34", "#6b7f42", "#94a552", "#cdd078"), ramp("#43302f", "#624638", "#835f46", "#a87e58"), 3, False)
    ledge(); rocks(); hanging_trunk(); world_tiles(); meteor(); stomping_leg(); cargo(); tunnel()
    pillar(20, 72, "tallwall", 4, False); pillar(24, 192, "giantwall", 8, True)
    for b, t in ((False, ""), (True, "_b")):
        save(dragonfly(b), "blade" + t); save(pteranodon(b), "flyer" + t)
        save(gear(8, WOOD, .39 * b), "blade_era2" + t); save(gear(10, IRON, .31 * b), "blade_era3" + t)
        save(gull(b), "flyer_era2" + t); save(glider(b), "flyer_era3" + t)
    coin(); swirl(28, 68, "portal", 0); swirl(64, 280, "portal_big", 2); marks(); decor()
    boss(); map_things(); ui(); logo(); menu()
    icon()
    print("objects written to", SLOTS)
