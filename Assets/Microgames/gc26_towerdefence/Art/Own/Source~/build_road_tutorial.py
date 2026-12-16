"""Builds ../32px/Road_Tutorial.png (the tutorial's road) from Road_Tutorial.piskel: frame 0 straight,
frame 1 a corner joining the top and the right side.
The game wants 3 straight tiles and 2 corners joining the bottom and the right side (like Road_01). This road has
no variants, so the same tile is repeated, and the corner is mirrored top to bottom.
Usage: python build_road_tutorial.py   (standard library only)
"""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piskel2png as p

here = os.path.dirname(os.path.abspath(__file__))
doc = json.load(open(os.path.join(here, "Road_Tutorial.piskel"), encoding="utf-8"))["piskel"]
assert len(doc["layers"]) == 1, "one layer expected"
fr = p.layer_frames(json.loads(doc["layers"][0]), 32, 32)
straight, corner = fr[0], fr[1][::-1]
tiles = [straight] * 3 + [corner] * 2
rows = [sum((list(t[y]) for t in tiles), []) for y in range(32)]
p.write_png(os.path.join(here, "..", "32px", "Road_Tutorial.png"), 32 * len(tiles), 32, rows)
print(len(tiles), "tiles")
