"""Builds ../32px/Mountain.png (13 frames of 32x32 in a row) from Mountain.piskel, for Level 3.1: frames 0-7 as drawn,
without the black lines down both sides of the wall's blocks (3, 5-7). Five frames are added for the mountain on wide
screens, all with a black line along the mountain's edge: its slanted side in the stripes of the island's side walls
(build_island.py): 8 whole, 10 its lower end cut off, 11 its upper end running out into the dark ground; and 9 the dark
ground with the upper right corner cut off. 12 is for upright screens: the same stripes without a line, above the corners.
Usage: python build_mountain.py   (standard library only)
"""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piskel2png as p

WALL, LIGHT, DARK = (123, 123, 123, 255), (139, 139, 139, 255), (123, 123, 123, 255)
here = os.path.dirname(os.path.abspath(__file__))
doc = json.load(open(os.path.join(here, "Mountain.piskel"), encoding="utf-8"))["piskel"]
assert len(doc["layers"]) == 1, "one layer expected"
layer = json.loads(doc["layers"][0])
fr = p.layer_frames(layer, 32, 32)
frames = [[[tuple(c) for c in row] for row in fr[i]] for i in range(layer["frameCount"])]
for f in (3, 5, 6, 7):
    for row in frames[f]: row[0] = row[31] = WALL
GROUND, BLACK, CLEAR = (211, 211, 211, 255), (0, 0, 0, 255), (0, 0, 0, 0)
def stripe(x): return DARK if x % 2 else LIGHT
def tile(color): return [[color(x, y) for x in range(32)] for y in range(32)]
frames.append(tile(lambda x, y: BLACK if x == 31 else stripe(x)))
# Slanted lines are two pixels thick: one looks thinner than a straight line.
frames.append(tile(lambda x, y: CLEAR if x > y else BLACK if x > y - 2 else GROUND))
frames.append(tile(lambda x, y: CLEAR if x + y > 31 else BLACK if x + y > 29 else stripe(x)))
frames.append(tile(lambda x, y: BLACK if x == 31 else GROUND if x + y < 31 else stripe(x)))
frames.append(tile(lambda x, y: stripe(x)))
rows = [sum((t[y] for t in frames), []) for y in range(32)]
p.write_png(os.path.join(here, "..", "32px", "Mountain.png"), 32 * len(frames), 32, rows)
print(len(frames), "frames")
