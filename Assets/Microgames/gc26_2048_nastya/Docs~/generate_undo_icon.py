"""Draws the Undo icon of Colours (gc26_2048_nastya): a circular arrow turning counter-clockwise.

Pure Python (no image libraries): white shape on a transparent background, tinted in Unity.
Run from the game folder:  python Docs~/generate_undo_icon.py
Writes Art/gc26_2048_nastya_UndoIcon.png (128x128).
"""
import math
import os
import struct
import zlib

SIZE = 128
SS = 4                      # supersampling per axis, for smooth edges
CX = CY = SIZE / 2
R = 38.0                    # arc radius (center of the stroke)
W = 13.0                    # stroke width
ARC_FROM, ARC_TO = 150.0, 450.0   # degrees, counter-clockwise; the gap is at the top-left
HEAD_AT = 90.0              # the arrowhead sits at the top...
HEAD_LEN = 26.0             # ...and points left, along the counter-clockwise direction
HEAD_HALF = 15.0

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Art', 'gc26_2048_nastya_UndoIcon.png')


def on_arc(x, y):
    dx, dy = x - CX, y - CY
    r = math.hypot(dx, dy)
    if abs(r - R) > W / 2:
        return False
    a = math.degrees(math.atan2(dy, dx)) % 360.0
    if a < ARC_FROM:
        a += 360.0
    return ARC_FROM <= a <= ARC_TO


def on_head(x, y):
    # Triangle: the base crosses the stroke at HEAD_AT, the tip goes along the tangent (counter-clockwise).
    t = math.radians(HEAD_AT)
    bx, by = CX + R * math.cos(t), CY + R * math.sin(t)
    nx, ny = math.cos(t), math.sin(t)          # outward
    tx, ty = -math.sin(t), math.cos(t)         # counter-clockwise tangent
    p1 = (bx + nx * HEAD_HALF, by + ny * HEAD_HALF)
    p2 = (bx - nx * HEAD_HALF, by - ny * HEAD_HALF)
    p3 = (bx + tx * HEAD_LEN, by + ty * HEAD_LEN)

    def side(a, b, p):
        return (b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0])

    d1, d2, d3 = side(p1, p2, (x, y)), side(p2, p3, (x, y)), side(p3, p1, (x, y))
    has_neg = d1 < 0 or d2 < 0 or d3 < 0
    has_pos = d1 > 0 or d2 > 0 or d3 > 0
    return not (has_neg and has_pos)


def coverage(px, py):
    hits = 0
    for sy in range(SS):
        for sx in range(SS):
            # Image rows go top to bottom; math y goes up.
            x = px + (sx + 0.5) / SS
            y = SIZE - (py + (sy + 0.5) / SS)
            if on_arc(x, y) or on_head(x, y):
                hits += 1
    return hits / (SS * SS)


def png(width, height, rows):
    def chunk(kind, data):
        c = struct.pack('>I', len(data)) + kind + data
        return c + struct.pack('>I', zlib.crc32(kind + data) & 0xFFFFFFFF)
    raw = b''.join(b'\x00' + bytes(r) for r in rows)
    return (b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', width, height, 8, 6, 0, 0, 0))
            + chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b''))


def main():
    rows = []
    for py in range(SIZE):
        row = []
        for px in range(SIZE):
            a = int(round(coverage(px, py) * 255))
            row += [255, 255, 255, a]
        rows.append(row)
    with open(OUT, 'wb') as f:
        f.write(png(SIZE, SIZE, rows))
    print(os.path.normpath(OUT))


if __name__ == '__main__':
    main()
