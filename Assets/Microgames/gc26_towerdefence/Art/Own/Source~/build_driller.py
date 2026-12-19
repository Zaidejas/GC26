"""
Builds the Driller's sheets from the drawings (run it in this folder: python -I build_driller.py).

Enemy_Driller.piskel (32x32): 0, 1 walking down and up, 2, 3 walking sideways (to the left), 4..9 death.
  -> ../32px/Enemy_Driller.png: the layout EnemyUnit reads: walking down, up, side (2 each), death down, up, side
     (6 each, the same drawing), then the digging frame.
Sign_Danger.piskel (32x32): 2 the Driller digging, 3, 4 the danger sign (0, 1 the same walking frames, not used).
  -> ../32px/Sign_Danger.png: the sign's two frames.
Tunnel.piskel (32x32): 0..4 the crack growing down through a tile, 5 the crack with red flowers, 6, 7 the open tunnel.
  -> ../32px/Tunnel.png: as drawn, side by side.
"""
import json, os, sys
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from piskel2png import layer_frames, write_png


def load(name):
    p = json.load(open(os.path.join(HERE, name), encoding="utf-8"))["piskel"]
    frames = layer_frames(json.loads(p["layers"][0]), p["width"], p["height"])
    return [frames[i] for i in sorted(frames)]


def save(name, frames):
    rows = [[px for f in frames for px in f[y]] for y in range(32)]
    write_png(os.path.join(HERE, "..", "32px", name), 32 * len(frames), 32, rows)


driller = load("Enemy_Driller.piskel")
walk, side, death = driller[0:2], driller[2:4], driller[4:10]
# Drawn lower than the rest: 3 pixels up, so its tentacles stay on the road.
side = [f[3:] + [[(0, 0, 0, 0)] * 32 for _ in range(3)] for f in side]
first = load("Sign_Danger.piskel")
dig = first[2]
save("Enemy_Driller.png", walk + walk + side + death * 3 + [dig])
save("Sign_Danger.png", first[3:5])
save("Tunnel.png", load("Tunnel.piskel"))
