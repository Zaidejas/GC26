# gc26_minesweeper — Manosweeper

- Ветка: `game/gc26_minesweeper`
- Неймспейс: `GC26.Minesweeper`
- Стартовая сцена: `Scenes/gc26_minesweeper_Main.unity` (компонент `MinesweeperGame` на объекте `MinesweeperGame`)
- Команда: Tvareena
- Концепт: [`Docs~/Minesweeper_Concept.md`](Docs~/Minesweeper_Concept.md), дизайн: [`Docs~/Minesweeper_GDD.md`](Docs~/Minesweeper_GDD.md), техническое описание: [`Docs~/Minesweeper_TDD.md`](Docs~/Minesweeper_TDD.md), браузерный прототип: [`Docs~/Minesweeper_Prototype/`](Docs~/Minesweeper_Prototype/README.md)
- `Docs~` ends with `~`, so Unity doesn't import it; it lives in the game folder because of rule 1 (only your own folder).

Как играть (How to play):
- Tap cells to reveal them. **Avoid the red flags!**
- A number shows how many red flags touch that cell, including diagonally.
- Long press (on a computer: right-click) a cell to mark it with a yellow flag where you suspect a red flag. The Flag button at the bottom does the same with a normal tap.
- Tap an opened number when all its red flags are marked to open the cells around it.
- Pinch with two fingers (mouse wheel on a computer) to zoom in and out; drag with two fingers (or with the wheel held) to move around.
- Open every cell without a red flag to win. Your first tap is always safe.
- Top bar: ☰ pause (Resume / Settings / Menu / Lobby), red flag counter, face = restart, timer, ? = How to play. Tap the counter or timer to see what it counts.
- Every pop-up closes with × in its top-right corner.
- **Menu** always means Manosweeper's own menu (Play / Settings / Lobby); **Lobby** (start screen, pause, win/loss panel; Back on the start screen) leaves Manosweeper for the GC26 menu, as RULES.md rule 9 asks. On its own (the Windows / Android build of this game alone) Lobby closes the app.

## Structure
| Folder | What's inside |
|---|---|
| `Scripts/Core/` | The rules in plain C# (`MinesweeperBoard`, `MinesweeperCell`, `MinesweeperState`, `MinesweeperDifficulty`, `MinesweeperLossLines`) and `MinesweeperSolver`, which checks that a board can be solved without guessing |
| `Scripts/` | `MinesweeperGame` (the `IMicrogame`; builds the whole UI from code) and `MinesweeperGameDebug` (its debug mode: Editor and development builds only, F1 or 5 taps on the version), `MinesweeperCellView` (tap / long press / right click), `MinesweeperHowToPlayDemo` (the animation in How to play), `MinesweeperSprites` (graphics drawn in code), `MinesweeperSafeArea` |
| `Resources/gc26_minesweeper/gc26_minesweeper_icon.png` | The game's tile in the GC26 main menu (PNG 256×256, as RULES.md requires) |
| `Resources/gc26_minesweeper/loss_lines.txt` | Lines shown after a loss, one per line; `#` lines are comments. Add lines here, no code changes needed |
| `Editor/` | `GC26 → Minesweeper → Create Main Scene` and `Build Windows Player` |
| `Tests/EditMode/` | Unit tests for the rules (Test Runner → EditMode) |

## Version
The version is shown at the bottom of every screen. It lives in `Scripts/MinesweeperVersion.cs`: bump it with every change (MAJOR.MINOR.PATCH: PATCH = fixes and small tweaks, MINOR = new features, MAJOR = big redesigns) and add a line below.

In Unity: **GC26 → Minesweeper → Version → Bump Version...** — describe the change, press Patch, Minor or Major; it updates the number and adds the row here. **Show Current Version** shows the number and what the three parts mean.

| Version | Changes |
|---|---|
| 0.20.5 | The demo and the gameplay video (14 s) also show a lost round with its loss line and the Lobby "Are you sure?" dialog |
| 0.20.4 | Gameplay video made by the game itself (`-minesweeperVideo <folder>`): the demo round as 300 Full HD portrait frames, 30 fps, exactly 10 seconds, for an MP4 made with ffmpeg. The demo's waits now use game time |
| 0.20.3 | Win-rate test (`MinesweeperWinRateTests`, run by name): a careful player who guesses without peeking (`MinesweeperSolver.PlayLikePlayer`) wins Beginner 100%, Intermediate 54%, Expert 30% (±2.5 points). The game itself is unchanged |
| 0.20.2 | Hand-in: **GC26 → Minesweeper → Build Android APK** (64-bit APK in Builds/Manosweeper_Android, shared settings put back, Editor switched back to Windows); the icon texture is imported at most 1024×1024 (the size rule); the Concept says how guessing works now (Beginner never, other levels at most 4% of moves) |
| 0.20.1 | Fix: cells didn't react to clicks, and the board zoomed / moved by itself, inside the new EhuOS menu: it draws each game in a window through a camera, and Manosweeper's screen-point sums assumed a plain screen overlay. They now use the canvas's own camera. Also: a cell press follows the device that started it, and the UI's pointer-up ends it as a safety net |
| 0.20.0 | RULES.md rule 9: a **Lobby** button on the start screen (always shown), in pause (replaces Exit) and on the win/loss panel; Back / Esc on the start screen works as Lobby. It calls `exit(score)` once; on its own it closes the app, only under `MicrogameRunner.IsRunning == false`. No more `SceneManager.LoadScene` of the GC26 menu |
| 0.19.0 | Guessing per move: Beginner boards are logic only; Intermediate / Expert boards need at least one guess, and at most 4% of their opening clicks are guesses (`MinesweeperSolver.Analyze` counts moves and guesses, `PlaceMinesGuessShare` re-rolls until a board fits). The older "4% of boards" rule stays as a debug-menu switch |
| 0.18.0 | Menu: a looping gameplay animation under Play / Settings / Main menu (`MinesweeperMenuDemo`: tap opens an area, long press places yellow flags, a number opens) |
| 0.17.0 | Tutorial: only the first tap opens cells; after it a tap anywhere (board or the bubble) moves to the next message; yellow flags as often as you like; no × on the tutorial bubble |
| 0.16.2 | Right-click = yellow flag no longer depends on the UI input setup: the game reads the right mouse button itself and flags the cell that is topmost under the pointer (never one behind a pop-up, bubble or hint) |
| 0.16.1 | Tutorial: after the player's yellow flag, the bubble steps aside for 1 second (flag still framed, timer paused), then "Good luck" appears without covering the flag |
| 0.16.0 | Menu in two pages: first **Play**, **Settings**, **Main menu**; Play opens "Choose a level" with the three levels and a **Back** button (Esc / Android Back also go back) |
| 0.15.0 | Level screen: **Main menu** button (next to Settings) back to the GC26 main menu with the game icons; shown only when there is a GC26 menu (started from it, or its scene in Build Settings) |
| 0.14.1 | Self-test: a real right-click through the Input System (mouse on a hidden cell, right button down/up) must place a yellow flag and a second one must remove it |
| 0.14.0 | The game is called **Manosweeper**: level-screen title (motto "Avoid the red flags" above it), GC26 menu tile, window title, `Manosweeper.exe` in `Builds/Manosweeper_Windows/`. The hidden hazards are still red flags |
| 0.13.4 | GC26 main menu: menu icon `Resources/gc26_minesweeper/gc26_minesweeper_icon.png` (PNG 256×256), one-line description in `microgame.json`; Exit pressed twice inside the GC26 menu no longer quits the whole app |
| 0.13.3 | Loss window dark red with a red edge; Reveal / Flag hidden while the end panel shows; background colour (not black) outside the safe area; compact tutorial bubble; bigger version number with a clear gap above it; Exit works in the Editor (stops Play mode) and never goes dead |
| 0.13.2 | The end-of-round panel ("You hit a red flag!" / "You won!") has no × any more: only New game and Menu |
| 0.13.1 | Input fixes: the timer stands still while the tutorial explains and doesn't count time in the background; a slow tap on a number still opens its neighbours; yellow flags before the first tap count as progress (Restart / Menu ask); a held cell keeps the mode it was pressed in; Enter / Space / arrow keys no longer press buttons. Build Windows Player stops with a message, instead of half deleting the old build, while Manosweeper is still running |
| 0.13.0 | GIF clips made by the game itself (`-minesweeperGifs <folder>`): tutorial, gameplay with yellow flags, losing, winning; 540×960, 10 frames a second, played with a visible finger. Own GIF writer (`MinesweeperGifEncoder`) with unit tests. The screenshot mode also saves three loss screens with different loss lines |
| 0.12.2 | Unity's Device Simulator counts as a touch device: the tutorial, How to play and hints say "Long press" there (right-click doesn't exist in the Simulator); the tutorial's yellow-flag step also mentions the Flag button |
| 0.12.1 | Exit always asks "Are you sure you want to exit?" (pause → Exit, and Back / Esc on the level screen), not only during a game; the safe button says "Stay" on the level screen |
| 0.12.0 | Settings (level screen and pause): Sound and Vibration on/off; sounds made in code for opening, flood fill, flags, win and loss. Smaller Windows build (no splash, code stripping, DirectX 11 only). Full HD screenshot mode (`-minesweeperShots`); self-playing demo for recording the gameplay video (`-minesweeperDemo`). One-page concept document |
| 0.11.0 | Debug mode (Editor and development builds only): F1 or 5 taps on the version; show red flags, win / lose now, next safe cell, board numbers to replay a board, reset saved data, info line, console logs |
| 0.10.1 | Counter / timer / yellow-flag hints stay until the next tap or click anywhere (tapping the counter again closes it), instead of disappearing after 3 s |
| 0.10.0 | × close button in the top-right corner of every pop-up; level screen: no Exit button, Best only once a level is won; tapping the counter or timer explains it; first tap on a yellow flag explains why it doesn't open; "New game" instead of "Play again" |
| 0.9.0 | Zoom: pinch with two fingers (or the mouse wheel) to zoom in and out, drag with two fingers (or the wheel held) to move; no scroll bars, the view stays on the board. First time on Expert: a "Zoom in and out" hint with an animation |
| 0.8.0 | Board shape fits the screen: the same cells are rearranged for bigger cells (Expert 16×30 / 20×24 / 30×16, chosen at the start of a round); the magnifier only appears for touch, never with a mouse |
| 0.7.0 | Precise taps on small cells: slide the finger to aim, a magnifier shows the cells under it (Expert, and Intermediate on phones); thinner board margins (cells 4–10% bigger) |
| 0.6.1 | How to play: × close button in the top-right corner, works on every page |
| 0.6.0 | How to play: 4 pages, one per tap (open a cell, what a number means, red flag = lose, yellow flag), each a short animation with one line of text |
| 0.5.0 | Tutorial: new step that highlights a cell that must hide a red flag and asks to mark it (long press on phones, right-click on computers), then "Avoid the red flags! Good luck!" |
| 0.4.0 | Tutorial bubble in the middle of the screen (may cover the board, never the highlighted cell); How to play has a looping animation and much shorter text |
| 0.3.1 | Button words match their action: pause is now Resume / Menu (level screen) / Exit (leave Manosweeper); questions and Back say "go to the menu" or "exit" |
| 0.3.0 | "Are you sure you want to leave and lose your progress?" before restart, Change level, Exit to menu or Back during a game in progress |
| 0.2.2 | Class rules (tools/): tutorial state is no longer static (rule 6), docs moved into the game folder as `Docs~/` (rule 1), branch `game/gc26_minesweeper` |
| 0.2.1 | About 4% of boards need a guess again, on every level (MinesweeperBoard.GuessChance); measured 3.9% |
| 0.2.0 | No-guess boards: every board can be solved by logic from the first tap (MinesweeperSolver). Before: 11.5% / 33.8% / 89.3% of Beginner / Intermediate / Expert boards needed a guess |
| 0.1.2 | Editor: GC26 → Minesweeper → Version menu to bump the version and add the changelog row |
| 0.1.1 | Version number at the bottom of the screen; used for the Windows build |
| 0.1.0 | First playable version: levels, tutorial, How to play, pause, loss lines, Windows build |

## Windows build for other PCs
`GC26 → Minesweeper → Build Windows Player` makes `Builds/Manosweeper_Windows/` (not committed). Copy the whole folder (or its zip) to any Windows PC and run `Manosweeper.exe` — nothing to install.
