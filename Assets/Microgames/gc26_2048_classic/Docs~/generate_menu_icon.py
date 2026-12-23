"""Draws the GC26 menu icon of Colours (gc26_2048_classic), RULES.md "Иконка игры в меню".

Same picture as the Android launcher icon (Android~/res/drawable/ic_launcher.xml): four tiles of the
Basic Theme palette on the background colour. Pure Python, no image libraries.
Run from the game folder:  python Docs~/generate_menu_icon.py
Writes Resources/gc26_2048_classic/gc26_2048_classic_icon.png, 256x256.
"""
import os

from generate_icons import SS, png, rounded_rect

SIZE = 256
BACKGROUND = (0x23, 0x1C, 0x20)
TILES = [  # (x0, y0, colour), image coordinates
    (36, 36, (0xE3, 0xD6, 0xBF)),    # 2, chalk
    (135, 36, (0xAA, 0xBA, 0xAE)),   # 4, sea sage
    (36, 135, (0xB5, 0x72, 0x8A)),   # 64, thulian pink
    (135, 135, (0xC4, 0x45, 0x69)),  # 1024, berry
]
TILE = 85

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Resources', 'gc26_2048_classic')


def main():
    layers = [(rounded_rect(0, 0, SIZE, SIZE, 44), BACKGROUND)]
    layers += [(rounded_rect(x, y, x + TILE, y + TILE, 14), c) for x, y, c in TILES]
    rows = []
    for py in range(SIZE):
        row = []
        for px in range(SIZE):
            r = g = b = a = 0.0
            for shape, colour in layers:
                hits = sum(shape(px + (sx + 0.5) / SS, py + (sy + 0.5) / SS)
                           for sy in range(SS) for sx in range(SS)) / (SS * SS)
                if hits:  # "over" compositing, premultiplied
                    r, g, b = (colour[0] * hits + r * (1 - hits), colour[1] * hits + g * (1 - hits),
                               colour[2] * hits + b * (1 - hits))
                    a = hits + a * (1 - hits)
            row += [int(round(v / a)) if a else 0 for v in (r, g, b)] + [int(round(a * 255))]
        rows.append(row)
    os.makedirs(OUT, exist_ok=True)
    path = os.path.normpath(os.path.join(OUT, 'gc26_2048_classic_icon.png'))
    with open(path, 'wb') as f:
        f.write(png(SIZE, SIZE, rows))
    print(path)


if __name__ == '__main__':
    main()
