"""Draws the HUD and menu icons of Colours (gc26_2048_classic).

Pure Python (no image libraries): white shapes on a transparent background, tinted in Unity.
Run from the game folder:  python Docs~/generate_icons.py
Writes 128x128 PNGs to Art/:
  gc26_2048_classic_UndoIcon.png     a plain arrow pointing left (back)
  gc26_2048_classic_NewGameIcon.png  a circular arrow (start over)
  gc26_2048_classic_PauseIcon.png    two bars
  gc26_2048_classic_ExitIcon.png     a door frame with an arrow going out to the left
  gc26_2048_classic_SettingsIcon.png a classic gear
  gc26_2048_classic_SoundOnIcon.png  headphones (sound on)
  gc26_2048_classic_SoundOffIcon.png the same headphones crossed out (sound off)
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
    path = os.path.normpath(os.path.join(ART, 'gc26_2048_classic_' + name + '.png'))
    with open(path, 'wb') as f:
        f.write(png(SIZE, SIZE, rows))
    print(path)


def main():
    write('UndoIcon', undo_icon())
    write('NewGameIcon', new_game_icon())
    write('PauseIcon', pause_icon())
    write('ExitIcon', exit_icon())
    write('SettingsIcon', settings_icon())
    write('SoundOnIcon', sound_on_icon())
    write('SoundOffIcon', sound_off_icon())


if __name__ == '__main__':
    main()
