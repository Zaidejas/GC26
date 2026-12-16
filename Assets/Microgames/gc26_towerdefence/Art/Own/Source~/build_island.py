"""Builds ../32px/Island.png (10 frames of 32x32 in a row) from Island.piskel, without the black lines on the
walls: frames 6-9 (side walls under the corners, front wall) get the wall's own color there. The floor keeps its
black outline (frames 1-5).
Usage: python build_island.py   (standard library only)
"""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piskel2png as p

BLACK = (0, 0, 0, 255)
LIGHT, DARK = (139, 139, 139, 255), (123, 123, 123, 255)  # the side walls' stripes
here = os.path.dirname(os.path.abspath(__file__))
doc = json.load(open(os.path.join(here, "Island.piskel"), encoding="utf-8"))["piskel"]
assert len(doc["layers"]) == 1, "one layer expected"
layer = json.loads(doc["layers"][0])
fr = p.layer_frames(layer, 32, 32)
frames = [[[tuple(c) for c in row] for row in fr[i]] for i in range(layer["frameCount"])]
for f, even, odd in ((6, LIGHT, DARK), (7, LIGHT, DARK), (8, DARK, LIGHT), (9, DARK, DARK)):
    for row in frames[f]:
        for x in range(32):
            if row[x] == BLACK: row[x] = odd if x % 2 else even
rows = [sum((t[y] for t in frames), []) for y in range(32)]
p.write_png(os.path.join(here, "..", "32px", "Island.png"), 32 * len(frames), 32, rows)
print(len(frames), "frames")
