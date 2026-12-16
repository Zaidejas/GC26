"""Pixel backdrops for the runner: skies, three parallax strips per timeline, the lava in the pits.
Timeline 1 (dinosaurs) uses the plain slot names, 2 and 3 add _era2 / _era3.
Writes Resources/gc26_timetraveler/Slots/: runner_bg_past|future, runner_layer_far|mid|near (+ _eraN), runner_pit.
Run:  python Tools~/world_backdrops.py      (needs Pillow, numpy). Same run -> same bytes.
"""
import math, os, random
import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
SLOTS = os.path.join(ROOT, "Resources", "gc26_timetraveler", "Slots")


def hexc(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def ramp(*h):
    return [hexc(x) for x in h]


def save(img, name):
    os.makedirs(SLOTS, exist_ok=True)
    img.save(os.path.join(SLOTS, name + ".png"))


# ---------- strips that tile sideways ----------

class Strip:
    """Draw past either edge: fold() wraps the overflow round, so the strip tiles."""
    PAD = 120

    def __init__(self, w, h, seed):
        self.w, self.h = w, h
        self.img = Image.new("RGBA", (w + 2 * self.PAD, h), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.img)
        self.r = random.Random(seed)

    def x(self, x):
        return x + self.PAD

    def ridge(self, base, amp, seed, cols, step=2, harmonics=(1, 2, 3, 5, 9, 17), depth=14):
        """A hill line that tiles; light rim on top, darker with depth, dithered between the tones."""
        r = random.Random(seed)
        ph = [(k, r.random() * 6.28, r.uniform(.5, 1) / (k ** .75)) for k in harmonics]
        n = sum(p[2] for p in ph)
        xs = (np.arange(self.w + 2 * self.PAD) - self.PAD) // step * step
        hs = sum(a * np.sin(2 * math.pi * k * xs / self.w + p) for k, p, a in ph) / n
        top = np.round((self.h - base - amp * hs) / step).astype(int) * step
        yy, xx = np.mgrid[0:self.h, 0:len(xs)]
        d = yy - top[None, :]
        j = ((xx + yy) % 2) * depth * .35 + 4 * np.sin((xx - self.PAD) * 2 * math.pi * 6 / self.w)
        tone = np.where(d < 2, 3, np.where(d + j < depth, 2, np.where(d + j < depth * 3.2, 1, 0)))
        a = np.array(self.img)
        pal = np.array(cols, dtype=np.uint8)
        m = d >= 0
        a[m] = pal[tone][m]
        self.img = Image.fromarray(a)
        self.d = ImageDraw.Draw(self.img)
        return lambda x: int(top[min(max(int(x) + self.PAD, 0), len(xs) - 1)])

    def spread(self, n, jitter=.6):
        s = self.w / n
        return [int(i * s + self.r.uniform(0, jitter) * s) for i in range(n)]

    def fold(self):
        p, w = self.PAD, self.w
        out = self.img.crop((p, 0, p + w, self.h))
        left, right = self.img.crop((0, 0, p, self.h)), self.img.crop((p + w, 0, w + 2 * p, self.h))
        under = Image.new("RGBA", out.size, (0, 0, 0, 0))
        under.alpha_composite(left, (w - p, 0))
        under.alpha_composite(right, (0, 0))
        under.alpha_composite(out)
        return under


def frond(d, x, y, ang, length, cols, droop=.035, leaf=6):
    """One palm / fern leaf: a bending rib with leaflets hanging off it."""
    px, py = x, y
    n = int(length)
    for i in range(n):
        t = i / n
        ang += droop * (1 if math.cos(ang) >= 0 else -1) * (.5 + t)
        nx, ny = px + math.cos(ang), py + math.sin(ang)
        if i % 2 == 0 and i > 2:
            l = leaf * math.sin(math.pi * min(1, t * .85 + .18))
            side = 1 if math.cos(ang) >= 0 else -1
            d.line([(nx, ny), (nx - side * l * .35, ny + l)], fill=cols[1])
            d.line([(nx, ny), (nx + side * l * .25, ny - l * .45)], fill=cols[2])
        d.line([(px, py), (nx, ny)], fill=cols[3] if t < .75 else cols[2])
        px, py = nx, ny


def crown(d, x, y, r, size, cols, n=9, leaf=6):
    for i in range(n):
        a = -math.pi * (i + .5) / n
        frond(d, x, y, a + r.uniform(-.12, .12), size * r.uniform(.8, 1.1), cols, leaf=leaf)


def palm(s, x, ground, height, trunk, leaves, size=26, leaf=7):
    """A tree fern: bent ringed trunk and a crown of fronds."""
    x = s.x(x)
    lean = s.r.uniform(-.18, .18)
    for i in range(height):
        t = i / height
        cx = x + math.sin(t * 1.6) * lean * height
        w = 4 - 2 * t + (2 if i < 4 else 0)
        y = ground - i
        s.d.line([(cx - w, y), (cx + w, y)], fill=trunk[0 if i % 6 == 0 else 1])
        s.d.point((cx - w, y), fill=trunk[2])
        s.d.point((cx - w + 1, y), fill=trunk[2])
    crown(s.d, cx, ground - height, s.r, size, leaves, leaf=leaf)


def araucaria(s, x, ground, height, cols):
    """The flat-topped conifer of every dinosaur picture: layered umbrellas."""
    x = s.x(x)
    s.d.rectangle([x - 2, ground - height, x + 2, ground], fill=cols[0])
    s.d.line([(x - 2, ground - height), (x - 2, ground)], fill=cols[1])
    for i in range(5):
        y = ground - height + i * 9
        w = [16, 25, 21, 15, 9][i]
        for k in range(5):
            s.d.line([(x - w + k * 3, y - k), (x + w - k * 3, y - k)], fill=cols[2 if k > 2 else 1])
        for k in range(-w, w, 3):
            s.d.line([(x + k, y), (x + k, y + s.r.randint(1, 4))], fill=cols[1])


def sauropod(s, x, ground, k, cols, flip=1):
    """A grazing long-neck, seen from far away."""
    x = s.x(x)
    P = lambda a, b: (x + flip * a * k, ground - b * k)

    def limb(pts, w0, w1, c):
        for (ax, ay), (bx, by), i in zip(pts, pts[1:], range(99)):
            n = 14
            for j in range(n + 1):
                t = j / n
                tt = (i + t) / (len(pts) - 1)
                w = (w0 + (w1 - w0) * tt) * k
                cx, cy = P(ax + (bx - ax) * t, ay + (by - ay) * t)
                s.d.ellipse([cx - w, cy - w, cx + w, cy + w], fill=c)
    for lx in (-9, 7):
        limb([(lx + 3, 14), (lx + 3, 0)], 2.6, 2, cols[0])
    limb([(-10, 20), (-24, 16), (-40, 8)], 6, .6, cols[1])
    limb([(-9, 20), (8, 21)], 8, 8, cols[1])
    limb([(9, 24), (19, 38), (25, 56)], 5.5, 2, cols[1])
    limb([(25, 57), (31, 55)], 2.6, 1.6, cols[1])
    for lx in (-9, 8):
        limb([(lx, 16), (lx, 0)], 3.2, 2.4, cols[1])
    limb([(-11, 25), (7, 26.5)], 2, 2, cols[2])
    limb([(8, 28), (17, 41), (23, 57)], 1.6, .8, cols[2])


def smoke(img, x, y, r, col, n=70, drift=.9):
    a = img.load()
    puffs = []
    for i in range(15):                              # a bent trail of growing puffs, dithered at the edges
        t = i / 14
        puffs.append((x + drift * n * t + math.sin(t * 8) * 5, y - n * t * .95, 3 + 10 * t + r.uniform(-1, 2)))
    for py in range(img.height):
        for px in range(img.width):
            d = min(math.hypot(px - cx, (py - cy) * 1.25) / w for cx, cy, w in puffs)
            if d < .62 or (d < 1 and (px + py) % 2 == 0):
                lit = min(math.hypot(px - cx + w * .35, (py - cy) * 1.25 + w * .4) / w for cx, cy, w in puffs) < .55
                a[px, py] = col[1] if lit else col[0]


def volcano(s, x, ground, w, h, cols, lava):
    x = s.x(x)
    crater = w * .13
    r = random.Random(w)
    for i in range(h):
        t = i / h                                   # 0 top, 1 bottom
        half = crater + (w / 2 - crater) * t ** 1.5
        y = ground - h + i
        l, rr = x - half + r.choice((0, 0, 1)), x + half
        s.d.line([(l, y), (rr, y)], fill=cols[1])
        s.d.line([(l, y), (x - half * .35 + math.sin(i * .35) * 3, y)], fill=cols[2])
        s.d.line([(l, y), (l + 2, y)], fill=cols[3])
        s.d.line([(x + half * .45 + math.sin(i * .5) * 4, y), (rr, y)], fill=cols[0])
    s.d.ellipse([x - crater, ground - h - 2, x + crater, ground - h + 3], fill=lava[1])
    s.d.ellipse([x - crater + 3, ground - h - 1, x + crater - 3, ground - h + 1], fill=lava[2])
    for k, (dx, ln) in enumerate(((-5, .62), (6, .42), (1, .8))):
        px = x + dx
        for i in range(int(h * ln)):
            px += r.choice((-1, 0, 0, 1)) + (dx * .035)
            c = lava[1] if i < h * ln * .5 else lava[0]
            s.d.line([(px, ground - h + i), (px + (2 if i < h * ln * .4 else 1), ground - h + i)], fill=c)
    smoke(s.img, x, ground - h - 4, r, (cols[2], cols[3]), n=min(70, int((ground - h) * 1.0) - 4))


# ---------- skies ----------

def sky(stops, sun=None, sun_cols=None, seed=1, stars=0, clouds=None, birds=None):
    """Banded sky with dithered edges, a disc, streaky clouds. 270 x 480, horizon about row 370."""
    W, H = 270, 480
    n = len(stops)
    a = np.zeros((H, W, 4), np.uint8)
    yy, xx = np.mgrid[0:H, 0:W]
    f = np.clip(yy / 385 * (n - 1), 0, n - 1 - 1e-6)
    i = f.astype(int)
    frac = f - i
    bayer = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16
    th = bayer[yy % 4, xx % 4]
    # Mostly flat bands; the dither only lives in the last third of each band.
    up = np.clip((frac - .62) / .38, 0, 1) > th + .02
    pal = np.array(ramp(*stops), np.uint8)
    a[:] = pal[np.minimum(i + up, n - 1)]
    img = Image.fromarray(a)
    d = ImageDraw.Draw(img)
    r = random.Random(seed)
    for _ in range(stars):
        x, y = r.randrange(W), int(r.random() ** 1.5 * 260)
        d.point((x, y), fill=hexc("#dff2ff") if r.random() < .5 else hexc("#7fa6d8"))
    if sun:
        x, y, rad = sun
        for k, c in enumerate(sun_cols):
            q = rad - k * rad * .13
            d.ellipse([x - q, y - q, x + q, y + q], fill=hexc(c))
    if clouds:
        for _ in range(9):
            x, y, w = r.randrange(-20, W), r.randrange(70, 330), r.randrange(40, 120)
            for k in range(r.randint(2, 4)):
                o, l = r.randint(-12, 12), w * (1 - k * .25)
                d.rectangle([x + o, y - k * 3, x + o + l, y - k * 3 + 2], fill=hexc(clouds[0 if k else 1]))
    if birds:
        for x, y, k in ((52, 118, 1.0), (84, 104, .7), (214, 168, .6)):
            c = hexc(birds)
            d.polygon([(x, y), (x - 13 * k, y - 6 * k), (x - 20 * k, y + 1 * k), (x - 9 * k, y - 1 * k), (x, y + 3 * k),
                       (x + 8 * k, y - 2 * k), (x + 19 * k, y - 1 * k), (x + 12 * k, y - 8 * k)], fill=c)
            d.polygon([(x - 2 * k, y + 1), (x + 3 * k, y + 8 * k), (x + 8 * k, y + 9 * k), (x + 2 * k, y + 1)], fill=c)
            d.line([(x + 3 * k, y + 7 * k), (x - 2 * k, y + 5 * k)], fill=c)
    return img


def cold(img):
    """The FUTURE: the same place as a cold blue night."""
    a = np.array(img).astype(float)
    l = (a[..., 0] * .35 + a[..., 1] * .45 + a[..., 2] * .2) / 255
    stops = np.array([[10, 14, 38], [18, 34, 72], [28, 72, 116], [64, 138, 170], [170, 226, 232]], float)
    f = np.clip(l * 1.15, 0, 1) * 4
    i = np.minimum(f.astype(int), 3)
    q = np.round((f - i) * 3) / 3
    a[..., :3] = stops[i] + (stops[i + 1] - stops[i]) * q[..., None]
    return Image.fromarray(a.astype(np.uint8))


def skies():
    past = sky(["#3d2848", "#5c3350", "#8a4554", "#bd6050", "#e08a55", "#f2b56b", "#f9d795"],
               sun=(192, 238, 34), sun_cols=["#f6c072", "#fbdc93", "#fff0bd"], seed=4,
               clouds=("#d9775a", "#f0a868"), birds="#4a2b44")
    save(past, "runner_bg_past")
    fut = sky(["#0d1230", "#131d44", "#1b2f5e", "#23477a", "#2f6a93", "#4a93ab", "#7cc3c4"],
              sun=(192, 150, 24), sun_cols=["#8fc4d6", "#c4ebee", "#ecfffb"], seed=4, stars=90,
              clouds=("#24507f", "#2f6a93"), birds="#0d1230")
    save(fut, "runner_bg_future")
    past2 = sky(["#2f5d86", "#3f7b9e", "#5b9cb4", "#82bcc4", "#add6cd", "#d6ebd2"],
                sun=(70, 130, 22), sun_cols=["#e3ecc4", "#fbf6d2"], seed=8, clouds=("#b9dcd6", "#e6f2e0"), birds=None)
    save(past2, "runner_bg_past_era2")
    past3 = sky(["#5a4668", "#7d5672", "#a86d76", "#cf8f7c", "#e8b78c", "#f5dcae"],
                sun=(200, 262, 28), sun_cols=["#f7d296", "#fff0c8"], seed=12, clouds=("#d9a088", "#efc6a0"))
    save(past3, "runner_bg_past_era3")
    for e in (2, 3):
        save(fut, f"runner_bg_future_era{e}")
    return past


# ---------- timeline 1: the age of dinosaurs ----------

def dinos():
    s = Strip(960, 230, 11)
    far = ramp("#6b3f57", "#80495a", "#965a5d", "#b87562")
    lava = ramp("#d9542f", "#ff9a3c", "#ffe28a", "#a0606a")
    s.ridge(70, 26, 3, ramp("#8d5460", "#9c5f62", "#ad6c64", "#c98a6c"), depth=20)
    volcano(s, 190, 205, 230, 150, far, lava)
    volcano(s, 700, 215, 150, 88, ramp("#7b4a5c", "#8d5460", "#a16362", "#c08069"), lava)
    g = s.ridge(38, 14, 5, ramp("#4f3a52", "#5b4254", "#6b4d57", "#8c6560"), depth=12)
    for x, k, f in ((60, .95, 1), (420, 1.25, -1), (500, .7, -1), (860, 1.05, 1)):
        sauropod(s, x, g(x) + 4, k, ramp("#402f48", "#4a364c", "#7d5a5c"), f)
    for x in (110, 150, 330, 360, 560, 610, 640, 790, 930):
        araucaria(s, x, g(x) + 3, s.r.randint(42, 64), ramp("#3a3346", "#453c4b", "#5c4f52"))
    save(s.fold(), "runner_layer_far")

    s = Strip(800, 210, 21)
    back = ramp("#1f4347", "#28534f", "#33655a", "#4b8064")
    trunk = ramp("#2a2b38", "#3b3640", "#5a4a4a")
    leaf = ramp("#1d4a44", "#265c4c", "#35754f", "#5c9a58")
    g = s.ridge(62, 12, 7, back, depth=18)
    for x in s.spread(9):
        palm(s, x, g(x) + 6, s.r.randint(70, 118), trunk, ramp("#1d3f44", "#24504c", "#2f6455", "#417a5c"), 28, 7)
    g = s.ridge(44, 8, 8, ramp("#173a3c", "#1f4a44", "#2a5d4b", "#478058"), depth=12)
    for x in s.spread(8, .7):
        palm(s, x, g(x) + 6, s.r.randint(44, 96), trunk, leaf, 32, 9)
    for x in s.spread(16):
        crown(s.d, s.x(x), g(x) + 4, s.r, s.r.randint(13, 20), leaf, n=7, leaf=6)
    s.ridge(26, 6, 9, ramp("#12302f", "#183b36", "#20493c", "#346548"), depth=10)
    save(s.fold(), "runner_layer_mid")

    s = Strip(640, 100, 31)
    near = ramp("#0f2b2b", "#163933", "#1f4d3c", "#347048")
    g = s.ridge(34, 6, 13, near, depth=9)
    for x in s.spread(17, .8):
        crown(s.d, s.x(x), g(x) + 5, s.r, s.r.randint(18, 30), near, n=8, leaf=8)
    for x in s.spread(7):                        # horsetails
        for k in range(3):
            xx, h = s.x(x) + k * 6, s.r.randint(22, 44)
            y = g(x) + 4
            for i in range(h):
                s.d.line([(xx - 1, y - i), (xx + 1, y - i)], fill=near[3] if i % 6 == 5 else near[2])
                if i % 6 == 5 and i < h - 3:
                    s.d.line([(xx - 5, y - i - 2), (xx - 2, y - i)], fill=near[2])
                    s.d.line([(xx + 5, y - i - 2), (xx + 2, y - i)], fill=near[2])
    s.ridge(22, 4, 14, near, depth=8)
    save(s.fold(), "runner_layer_near")


# ---------- timeline 2: the age of exploration ----------

def galleon(s, x, y, k, hull, sail):
    x = s.x(x)
    d = s.d
    P = lambda *p: [(x + a * k, y - b * k) for a, b in p]
    d.polygon(P((-26, 12), (-22, 0), (20, 0), (28, 10), (34, 12), (22, 12), (20, 8), (-14, 8), (-16, 14)), fill=hull[1])
    d.line(P((-22, 4), (23, 4)), fill=hull[2])
    for m, h in ((-13, 34), (2, 42), (15, 32)):
        d.line(P((m, 8), (m, h)), fill=hull[0], width=2)
        for j, (b, w) in enumerate(((h - 12, 7), (h - 25, 9))):
            if b < 11:
                continue
            d.polygon(P((m - w, b), (m - w + 2, b + 10), (m + w - 2, b + 10), (m + w + 2, b)), fill=sail[1])
            d.polygon(P((m - w, b), (m - w + 2, b + 10), (m - w + 6, b + 10), (m - w + 4, b)), fill=sail[2])
    d.polygon(P((2, 42), (2, 47), (12, 45)), fill=hexc("#b8503f"))


def exploration():
    s = Strip(960, 200, 41)
    s.ridge(84, 22, 42, ramp("#5f94a0", "#6ba2a8", "#79b0ae", "#9cc9ba"), depth=18, harmonics=(1, 2, 3, 7))
    sea = ramp("#2f6f8a", "#37809a", "#4593a6", "#a7dcd4")
    s.ridge(70, 0, 43, sea, depth=10)
    for i in range(170):
        x, y = s.r.randrange(960), s.r.randrange(134, 198)
        w = 2 + (y - 130) // 7
        s.d.rectangle([s.x(x), y, s.x(x) + w, y], fill=sea[3] if s.r.random() < .35 else sea[2])
    for x, y, k in ((150, 150, 1.5), (520, 142, .9), (790, 156, 1.8)):
        galleon(s, x, y, k, ramp("#3b2c38", "#5d4040", "#8d6448"), ramp("#b9b49c", "#e0d8b8", "#f7f1d8"))
    save(s.fold(), "runner_layer_far_era2")

    s = Strip(800, 190, 51)
    sand = ramp("#7d6a58", "#a38a66", "#c4a878", "#e4cd96")
    trunk = ramp("#4a3a3c", "#6b5046", "#92704f")
    g = s.ridge(56, 10, 52, ramp("#2d5f52", "#37705a", "#478663", "#6ea774"), depth=14)
    for x in s.spread(9):
        palm(s, x, g(x) + 6, s.r.randint(50, 105), trunk, ramp("#24564a", "#2f6b50", "#418457", "#74ad62"), 30, 8)
    s.ridge(30, 6, 53, sand, depth=10)
    save(s.fold(), "runner_layer_mid_era2")

    s = Strip(640, 80, 61)
    c = ramp("#274a44", "#33604c", "#477a52", "#78a360")
    g = s.ridge(28, 5, 62, c, depth=8)
    for x in s.spread(40, .9):
        for k in range(5):
            h = s.r.randint(10, 26)
            s.d.line([(s.x(x) + k * 2, g(x) + 3), (s.x(x) + k * 2 + s.r.randint(-5, 6), g(x) - h)], fill=c[s.r.choice((2, 3))], width=1 + k % 2)
    s.ridge(18, 3, 63, c, depth=8)
    save(s.fold(), "runner_layer_near_era2")


# ---------- timeline 3: the renaissance ----------

def house(s, x, g, w, h, wall, roof, r):
    x = s.x(x)
    s.d.rectangle([x, g - h, x + w, g], fill=wall[1])
    s.d.rectangle([x, g - h, x + max(2, w // 5), g], fill=wall[2])
    s.d.polygon([(x - 2, g - h), (x + w + 2, g - h), (x + w - 3, g - h - w * .3), (x + 3, g - h - w * .3)], fill=roof[1])
    s.d.line([(x - 2, g - h), (x + w + 2, g - h)], fill=roof[0])
    for yy in range(int(g - h + 6), int(g - 6), 11):
        for xx in range(int(x + 4), int(x + w - 3), 8):
            s.d.rectangle([xx, yy, xx + 2, yy + 4], fill=hexc("#ffd98a") if r.random() < .25 else wall[0])


def cypress(s, x, g, h, c):
    x = s.x(x)
    for i in range(h):
        w = 1 + 5 * math.sin(math.pi * min(1, (i / h) ** .6 * .93 + .02))
        s.d.line([(x - w, g - h + i), (x + w, g - h + i)], fill=c[1 + (i + int(w)) % 2])
        s.d.line([(x - w, g - h + i), (x - w + 1, g - h + i)], fill=c[3])


def renaissance():
    s = Strip(960, 210, 71)
    s.ridge(86, 24, 72, ramp("#96707c", "#a67d80", "#b88b86", "#d3a994"), depth=20, harmonics=(1, 2, 3, 6))
    g = s.ridge(58, 14, 73, ramp("#7a6470", "#877074", "#968077", "#b39c84"), depth=16, harmonics=(1, 2, 4))
    wall, roof = ramp("#7a5a62", "#b98d7c", "#d8ae90"), ramp("#7d4248", "#a3584d", "#c9785a")
    for x in range(250, 520, 17):
        house(s, x + s.r.randint(-3, 3), g(x) + 6, s.r.randint(14, 24), s.r.randint(20, 44), wall, roof, s.r)
    x, y = s.x(385), g(385) - 30                    # the great dome
    s.d.rectangle([x - 30, y - 8, x + 30, y + 34], fill=wall[1])
    s.d.rectangle([x - 30, y - 8, x - 22, y + 34], fill=wall[2])
    for i in range(38):
        w = 28 * math.sqrt(max(0, 1 - ((38 - i) / 40) ** 2.4))
        s.d.line([(x - w, y - 46 + i), (x + w, y - 46 + i)], fill=roof[1])
        s.d.line([(x - w, y - 46 + i), (x - w * .55, y - 46 + i)], fill=roof[2])
        for k in (-.35, .1, .55):
            s.d.point((x + w * k, y - 46 + i), fill=wall[2])
    s.d.rectangle([x - 4, y - 58, x + 4, y - 45], fill=wall[2])
    s.d.polygon([(x - 5, y - 58), (x + 5, y - 58), (x, y - 68)], fill=roof[1])
    s.d.rectangle([x + 46, y - 50, x + 58, y + 34], fill=wall[2])      # the bell tower
    s.d.rectangle([x + 54, y - 50, x + 58, y + 34], fill=wall[0])
    for k in (-42, -22, -2):
        s.d.rectangle([x + 50, y + k, x + 53, y + k + 9], fill=wall[0])
    s.d.rectangle([x + 44, y - 53, x + 60, y - 50], fill=wall[1])
    for x in (80, 100, 200, 610, 660, 850, 872):
        cypress(s, x, g(x) + 4, s.r.randint(26, 40), ramp("#4e5156", "#58605c", "#647060", "#82906c"))
    save(s.fold(), "runner_layer_far_era3")

    s = Strip(800, 200, 81)
    c = ramp("#3c4f3e", "#4a6045", "#5e774c", "#8a9b5c")
    g = s.ridge(54, 12, 82, c, depth=16)
    wall, roof = ramp("#5a3f48", "#a87862", "#cf9d78"), ramp("#6b3038", "#8f4740", "#b5654c")
    for x in (40, 95, 310, 372, 600):
        house(s, x, g(x) + 10, s.r.randint(34, 50), s.r.randint(52, 84), wall, roof, s.r)
    for x in (10, 160, 190, 230, 285, 440, 480, 520, 570, 690, 730, 770):
        cypress(s, x, g(x) + 6, s.r.randint(56, 110), ramp("#24382f", "#2d4637", "#38553c", "#5d7a48"))
    s.ridge(28, 6, 83, ramp("#2c4034", "#37503a", "#486641", "#728a52"), depth=10)
    save(s.fold(), "runner_layer_mid_era3")

    s = Strip(640, 80, 91)
    c = ramp("#22362e", "#2d4836", "#3d5f3e", "#66854a")
    s.ridge(34, 7, 92, c, depth=10, harmonics=(5, 9, 17, 31))
    for x in s.spread(30):
        s.d.rectangle([s.x(x), s.r.randint(48, 62), s.x(x) + 1, 63], fill=hexc(s.r.choice(("#d98a6a", "#e6c16e", "#c96a6a"))))
    save(s.fold(), "runner_layer_near_era3")


def pit():
    """Seen only through gaps in the ground: a dark cleft with lava at the bottom. 256 x 224, tiles sideways."""
    W, H = 256, 224
    rock = ramp("#130e1a", "#1c141f", "#2a1b25", "#3a2429")
    lava = ramp("#8f2a22", "#d9482a", "#ff8a35", "#ffd873")
    img = Image.new("RGBA", (W, H), rock[1])
    a = img.load()
    for y in range(H):
        for x in range(W):
            n = math.sin(x * 2 * math.pi * 5 / W + y * .13) + math.sin(x * 2 * math.pi * 11 / W - y * .21) * .7
            c = rock[2] if n > .9 else rock[0] if n < -1 else rock[1]
            glow = (y - 62) / 26 + n * .12
            if y < 90 and glow > .35 and (glow > .75 or (x + y) % 2 == 0):
                c = hexc("#4d2226") if glow < .8 else hexc("#6e2a26")
            level = 88 + round(1.5 * math.sin(x * 2 * math.pi * 4 / W))
            if y >= level:
                m = math.sin(x * 2 * math.pi * 3 / W + y * .5) + math.sin(x * 2 * math.pi * 7 / W - y * .33)
                c = lava[3] if y < level + 2 else lava[2] if m > .4 else lava[1] if m > -.9 else lava[0]
            a[x, y] = c
    save(img, "runner_pit")


if __name__ == "__main__":
    skies(); dinos(); exploration(); renaissance(); pit()
    print("backdrops written to", SLOTS)
