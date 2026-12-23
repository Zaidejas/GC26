"""
Builds the letters of the title from the drawing (run it in this folder: python -I build_title.py).

Title_Letters.piskel (24x24): L A S T B I O N on black, all the letters of LAST BASTION.
  -> ../32px/Title_Letters.png: the same 8 frames in a row, the black taken away: the main menu puts them over its background
     (MainMenuView, TitleBanner; a black menu with falling dust is kept for later).
"""
import json, os, sys
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from piskel2png import layer_frames, write_png

p = json.load(open(os.path.join(HERE, "Title_Letters.piskel"), encoding="utf-8"))["piskel"]
frames = layer_frames(json.loads(p["layers"][0]), p["width"], p["height"])
w, h = p["width"], p["height"]
rows = [[(0, 0, 0, 0) if sum(px[:3]) < 60 else tuple(px) for i in sorted(frames) for px in frames[i][y]] for y in range(h)]
write_png(os.path.join(HERE, "..", "32px", "Title_Letters.png"), w * len(frames), h, rows)
