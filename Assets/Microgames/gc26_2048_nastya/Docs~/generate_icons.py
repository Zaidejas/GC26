"""Draws the HUD and menu icons of Colours (gc26_2048_nastya).

Pure Python (no image libraries): white shapes on a transparent background, tinted in Unity.
Run from the game folder:  python Docs~/generate_icons.py
Writes 128x128 PNGs to Art/:
  gc26_2048_nastya_UndoIcon.png     a plain arrow pointing left (back)
  gc26_2048_nastya_NewGameIcon.png  a circular arrow (start over)
  gc26_2048_nastya_PauseIcon.png    two bars
  gc26_2048_nastya_ExitIcon.png     a door frame with an arrow going out to the left
  gc26_2048_nastya_SettingsIcon.png a classic gear
  gc26_2048_nastya_SoundOnIcon.png  headphones (sound on)
  gc26_2048_nastya_SoundOffIcon.png the same headphones crossed out (sound off)
  gc26_2048_nastya_Sign<Name>.png   the 12 zodiac signs for the Zodiac level (Aries ... Pisces)
Only the signs:  python Docs~/generate_icons.py signs
"""
import math
import os
import struct
import zlib

SIZE = 128
SS = 4          # supersampling per axis, for smooth edges
W = 13.0        # stroke width of every icon
C = SIZE / 2

ART = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Art')


# ---------- shapes: (x, y) -> inside?  Math axes: y goes up. ----------

def segment(ax, ay, bx, by, width=W):
    """A stroke with round ends from A to B."""
    def inside(x, y):
        dx, dy = bx - ax, by - ay
        t = max(0.0, min(1.0, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy)))
        return math.hypot(x - ax - t * dx, y - ay - t * dy) <= width / 2
    return inside


def triangle(p1, p2, p3):
    def side(a, b, p):
        return (b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0])

    def inside(x, y):
        d = (side(p1, p2, (x, y)), side(p2, p3, (x, y)), side(p3, p1, (x, y)))
        return not (min(d) < 0 < max(d))
    return inside


def rounded_rect(x0, y0, x1, y1, r):
    def inside(x, y):
        cx = min(max(x, x0 + r), x1 - r)
        cy = min(max(y, y0 + r), y1 - r)
        return x0 <= x <= x1 and y0 <= y <= y1 and math.hypot(x - cx, y - cy) <= r
    return inside


def arc(r, a_from, a_to):
    """A stroke along a circle around the center, counter-clockwise from a_from to a_to degrees."""
    def inside(x, y):
        dx, dy = x - C, y - C
        if abs(math.hypot(dx, dy) - r) > W / 2:
            return False
        a = math.degrees(math.atan2(dy, dx)) % 360.0
        if a < a_from:
            a += 360.0
        return a_from <= a <= a_to
    return inside


def union(*shapes):
    return lambda x, y: any(s(x, y) for s in shapes)


# ---------- strokes for the zodiac signs: points in 0..1, y up ----------

def path(*points):
    """A stroke through the points (0..1 coordinates), round joints and ends."""
    pts = [(px * SIZE, py * SIZE) for px, py in points]
    segs = list(zip(pts, pts[1:]))
    boxes = [(min(a[0], b[0]) - W, max(a[0], b[0]) + W, min(a[1], b[1]) - W, max(a[1], b[1]) + W) for a, b in segs]

    def inside(x, y):
        for (a, b), (x0, x1, y0, y1) in zip(segs, boxes):
            if x0 <= x <= x1 and y0 <= y <= y1 and segment(a[0], a[1], b[0], b[1])(x, y):
                return True
        return False
    return inside


def curve(p0, p1, p2, p3, n=24):
    """A cubic Bezier curve as a list of points, for path()."""
    out = []
    for i in range(n + 1):
        t = i / n
        u = 1 - t
        out.append((u ** 3 * p0[0] + 3 * u * u * t * p1[0] + 3 * u * t * t * p2[0] + t ** 3 * p3[0],
                    u ** 3 * p0[1] + 3 * u * u * t * p1[1] + 3 * u * t * t * p2[1] + t ** 3 * p3[1]))
    return out


def ring(cx, cy, r, a_from=0.0, a_to=360.0, n=36):
    """Points along a circle (0..1 coordinates), counter-clockwise from a_from to a_to degrees."""
    return [(cx + r * math.cos(math.radians(a_from + (a_to - a_from) * i / n)),
             cy + r * math.sin(math.radians(a_from + (a_to - a_from) * i / n))) for i in range(n + 1)]


def strokes(*point_lists):
    return union(*(path(*p) for p in point_lists))


def hump_legs(last_leg_bottom):
    """The 'm' shared by Virgo and Scorpio: three legs joined by two arches."""
    return [[(0.16, 0.22), (0.16, 0.70)],
            ring(0.28, 0.62, 0.12, 180.0, 0.0),
            [(0.40, 0.62), (0.40, 0.22)],
            ring(0.52, 0.62, 0.12, 180.0, 0.0),
            [(0.64, 0.62), (0.64, last_leg_bottom)]]


SIGNS = {
    # 2 = Aries ... 4096 = Pisces (Levels2048.Signs)
    'Aries': lambda: strokes([(0.50, 0.16), (0.50, 0.58)],
                             ring(0.33, 0.62, 0.17, 0.0, 215.0), ring(0.67, 0.62, 0.17, -35.0, 180.0)),
    'Taurus': lambda: strokes(ring(0.50, 0.36, 0.20), ring(0.50, 0.86, 0.30, 200.0, 340.0)),
    'Gemini': lambda: strokes(curve((0.18, 0.84), (0.40, 0.72), (0.60, 0.72), (0.82, 0.84)),
                              curve((0.18, 0.16), (0.40, 0.28), (0.60, 0.28), (0.82, 0.16)),
                              [(0.37, 0.76), (0.37, 0.24)], [(0.63, 0.76), (0.63, 0.24)]),
    'Cancer': lambda: strokes(ring(0.30, 0.62, 0.11), ring(0.70, 0.38, 0.11),
                              curve((0.30, 0.73), (0.50, 0.86), (0.76, 0.84), (0.87, 0.66)),
                              curve((0.70, 0.27), (0.50, 0.14), (0.24, 0.16), (0.13, 0.34))),
    'Leo': lambda: strokes(ring(0.30, 0.32, 0.12),
                           [(0.40, 0.39)] + curve((0.40, 0.39), (0.24, 0.66), (0.38, 0.88), (0.58, 0.86))[1:]
                           + curve((0.58, 0.86), (0.80, 0.84), (0.80, 0.56), (0.66, 0.38))[1:]
                           + curve((0.66, 0.38), (0.55, 0.22), (0.70, 0.12), (0.86, 0.20))[1:]),
    'Virgo': lambda: strokes(*hump_legs(0.36),
                             curve((0.64, 0.36), (0.64, 0.62), (0.92, 0.50), (0.80, 0.30))
                             + curve((0.80, 0.30), (0.74, 0.20), (0.64, 0.14), (0.54, 0.10))[1:]),
    'Libra': lambda: strokes([(0.14, 0.24), (0.86, 0.24)],
                             [(0.14, 0.44), (0.37, 0.44)] + ring(0.50, 0.54, 0.165, 218.0, -38.0)
                             + [(0.86, 0.44)]),
    'Scorpio': lambda: strokes(*hump_legs(0.30),
                               [(0.64, 0.30), (0.70, 0.22), (0.88, 0.22)],
                               [(0.79, 0.31), (0.88, 0.22), (0.79, 0.13)]),
    'Sagittarius': lambda: strokes([(0.18, 0.18), (0.82, 0.82)],
                                   [(0.52, 0.82), (0.82, 0.82), (0.82, 0.52)],
                                   [(0.30, 0.52), (0.50, 0.32)]),
    'Capricorn': lambda: strokes([(0.12, 0.74), (0.28, 0.26), (0.42, 0.70)]
                                 + curve((0.42, 0.70), (0.52, 0.92), (0.64, 0.66), (0.60, 0.40))[1:],
                                 ring(0.71, 0.32, 0.12),
                                 curve((0.62, 0.24), (0.56, 0.10), (0.44, 0.08), (0.36, 0.14))),
    'Aquarius': lambda: strokes([(0.12, 0.56), (0.27, 0.68), (0.42, 0.56), (0.57, 0.68), (0.72, 0.56), (0.88, 0.68)],
                                [(0.12, 0.32), (0.27, 0.44), (0.42, 0.32), (0.57, 0.44), (0.72, 0.32), (0.88, 0.44)]),
    'Pisces': lambda: strokes(ring(-0.02, 0.50, 0.36, -52.0, 52.0), ring(1.02, 0.50, 0.36, 128.0, 232.0),
                              [(0.26, 0.50), (0.74, 0.50)]),
}


# ---------- icons ----------

def undo_icon():
    # A plain arrow pointing left: a shaft and a solid head.
    tip, head_back, half = 20.0, 56.0, 30.0
    return union(segment(head_back - 4, C, 108, C),
                 triangle((tip, C), (head_back, C + half), (head_back, C - half)))


def new_game_icon():
    # A circular arrow turning counter-clockwise; the gap is at the top-left, the head at the top points left.
    r, head_len, head_half = 38.0, 26.0, 15.0
    bx, by = C, C + r
    return union(arc(r, 150.0, 450.0),
                 triangle((bx, by + head_half), (bx, by - head_half), (bx - head_len, by)))


def pause_icon():
    return union(rounded_rect(34, 24, 56, 104, 6), rounded_rect(72, 24, 94, 104, 6))


def exit_icon():
    # The door frame on the right, open on the left where the arrow leaves through it.
    left, right, top, bottom = 58.0, 106.0, 108.0, 20.0
    frame = union(
        segment(left, top, right, top), segment(right, top, right, bottom), segment(right, bottom, left, bottom),
        segment(left, top, left, 86), segment(left, bottom, left, 42))
    # The arrow goes out of the door to the left.
    tip, head_back, half = 14.0, 40.0, 20.0
    arrow = union(segment(head_back - 4, C, 88, C),
                  triangle((tip, C), (head_back, C + half), (head_back, C - half)))
    return union(frame, arrow)


def settings_icon():
    # A classic gear: eight slightly tapered teeth around a ring with a round hole.
    body, tip, hole, teeth = 38.0, 56.0, 16.0, 8

    def inside(x, y):
        dx, dy = x - C, y - C
        r = math.hypot(dx, dy)
        if r <= hole or r > tip:
            return False
        if r <= body:
            return True
        step = 2 * math.pi / teeth
        a = math.atan2(dy, dx)
        off = (a + step / 2) % step - step / 2          # angle to the nearest tooth axis
        half_width = 11.0 - (r - body) * 0.2             # teeth narrow towards the tip
        return abs(r * math.sin(off)) <= half_width
    return inside


def headphones():
    # A headband arc over the top and a rounded ear cup on each side.
    band = arc(40.0, 0.0, 180.0)
    left = union(segment(C - 40, C, C - 40, 52), rounded_rect(C - 50, 22, C - 28, 70, 9))
    right = union(segment(C + 40, C, C + 40, 52), rounded_rect(C + 28, 22, C + 50, 70, 9))
    return union(band, left, right)


def sound_on_icon():
    return headphones()


def sound_off_icon():
    # The headphones with a gap cut around a diagonal slash from the top-left to the bottom-right.
    a, b = (16.0, 112.0), (112.0, 16.0)
    slash = segment(a[0], a[1], b[0], b[1])
    gap = segment(a[0], a[1], b[0], b[1], width=W * 2.6)
    phones = headphones()
    return lambda x, y: slash(x, y) or (phones(x, y) and not gap(x, y))


# ---------- output ----------

def coverage(shape, px, py):
    hits = 0
    for sy in range(SS):
        for sx in range(SS):
            # Image rows go top to bottom; math y goes up.
            if shape(px + (sx + 0.5) / SS, SIZE - (py + (sy + 0.5) / SS)):
                hits += 1
    return hits / (SS * SS)


def png(width, height, rows):
    def chunk(kind, data):
        c = struct.pack('>I', len(data)) + kind + data
        return c + struct.pack('>I', zlib.crc32(kind + data) & 0xFFFFFFFF)
    raw = b''.join(b'\x00' + bytes(r) for r in rows)
    return (b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', width, height, 8, 6, 0, 0, 0))
            + chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b''))


def write(name, shape):
    rows = []
    for py in range(SIZE):
        row = []
        for px in range(SIZE):
            row += [255, 255, 255, int(round(coverage(shape, px, py) * 255))]
        rows.append(row)
    path = os.path.normpath(os.path.join(ART, 'gc26_2048_nastya_' + name + '.png'))
    with open(path, 'wb') as f:
        f.write(png(SIZE, SIZE, rows))
    print(path)


def main():
    import sys
    if sys.argv[1:] == ['signs']:  # only the zodiac signs
        for name, shape in SIGNS.items():
            write('Sign' + name, shape())
        return
    for name, shape in SIGNS.items():
        write('Sign' + name, shape())
    write('UndoIcon', undo_icon())
    write('NewGameIcon', new_game_icon())
    write('PauseIcon', pause_icon())
    write('ExitIcon', exit_icon())
    write('SettingsIcon', settings_icon())
    write('SoundOnIcon', sound_on_icon())
    write('SoundOffIcon', sound_off_icon())


if __name__ == '__main__':
    main()
