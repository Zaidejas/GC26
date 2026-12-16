# Manosweeper: Game Concept

**One line:** classic Minesweeper logic, made for one hand on a phone. Avoid the red flags!

| | |
|---|---|
| **Title** | Manosweeper |
| **Genre** | Single-player logic puzzle (Minesweeper-style) |
| **Platform** | Android phones and tablets (main); Windows PC; browser prototype |
| **Orientation** | Portrait |
| **Engine** | Unity 6 (URP), C# |
| **Language** | English |
| **Session length** | 10 seconds to a few minutes per round |

## Idea
A field of closed cells hides **red flags**. Tap a cell to open it: a number tells how many red flags touch it. Use the numbers to work out where the red flags are, mark them with **yellow flags**, and open every safe cell to win. Open a red flag and you lose. A loss shows a short, light-hearted line about red flags.

## What makes it different
- **Fair boards:** the first tap is always safe, and a logic solver checks the layout: Beginner never needs a guess, and on Intermediate and Expert at most 4% of the moves are guesses.
- **Built for touch:** long press for a yellow flag, a flag mode button, slide-to-aim, a magnifier for small cells, pinch zoom. Expert's 480 cells are rearranged to fit the screen.
- **Easy to learn:** a short tutorial in the first game, an animated "How to play", and short hints when the player taps the counters or a yellow flag.
- **Own content only:** all graphics and sounds are made in code.

## Levels
Beginner 9×9 (10 red flags), Intermediate 16×16 (40), Expert 16×30 (99). The best time on each level is saved.

## Audience
Players aged 10 and up who like short brain teasers on the bus, in a queue or on a break. It suits both Minesweeper fans who want the classic rules on a phone and newcomers, thanks to the tutorial and the hints. No account, internet or ads.

## Core loop
Pick a level → tap to open cells → read the numbers → mark yellow flags → open all safe cells (win, beat your best time) or hit a red flag (lose, read the line) → New game.

Full details: [Minesweeper_GDD.md](Minesweeper_GDD.md).
