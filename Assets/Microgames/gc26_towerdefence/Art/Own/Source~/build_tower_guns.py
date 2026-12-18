"""Builds the guns that turn on top of a tower: ../32px/Tower_Cannon.png and ../32px/Tower_Sniper.png.
12 square frames side by side, the platform's centre in the frame's centre. The gun points up; the game turns
the sprite itself smoothly towards the enemy.
Frames: 0 rest, 1-7 charge, 8 flash (the shot), 9-11 recoil: the rails jump back and return, the lights go out
(the Cannon is discharged at once: its lights are dark, then come back to the rest).
Drawn: Tower_<Name>.piskel (9 frames of 64x64, up); the recoil is made here from the drawn frames.
Usage: python build_tower_guns.py   (standard library only)
"""
import json, os, sys
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piskel2png as p

here = os.path.dirname(os.path.abspath(__file__))
NONE = (0, 0, 0, 0)
# name: frame size, left and top of the frame in the drawing, columns and rows of the rails that jump back,
# recoil (drawn frame that gives the lights, how many pixels the rails are back, colours of the lights or None)
DARK = {(0x00, 0xA6, 0x9B): (0x00, 0x3D, 0x39), (0x2E, 0xFF, 0xF1): (0x00, 0x6A, 0x63)}
DIM = {(0x00, 0xA6, 0x9B): (0x00, 0x6A, 0x63), (0x2E, 0xFF, 0xF1): (0x00, 0xA6, 0x9B)}
GUNS = {
    "Cannon": (56, 4, 13, (29, 30, 33, 34), range(15, 34), ((0, 3, DARK), (0, 2, DARK), (0, 1, DIM))),
    "Sniper": (64, 0, 5, range(27, 37), range(5, 40), ((7, 4, None), (4, 2, None), (0, 1, None))),
}


def build(name, size, left, top, rail_columns, rail_rows, recoil):
    doc = json.load(open(os.path.join(here, f"Tower_{name}.piskel"), encoding="utf-8"))["piskel"]
    frames = None
    for raw in doc["layers"]:
        layer = json.loads(raw)
        fr = p.layer_frames(layer, 64, 64)
        frames = [fr[i] for i in range(len(fr))] if frames is None else \
            [[[p.over(frames[i][y][x], fr[i][y][x], layer.get("opacity", 1)) for x in range(64)]
              for y in range(64)] for i in range(len(fr))]

    rails = {(x, y) for x in rail_columns for y in rail_rows}
    for lights, back, colors in recoil:
        img = [[(*(colors or {}).get(tuple(c[:3]), tuple(c[:3])), c[3]) for c in row] for row in frames[lights]]
        out = [list(r) for r in img]
        for x, y in rails:  # their lower end slides under the gun
            out[y][x] = img[y - back][x] if (x, y - back) in rails else NONE
        frames.append(out)

    rows = [sum(([tuple(c) for c in f[top + y][left:left + size]] if top + y < 64 else [NONE] * size for f in frames), [])
            for y in range(size)]
    p.write_png(os.path.join(here, "..", "32px", f"Tower_{name}.png"), size * len(frames), size, rows)
    print(name, size * len(frames), "x", size)


for gun, settings in GUNS.items(): build(gun, *settings)
