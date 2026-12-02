# Own art — how to add drawings / Своя графика — как добавлять рисунки

## Where to put files / Куда класть

```
Art/Own/16px/   — drawn at 16×16 pixels per map tile (big, chunky pixels)
Art/Own/32px/   — drawn at 32×32 pixels per map tile (a bit more detail)
```

The folder name sets the size: everything in `16px` is shown 16 px = 1 tile, in `32px` 32 px = 1 tile.
Unity imports it sharp (no blur, no compression, max 1024×1024) automatically.
Имя папки задаёт масштаб. Unity сам импортирует без размытия и сжатия.

File names: Latin letters, digits, `_`, no spaces (exam rule). Example: `Bat.png`, `Tower_Frost.png`.
Имена файлов: латиница, цифры, `_`, без пробелов.

## Sizes / Размеры (for 16px; double them for 32px)

| What | Frame size | Notes |
|---|---|---|
| Map tile (grass, road) | 16×16 | must repeat seamlessly; road edges on the **left and right** |
| Small enemy (Runner, Bat) | 16×16 | |
| Normal enemy (Grunt, Shaman) | 16×16 or 24×24 | |
| Big enemy (Brute) | 24×24 | |
| Boss (Warlord) | 32×32 | |
| Tower base | 16 wide × 32 tall | 3 frames side by side: level I, II, III |
| Tower weapon | 16×16 or 24×24 | one sheet per level; frame 1 = resting, the rest = shot; drawn **pointing up** |

## Enemy sheet layout / Порядок кадров врага

One PNG, all frames the same size, left to right, then the next row:

```
move down  ×N | move up  ×N | move side  ×N | death down ×M | death up ×M | death side ×M
```

- N (move frames) and M (death frames) are your choice, the same for all three directions (e.g. N = 4, M = 6).
- Side frames look **left** (right is mirrored automatically). If you draw them looking right, tick *Side Faces Right*.
- One frame per direction is fine to start with (N = 1).
- Transparent background, PNG.

## From Piskel / Из Piskel

Sources live in `Art/Own/Source~/` (Unity ignores folders ending in `~`, Git keeps them).
Convert a `.piskel` into the PNG the game uses:

```
python "Art/Own/Source~/piskel2png.py" "Art/Own/Source~/Grass_01.piskel" Art/Own/32px/Grass_01.png --fps 1
```

It merges the visible layers, skips hidden frames, lays the frames side by side (wrapping at 1024 px)
and prints frame size, frame count and fps. `--fps` also saves that speed into the `.piskel`.

## Hooking it up / Как подключить

1. Put the PNG into `Art/Own/16px/` (or `32px/`).
2. Open the enemy in `Data/Enemies/` (or the tower in `Data/Towers/`) and set:
   - **Sheet** (or **Base Sheet** / **Weapon Sheets**) — your PNG,
   - **Frame Size**, **Move Frames**, **Death Frames** (enemy) or **Base Frame Width / Height** (tower),
   - **Pixels Per Tile** — 16 or 32, the same as the folder.
3. Map tiles: drag them into **Grass Tile** / **Road Tile** on the `EnemyPath` object.
4. Press Play. If the size looks off, change **Sprite Scale** (enemy) or the offsets (tower).

## Palette tip / Совет по палитре

Use one small palette for everything (16–32 colours, e.g. from https://lospec.com/palette-list).
One palette is what makes separate drawings look like one game.
Одна палитра на всю игру — главный секрет единого стиля.
