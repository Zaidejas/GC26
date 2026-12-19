"""Builds ../16px/Cards.png (5 frames of 16x16) from Cards.piskel: the backs of the cards for towers, enemies,
bonuses, places and everything else. The game stretches them by the middle, so the four notches in the middle of the
golden frame's sides are taken out here and put back by the game (CardSkin) at their own size.
Usage: python build_cards.py   (standard library only)
"""
import json, os, sys
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piskel2png as p

here = os.path.dirname(os.path.abspath(__file__))
S, COUNT, GOLDEN = 16, 5, 2
doc = json.load(open(os.path.join(here, "Cards.piskel"), encoding="utf-8"))["piskel"]
layer = p.layer_frames(json.loads(doc["layers"][0]), S, S)
for a in (7, 8):
    for b in (1, 14):
        layer[GOLDEN][a][b] = layer[GOLDEN][b][a] = layer[GOLDEN][5][5]
rows = [[tuple(layer[i][y][x]) for i in range(COUNT) for x in range(S)] for y in range(S)]
p.write_png(os.path.join(here, "..", "16px", "Cards.png"), S * COUNT, S, rows)
