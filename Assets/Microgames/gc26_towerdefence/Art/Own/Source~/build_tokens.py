"""Builds the healing and the Stump's token from the drawings (needs Pillow): python build_tokens.py

Heal_And_Call.piskel (32x32): 0..2 the healer's token, whole and breaking, 3..7 a cross with its outline going out,
  8 the Stump's token.
Heal_Aura_And_Flash.piskel (32x32): 0 the Stump's token when it calls (1..6: see build_shaman.py).
  -> ../32px/Heal_Token.png: 3 frames of 18x18.
  -> ../32px/Heal_Pulse.png: 5 frames of 15x15 for the one that is healed: the drawn cross made
     smaller (less room inside), its outline goes out less far.
  -> ../32px/Stump_Token.png: 12 frames of 33x18 with a number: x01..x05 how many come out next, then the flash with
     x01..x05 when they come,
     then it breaks as the healer's does, along a bent crack (made here), when he dies.
Air_Token.piskel (32x32): a crossed eye for a tower that cannot shoot at the flying one near it.
  -> ../32px/Air_Token.png: 5 frames of 16x16: it appears pixel by pixel (backwards it dissolves), the last one is whole.
Slow.piskel (32x32): 0..5 snowflakes and what is left of them, 6..9 arrows that turn into snowflakes and melt.
  -> ../32px/Slow_Flakes.png (2 frames of 7x7) and ../32px/Slow_Arrows.png (4): one of each, the game scatters them.
"""
import base64, io, json, math, os
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "32px")


def load(name):
    raw = json.loads(json.load(open(os.path.join(HERE, name), encoding="utf-8"))["piskel"]["layers"][0])
    sheet = Image.open(io.BytesIO(base64.b64decode(raw["chunks"][0]["base64PNG"].split(",")[1]))).convert("RGBA")
    return [sheet.crop((i * 32, 0, i * 32 + 32, 32)) for i in range(raw["frameCount"])]


drawn, called = load("Heal_And_Call.piskel"), load("Heal_Aura_And_Flash.piskel")[0]
DIGITS = {"0": "111101101101111", "1": "110010010010111", "2": "111001111100111", "3": "111001011001111",
          "4": "101101111001001", "5": "111100111001111"}
WHITE = (255, 255, 255, 255)


def save(name, frames):
    w, h = frames[0].size
    out = Image.new("RGBA", (w * len(frames), h))
    for i, f in enumerate(frames):
        out.paste(f, (i * w, 0))
    out.save(os.path.join(OUT, name))
    print(name, out.size)


def token(im, count):
    """Placed as the Bud's (Bar_Bud.piskel): the token on the left, x and two digits up on its right."""
    out = Image.new("RGBA", (33, 18))
    out.paste(im.crop((7, 7, 25, 25)), (2, 0))
    if count is None:
        return out
    for x, y in ((20, 2), (22, 2), (21, 3), (20, 4), (22, 4)):
        out.putpixel((x, y), WHITE)
    for n, digit in enumerate("0" + str(count)):
        for k, on in enumerate(DIGITS[digit]):
            if on == "1":
                out.putpixel((24 + n * 4 + k % 3, 1 + k // 3), WHITE)
    return out


def broken(im, crack):
    """The healer's break (frames 1 and 2) for another token: the crack is bent, not straight."""
    out = im.copy()
    for y in range(32):
        for x in range(32):
            across, along = (x - y) / 2, (x + y - 31) / 2
            bend = -1.6 * math.sin(along * math.pi / 8)
            if abs(across - bend) < crack:
                out.putpixel((x, y), (0, 0, 0, 0))
    return out


def smaller(im, step):
    """The drawn cross without one line in the middle and one in each arm (7x7), and its outline going out again, only
    3 pixels far: close, further, in four parts, dots."""
    out = Image.new("RGBA", (15, 15))
    kept = [i for i in range(11, 21) if i not in (12, 15, 19)]
    cross = [(x + 4, y + 4) for y in range(7) for x in range(7) if im.getpixel((kept[x], kept[y]))[3]]
    for x, y in cross:
        out.putpixel((x, y), (255, 75, 75, 255))
    for y in range(15):
        for x in range(15):
            far = min(max(abs(x - a), abs(y - b)) for a, b in cross)
            corner = abs(abs(x - 7) - abs(y - 7)) < 2  # where the drawn outline comes apart
            inside = min(abs(x - 7), abs(y - 7)) == 0 and max(abs(x - 7), abs(y - 7)) < 3
            if step and not inside and far == (0, 1, 2, 2, 3)[step] and out.getpixel((x, y))[3] == 0:
                if step < 3 or (step == 3 and not corner) or (step == 4 and (x + y) % 2 == 0):
                    out.putpixel((x, y), (83, 11, 11, 255))
    return out


save("Heal_Token.png", [f.crop((7, 7, 25, 25)) for f in drawn[:3]])
save("Heal_Pulse.png", [smaller(drawn[3], i) for i in range(5)])
save("Stump_Token.png", [token(drawn[8], n) for n in range(1, 6)] + [token(called, n) for n in range(1, 6)]
     + [token(broken(called, c), None) for c in (0.9, 3.4)])

# In which order the pixels of every 4x4 square come: evenly spread, so half of them is every second pixel.
SPREAD = ((0, 8, 2, 10), (12, 4, 14, 6), (3, 11, 1, 9), (15, 7, 13, 5))


def dissolving(im, share):
    out = im.copy()
    for y in range(im.height):
        for x in range(im.width):
            if SPREAD[y % 4][x % 4] >= share * 16:
                out.putpixel((x, y), (0, 0, 0, 0))
    return out


eye = load("Air_Token.piskel")[0].crop((8, 8, 24, 24))
save("Air_Token.png", [dissolving(eye, share) for share in (0.125, 0.25, 0.5, 0.75, 1)])

cold = load("Slow.piskel")
save("Slow_Flakes.png", [cold[i].crop((5, 7, 12, 14)) for i in (0, 1)])
save("Slow_Arrows.png", [cold[i].crop((2, 24, 9, 31)) for i in (6, 7, 8, 9)])
