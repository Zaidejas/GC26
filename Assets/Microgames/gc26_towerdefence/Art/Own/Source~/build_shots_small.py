"""Builds ../16px/Shot_Archer.png and ../16px/Shot_Frost.png from Shots_Archer_Frost.piskel (9 frames of 32x64).
Frame 0 is the arrow, pointing up; 1-4 the snowball turning in flight, 5 it falls apart, 6 the snow lies on the
ground, 7 it melts; 8 is empty. Every frame is cut to the 16x16 pixels around its middle.
Usage: python build_shots_small.py   (standard library only)
"""
import json, os, sys
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piskel2png as p

here = os.path.dirname(os.path.abspath(__file__))
S, LEFT, TOP = 16, 8, 24
doc = json.load(open(os.path.join(here, "Shots_Archer_Frost.piskel"), encoding="utf-8"))["piskel"]
layer = p.layer_frames(json.loads(doc["layers"][0]), 32, 64)
for name, numbers in (("Shot_Archer", [0]), ("Shot_Frost", range(1, 8))):
    rows = [[tuple(c) for i in numbers for c in layer[i][TOP + y][LEFT:LEFT + S]] for y in range(S)]
    p.write_png(os.path.join(here, "..", "16px", name + ".png"), len(rows[0]), S, rows)
    print(name, len(rows[0]), "x", S)
