"""Builds ../32px/Button_Simulation.png: the green frame of UI_Buttons (frame 11) in light blue, for the
simulation (tutorial) in the level menu.
Usage: python build_button_simulation.py   (standard library only)
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piskel2png as p

GREEN, BLUE = (30, 179, 0, 255), (0, 155, 205, 255)
art = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "32px")
w, h, rows = p.read_png_bytes(open(os.path.join(art, "UI_Buttons.png"), "rb").read())
out = [[BLUE if tuple(c) == GREEN else tuple(c) for c in row[11 * 32:12 * 32]] for row in rows[:32]]
p.write_png(os.path.join(art, "Button_Simulation.png"), 32, 32, out)
print("pixels recolored:", sum(c == BLUE for row in out for c in row))
