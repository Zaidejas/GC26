"""Builds ../32px/Shot_Sniper.png (8 frames of 32x32) from Shot_Sniper.piskel.
0 the bullet alone (the two rows at the top of drawn frame 1, moved to the middle), 1-3 the trail of rings and how it
falls apart (drawn frames 2-4; they repeat every 32 pixels, so the game lays them end to end), 4-7 the mark on the
target: closing in (5, 6, 7) and its light blink (8).
Usage: python build_shot_sniper.py   (standard library only)
"""
import json, os, sys
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piskel2png as p

here = os.path.dirname(os.path.abspath(__file__))
S, NONE = 32, (0, 0, 0, 0)
doc = json.load(open(os.path.join(here, "Shot_Sniper.piskel"), encoding="utf-8"))["piskel"]
layer = p.layer_frames(json.loads(doc["layers"][0]), S, S)
frames = [[[tuple(c) for c in row] for row in layer[i]] for i in range(8)]
bullet = [[NONE] * S for _ in range(S)]
bullet[15], bullet[16] = frames[0][1], frames[0][2]
frames[0] = bullet
rows = [sum((f[y] for f in frames), []) for y in range(S)]
p.write_png(os.path.join(here, "..", "32px", "Shot_Sniper.png"), S * 8, S, rows)
print(S * 8, "x", S)
