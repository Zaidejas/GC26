"""Builds ../32px/Void.png from Void.piskel (two 32x32 frames, black and almost black): a 64x64 checker that the
game repeats behind the tutorial island. The lighter frame is at the bottom left and top right, so it carries on
the island's checker (lighter void where the island would be white).
Usage: python build_void.py   (standard library only)
"""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piskel2png as p

here = os.path.dirname(os.path.abspath(__file__))
doc = json.load(open(os.path.join(here, "Void.piskel"), encoding="utf-8"))["piskel"]
assert len(doc["layers"]) == 1, "one layer expected"
fr = p.layer_frames(json.loads(doc["layers"][0]), 32, 32)
for i in (0, 1):
    print(i, "colors:", sorted({tuple(c) for row in fr[i] for c in row}))
dark, light = sorted((fr[0], fr[1]), key=lambda f: sum(sum(c[:3]) for row in f for c in row))
rows = [list(dark[y]) + list(light[y]) for y in range(32)] + [list(light[y]) + list(dark[y]) for y in range(32)]
p.write_png(os.path.join(here, "..", "32px", "Void.png"), 64, 64, rows)
