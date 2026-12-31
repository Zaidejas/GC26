"""Builds ../32px/Decor_Task.png (9 frames of 32x48 in a row), the decorations of Level 3.1.
From Decor_Task.piskel: 0 a cell standing out of the mountain's wall, seen from the side, 1-3 trees, 4 lantern from the
side (gets the black outline here, like the other two), 5-6 stones. From Lantern_Task.piskel (its first frame is the
cell again): 7 lantern from the front, 8 from behind. Every frame is moved down to stand on the bottom row.
Usage: python build_decor_task.py   (standard library only)
"""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piskel2png as p

W, H = 32, 48
CLEAR, BLACK = (0, 0, 0, 0), (0, 0, 0, 255)
here = os.path.dirname(os.path.abspath(__file__))

def load(name):
    doc = json.load(open(os.path.join(here, name), encoding="utf-8"))["piskel"]
    assert len(doc["layers"]) == 1, "one layer expected"
    layer = json.loads(doc["layers"][0])
    drawn = p.layer_frames(layer, W, H)
    return [[[tuple(c) for c in row] for row in drawn[i]] for i in range(layer["frameCount"])]

def outline(f):
    def near(x, y):
        return any(f[j][i][3] for j in range(max(0, y - 1), min(H, y + 2)) for i in range(max(0, x - 1), min(W, x + 2)))
    return [[f[y][x] if f[y][x][3] else BLACK if near(x, y) else CLEAR for x in range(W)] for y in range(H)]

def stand(f):
    foot = max(y for y in range(H) if any(c[3] for c in f[y]))
    return [[CLEAR] * W for _ in range(H - 1 - foot)] + f[:foot + 1]

frames, lanterns = load("Decor_Task.piskel"), load("Lantern_Task.piskel")
assert len(frames) == 7 and len(lanterns) == 3
frames[4] = outline(frames[4])
frames = [stand(f) for f in frames + lanterns[1:]]
rows = [sum((f[y] for f in frames), []) for y in range(H)]
p.write_png(os.path.join(here, "..", "32px", "Decor_Task.png"), W * len(frames), H, rows)
print(len(frames), "frames")
