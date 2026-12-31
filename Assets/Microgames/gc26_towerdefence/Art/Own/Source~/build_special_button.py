"""Builds the button of a special level (Level 3.1) in the level menu:
../32px/Button_Special.png: the green frame of UI_Buttons (frame 11) in yellow;
../32px/Lock.png: the lock on it (Lock.piskel, 8 frames of 15x15: closed, opening, turning, gone).
Usage: python build_special_button.py   (standard library only)
"""
import base64, json, os, sys
here = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, here)
import piskel2png as p

GREEN, YELLOW = (30, 179, 0, 255), (242, 186, 0, 255)
art = os.path.join(here, "..", "32px")
w, h, rows = p.read_png_bytes(open(os.path.join(art, "UI_Buttons.png"), "rb").read())
out = [[YELLOW if tuple(c) == GREEN else tuple(c) for c in row[11 * 32:12 * 32]] for row in rows[:32]]
p.write_png(os.path.join(art, "Button_Special.png"), 32, 32, out)

layer = json.loads(json.load(open(os.path.join(here, "Lock.piskel"), encoding="utf-8"))["piskel"]["layers"][0])
w, h, rows = p.read_png_bytes(base64.b64decode(layer["chunks"][0]["base64PNG"].split(",")[1]))
p.write_png(os.path.join(art, "Lock.png"), w, h, rows)
print("lock", w, h)
