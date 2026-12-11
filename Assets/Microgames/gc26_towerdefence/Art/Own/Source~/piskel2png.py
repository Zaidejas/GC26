"""Convert a Piskel project (.piskel) into a PNG sprite sheet for the game.

Usage:
    python piskel2png.py <file.piskel> <out.png> [--fps N] [--split] [--include-hidden]

- All visible layers are merged (bottom to top, with layer opacity), hidden frames are skipped.
- Frames are placed left to right; a new row starts when the next frame would go past 1024 px
  (exam limit: textures at most 1024x1024).
- Prints frame size, frame count, columns and fps, which go into the game data.
- --fps N also writes N into the .piskel file, so the source keeps the chosen speed.
- --include-hidden also takes frames hidden in Piskel (e.g. a frame kept aside on purpose).
- --split writes every frame to its own PNG (out_01.png, out_02.png, ...): for frames that are
  separate variants (e.g. several grass tiles drawn on one canvas), not an animation.

Only the Python standard library is used (no Pillow needed).
"""
import base64, json, re, struct, sys, zlib


def read_png_bytes(data):
    pos, idat, plte, trns = 8, b"", None, None
    while pos < len(data):
        n = struct.unpack(">I", data[pos:pos + 4])[0]
        typ, body = data[pos + 4:pos + 8], data[pos + 8:pos + 8 + n]
        if typ == b"IHDR": w, h, depth, ctype, _, _, inter = struct.unpack(">IIBBBBB", body)
        elif typ == b"IDAT": idat += body
        elif typ == b"PLTE": plte = body
        elif typ == b"tRNS": trns = body
        elif typ == b"IEND": break
        pos += 12 + n
    assert depth == 8 and inter == 0, "only 8-bit, non-interlaced PNG"
    bpp = {6: 4, 2: 3, 3: 1, 4: 2, 0: 1}[ctype]
    raw, stride = zlib.decompress(idat), w * bpp
    out, prev, i = bytearray(h * stride), bytearray(stride), 0
    for y in range(h):
        ft = raw[i]; i += 1
        line = bytearray(raw[i:i + stride]); i += stride
        for x in range(stride):
            a = line[x - bpp] if x >= bpp else 0
            b = prev[x]; c = prev[x - bpp] if x >= bpp else 0
            if ft == 1: line[x] = (line[x] + a) & 255
            elif ft == 2: line[x] = (line[x] + b) & 255
            elif ft == 3: line[x] = (line[x] + ((a + b) >> 1)) & 255
            elif ft == 4:
                p = a + b - c; pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
                line[x] = (line[x] + (a if pa <= pb and pa <= pc else b if pb <= pc else c)) & 255
        out[y * stride:(y + 1) * stride] = line
        prev = line
    px = []
    for y in range(h):
        row = []
        for x in range(w):
            o = y * stride + x * bpp
            if ctype == 6: row.append(tuple(out[o:o + 4]))
            elif ctype == 2: row.append(tuple(out[o:o + 3]) + (255,))
            elif ctype == 3:
                k = out[o]; row.append(tuple(plte[k * 3:k * 3 + 3]) + ((trns[k] if trns and k < len(trns) else 255),))
            elif ctype == 4: row.append((out[o], out[o], out[o], out[o + 1]))
            else: row.append((out[o], out[o], out[o], 255))
        px.append(row)
    return w, h, px


def write_png(path, w, h, px):
    raw = b"".join(b"\x00" + bytes(c for p in row for c in p) for row in px)
    def chunk(t, d): return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xffffffff)
    open(path, "wb").write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
                           + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def over(dst, src, opacity):
    """Alpha-blend src over dst (both RGBA tuples)."""
    sa = src[3] / 255 * opacity
    if sa <= 0: return dst
    da = dst[3] / 255
    oa = sa + da * (1 - sa)
    if oa <= 0: return (0, 0, 0, 0)
    rgb = tuple(round((src[i] * sa + dst[i] * da * (1 - sa)) / oa) for i in range(3))
    return rgb + (round(oa * 255),)


def layer_frames(layer, fw, fh):
    """Frame index -> 2D pixel list, read from the layer's chunks and their layout."""
    frames = {}
    for chunk in layer["chunks"]:
        png = base64.b64decode(chunk["base64PNG"].split(",", 1)[1])
        w, h, px = read_png_bytes(png)
        for col, column in enumerate(chunk["layout"]):
            for row, index in enumerate(column):
                frames[index] = [r[col * fw:(col + 1) * fw] for r in px[row * fh:(row + 1) * fh]]
    return frames


def main():
    src, out = sys.argv[1], sys.argv[2]
    fps_override = None
    if "--fps" in sys.argv:
        fps_override = float(sys.argv[sys.argv.index("--fps") + 1])

    doc = json.load(open(src, encoding="utf-8"))
    p = doc["piskel"]
    fw, fh = p["width"], p["height"]
    layers = [json.loads(s) for s in p["layers"]]
    count = layers[0]["frameCount"]
    hidden = {int(x) for x in p.get("hiddenFrames", []) if x is not None and str(x).strip() != ""}

    merged = []
    per_layer = [(layer_frames(l, fw, fh), float(l.get("opacity", 1))) for l in layers]
    for f in range(count):
        if f in hidden and "--include-hidden" not in sys.argv: continue
        img = [[(0, 0, 0, 0)] * fw for _ in range(fh)]
        for frames, opacity in per_layer:     # first layer = bottom
            if f not in frames: continue
            for y in range(fh):
                for x in range(fw):
                    img[y][x] = over(img[y][x], frames[f][y][x], opacity)
        merged.append(img)

    if "--split" in sys.argv:
        base = out[:-4] if out.lower().endswith(".png") else out
        for i, img in enumerate(merged):
            write_png(f"{base}_{i + 1:02d}.png", fw, fh, img)
        print(f"{base}_01..{len(merged):02d}.png: {len(merged)} separate frames of {fw}x{fh}")
        return

    cols = max(1, min(len(merged), 1024 // fw))
    rows = (len(merged) + cols - 1) // cols
    assert cols * fw <= 1024 and rows * fh <= 1024, "sheet would be larger than 1024x1024"
    sheet = [[(0, 0, 0, 0)] * (cols * fw) for _ in range(rows * fh)]
    for i, img in enumerate(merged):
        ox, oy = (i % cols) * fw, (i // cols) * fh
        for y in range(fh):
            sheet[oy + y][ox:ox + fw] = img[y]
    write_png(out, cols * fw, rows * fh, sheet)

    fps = fps_override if fps_override is not None else p["fps"]
    if fps_override is not None:
        p["fps"] = fps_override if fps_override != int(fps_override) else int(fps_override)
        with open(src, "w", encoding="utf-8", newline="") as fh_out:
            json.dump(doc, fh_out, separators=(",", ":"))
    names = ", ".join(l.get("name", "?") for l in layers)
    print(f"{out}: frame {fw}x{fh}, frames {len(merged)}, columns {cols}, fps {fps}, layers: {names}")


if __name__ == "__main__":
    main()
