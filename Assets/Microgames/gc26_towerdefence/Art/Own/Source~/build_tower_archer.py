"""Builds the Archer tower from Tower_Archer.piskel (32x64 frames):
../32px/Tower_Archer_Base.png  - frame 0, the stone base (32x64).
../32px/Tower_Archer_Platform.png - the platform oval (24x24), it never turns.
../32px/Tower_Archer_Weapon.png - what lies on the platform (crossbow and marks), 8 directions x 2 rows of 24x24,
  transparent around them, so the game can turn them a little more towards the enemy:
  column k points k*45 degrees counter-clockwise from up (0 up, 1 up-left, 2 left ... 7 up-right),
  row 0 resting (string drawn back), row 1 the shot (string released).
Only two directions are drawn: up (frame 2: shot on top, resting below) and up-left
(frame 4 top: resting, frame 3 middle: shot). The others turn the platform details by 90 degrees;
the oval itself (22x20, seen a little from the side) never turns.
Usage: python build_tower_archer.py   (standard library only)
"""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piskel2png as p

here = os.path.dirname(os.path.abspath(__file__))
S = 24  # weapon frame size; the oval's centre is the frame's centre


def frames(name):
    doc = json.load(open(os.path.join(here, name), encoding="utf-8"))["piskel"]
    fw, fh = doc["width"], doc["height"]
    merged = None
    for raw in doc["layers"]:
        layer = json.loads(raw)
        fr = p.layer_frames(layer, fw, fh)
        if merged is None: merged = fr
        else:
            merged = [[[p.over(merged[i][y][x], fr[i][y][x], layer.get("opacity", 1)) for x in range(fw)]
                       for y in range(fh)] for i in range(len(fr))]
    return merged


def cut(img, top):
    """24x24 around the oval whose top outline row is `top` (oval: columns 5..26, 20 rows)."""
    rows = [row[4:4 + S] for row in img[top - 2:top - 2 + S]]
    return [r if 2 <= y <= 21 else [(0, 0, 0, 0)] * S for y, r in enumerate(rows)]


def dark(c): return c[3] > 0 and max(c[:3]) < 50


src = frames("Tower_Archer.piskel")
up_shot, up_rest = cut(src[2], 4), cut(src[2], 25)
diag_rest, diag_shot = cut(src[4], 2), cut(src[3], 22)

# The oval: per row, the dark outline runs at both ends and plain green between them.
plate, inside = [[(0, 0, 0, 0)] * S for _ in range(S)], [[False] * S for _ in range(S)]
green = up_shot[11][6]
for y in range(S):
    xs = [x for x in range(S) if dark(up_shot[y][x])]
    if not xs: continue
    l, r = xs[0], xs[-1]
    while l <= r and dark(up_shot[y][l]): l += 1
    while r >= l and dark(up_shot[y][r]): r -= 1
    for x in range(xs[0], xs[-1] + 1):
        inside[y][x] = l <= x <= r
        plate[y][x] = green if inside[y][x] else up_shot[y][x]


def turned(img, quarters):
    """Platform details turned by quarters*90 degrees counter-clockwise, kept inside the oval."""
    out = [[(0, 0, 0, 0)] * S for _ in range(S)]
    for y in range(S):
        for x in range(S):
            c = img[y][x]
            if not inside[y][x] or c == green: continue
            tx, ty = x, y
            for _ in range(quarters % 4): tx, ty = ty, S - 1 - tx
            if inside[ty][tx]: out[ty][tx] = c
    return out


sheet_rows = []
for up, diag in ((up_rest, diag_rest), (up_shot, diag_shot)):
    cells = [turned(up if k % 2 == 0 else diag, k // 2) for k in range(8)]
    sheet_rows += [sum((c[y] for c in cells), []) for y in range(S)]
p.write_png(os.path.join(here, "..", "32px", "Tower_Archer_Platform.png"), S, S, plate)
p.write_png(os.path.join(here, "..", "32px", "Tower_Archer_Weapon.png"), S * 8, S * 2, sheet_rows)
p.write_png(os.path.join(here, "..", "32px", "Tower_Archer_Base.png"), 32, 64, src[0])
