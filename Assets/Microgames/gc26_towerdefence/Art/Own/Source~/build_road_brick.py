"""Builds ../32px/Road_Brick.png (13 frames of 32x32 in a row) from Road_Brick.piskel and Road_Brick_Exit.piskel.

Frames: 0-2 straight (top to bottom), 3-4 corner (bottom and right),
5-8 diagonal in (A in from the left, B and C corner pieces, D diagonal; stones in columns),
9-12 diagonal out (D2 diagonal, B2 and C2 corner pieces, E out at the bottom; stones in rows).
The diagonal frames are cut from the 64x64 canvases: A/D2 top left, B/B2 top right, C/C2 bottom left, D/E bottom right.
Usage: python build_road_brick.py   (standard library only)
"""
import base64, json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import piskel2png as p

here = os.path.dirname(os.path.abspath(__file__))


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


def cell(img, cx, cy):
    return [row[cx * 32:cx * 32 + 32] for row in img[cy * 32:cy * 32 + 32]]


main, out = frames("Road_Brick.piskel"), frames("Road_Brick_Exit.piskel")
tiles = [cell(main[i], 0, 0) for i in range(5)]
for sheet in (main[5], out[0]):
    tiles += [cell(sheet, 0, 0), cell(sheet, 1, 0), cell(sheet, 0, 1), cell(sheet, 1, 1)]

GRASS = (0x29, 0x82, 0x10)  # drawn beside the road


def cut_grass(tile):
    """The plain grass beside the road becomes transparent (the real grass tile lies under it anyway), so a
    tunnel can run up to the road's edge from below. Spread from the tile's border: moss on the road stays."""
    tile = [list(row) for row in tile]
    todo = [(x, y) for x in range(32) for y in range(32) if x in (0, 31) or y in (0, 31)]
    while todo:
        x, y = todo.pop()
        if not (0 <= x < 32 and 0 <= y < 32) or tuple(tile[y][x]) != GRASS + (255,): continue
        tile[y][x] = GRASS + (0,)
        todo += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    return tile


tiles = [cut_grass(t) for t in tiles]
rows = [sum((t[y] for t in tiles), []) for y in range(32)]
dst = os.path.join(here, "..", "32px", "Road_Brick.png")
p.write_png(dst, 32 * len(tiles), 32, rows)
print(f"{os.path.normpath(dst)}: {len(tiles)} frames of 32x32")
