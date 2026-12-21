"""
Builds the Grunt's sheet from the drawings (run it in this folder: python -I build_grunt.py).

Enemy_Grunt.piskel (31x31): 0, 1 walking down (the face), 2..4 walking sideways (to the left), 5..8 walking up (the back).
Enemy_Grunt_Death.piskel (31x31): 0 the living Grunt, 1..6 it turns to ash and falls apart, 7 empty (not used).
  -> ../32px/Enemy_Grunt.png: frames of 21x21 (the same middle, less empty space, so it is not tiny on the cards),
     in the order EnemyUnit reads: walking down, up, side (4 each), death down, up, side (6 each).
The drawn death is seen from the front, and turning to the front to die looks wrong. So the back and the side have
their own, made here: the walking frame in the same greys, blown apart.
"""
import collections, json, os, random, sys
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from piskel2png import layer_frames, write_png

SIZE, CUT = 21, 5
EMPTY = (0, 0, 0, 0)


def load(name):
    p = json.load(open(os.path.join(HERE, name), encoding="utf-8"))["piskel"]
    frames = layer_frames(json.loads(p["layers"][0]), p["width"], p["height"])
    return [[row[CUT:CUT + SIZE] for row in frames[i][CUT:CUT + SIZE]] for i in sorted(frames)]


drawn, dying = load("Enemy_Grunt.piskel"), load("Enemy_Grunt_Death.piskel")

# Which grey every color turned into in the drawing.
votes = collections.defaultdict(collections.Counter)
for alive, ash in zip(dying[0], dying[1]):
    for a, b in zip(alive, ash):
        if a[3] and b[3]:
            votes[a][b] += 1
GREY = {color: found.most_common(1)[0][0] for color, found in votes.items()}


def to_grey(px):
    if px[3] == 0:
        return EMPTY
    near = min(GREY, key=lambda c: sum((c[i] - px[i]) ** 2 for i in range(3)))
    return GREY[near]


def scatter(frame):
    """The whole walking frame in grey (outline and feet too), then it blows apart in five steps."""
    grey = [[to_grey(px) for px in row] for row in frame]
    frames, middle = [grey], SIZE // 2
    for step in range(1, 6):
        rnd = random.Random(5)  # the same flakes in every step
        out = [[EMPTY] * SIZE for _ in range(SIZE)]
        for y in range(SIZE):
            for x in range(SIZE):
                speed, life = rnd.uniform(0.02, 0.1), rnd.uniform(0.7, 5.4)
                if grey[y][x][3] == 0 or life < step:
                    continue
                far = speed * step * (step + 1) / 2  # slowly at first, then faster
                nx, ny = round(x + (x - middle) * far), round(y + (y - middle) * far * 0.8)
                if 0 <= nx < SIZE and 0 <= ny < SIZE:
                    out[ny][nx] = grey[y][x]
        frames.append(out)
    return frames


walk = [drawn[i] for i in (0, 1, 0, 1, 5, 6, 7, 8, 2, 3, 4, 3)]
death = dying[1:7] + scatter(drawn[5]) + scatter(drawn[2])
frames = walk + death
rows = [[px for f in frames for px in f[y]] for y in range(SIZE)]
write_png(os.path.join(HERE, "..", "32px", "Enemy_Grunt.png"), SIZE * len(frames), SIZE, rows)
