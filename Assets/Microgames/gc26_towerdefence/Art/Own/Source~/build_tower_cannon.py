"""Builds ../32px/Tower_Cannon.png: 12 frames of 56x56 side by side, the platform's centre in the frame's centre.
The gun points up; the game turns the sprite itself smoothly towards the enemy.
Frames: 0 rest, 1-7 charge, 8 flash (the shot), 9-11 recoil: the rails jump back and return, the lights go out.
Drawn: Tower_Cannon.piskel (9 frames of 64x64); the recoil is made here from the drawn frames.
Usage: python build_tower_cannon.py   (standard library only)
"""
import json, os, sys
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piskel2png as p

here = os.path.dirname(os.path.abspath(__file__))
S, LEFT, TOP = 56, 4, 13  # the platform's centre is between pixels 31|32 and 40|41 of the drawing
NONE = (0, 0, 0, 0)
RECOIL = ((7, 3), (4, 2), (0, 1))  # (drawn frame that gives the lights, how many pixels the rails are back)
RAILS = {(x, y) for x in (29, 30, 33, 34) for y in range(15, 34)}

doc = json.load(open(os.path.join(here, "Tower_Cannon.piskel"), encoding="utf-8"))["piskel"]
frames = None
for raw in doc["layers"]:
    layer = json.loads(raw)
    fr = p.layer_frames(layer, 64, 64)
    frames = [fr[i] for i in range(len(fr))] if frames is None else \
        [[[p.over(frames[i][y][x], fr[i][y][x], layer.get("opacity", 1)) for x in range(64)]
          for y in range(64)] for i in range(len(fr))]

for lights, back in RECOIL:
    img = frames[lights]
    out = [list(r) for r in img]
    for x, y in RAILS:  # their lower end slides under the gun
        out[y][x] = img[y - back][x] if (x, y - back) in RAILS else NONE
    frames.append(out)

rows = [sum(([tuple(c) for c in f[TOP + y][LEFT:LEFT + S]] if TOP + y < 64 else [NONE] * S for f in frames), [])
        for y in range(S)]
p.write_png(os.path.join(here, "..", "32px", "Tower_Cannon.png"), S * len(frames), S, rows)
print(S * len(frames), "x", S)
