"""Builds ../32px/Decor.png from Decor.piskel: map decorations, 5 frames of 32x48 side by side,
each moved down so its lowest pixel sits on the bottom row (the game stands them on that row).
Frames: 0 big fir, 1 two firs, 2 small fir, 3 lantern post (lantern on the left, post on the right), 4 stone.
Usage: python build_decor.py   (standard library only)
"""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piskel2png as p

here = os.path.dirname(os.path.abspath(__file__))
doc = json.load(open(os.path.join(here, "Decor.piskel"), encoding="utf-8"))["piskel"]
W, H = doc["width"], doc["height"]
merged = None
for raw in doc["layers"]:
    layer = json.loads(raw)
    fr = p.layer_frames(layer, W, H)
    fr = [fr[i] for i in range(len(fr))]
    if merged is None: merged = fr
    else:
        merged = [[[p.over(merged[i][y][x], fr[i][y][x], layer.get("opacity", 1)) for x in range(W)]
                   for y in range(H)] for i in range(len(fr))]

empty = (0, 0, 0, 0)
out = []
for img in merged:
    rows = [y for y in range(H) if any(c[3] for c in img[y])]
    shift = H - 1 - rows[-1] if rows else 0
    out.append([[empty] * W for _ in range(shift)] + img[:H - shift])
    cols = [x for x in range(W) if any(img[y][x][3] for y in range(H))]
    print("frame", len(out) - 1, "moved down", shift, "columns", cols[0], "..", cols[-1])
sheet = [sum((f[y] for f in out), []) for y in range(H)]
p.write_png(os.path.join(here, "..", "32px", "Decor.png"), W * len(out), H, sheet)
