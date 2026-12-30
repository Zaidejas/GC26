"""
Builds the shield emblem next to an enemy's bar from the drawing (run it in this folder: python -I build_shield_emblem.py).

Shield_Emblem.piskel (32x32): 0..5 the emblem from white to black, darker as the shield goes down. The clear lines inside it
  are filled and it gets an outline: both go the other way, from black to red (made here).
  -> ../32px/Shield_Emblem.png: 11 frames of 32x48 in a row (EnemyHealthBar): the 6 drawn ones, then 5 of the last one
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
LINE = ((20, 20, 20), (220, 0, 0))  # the lines of the first and of the last drawn frame


def lined(frame, share):
    """Fills the holes and draws the outline: every clear pixel inside the emblem or next to it."""
    line = tuple(round(a + (b - a) * share) for a, b in zip(*LINE)) + (255,)
    outside, queue = set(), [(0, 0)]
    while queue:
        x, y = queue.pop()
        if (x, y) in outside or not (0 <= x < WIDE and 0 <= y < TALL) or frame[y][x][3]:
            continue
        outside.add((x, y))
        queue += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    out = [row[:] for row in frame]
    for y in range(TALL):
        for x in range(WIDE):
            near = any(0 <= x + a < WIDE and 0 <= y + b < TALL and frame[y + b][x + a][3] for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if not frame[y][x][3] and ((x, y) not in outside or near):
                out[y][x] = line
    return out


frames = [lined(f, i / (len(frames) - 1)) for i, f in enumerate(frames)]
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
