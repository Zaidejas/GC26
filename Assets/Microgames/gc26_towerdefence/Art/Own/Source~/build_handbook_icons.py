"""Builds ../16px/Handbook_Icons.png (7 frames of 16x16): towers, enemies, bonuses, map from
Handbook_Icons.piskel, other from Handbook_Icon_Other.piskel, the "?" of the rules from Handbook_Icon_Guide.piskel, then the "i" of the How to play button. The drawn button (black frame, #696969 or #505050 inside) is left out: in the game the
icons lie on the real buttons, which turn green when chosen.
Usage: python build_handbook_icons.py   (standard library only)
"""
import json, os, sys
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piskel2png as p

here = os.path.dirname(os.path.abspath(__file__))
S, BACK, NONE = 16, ((105, 105, 105), (80, 80, 80)), (0, 0, 0, 0)


def drawn(name):
    doc = json.load(open(os.path.join(here, name), encoding="utf-8"))["piskel"]
    return p.layer_frames(json.loads(doc["layers"][0]), S, S)


icons = drawn("Handbook_Icons.piskel")
frames = [icons[0], icons[1], icons[2], icons[3], drawn("Handbook_Icon_Other.piskel")[0],
          drawn("Handbook_Icon_Guide.piskel")[0], icons[4]]


def pixel(frame, x, y):
    edge = x in (0, S - 1) or y in (0, S - 1)
    return NONE if edge or tuple(frame[y][x][:3]) in BACK else tuple(frame[y][x])


rows = [[pixel(f, x, y) for f in frames for x in range(S)] for y in range(S)]
p.write_png(os.path.join(here, "..", "16px", "Handbook_Icons.png"), S * len(frames), S, rows)
