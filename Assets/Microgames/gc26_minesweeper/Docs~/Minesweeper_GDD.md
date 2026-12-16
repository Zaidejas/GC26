# Manosweeper: Game Design Document (GDD)

| | |
|---|---|
| **Title** | Manosweeper (a Minesweeper-style game) |
| **Genre** | Single-player logic / puzzle game |
| **Engine** | Unity 6000.5.6f1 (URP), C#; project GC26, branch `game/gc26_minesweeper` |
| **Platform** | Android phones (main); Android tablets supported; iOS optional later |
| **Orientation** | Portrait only |
| **Input** | Touch: tap, long press, drag, pinch; Android Back button |
| **Target player** | Anyone who likes short logic puzzles on the go; one round lasts from 10 seconds to a few minutes, playable one-handed on small boards |
| **Related documents** | [Minesweeper_Concept.md](Minesweeper_Concept.md) (one-page concept), [Minesweeper_TDD.md](Minesweeper_TDD.md) (architecture, code, development plan and tasks), [Minesweeper_Prototype/](Minesweeper_Prototype/README.md) (playable browser prototype), [task board](https://github.com/users/Zaidejas/projects/6) |

> **How to open:** this is a Markdown file; it opens in any text editor and looks best in VS Code (`Ctrl+Shift+V`) or on GitHub. The prototype opens by double-clicking `Minesweeper_Prototype/index.html`.

---

## 1. Game concept

The player sees a rectangular field of closed squares. Some squares hide **red flags**. The player taps squares to open them one at a time. Each opened square shows how many red flags touch it, and the player uses those numbers to work out where the red flags are. The player **wins** by opening every square that doesn't hide a red flag and **loses** by opening a red flag. In short: **avoid the red flags**.

**Design pillars**
1. **Pure logic:** almost every situation can be solved by thinking, not guessing. The first tap is always safe.
2. **Made for fingers:** every action has a clear touch gesture, a mistaken tap is hard to make, and the board can be zoomed so cells are never too small to hit.
3. **Quick sessions:** a round can be started, paused (by leaving the app) and finished in moments; restarting takes one tap.
4. **Faithful to the classic:** the same rules as the original Minesweeper, adapted only where touch requires it.

### 1.1 Theme and terminology
The rules are classic Minesweeper, but the theme is **"avoid the red flags"**:

| In the game (what the player sees) | In this document and in the code |
|---|---|
| **Red flag**: a rectangular red flag hidden under a square; the hazard to avoid | "mine" (`IsMine`, `MineCount`) |
| **Yellow flag**: the marker the player places on suspicious squares | "flag" (`IsFlagged`, `ToggleFlag`) |

All text the player sees says "red flags", never "mines". In the rest of this document, "mine" means a hidden red flag and "flag" means the player's yellow flag.

### 1.2 Scope

#### Must have (MVP, done by the end of week 7)

- A grid of cells with randomly placed red flags, shown in portrait mode
- Every new board starts with all cells hidden; nothing is revealed until the player taps
- **Tap** reveals a cell; **long press** places or removes a flag (with a short vibration)
- A **flag-mode toggle button**: while it's on, a tap places a flag instead of revealing
- Numbers show how many mines touch each cell
- Revealing an empty (0) cell automatically opens its neighbours (flood fill)
- The first tap is always safe
- Win when every safe cell is revealed; lose when a red flag is revealed
- On a loss, the pop-up shows one random line from a list under the "lost" message; the list is a text file you can add lines to later
- UI: mine counter, timer, restart button, all inside the phone's **safe area** (clear of the notch and rounded corners)
- Runs on a real Android phone

#### Should have (weeks 8–10)

- Three difficulty levels designed for portrait: Beginner 9×9 with 10 mines, Intermediate 16×16 with 40, **Expert 16×30** with 99 (the classic 30×16 board turned upright)
- A main menu scene; the Android **Back** button works
- **Pinch to zoom and drag to pan**, needed so Expert cells are big enough to tap
- Chording: tap a revealed number whose flags are all placed to open its remaining neighbours
- Best times saved with `PlayerPrefs`
- Timer pauses when the app goes to the background
- Sound effects, vibration, settings for sound and vibration on/off

#### Nice to have (only if there is time left)

- Small animations (tile pop, camera shake)
- Google Play internal-testing release
- iOS build (needs a Mac and an Apple developer account)
- A custom board size

What is left out of the game is listed in section 10.

## 2. Game elements

### 2.1 The board
- A grid of squares (cells). Its size and number of mines depend on the difficulty.
- Each cell either hides a **mine** or is **safe**.
- Each safe cell has a **number** from 0 to 8: how many of its up to 8 neighbours (horizontal, vertical and diagonal) contain mines.

```
 Neighbours of X:
 ┌───┬───┬───┐
 │ ↖ │ ↑ │ ↗ │
 ├───┼───┼───┤
 │ ← │ X │ → │
 ├───┼───┼───┤
 │ ↙ │ ↓ │ ↘ │
 └───┴───┴───┘
 Corner cells have 3 neighbours, edge cells have 5, all others have 8.
```

### 2.2 Cell states

| State | Looks like | Meaning |
|---|---|---|
| Hidden | Raised grey tile | Not opened yet |
| Pressed | Hidden tile, slightly darker | A finger is currently on it |
| Flagged | Hidden tile with a **yellow** flag | The player thinks a red flag is hidden here |
| Revealed, empty (0) | Flat, blank tile | No mines nearby |
| Revealed, number 1–8 | Flat tile with a coloured number | That many mines nearby |
| Red flag (after a loss) | **Rectangular red flag** on a flat tile | A red flag the player did not find |
| Hit red flag | Red flag on a dark tile with a bright border | The red flag the player tapped |
| Wrong flag (after a loss) | Yellow flag with a cross | A yellow flag was placed on a safe cell |

**Number colours** (classic): 1 blue, 2 green, 3 red, 4 dark blue, 5 dark red, 6 teal, 7 black, 8 grey. Numbers are bold and large so they're readable on a small screen.

### 2.3 Difficulty levels
Boards are arranged for a **tall, portrait** screen.

| Level | Size (columns × rows) | Mines | Mine density | On a typical phone |
|---|---|---|---|---|
| Beginner | 9 × 9 | 10 | 12% | Whole board fits with large cells; no zoom needed |
| Intermediate | 16 × 16 | 40 | 16% | Whole board fits; zoom helps on small phones |
| Expert | 16 × 30 | 99 | 21% | Whole board fits; small cells, made easy to hit by slide-to-aim and the magnifier (3.5). On wider screens the same 480 cells can be arranged as 20 × 24 or 30 × 16 |

Expert is the classic 30×16 board turned upright, so it has the same difficulty as the original. (A custom board size is a future idea, section 11; it is not in the game.)

### 2.4 Characters
Manosweeper has no characters or story: it's a pure logic puzzle. The only "face" is the smiley button in the top bar, which reacts to the game: 🙂 normal, 😮 while a finger is on a cell, 😵 after a loss, 😎 after a win. Tapping it starts a new board.

## 3. Rules

### 3.1 Starting a round
1. A round always starts from the **difficulty choice**: the app opens on it, and the player picks Beginner, Intermediate or Expert before any board is shown.
2. The round starts in the **Ready** state: **every cell is hidden**, the timer shows `000`, and the counter shows the total number of red flags. The game never opens or marks any cell by itself before the player's first action; this is true for every new board (from the menu, the face button or New game).
3. Mines are **not** placed until the first reveal.
4. On the first tap that reveals a cell, mines are placed randomly, but **never on the tapped cell or its 8 neighbours**. So the first tap always opens a 0, which opens an area of the board.
   - **How much guessing:** the red flags are placed once, at that first tap, and never move afterwards. Before the first cell opens, a logic solver plays the layout from that tap the way a careful player would. It counts the **moves** (opening clicks; a flood fill is one click) and the **guesses** (clicks made while no cell can be proven safe). Layouts that don't fit the level's rule are thrown away and re-rolled, so the player only ever sees a fitting board:
     - **Beginner:** logic only, never a guess.
     - **Intermediate and Expert:** **at least one guess**, but **at most 4% of the moves** are guesses (one guess is always allowed). Typically about 60–90 moves on Intermediate (1–3 guesses allowed) and 150–200 on Expert (6–8 allowed).
     - If no fitting layout is found within 1.5 seconds (1000 tries), the closest one is kept.
     - The guess count assumes lucky guesses; a wrong guess still loses, as in classic Minesweeper.
     - The debug menu (6.8) can switch Intermediate and Expert back to the older rule: about 4% of whole boards need a guess (any number of guesses), the rest are logic only. (Measured on 400 boards per level, purely random layouts needed a guess in 11.5% of Beginner, 33.8% of Intermediate and 89.3% of Expert boards; the older rule made that 3.9% on each level.)
5. The timer starts on that first reveal and the round enters the **Playing** state.

### 3.2 Opening a cell (tap)
- **Mine:** the round is lost immediately.
- **Number 1–8:** only that cell opens.
- **0 (empty):** the cell opens, and all its neighbours open automatically. Any neighbour that is also a 0 opens its neighbours too, and so on. This chain stops at numbered cells, so an empty region opens along with its numbered border ("flood fill").
- Tapping a flagged cell does nothing (in normal mode). The first time this happens (each time Manosweeper is opened) a short hint below the top bar says: "A cell with a yellow flag doesn't open. Long press (computers: Right-click) it to remove the flag."
- A cell opens when the finger is **lifted**, not when it touches. While the finger is down it can **slide to aim**: the cell under the finger is the one that opens on release (see 3.5). Lifting the finger outside the board opens nothing.

### 3.3 Flagging (long press, right-click, or tap in flag mode)
There are three ways to flag, so players can choose what's comfortable:
- **Right-click** (computers, a must): a right mouse click on a hidden cell places a yellow flag at once, or removes it, in either mode. It works however the UI's input is set up (the game reads the right button itself), including inside the GC26 main menu. A right-click on something covering the board (a pop-up, the tutorial bubble, a hint, the bars) never flags the cell behind it. Unity's Device Simulator has no right button (it turns the mouse into a finger): use long press there.
- **Long press** (hold about 0.4 s) on a hidden cell places a flag, or removes one. The phone gives a short vibration to confirm.
- **Flag mode:** the button in the bottom bar switches between ⛏ **Reveal mode** (default) and 🚩 **Flag mode**. In flag mode a normal tap places or removes a flag. Long press still flags in both modes.

Rules for flags:
- A flagged cell is protected: it can't be opened by a tap or by flood fill.
- Opened cells can't be flagged.
- Flags are only a note for the player. The game doesn't check whether they're correct until the round ends.

### 3.4 Chording (open a number's remaining neighbours)
- Tapping an **opened number** whose neighbouring flags **equal that number** opens all of its other hidden, unflagged neighbours at once. This works in both reveal and flag mode.
- If the number of flags doesn't match, nothing happens.
- If one of those flags is wrong, chording opens a mine and the round is lost.

### 3.5 Small cells: board shape, zoom, aim and magnifier (no scroll bars)
Zoomed out, the whole board always fits the screen. On a phone, 16 columns can't be wider than about **4 mm each** (screen width ÷ 16), while a comfortable touch target is 7–9 mm. So the player can zoom in, and tapping is made precise even without zooming:

| Screen | Expert cell size |
|---|---|
| Phone 16:9 (1080×1920) | about 3.4 mm |
| Phone 20:9 (1080×2400) | about 4.1 mm |
| Small phone (720×1600) | about 4.0 mm |
| Tablet (1536×2048) | about 5.9 mm |

- **Zoom:** on phones, **pinch with two fingers** to zoom in and out and **drag with two fingers** to move the zoomed view; on computers the **mouse wheel** zooms around the pointer and **dragging with the wheel held** moves the view. Zooming stops when cells look about 130 units big (Beginner never zooms: its cells are already that big). There are no scroll bars, and the view is held on the board: zoomed out, the whole board fits; zoomed in, its edges can't be dragged away from the screen's edges. Every new board starts zoomed out. One finger (or the left button) still only aims and taps, so a pinch never opens or flags a cell, even when one finger lifts before the other.
- **Zoom hint:** the first time Expert opens (saved, so only once), a pop-up "Zoom in and out" plays a short looping animation: two fingers spread and the board grows, they drag and it moves, they pinch and it shrinks (on computers a pointer shows "scroll ▲", "wheel + drag", "scroll ▼"), with one caption and a **Got it** button (Back also closes it). If the tutorial is running on that board, the hint comes right after it.
- **Slide to aim:** the finger can slide while pressed; the cell under it is highlighted and is the one that opens when the finger is lifted. Holding still on a cell for 0.4 s still puts a yellow flag (the wait starts again after each slide).
- **Board shape fits the screen:** when a new board starts, its cells may be rearranged to fill the free space better: the same number of cells and red flags, only the outline changes. Expert can be 16×30 (tall phones), 20×24 (wider portrait screens, tablets) or 24×20 / 30×16 (landscape windows on PC); the game picks whichever gives the biggest cells, and keeps the level's own shape on a tie. Beginner and Intermediate stay square. The shape is chosen again if the window changes before the first move; after that it stays for the whole round. On a tall phone 16×30 is already the best fit, so phones are unchanged.
- **Magnifier (touch only):** when cells look small (Expert or Intermediate on phones, not zoomed in enough) and the player uses a finger, a box above the finger shows the 3×3 cells around it **enlarged**, with the cell that will be hit framed in yellow. It appears after a short moment (0.12 s), so quick taps don't flash it. Near the top of the board it shows below the finger instead, and it always stays on screen. A mouse never shows it: the pointer doesn't hide the cell.
- The board uses almost the whole space between the bars (thin margins), which makes cells 4–10% bigger than before.

### 3.6 Mine counter
- Shows **total red flags − yellow flags placed**.
- It can go below zero if the player places more flags than there are mines. That's a hint that some flags are wrong.

### 3.7 Timer
- Counts whole seconds from the first reveal.
- **Pauses** while the app is in the background (Home button, phone call, screen locked) and while the "How to play" pop-up is open, and continues afterwards.
- Stops when the round is won or lost.
- Stops at 999.

### 3.8 Winning
- The round is won as soon as **every safe cell is opened**. Flags aren't needed to win.
- On a win: the timer stops, every remaining mine is flagged automatically, the mine counter shows `000`, the face shows 😎, and the win sound plays.
- If the time is lower than the saved best time for that difficulty, it becomes the new **best time** and the player sees a "New record!" message.

### 3.9 Losing
- The round is lost as soon as a mine is opened, by a normal tap or by chording.
- On a loss: the timer stops, the tapped red flag is highlighted, all other red flags are shown, wrongly placed yellow flags are crossed out, the face shows 😵, the loss sound plays, the phone vibrates, and the camera shakes briefly.
- The loss panel shows **one randomly picked line** from the loss lines list under the "lost" message (see 6.4).

### 3.10 After the round
- The board can't be changed any more after a win or loss, but the player can still zoom and pan to look at it.
- The player can restart (face button or **New game**) or return to the menu (**Menu** button or Android **Back**).

## 4. Controls

| Gesture | Where | Action |
|---|---|---|
| Tap | Hidden cell, reveal mode | Open it |
| Tap | Hidden cell, flag mode | Place or remove a flag |
| Long press (~0.4 s) | Hidden cell, any mode | Place or remove a flag (with vibration) |
| Right mouse click (computer) | Hidden cell, any mode | Place or remove a flag at once |
| Tap | Opened number | Chord |
| Finger held on the board | — | Tile looks pressed; face changes to 😮; on small cells a magnifier shows the cells under the finger |
| Slide while pressed | Board | Aim at another cell; it opens on release |
| Two-finger pinch | Board | Zoom in or out (3.5) |
| Two-finger drag | Board, zoomed in | Move the view (no scroll bars; it stays on the board) |
| Mouse wheel / drag with the wheel held | Board (computer) | Zoom around the pointer / move the view |
| Tap face button | Top bar | Restart with the same difficulty (asks first during a game in progress, 6.7) |
| Tap **?** button | Top bar (right) | Open the "How to play" pop-up; OK or a tap anywhere closes it |
| Tap ⛏/🚩 button | Bottom bar | Switch between reveal and flag mode |
| Tap Menu button / Android **Back** | Game screen | Back to the main menu (asks first during a game in progress, 6.7) |
| Android **Back** | Manosweeper's first menu page | Same as **Lobby** (asks first) |

All buttons are at least 48 dp (about 9 mm) so they're easy to hit with a thumb. The flag-mode button is at the bottom, within thumb reach.

## 5. User flow

### 5.1 Screen flow

```
          ┌───────────────┐   Back
 Launch ─►│   Main Menu   │──────────► app closes
          └──┬─────────┬──┘
   choose    │         │ ⚙ Settings
   difficulty│         ▼
             │   ┌───────────────┐
             │   │ Settings panel│ sound / vibration on-off
             │   └───────────────┘
             ▼                                    Menu button / Back
          ┌───────────────┐                       from any state
          │  Game: Ready  │◄─────────────┐        ──► Main Menu
          └──────┬────────┘              │
                 │ first reveal tap      │ Restart
                 ▼                       │ (face / New game)  
          ┌───────────────┐              │ from any state
          │ Game: Playing │──────────────┤
          └───┬───────┬───┘              │
   all safe   │       │ mine opened      │
   cells open ▼       ▼                  │
      ┌──────────┐ ┌──────────┐          │
      │   Won    │ │   Lost   │──────────┘
      │ (record?)│ │          │
      └──────────┘ └──────────┘

 The app always opens on the Main Menu (difficulty choice); there is no
 splash or intro screen. Every new board starts with all cells hidden.

 Leaving the app (Home, call, lock) at any time pauses the timer;
 returning continues the same round.
```

### 5.2 Step-by-step: first-time player
1. The player opens the app and the **difficulty choice (Main Menu)** appears straight away.
2. The player taps **Beginner**. The **Game** screen loads with a 9×9 board filling the width of the screen, **all cells hidden**; the counter shows `010` and the timer `000`.
3. Because it's the first game since opening the app, the **tutorial** (6.5) asks them to tap any cell. They tap; it is always safe, an area opens, and the timer starts.
4. The tutorial highlights the opened cell with the biggest number: "This cell has 3 red flags around it — be careful!" The player taps **Got it** (or just keeps playing).
5. The player studies the numbers, long-presses cells they're sure hide red flags (the phone buzzes and a yellow flag appears), and taps cells they're sure are safe.
6. **Either:**
   - **a.** All safe cells are open → **Win**: 😎, the time is shown and maybe saved as a record. **Or:**
   - **b.** The player opens a mine → **Lose**: the phone vibrates and all mines are shown, 😵.
6. The player taps **New game**, or presses **Back** to return to the menu and choose another difficulty.

### 5.3 Step-by-step: experienced player
1. Menu → **Expert**. The 16×30 board appears fully zoomed out.
2. First tap → a large area opens.
3. The player pinches to zoom into one area and drags to move around.
4. The player switches to 🚩 flag mode for quick flagging, then taps numbers to **chord** and clear cells fast.
5. A phone call interrupts; the timer pauses. After the call the player returns and continues.
6. Wins in 142 s → "New record!" → the best time for Expert is updated in the menu.
7. Taps **New game** at once to try for a better time.

## 6. Screens

All layouts are **portrait** and stay inside the phone's **safe area** (clear of the notch, camera hole and rounded corners).

### 6.1 Main Menu (the first screen)
Two pages under the game's name. The menu always opens on the first one.
```
┌───────────────────────────┐   ┌───────────────────────────┐
│    Avoid the red flags    │   │    Avoid the red flags    │
│       MANOSWEEPER         │   │       MANOSWEEPER         │
│                           │   │      Choose a level       │
│  ┌─────────────────────┐  │   │  ┌─────────────────────┐  │
│  │        Play         │  │   │  │ Beginner            │  │
│  └─────────────────────┘  │   │  │ 9×9 · 10 red flags  │  │
│  ┌─────────────────────┐  │   │  └─────────────────────┘  │
│  │      Settings       │  │   │  ┌─────────────────────┐  │
│  └─────────────────────┘  │   │  │ Intermediate        │  │
│  ┌─────────────────────┐  │   │  │ 16×16 · 40 red flags│  │
│  │        Lobby        │  │   │  └─────────────────────┘  │
│  └─────────────────────┘  │   │  ┌─────────────────────┐  │
│                           │   │  │ Expert              │  │
│                           │   │  │ 16×30 · 99 red flags│  │
│                           │   │  └─────────────────────┘  │
│                           │   │  ┌─────────────────────┐  │
│                           │   │  │        Back         │  │
│                           │   │  └─────────────────────┘  │
└───────────────────────────┘   └───────────────────────────┘
        home page                       levels page
```
- **Home page:** **Play** (big, yellow), **Settings** and **Lobby**, in the middle of the screen. **Play** opens the levels page.
- **Under those buttons:** a small looping animation of the game on a 6×4 demo board: a finger taps a cell and an area opens, long-presses a cell (a yellow ring fills) to place a yellow flag, taps a number open, places a second flag, then the board resets. It's decoration only (taps go through to nothing) and runs only while the home page is shown.
- **Levels page:** "Choose a level", then the three levels, each showing the board size and the number of red flags, and **Best: N s** once that level has been won. Tapping a level starts a game. **Back** (also Esc / Android Back) returns to the home page.
- At the top of both pages: the game's name, **Manosweeper**, in red, with the motto "Avoid the red flags" above it. The same name is the tile title in the GC26 main menu, the window title and the file name (`Manosweeper.exe`).
- The menu has **no instructions text**; new players learn the controls from the first-game tutorial (6.5) and the **?** button in the game (6.6).
- **Settings** opens the settings panel (6.9): **Sound** on/off and **Vibration** on/off.
- **Lobby** (RULES.md rule 9) is on this page, in the pause menu and on the win/loss panel: it leaves Manosweeper and returns to the GC26 main menu with all the games' icons (`exit(score)`, once). Android Back / Esc on this page works as Lobby. It always asks first ("Are you sure you want to go to the lobby?"; during a game: "… and lose your progress?").
- The Lobby button is always shown. When Manosweeper runs on its own (its own Windows / Android build, or Play on its scene), there is no GC26 menu: Lobby then closes the app (only when `MicrogameRunner.IsRunning` is false; in the Unity Editor it stops Play mode). Manosweeper never loads the GC26 menu scene itself.
- **Menu** in the game (pause, end-of-round panel) returns to the home page.
- A level shows **Best: N s** only once it has been won; before that its line shows just the size and red flags.
- Every pop-up (How to play, pause, "Are you sure?", zoom hint, settings) has a **× close button in its top-right corner**. It does the safe thing: pause × = Resume, "Are you sure?" × = Keep playing. The tutorial bubble has no ×: a tap anywhere moves it to its next message (6.5). The end-of-round panel ("You won!" / "You hit a red flag!") has no ×: its only choices are **New game** and **Menu**, and while it shows the Reveal / Flag buttons are hidden. The loss panel is dark red with a red edge, so it doesn't look like the other windows; the win panel keeps the normal colour.
- The tutorial bubble is compact (760 units wide, centred), not the full width of the screen.
- The strips outside the safe area (notch at the top, gesture bar at the bottom) have the game's background colour, not black.
- The version number is a little bigger and sits in its own clear strip under the bottom bar and the Settings button.
- **Lobby** never becomes a dead button: if `exit` was already called, it closes Manosweeper's own app (on its own only).

### 6.2 Game screen
```
┌───────────────────────────┐
│       (notch / status)    │
│ [☰] 010   🙂   000   [?] │  ← top bar: menu, red flag counter, face, timer, help
├───────────────────────────┤
│ ┌─┬─┬─┬─┬─┬─┬─┬─┬─┐       │
│ │ │ │ │1│■│■│■│■│■│       │
│ ├─┼─┼─┼─┼─┼─┼─┼─┼─┤       │
│ │ │ │1│2│■│🚩│■│■│■│      │  ← board: fills the width; pinch to zoom,
│ ├─┼─┼─┼─┼─┼─┼─┼─┼─┤          drag to pan
│ │  ...                    │
│ └─┴─┴─┴─┴─┴─┴─┴─┴─┘       │
│                           │
├───────────────────────────┤
│      [ ⛏  |  🚩 ]         │  ← bottom bar: reveal/flag mode toggle
│       (home indicator)    │
└───────────────────────────┘
```
- In the sketches, 🚩 stands for the player's **yellow** flag (on the board and on the mode toggle).
- **Menu button** (☰, top left): back to the main menu.
- **Red flag counter**: red flags minus yellow flags, three digits. Tapping it (or the timer) shows a short hint below the top bar until the next tap or click anywhere (on the hint, on the same counter again, on the board…; that tap only closes the hint, it doesn't open a cell under it): "Red flags left to find: all red flags minus your yellow flags" / "Time in seconds since your first tap".
- **Face button** (centre): shows the state and restarts the round when tapped.

  | Face | When |
  |---|---|
  | 🙂 | Ready or Playing |
  | 😮 | A finger is held on the board |
  | 😎 | Won |
  | 😵 | Lost |

- **Timer**: seconds, three digits.
- **Help button** (?, top right): opens the "How to play" pop-up (6.6).
- **Mode toggle** (bottom): the active mode is highlighted. It sits at the bottom so the thumb can reach it easily.
- The board starts zoomed so it fills the space between the bars.

### 6.3 End-of-round message
A panel that slides up from the bottom, so the board stays visible above it and can still be zoomed and panned to study it.
- Win: "You won! Time: 37 s" (+ "New record!" if applicable) — [New game] [Menu]
- Loss: "You hit a red flag!", with **one random line from the loss lines list** below it in smaller text — [New game] [Menu]

### 6.4 Loss lines
- A list of short lines, one of which is picked at random each time the player loses and shown under the "lost" message.
- The list is a plain text file in the project (`Assets/Text/loss_lines.txt`), **one line per entry**. To add lines later, add new lines to the file and rebuild the app; no code changes are needed.
- Empty lines are ignored, and lines starting with `#` are comments (not shown).
- The panel's text box wraps long lines, but lines should be short (about 80 characters or less) to read well on a phone.
- If the list is empty, only the "lost" message is shown.

### 6.5 First-game tutorial
A short tutorial runs in the **first game each time Manosweeper is opened** (from the GC26 menu, or as its own app), whatever difficulty the player chooses. Later games before leaving Manosweeper don't show it. It is a message bubble **in the middle of the screen, on top of the board**, with no × button.

**Taps during the tutorial:**
- **Only one opening tap:** the first tap (step 1) opens cells. After it, until the tutorial ends, a tap that would open a cell, or open a number's neighbours, opens nothing and **moves the tutorial to its next message** instead.
- **A tap anywhere moves on:** on the board, or on the bubble itself, from step 2 on (the same as the bubble's button). Step 1 waits for the first tap on a cell.
- **Yellow flags without limits:** long press, right-click and taps in Flag mode place and remove yellow flags as often as the player likes, in every step.

1. **Before the first tap:** "Tap any cell to start. Your first tap is always safe." The bubble has no button; it waits for the tap.
2. **After the first tap:** the opened cell with the **biggest number** gets a pulsing yellow outline (if several share the biggest number, the first one found is used; on a big board the view scrolls to it). The bubble says: **"This cell has *N* red flags around it — be careful!"** ("1 red flag" when N is 1). It has a **Got it** button. **Got it**, a tap anywhere, or a yellow flag goes to step 3.
3. **Mark a red flag:** the game finds a hidden cell that the numbers prove must hide a red flag (next to an opened number whose hidden neighbours are exactly as many as its missing red flags) and highlights it. The bubble says: **"The numbers show this cell must hide a red flag. Long press it (or use the Flag button) to mark it with a yellow flag."** On a computer it says **"Right-click it"** instead of "Long press it". Unity's Device Simulator counts as a phone (it turns the mouse into a finger, so right-click doesn't exist there), so it says "Long press"; the same rule picks the words in How to play, the yellow-flag hint and the zoom hint. The step ends when that cell gets a yellow flag (long press, right-click, or a tap in Flag mode), or with **Skip** or a tap anywhere. Yellow flags on other cells are allowed and keep this step. If the board has no such cell yet, this step is skipped.
4. **Send-off:** **"Avoid the red flags! Good luck!"** with a **Let's go!** button, in the middle of the screen. **Let's go!**, a tap anywhere, or a yellow flag closes the tutorial. When step 3 ended with the player's yellow flag, the bubble first disappears for **1 second** while the new flag stays framed (the timer is paused), so the player sees what they did; then the send-off appears, moved up or down so it never covers that flag. (After **Skip** it appears at once.)

The tutorial also closes at once if the round is won or lost, or the player leaves the game.

- The bubble is shown **in the middle of the screen** and may cover part of the board, but **never the highlighted cell**: if it would, it moves just above that cell, or just below it when there's no room above.
- It counts as seen for this session once step 2 has appeared. Nothing is saved: closing and reopening the app shows it again. If the player leaves a game before their first tap, the tutorial starts again in their next game.

### 6.6 "How to play" pop-up
Opened any time during a game with the **?** button at the right end of the top bar.

```
┌───────────────────────────┐
│░░░░░░░░░░░░░░░░░░░░░░░░░░░│  ← the rest of the screen is dimmed
│░┌───────────────────────┐░│
│░│      How to play   [×]│░│  ← × closes it
│░│    ┌──┬──┬──┬──┐      │░│
│░│    │  │  │1 │■ │  ●   │░│  ← animated 4×3 demo board,
│░│    ├──┼──┼──┼──┤      │░│    ● = the "finger"
│░│    │  │  │2 │■ │      │░│
│░│    ├──┼──┼──┼──┤      │░│
│░│    │  │  │1 │■ │      │░│
│░│    └──┴──┴──┴──┘      │░│
│░│  Tap a cell to open it│░│  ← one short line per page
│░│         1 / 4         │░│  ← page number
│░│      [   Next   ]     │░│  ← "Got it" on the last page
│░└───────────────────────┘░│
│░░░░░░░░░░░░░░░░░░░░░░░░░░░│
└───────────────────────────┘
```

**Four pages, one per tap.** Each page loops a short animation with one line of text:

| Page | Animation | Text |
|---|---|---|
| 1 / 4 | The finger taps a hidden cell and an area opens, cell by cell | Tap a cell to open it |
| 2 / 4 | The "2" pulses in a yellow frame; the two red flags it counts fade in around it | A number = how many red flags touch it |
| 3 / 4 | The finger taps a hidden cell: dark tile with a red flag, the board shakes | Tap a red flag and you lose! |
| 4 / 4 | The finger holds a hidden cell while a yellow ring fills, then a yellow flag appears | Long press to mark it with a yellow flag (on a computer: "Right-click …") |

**Behaviour:**
- A tap **anywhere** (or the **Next** button) shows the next page. On the last page the button says **Got it**, and a tap closes the pop-up.
- An **×** button in the top-right corner of the pop-up closes it at once, on any page.
- It always starts again at page 1 when opened.
- The taps never reach the board, so they can't open or flag a cell by accident.
- The timer is paused while the pop-up is open.
- Android **Back** closes the pop-up first; a second Back goes to the menu.
- The pop-up doesn't change the round in any way and can be opened as often as the player wants, also during the tutorial or after the round ends.

### 6.7 "Are you sure?" before losing progress
Anything that would throw away a **game in progress** asks first. A game is in progress from the first opened cell until the round is won or lost; before the first tap, or after the round ends, there is nothing to lose and the action happens at once.

| Action | Question | "Yes" button |
|---|---|---|
| Face button (restart) | Are you sure you want to start a new game and lose your progress? | New game |
| Pause → Menu | Are you sure you want to go to the menu and lose your progress? | Menu |
| Pause → Lobby or win/loss panel → Lobby (game in progress) | Are you sure you want to go to the lobby and lose your progress? | Lobby |
| Lobby with no game in progress, or Back / Esc on the first menu page | Are you sure you want to go to the lobby? (safe button: **Stay**) | Lobby |
| Android Back / Escape in the game | Are you sure you want to go to the menu and lose your progress? | Menu |

**Button words mean the same everywhere:**
- **Menu** = Manosweeper's own main menu, the level screen (pause menu, end-of-round panel, Back in the game).
- **Lobby** = leave Manosweeper: back to the GC26 menu (start screen, pause menu, win/loss panel). On its own, it closes the app.

The pause menu (☰ in the top bar) has **Resume**, **Settings**, **Menu** and **Lobby**.

- Two buttons: **Keep playing** (big, yellow, on top: the safe choice) and the red "Yes" button.
- Only the buttons close it; a tap next to the dialog does nothing, so a stray tap can't decide for the player. Android Back means **Keep playing**.
- **Keep playing** returns to the same game exactly as it was. The timer is paused while the question is shown.

### 6.9 Settings
Opened with the **Settings** button on the level screen and in the pause menu. A pop-up like the others (× in the corner, Back closes it; opened from pause, closing it returns to pause):
- **Sound: On / Off**: a click plays when it's switched on.
- **Vibration: On / Off**: a short buzz when it's switched on; a note says vibration works on phones.
- **Done** closes it. Both choices are saved at once (section 8).

### 6.8 Debug mode (testing only)
For testing. It exists only in the Unity Editor and in **development builds**; a normal build has none of it.

- **Open:** F1 on a computer, or **5 quick taps on the version number** at the bottom of the screen (within 2 s). It is a pop-up like the others (× in the corner, Back/Esc closes it, the timer pauses).
- **Info line:** board number, level and shape, first tap, cell size, zoom, and whether the input is touch or mouse.
- **Show red flags (On/Off):** hidden cells with a red flag show it faintly. Red flags only exist after the first tap.
- **Win now / Lose now:** ends the round at once (taps the middle cell first if nothing is open yet). Win now saves a best time like a real win; use Reset saved data afterwards.
- **Next safe cell:** opens a safe cell, preferably next to the opened area.
- **Board number + Play board:** every board has a 6-digit number. The same number, board shape and first tap give exactly the same board, so a bug report can say e.g. "board 482913, 20×24, first tap 4,7". Type the number and press Play board to start that board.
- **Guessing: ≤4% of moves / 4% of boards (old):** switches the rule for Intermediate and Expert boards (3.1), from the next board on. Not saved: every start uses ≤4% of moves. Beginner is always logic only. The console log shows each new board's moves, guesses and guess share.
- **Reset saved data:** clears the best times and the zoom hint, and shows the tutorial and the yellow-flag hint again.
- **Logs:** new boards (number and shape), taps, yellow flags, wins and losses go to the Unity console / player log as `[gc26_minesweeper] …`.

## 7. Feedback: audio, vibration and visuals

| Event | Visual | Sound | Vibration |
|---|---|---|---|
| Finger down on a hidden cell | Tile looks pressed, face 😮 | — | — |
| Open one cell | The cell opens | Soft click | — |
| Flood fill / chord | The area opens | Short rising sweep | — |
| Place or remove a yellow flag | Yellow flag appears or disappears | Short tick | Short buzz (long press only) |
| Lose | Hit red flag highlighted, all red flags shown, wrong yellow flags crossed out, 😵, random loss line | Low buzz | Yes |
| Win | Remaining red flags covered with yellow flags, 😎 | Four-note jingle | — |
| New record | "New record!" text | — (the jingle is enough) | — |

All sounds are made in code (short tones), so the game ships no audio files and uses no outside content. Sound and vibration can each be turned off in **Settings** (6.9); the choices are remembered. Sound volume follows the device's media volume. Vibration only works on phones.

## 8. Saved data

Stored locally on the phone with `PlayerPrefs`:

| Key | Value |
|---|---|
| `best_Beginner`, `best_Intermediate`, `best_Expert` | Best winning time in seconds |
| `sound` | 1 = on, 0 = off |
| `vibration` | 1 = on, 0 = off |
| `zoom_hint_seen` | 1 once the "Zoom in and out" hint was shown |

(Each key is stored as `MicrogameSave.Key("gc26_minesweeper", key)`, as the class rules require.)

No account, internet connection or special permissions are needed. Uninstalling the app deletes this data.

## 9. Edge cases

| Situation | Expected behaviour |
|---|---|
| First tap near a corner or edge | The safe area is clipped to the board; the tap is still safe |
| Long press before the first reveal | The flag is placed; the timer doesn't start |
| Finger moves while pressed | Aims at the cell now under the finger; that cell opens on release (3.5) |
| Finger slides off the board and is lifted there | Nothing opens |
| Second finger touches during a tap | Becomes a pinch; the tap is cancelled |
| Touch starts on a button | Only the button reacts, never the cell behind it |
| Touch outside the board (empty margin) | Ignored |
| More flags than mines | Counter goes negative (e.g. `-02`) |
| Chord with the wrong number of flags | Nothing happens |
| App goes to background mid-round (call, Home, lock) | Timer pauses; the round is still there on return |
| Android closes the app while it's in the background | The round is lost (not saved); best times and settings are kept |
| Restart in the middle of a round | New board, timer reset; no best time saved |
| Timer reaches 999 | Stays at 999; the round continues |
| Phone with a notch or rounded corners | UI stays inside the safe area |
| Tablet or very tall phone | Board and UI scale; the board stays centred |
| Phone rotated | Nothing happens; the game stays in portrait |
| App reopened, or Back to the menu and a level chosen again | A brand-new board with all cells hidden; nothing from the previous board is shown |
| Loss lines list is empty | Only the "lost" message is shown |
| Very long loss line | The text wraps inside the panel |
| First game: player switches to flag mode or long-presses before the first tap | The tutorial keeps waiting for the first reveal tap |
| First game: player leaves before the first tap | The tutorial starts again in the next game |
| App closed and opened again | The tutorial shows again in the first game |
| Player taps the board area to close "How to play" | The pop-up closes; no cell is opened or flagged |
| Android Back while "How to play" is open | The pop-up closes; the game stays open |
| Restart, Menu or Back before the first tap (and no yellow flag yet), or after a win or loss | Happens at once, no question (nothing to lose) |
| Yellow flags placed before the first tap, then Restart, Menu or Back | Asks "Are you sure…?" first: the flags are progress too |
| Tutorial explanation (steps 2–4) on screen | The timer stands still while the player reads; it runs again after "Let's go!" or the next move |
| App comes back from the background, or the PC window gets focus again | The time away isn't counted (any frame over 0.25 s counts as 0.25 s) |
| Finger held on an opened number longer than the long-press time | Nothing happens while holding; lifting the finger still taps it (opens its neighbours if the flags match). Long press only acts on hidden cells |
| A second finger taps Flag / Reveal while the first holds a cell | The held cell acts in the mode it was pressed in |
| Enter, Space, arrow keys or WASD on a computer | Do nothing (no button stays selected after a click); Esc works as Back |
| Lobby (start screen, pause, win/loss panel, or Back on the start screen) at any time | Always asks "Are you sure you want to go to the lobby?" first |
| Android Back while "Are you sure?" is shown | Same as **Keep playing** |
| Very narrow phone (320 px wide) | The top bar's digits get slightly smaller so all five items (menu, counter, face, timer, ?) fit |
## 10. Out of scope

Landscape mode on phones, a web version of the Unity game (the browser prototype covers the web), multiplayer, online leaderboards, ads and in-app purchases, saving an unfinished round, and replays.

## 11. Possible future ideas

- iOS version
- Save and resume an unfinished round
- Lighter, shorter haptic "ticks" using a native haptics plugin- Dark theme
- Daily puzzle with a shared seed
- Statistics: games played, win rate, longest streak
- Google Play Games achievements

## 12. Prototype

A simple playable browser version of these rules is in [Minesweeper_Prototype/](Minesweeper_Prototype/README.md). Open `Minesweeper_Prototype/index.html` in any browser (no installation or internet needed) to try the rules, touch controls, first-game tutorial and loss lines before building the Unity version. (Reload the page to see the tutorial again.) It leaves out zoom/pan, sounds and settings.
