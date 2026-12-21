"""
Builds the raptor's sheet (the fast enemy, Data/Enemies/Runner) from the drawing (run it here: python -I build_raptor.py).

Enemy_Raptor.piskel (31x31): 0..7 walking down (the tail swings from side to side and back), 8..10 walking sideways
(to the left), 11..14 walking up, 15..18 walking down and to the left, 19..22 up and to the left (45 degree roads).
  -> ../32px/Enemy_Raptor.png: frames of 27x27 (the same middle), 11 columns, in the order EnemyUnit reads:
     walking down, up, side (8 each), death down, up, side (8 each), then the diagonals (EnemyData.diagonalFrames):
     walking down, up (8 each), death down, up (8 each).
The death is made here from the walking frames: the flowers and the vine that hold the bones wither, and the bones fall
in a heap and are gone.
"""
import json, os, random, sys
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from piskel2png import layer_frames, write_png

SIZE, CUT, COLUMNS = 27, 2, 11
EMPTY, OUTLINE, WITHERED = (0, 0, 0, 0), (20, 18, 20, 255), (96, 84, 84, 255)
GROUND = 22 - CUT  # the row the feet stand on

p = json.load(open(os.path.join(HERE, "Enemy_Raptor.piskel"), encoding="utf-8"))["piskel"]
drawn = layer_frames(json.loads(p["layers"][0]), p["width"], p["height"])
drawn = [[row[CUT:CUT + SIZE] for row in drawn[i][CUT:CUT + SIZE]] for i in sorted(drawn)]


def is_red(px):
    return px[3] and px[0] > px[1] + 40


def outlined(bones):
    out = [[EMPTY] * SIZE for _ in range(SIZE)]
    for (x, y) in bones:
        for a, b in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            if 0 <= x + a < SIZE and 0 <= y + b < SIZE:
                out[y + b][x + a] = OUTLINE
    for (x, y), px in bones.items():
        out[y][x] = px
    return out


def fall(frame):
    withered = [[WITHERED if is_red(px) else px for px in row] for row in frame]
    frames = [withered]
    loose = [(x, y, withered[y][x]) for y in range(SIZE) for x in range(SIZE)
             if withered[y][x][3] and max(withered[y][x][:3]) > 60]
    for height, spread, left in ((0.75, 0.05, 1), (0.45, 0.15, 0.95), (0.2, 0.25, 0.85), (0.1, 0.3, 0.55), (0.05, 0.35, 0.25)):
        rnd = random.Random(3)  # the same bones in every step
        bones = {}
        for x, y, px in loose:
            jump, side, life = rnd.uniform(0.7, 1.3), rnd.uniform(-3, 3), rnd.random()
            if life > left:
                continue
            nx = round(x + (x - SIZE // 2) * spread * 0.5 + side * spread * 2)
            ny = GROUND - round(max(0, GROUND - y) * min(1, height * jump))
            if 0 <= nx < SIZE:
                bones[(nx, ny)] = px
        frames.append(outlined(bones))
    return [frames[i] for i in (0, 1, 2, 3, 3, 4, 4, 5)]  # the heap lies a little longer


walk = drawn[:8] + drawn[11:15] * 2 + [drawn[i] for i in (8, 9, 10, 9)] * 2
frames = walk + fall(drawn[2]) + fall(drawn[11]) + fall(drawn[8])
frames += drawn[15:19] * 2 + drawn[19:23] * 2 + fall(drawn[15]) + fall(drawn[19])
rows = []
for start in range(0, len(frames), COLUMNS):
    line = frames[start:start + COLUMNS]
    line += [[[EMPTY] * SIZE] * SIZE] * (COLUMNS - len(line))
    rows += [[px for f in line for px in f[y]] for y in range(SIZE)]
write_png(os.path.join(HERE, "..", "32px", "Enemy_Raptor.png"), SIZE * COLUMNS, len(rows), rows)
