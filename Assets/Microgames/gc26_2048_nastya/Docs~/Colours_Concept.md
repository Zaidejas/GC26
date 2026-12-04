# Runes of 2048 — Concept

| | |
| --- | --- |
| **Title** | Runes of 2048 (ID `gc26_2048_nastya`) |
| **Genre** | Puzzle, sliding number tiles (2048-style), single player |
| **Platforms** | Android (portrait and landscape, touch) and Windows (keyboard and mouse); built in Unity 6 |
| **Audience** | 10+, casual players; short sessions of 2–10 minutes on the phone or between tasks on a PC |
| **Language** | English |
| **Version** | 1.0.15 (major.minor.build; the last number is the build and grows with each scene update) |

## Idea

One swipe moves every tile on a 4×4 board. Two equal tiles merge into one with double the value, and the score
grows by the new number. After each move a new 2 or 4 appears. The goal is a 2048 tile; the game ends when the
board is full and nothing can merge. The rules take ten seconds to learn, but every move asks to think one step
ahead: keep the big tile in a corner and build towards it.

## What makes it ours

- **Mediterranean Coast palette:** calm natural tones for small tiles (chalk, sea sage, olive) that turn into
  bright berry colours with a soft glow for big ones; 2048 pulses.
- **Tutorial inside the game:** the first game starts with short comments under the board that explain each
  rule as it happens; then a "Make 2048!" window, and the player goes on alone.
- **Feel:** short slide, merge and spawn animations, a bump on an invalid move, and our own generated sounds
  whose pitch rises with the tile value.
- **Themes:** Basic Theme, Synthwave, Darksynth and Nu Disco, each with its own colours, glow and sounds.
- **Comfort:** undo of one move, resume of an unfinished game, sound on/off, safe area for phones with a notch.

## Core loop

Swipe → tiles slide and merge → score grows → a new tile appears → plan the next swipe.

## Screens

Splash → start menu (New Game, Continue, Tutorial in three colours; a gear for settings, a door to quit;
version shown) → game (score, best, Undo, New Game and Pause icons in one row; a door icon back to the menu)
→ win / game over / pause windows. Details are in the GDD.

---

# Runes of 2048 — концепт

**Жанр:** головоломка со сдвигом числовых плиток (в стиле 2048), один игрок.
**Платформы:** Android (касания) и Windows (клавиатура и мышь), Unity 6.
**Аудитория:** от 10 лет, казуальные игроки, короткие сессии по 2–10 минут.

**Идея:** один свайп сдвигает все плитки поля 4×4. Две одинаковые плитки сливаются в одну с удвоенным
числом, счёт растёт. После каждого хода появляется 2 или 4. Цель — плитка 2048; игра заканчивается, когда
поле заполнено и ничего не сливается. Правила понятны за десять секунд, но каждый ход требует думать наперёд.

**Своё:** четыре темы (Basic Theme, Synthwave, Darksynth, Nu Disco) со своими цветами, свечением и звуками, первая партия с комментариями вместо отдельного обучения, собственные сгенерированные звуки, отмена хода, продолжение партии, безопасная зона для телефонов.
