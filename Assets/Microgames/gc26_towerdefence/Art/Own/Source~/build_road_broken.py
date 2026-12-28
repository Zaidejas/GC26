"""
Builds the road broken by the Stump (needs Pillow; run it here: python build_road_broken.py).

../32px/Tunnel.png: the open tunnel of the Driller, for now; its colours are made calmer, to go with the road's.
  -> ../32px/Road_Broken.png, 32x32 frames, drawn downwards: 2 straight ones, a corner (from the top to the right),
     and the torn end (the upper half ends at row 16, the lower one at row 32).
"""
import os, random
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__))
T = 32
tunnel = Image.open(os.path.join(HERE, "..", "32px", "Tunnel.png")).convert("RGBA")


def calmer(c):
    r, g, b, a = c
    if not a or abs(r - b) < 12:      # the small stones stay
        return c
    grey = (r * 3 + g * 5 + b) / 9
    return tuple(round(v * .5 + (grey * k) * .5) for v, k in ((r, 1.15), (g, 1), (b, .85))) + (a,)


def straight(i):
    f = tunnel.crop(((6 + i) * T, 0, (7 + i) * T, T))
    for y in range(T):
        for x in range(T):
            f.putpixel((x, y), calmer(f.getpixel((x, y))))
    return f


a, b = straight(0), straight(1)
corner = Image.new("RGBA", (T, T))
for y in range(T):
    for x in range(T):
        out = max(15 - x, y - 16)         # how far outside the middle line, on whichever arm it is
        if (15 - x) + (y - 16) > 19:      # the outer corner is round
            continue
        along = y if 15 - x > y - 16 else x
        if 0 <= 15 - out < T:
            corner.putpixel((x, y), a.getpixel((15 - out, along)))
end = b.copy()
rnd = random.Random(3)
for half in (0, 16):
    cut = 5
    for x in range(T):
        cut = max(1, min(9, cut + rnd.choice((-2, -1, 0, 1, 2))))
        deep = max(0, cut - round(4 * (1 - abs(x - 15.5) / 12)))   # longest in the middle
        for y in range(half + 16 - deep, half + 16):
            end.putpixel((x, y), (0, 0, 0, 0))
sheet = Image.new("RGBA", (4 * T, T))
for i, f in enumerate((a, b, corner, end)):
    sheet.paste(f, (i * T, 0))
sheet.save(os.path.join(HERE, "..", "32px", "Road_Broken.png"))
