"""Builds the Bud, the boss of Level 3, its attack and its bar (needs Pillow): python build_bud.py

Enemy_Driller.piskel (32x32): the Bud is a big Driller: every frame twice as big (Scale2x: round lines, no blocks), a few lines taken out, in the
  colours of Enemy_Bud.piskel, its first drawing.
  -> ../32px/Enemy_Bud.png (64x64): walking down, up, side (2 each), then death down, up, side (6 each), then digging (frame 2 of Sign_Danger.piskel).
Bud_Hands.piskel (48x64, 7 frames; the tower on layer 1 only shows the place, the hands are layer 2)
  -> ../32px/Bud_Hands.png: the 7 frames with a red edge, then the grip (frame 2) pulled to the left and to the right.
Shot_Cannon.png -> ../32px/Bud_Trail.png (80x80, 5 frames, the same in stone grey for the road): the explosion's rings smeared and dark green, more and more
  of them: the ground trembles under a seized tower; the last one stays.
Bar_Bud.piskel (33x18): 0 the full bar, 1-3 a hit and a used mark, 4-6 its death, 7-9 the token: usual, at an attack, used up.
  -> ../32px/Bar_Bud.png (33x16 pictures EnemyHealthBar puts together): full, hit (white, orange marks), lost (grey
     marks), the last hit (white, grey marks), black, and which mark a pixel belongs to (red 80, 160, 240 from the left).
  -> ../32px/Bud_Token.png (33x18): x03 x02 x01, the flash with x02 x01 x00, the grey one with x00.
"""
import base64, io, json, math, os, random
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "32px")
DARK_GREEN, DARK_STONE = (14, 66, 8, 255), (46, 43, 43, 255)


def load(name, layer):
    p = json.load(open(os.path.join(HERE, name), encoding="utf-8"))["piskel"]
    w, h, raw = p["width"], p["height"], json.loads(p["layers"][layer])
    out = [None] * raw["frameCount"]
    for c in raw["chunks"]:
        sheet = Image.open(io.BytesIO(base64.b64decode(c["base64PNG"].split(",")[1]))).convert("RGBA")
        for x, column in enumerate(c["layout"]):
            for y, f in enumerate(column):
                out[f] = sheet.crop((x * w, y * h, x * w + w, y * h + h))
    return out


def save(name, frames, columns):
    w, h = frames[0].size
    sheet = Image.new("RGBA", (w * columns, h * -(-len(frames) // columns)))
    for k, f in enumerate(frames):
        sheet.paste(f, (k % columns * w, k // columns * h))
    sheet.save(os.path.join(OUT, name))
    print(name, sheet.size)


MIDDLE = 62  # x and MIDDLE - x are mirrored in the drawing
RED = {(255, 203, 203): (188, 0, 0), (255, 188, 188): (233, 0, 0), (255, 173, 173): (140, 0, 0), (255, 255, 255): (245, 121, 121)}


def twice(im):
    """Scale2x: a corner takes the colour of its two neighbours when they agree."""
    w, h = im.size
    out = Image.new("RGBA", (w * 2, h * 2))

    def at(x, y):
        return im.getpixel((x, y)) if 0 <= x < w and 0 <= y < h else (0, 0, 0, 0)
    for y in range(h):
        for x in range(w):
            p, a, b, c, d = at(x, y), at(x, y - 1), at(x + 1, y), at(x - 1, y), at(x, y + 1)
            q = [a if c == a and c != d and a != b else p, b if a == b and a != c and b != d else p,
                 c if d == c and d != b and c != a else p, d if b == d and b != a and d != c else p]
            for k in range(4):
                r = q[k]
                out.putpixel((x * 2 + k % 2, y * 2 + k // 2), RED.get(r[:3], r[:3]) + (r[3],))
    return out


def smaller(frames, columns, rows):
    """Takes out the same lines from every frame: those most like their neighbours, columns in mirrored pairs."""
    size, px = frames[0].width, [f.load() for f in frames]

    def pick(cost, places, count):
        chosen = []
        for _, k in sorted((cost(k), k) for k in places):
            if len(chosen) < count and all(abs(k - c) > 2 for c in chosen):
                chosen.append(k)
        return chosen
    drawn, px = px, px[:10]  # the walking and death frames choose the lines
    left = pick(lambda x: sum(p[x, y] != p[x + 1, y] for p in px for y in range(size))
                + sum(p[MIDDLE - x, y] != p[MIDDLE - 1 - x, y] for p in px for y in range(size)), range(10, 27), columns // 2)
    gone_x = set(left) | {MIDDLE - x for x in left}
    gone_y = set(pick(lambda y: sum(p[x, y] != p[x, y + 1] for p in px for x in range(size)),
                      [y for y in range(15, 54) if not 37 <= y <= 40], rows))  # the eyes stay
    keep_x, keep_y = [x for x in range(size) if x not in gone_x], [y for y in range(size) if y not in gone_y]
    out = []
    for p in drawn:
        f = Image.new("RGBA", (size, size))
        for b, y in enumerate(keep_y):
            for a, x in enumerate(keep_x):
                f.putpixel((a + len(gone_x) // 2, b + len(gone_y) // 2), p[x, y])
        out.append(f)
    return out


def recoloured(f, color):
    out = Image.new("RGBA", f.size)
    out.paste(color, (0, 0), f.getchannel("A"))
    return out


def red_edge(f):
    out = f.copy()
    for y in range(f.height):
        for x in range(f.width):
            if f.getpixel((x, y))[3] and (y == 0 or not f.getpixel((x, y - 1))[3]):
                thick = y + 1 < f.height and f.getpixel((x, y + 1))[3]
                out.putpixel((x, y), (150, 14, 14, 255) if thick else (96, 8, 8, 255))
    return out


HOLES = ((5, 16), (43, 17), (4, 57), (43, 50))


def pulled(f, way):
    """The hands lean to a side; where they come out of the ground they stay."""
    out = Image.new("RGBA", f.size)
    for y in range(f.height):
        for x in range(f.width):
            c = f.getpixel((x, y))
            if c[3]:
                near = min(math.hypot(x - a, y - b) for a, b in HOLES) < 6
                out.putpixel((min(47, max(0, x + (0 if near else way))), y), c)
    return out


def trail(rings, part):
    out, rnd = Image.new("RGBA", (80, 80)), random.Random(5)
    for y in range(80):
        for x in range(80):
            along, seen, dx, dy = rnd.gauss(0, 1.3), rnd.random(), x - 39.5, y - 39.5
            d = math.hypot(dx, dy)
            sx = round(31.5 + dx / d * (d / 1.2 + along) + rnd.gauss(0, .8))
            sy = round(31.5 + dy / d * (d / 1.2 + along) + rnd.gauss(0, .8))
            if 0 <= sx < 64 and 0 <= sy < 64 and rings.getpixel((sx, sy))[3] and seen < part:
                out.putpixel((x, y), DARK_GREEN)
    return out


driller = smaller([twice(f) for f in load("Enemy_Driller.piskel", 0) + load("Sign_Danger.piskel", 0)[2:3]], 6, 6)
print("the Bud", driller[0].getbbox(), driller[2].getbbox())
side = driller[2:4]  # the petals stand where they do from the front: no jump at a turn
save("Enemy_Bud.png", driller[0:2] * 2 + side + driller[4:10] * 3 + driller[10:], 6)
hands = [red_edge(f) for f in load("Bud_Hands.piskel", 1)]
save("Bud_Hands.png", hands + [pulled(hands[2], -1), pulled(hands[2], 1)], 9)
cannon = Image.open(os.path.join(OUT, "Shot_Cannon.png")).convert("RGBA")
rings = cannon.crop((7 * 64, 64, 8 * 64, 128))
trails = [trail(rings, p) for p in (.18, .3, .42, .54, .66)]
save("Bud_Trail.png", trails + [recoloured(f, DARK_STONE) for f in trails], 5)

GREY, DIGITS = (87, 87, 87, 255), {"0": "111101101101111", "1": "110010010010111", "2": "111001111100111", "3": "111001011001111"}
bar = load("Bar_Bud.piskel", 0)
parts = [f.crop((0, 2, 33, 18)) for f in bar[:7]]
full, black = parts[0], parts[6]
lost, hit, last, marks = parts[3].copy(), parts[4].copy(), parts[4].copy(), Image.new("RGBA", full.size)
for y in range(16):
    for x in range(33):
        grey = black.getpixel((x, y)) == GREY
        inside = 0 < x < 32 and 0 < y < 15
        if inside:
            lost.putpixel((x, y), (35, 1, 1, 255))
            hit.putpixel((x, y), (255, 255, 255, 255))
        else:
            for f in (lost, hit):
                f.putpixel((x, y), full.getpixel((x, y)))
        last.putpixel((x, y), GREY if grey else hit.getpixel((x, y)))
        if grey:
            lost.putpixel((x, y), GREY)
            hit.putpixel((x, y), (220, 95, 16, 255))
            marks.putpixel((x, y), (80 * (1 + (x > 11) + (x > 19)), 0, 0, 255))
save("Bar_Bud.png", [full, hit, lost, last, black, marks], 6)


def token(f, count):
    """The drawn token with another number: the drawn one is taken away (right of it, the 5 upper rows)."""
    out = f.copy()
    for y in range(1, 6):
        for x in range(23, 33):
            out.putpixel((x, y), (0, 0, 0, 0))
    for n, digit in enumerate("0" + str(count)):
        for k, on in enumerate(DIGITS[digit]):
            if on == "1":
                out.putpixel((24 + n * 4 + k % 3, 1 + k // 3), (255, 255, 255, 255))
    return out


save("Bud_Token.png", [token(bar[7], n) for n in (3, 2, 1)] + [token(bar[8], n) for n in (2, 1, 0)] + [token(bar[9], 0)], 7)
