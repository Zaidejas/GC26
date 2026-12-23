"""
Builds the shield emblem next to an enemy's bar from the drawing (run it in this folder: python -I build_shield_emblem.py).

Shield_Emblem.piskel (32x32): 0..5 the emblem from white to black, darker as the shield goes down.
  -> ../32px/Shield_Emblem.png: 11 frames of 32x48 in a row (EnemyHealthBar): the 6 drawn ones, then 5 of the black one
     breaking into pieces that fall and thin out (made here).
"""
import json, os, random, sys
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from piskel2png import layer_frames, write_png

WIDE, TALL, PIECE = 32, 48, 4
EMPTY = (0, 0, 0, 0)
FALL = (1, 3, 7, 12, 18)          # pixels down in each step
LEFT = (1, 1, .85, .6, .3)        # share of the pieces still there

p = json.load(open(os.path.join(HERE, "Shield_Emblem.piskel"), encoding="utf-8"))["piskel"]
drawn = layer_frames(json.loads(p["layers"][0]), p["width"], p["height"])
frames = [[[tuple(px) for px in row] for row in drawn[i]] + [[EMPTY] * WIDE for _ in range(TALL - 32)] for i in sorted(drawn)]
last = frames[-1]
for fall, left in zip(FALL, LEFT):
    rnd = random.Random(4)  # the same pieces in every step
    out = [[EMPTY] * WIDE for _ in range(TALL)]
    for top in range(0, 32, PIECE):
        for start in range(0, WIDE, PIECE):
            speed, life = rnd.uniform(.6, 1.3), rnd.random()
            if life > left:
                continue
            aside = round((start + PIECE / 2 - WIDE / 2) / WIDE * fall * .8)
            for y in range(top, top + PIECE):
                for x in range(start, start + PIECE):
                    nx, ny = x + aside, y + round(fall * speed)
                    if last[y][x][3] and 0 <= nx < WIDE and ny < TALL:
                        out[ny][nx] = last[y][x]
    frames.append(out)
write_png(os.path.join(HERE, "..", "32px", "Shield_Emblem.png"), WIDE * len(frames), TALL,
          [[px for f in frames for px in f[y]] for y in range(TALL)])
