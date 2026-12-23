"""
Builds the pictures of the bonus cards from the drawing (run it in this folder: python -I build_perk_icons.py).

Perk_Icons.piskel (32x32, on black): Cannon radius, Archer rate, Frost slow, Tesla chain, Sniper, Crystals,
Cheap upgrades, Lives, Mine damage, Mine discount, Slow digging.
  -> ../32px/Perk_Icons.png: the same 11 frames in a row, the black background taken away, so the picture lies on the
     card itself (PerkChoiceView) instead of a black square.
"""
import json, os, sys
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from piskel2png import layer_frames, write_png

p = json.load(open(os.path.join(HERE, "Perk_Icons.piskel"), encoding="utf-8"))["piskel"]
frames = layer_frames(json.loads(p["layers"][0]), p["width"], p["height"])
w, h = p["width"], p["height"]
rows = [[(0, 0, 0, 0) if px[:3] == (0, 0, 0) or px[3] == 0 else tuple(px) for i in sorted(frames) for px in frames[i][y]]
        for y in range(h)]
write_png(os.path.join(HERE, "..", "32px", "Perk_Icons.png"), w * len(frames), h, rows)
