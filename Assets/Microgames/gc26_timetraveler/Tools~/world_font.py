"""The game's own typeface: an old book face with thick stems and slab serifs, drawn pixel by pixel.
Capitals are 8 pixels high, small letters 5, tails 2 below the line. A character that is missing here is taken
from the system font by Unity.
Writes Resources/gc26_timetraveler/gc26_timetraveler_font.ttf.
Run:  python Tools~/world_font.py      (no libraries needed). Same run -> same bytes.
"""
import os
import struct

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUT = f"{ROOT}/Resources/gc26_timetraveler/gc26_timetraveler_font.ttf"
PX, EM = 100, 1100          # font units per drawn pixel; 11 pixels = the font size
ASCENT, DESCENT = 10, 3     # line box, pixels

# Rows from the top of a capital; row 9 and 10 are below the line.
GLYPHS = {
    "A": "...##... ...##... ..#.##.. ..#.##.. .######. .#...##. .#...##. ###.####",
    "B": "######. .##..## .##..## .#####. .##..## .##..## .##..## ######.",
    "C": "..####.# .##...## ##.....# ##...... ##...... ##.....# .##...#. ..####..",
    "D": "######.. .##..##. .##...## .##...## .##...## .##...## .##..##. ######..",
    "E": "####### .##...# .##.#.. .####.. .##.#.. .##.... .##...# #######",
    "F": "####### .##...# .##.#.. .####.. .##.#.. .##.... .##.... ####...",
    "G": "..####.# .##...## ##.....# ##...... ##..#### ##...##. .##..##. ..####..",
    "H": "####.#### .##...##. .##...##. .#######. .##...##. .##...##. .##...##. ####.####",
    "I": "#### .##. .##. .##. .##. .##. .##. ####",
    "J": "..#### ...##. ...##. ...##. ...##. ##.##. ##.##. .###..",
    "K": "####.### .##...#. .##..#.. .####... .##.##.. .##..##. .##..##. ####.###",
    "L": "####... .##.... .##.... .##.... .##.... .##.... .##...# #######",
    "M": "###...#### .###..###. .###..###. .#.##.##. .#.##.##. .#..#.##. .#....##. ###..####",
    "N": "###..### .###..#. .####.#. .#.####. .#..###. .#...##. .#...##. ###...#.",
    "O": "..####.. .##..##. ##....## ##....## ##....## ##....## .##..##. ..####..",
    "P": "######. .##..## .##..## .##..## .#####. .##.... .##.... ####...",
    "Q": "..####.. .##..##. ##....## ##....## ##....## ##....## .##..##. ..####.. ....###. .....###",
    "R": "######.. .##..##. .##..##. .#####.. .##.##.. .##..##. .##..##. ####..##",
    "S": ".####.# ##...## ##....# #####.. ..##### #....## ##...## #.####.",
    "T": "######## #..##..# ...##... ...##... ...##... ...##... ...##... ..####..",
    "U": "####.### .##...#. .##...#. .##...#. .##...#. .##...#. .##...#. ..####..",
    "V": "####.### .##...#. .##...#. ..##.#.. ..##.#.. ..##.#.. ...##... ...##...",
    "W": "###.###.### .##..##..#. .##..##..#. .##.#.##.#. .##.#.##.#. ..##..###.. ..##...##.. ..#....#...",
    "X": "####.### .##...#. ..##.#.. ...##... ...##... ..#.##.. .#...##. ###.####",
    "Y": "####.### .##...#. ..##.#.. ..##.#.. ...##... ...##... ...##... ..####..",
    "Z": "####### #...##. ....##. ...##.. ..##... .##.... .##...# #######",
    "a": "- - - .###.. ...##. .####. ##.##. .###.#",
    "b": "###... .##... .##... .####. .##.## .##.## .##.## .####.",
    "c": "- - - .#### ##..# ##... ##..# .###.",
    "d": "..###. ...##. ...##. .####. ##.##. ##.##. ##.##. .###.#",
    "e": "- - - .###. ##.## ##### ##... .####",
    "f": "..### .##.# .##.. ####. .##.. .##.. .##.. ####.",
    "g": "- - - .###.# ##.##. ##.##. ##.##. .####. ...##. ####..",
    "h": "###... .##... .##... .####. .##.## .##.## .##.## ###.##",
    "i": ".##. .##. - ###. .##. .##. .##. ####",
    "j": "..## ..## - .### ..## ..## ..## ..## #.## .##.",
    "k": "###... .##... .##... .##.## .##.#. .####. .##.## ###.##",
    "l": "###. .##. .##. .##. .##. .##. .##. ####",
    "m": "- - - ########. .##.##.## .##.##.## .##.##.## ###.##.##",
    "n": "- - - #####. .##.## .##.## .##.## ###.##",
    "o": "- - - .###. ##.## ##.## ##.## .###.",
    "p": "- - - #####. .##.## .##.## .##.## .####. .##... ####..",
    "q": "- - - .####. ##.##. ##.##. ##.##. .####. ...##. ..####",
    "r": "- - - ##.## .##.# .##.. .##.. ####.",
    "s": "- - - .#### ##..# .###. #..## ####.",
    "t": "- ..#.. .##.. ####. .##.. .##.. .##.# ..##.",
    "u": "- - - ###.##. .##.##. .##.##. .##.##. ..###.#",
    "v": "- - - ###.## .##..# .##.#. ..###. ...#..",
    "w": "- - - ###.##.## .##.##..# .##.##.#. ..##.##.. ..#..#...",
    "x": "- - - ##..## .##.#. ..##.. .#.##. ##..##",
    "y": "- - - ###.## .##..# .##.#. ..###. ..##.. ..#... ##....",
    "z": "- - - ##### #.##. .##.. ##..# #####",
    "0": ".####. ##..## ##..## ##..## ##..## ##..## ##..## .####.",
    "1": "..##.. .###.. ..##.. ..##.. ..##.. ..##.. ..##.. .####.",
    "2": ".####. ##..## ....## ...##. ..##.. .##... ##...# ######",
    "3": ".####. ##..## ....## ..###. ....## ....## ##..## .####.",
    "4": "...##. ..###. .#.##. #..##. ###### ...##. ...##. ..####",
    "5": "###### ##...# ##.... #####. ....## ....## ##..## .####.",
    "6": "..###. .##... ##.... #####. ##..## ##..## ##..## .####.",
    "7": "###### #...## ....## ...##. ...##. ..##.. ..##.. ..##..",
    "8": ".####. ##..## ##..## .####. ##..## ##..## ##..## .####.",
    "9": ".####. ##..## ##..## ##..## .##### ....## ...##. .###..",
    ".": "- - - - - - ## ##",
    ",": "- - - - - - ## ## .# #.",
    ":": "- - - ## ## - ## ##",
    ";": "- - - ## ## - ## ## .# #.",
    "!": "## ## ## ## ## - ## ##",
    "?": ".####. ##..## ....## ...##. ..##.. - ..##.. ..##..",
    "'": "## ## .# #.",
    '"': "##.## ##.## #..#. -",
    "-": "- - - - #### #### - -",
    "+": "- - ..##.. ..##.. ###### ..##.. ..##.. -",
    "=": "- - - ##### - ##### - -",
    "/": "....# ....# ...#. ...#. ..#.. .#... .#... #....",
    "(": "..# .## ##. ##. ##. ##. ##. .## ..#",
    ")": "#.. ##. .## .## .## .## .## ##. #..",
    "%": "##...# ##..#. ...#.. ..#... ..#... .#.... #..## ...##",
    "&": ".###... ##.##.. ##.##.. .###... ####.## ##.###. ##..##. .###.##",
    "<": "- ...# ..## .##. ##.. .##. ..## ...#",
    ">": "- #... ##.. .##. ..## .##. ##.. #...",
    "*": "- #.#.# .###. ##### .###. #.#.#",
    "_": "- - - - - - - - ######",
    " ": "",
}


def outline(rows):
    """One rectangle per run of pixels in a row: (x0, y0, x1, y1) in font units, baseline at 0."""
    out = []
    for i, row in enumerate(rows):
        x = 0
        while x < len(row):
            if row[x] != "#":
                x += 1
                continue
            start = x
            while x < len(row) and row[x] == "#":
                x += 1
            out.append((start * PX, (7 - i) * PX, x * PX, (8 - i) * PX))
    return out


def glyf(rects):
    if not rects:
        return b"", (0, 0, 0, 0)
    box = (min(r[0] for r in rects), min(r[1] for r in rects), max(r[2] for r in rects), max(r[3] for r in rects))
    points = [p for x0, y0, x1, y1 in rects for p in ((x0, y0), (x0, y1), (x1, y1), (x1, y0))]   # clockwise
    data = struct.pack(">h4h", len(rects), *box)
    data += b"".join(struct.pack(">H", i * 4 + 3) for i in range(len(rects))) + struct.pack(">H", 0)
    data += b"\x01" * len(points)                      # on-curve points, 16-bit deltas
    for axis in (0, 1):
        last = 0
        for p in points:
            data += struct.pack(">h", p[axis] - last)
            last = p[axis]
    return data + b"\0" * (-len(data) % 4), box


def main():
    chars = sorted(GLYPHS)
    shapes = [[(0, 0, 400, 800)]] + [outline([r.replace("-", "") for r in GLYPHS[c].split()]) for c in chars]
    widths = [500] + [300 if c == " " else max(r[2] for r in s) + PX for c, s in zip(chars, shapes[1:])]
    glyphs, boxes = zip(*(glyf(s) for s in shapes))
    n = len(glyphs)
    up, down = ASCENT * PX, DESCENT * PX
    x0, y0 = min(b[0] for b in boxes), min(b[1] for b in boxes)
    x1, y1 = max(b[2] for b in boxes), max(b[3] for b in boxes)

    codes = [ord(c) for c in chars] + [0xFFFF]
    k = len(codes)
    power = 1
    while power * 2 <= k:
        power *= 2
    search = (power * 2, power.bit_length() - 1, k * 2 - power * 2)
    body = struct.pack(">4H", k * 2, *search) + struct.pack(f">{k}H", *codes) + b"\0\0" + struct.pack(f">{k}H", *codes)
    body += struct.pack(f">{k}H", *[(i + 1 - c) % 65536 for i, c in enumerate(codes[:-1])], 1) + b"\0\0" * k
    cmap = struct.pack(">HHHHL", 0, 1, 3, 1, 12) + struct.pack(">HHH", 4, len(body) + 6, 0) + body

    names = {0: "Made for Time Traveler Runner by Ilona Kostiuk", 1: "Timetraveler Old", 2: "Regular", 3: "Timetraveler Old 1",
             4: "Timetraveler Old", 5: "Version 1.0", 6: "TimetravelerOld"}
    records, strings = b"", b""
    for key, text in names.items():
        raw = text.encode("utf-16-be")
        records += struct.pack(">6H", 3, 1, 0x409, key, len(raw), len(strings))
        strings += raw

    offsets = [0]
    for g in glyphs:
        offsets.append(offsets[-1] + len(g))
    os2 = struct.pack(">HhHHH11h10s4L4sHHHhhhHHLLhhHHH", 4, sum(widths) // n, 400, 5, 0, *([300] * 8), 50, 300, 0,
                      bytes(10), 1, 0, 0, 0, b"NONE", 0x40, min(codes), max(codes[:-1]), up, -down, 0, up, down, 1, 0,
                      500, 800, 0, 32, 1)
    tables = {
        "OS/2": os2, "cmap": cmap, "glyf": b"".join(glyphs),
        "head": struct.pack(">LLLLHHQQ4hHHhhh", 0x10000, 0x10000, 0, 0x5F0F3CF5, 3, EM, 0, 0, x0, y0, x1, y1, 0, 8, 2, 1, 0),
        "hhea": struct.pack(">L3hH11hH", 0x10000, up, -down, 0, max(widths), 0, 0, x1, 1, 0, 0, 0, 0, 0, 0, 0, n),
        "hmtx": b"".join(struct.pack(">Hh", w, b[0]) for w, b in zip(widths, boxes)),
        "loca": struct.pack(f">{n + 1}L", *offsets),
        "maxp": struct.pack(">LH13H", 0x10000, n, max(len(s) for s in shapes) * 4, max(len(s) for s in shapes), 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0),
        "name": struct.pack(">3H", 0, len(names), 6 + len(records)) + records + strings,
        "post": struct.pack(">LLhhLLLLL", 0x30000, 0, -100, 100, 0, 0, 0, 0, 0),
    }

    def checksum(b):
        b += b"\0" * (-len(b) % 4)
        return sum(struct.unpack(f">{len(b) // 4}L", b)) & 0xFFFFFFFF

    head = struct.pack(">LHHHH", 0x10000, len(tables), 128, 3, len(tables) * 16 - 128)
    at = 12 + 16 * len(tables)
    directory, data, head_at = b"", b"", 0
    for tag in sorted(tables):
        raw = tables[tag]
        if tag == "head":
            head_at = at + len(data)
        directory += struct.pack(">4sLLL", tag.encode(), checksum(raw), at + len(data), len(raw))
        data += raw + b"\0" * (-len(raw) % 4)
    font = bytearray(head + directory + data)
    font[head_at + 8:head_at + 12] = struct.pack(">L", (0xB1B0AFBA - checksum(bytes(font))) & 0xFFFFFFFF)
    with open(OUT, "wb") as f:
        f.write(font)
    print("font written to", OUT)


if __name__ == "__main__":
    main()
