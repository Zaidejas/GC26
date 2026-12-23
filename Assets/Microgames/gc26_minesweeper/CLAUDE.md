# CLAUDE.md — Manosweeper (gc26_minesweeper)

Standing instructions for Claude Code in this game. Read this before every task.
For people: how to play, the folders and the version history are in [README.md](README.md).

## The project
- Manosweeper: a Minesweeper for phone and PC. Avoid the hidden **red flags**; the player marks them with **yellow flags**.
- Part of the shared GC26 Unity project: 15 student games, each in its own folder and branch, all opened from one shared menu (EhuOS).
- Branch: `game/gc26_minesweeper`. Game ID: `gc26_minesweeper`. Namespace: `GC26.Minesweeper`.
- Design documents: `Docs~/Minesweeper_Concept.md`, `Docs~/Minesweeper_GDD.md` (game design), `Docs~/Minesweeper_TDD.md` (technical design). Check them before changing how the game plays.

## Where things go
- **Only change files inside `Assets/Microgames/gc26_minesweeper/`** (class rule 1). Never touch `Assets/Core`, `Assets/Shared`, `ProjectSettings`, `Packages` or other games. Anything outside this folder is a separate request to the organiser.
- `Scripts/Core/` = the rules and other pure logic, in **plain C#** (no MonoBehaviour, no UI, no sound): `MinesweeperBoard`, `MinesweeperCell`, `MinesweeperState`, `MinesweeperDifficulty`, `MinesweeperSolver`, `MinesweeperLossLines`, `MinesweeperGifEncoder`. Keep it free of Unity screen code so it stays testable.
- `Scripts/` = the screen side: `MinesweeperGame` (a MonoBehaviour and a `partial` class split by topic: `MinesweeperGameSettings`, `MinesweeperGameDebug`, `MinesweeperGameCapture`), `MinesweeperCellView`, the demos, sprites, safe area and version.
- The screen side calls the rules; the rules never call the screen.
- `Tests/EditMode/` = unit tests for the rules. `Editor/` = Unity menu tools (build, version). `Docs~/` = documents Unity ignores.
- Before writing something new, search this folder for code that already does it and reuse it. Don't make a second system for the same job.

## Naming
- Every file's class starts with `Minesweeper` and all code lives in `namespace GC26.Minesweeper`. Small helper types nested inside a class may have short names (`Result`, `Run`, `Sfx`).
- PascalCase for classes, methods, public members, constants and `static readonly` values; camelCase for other private fields and local variables.
- Scenes start with the ID: `gc26_minesweeper_Main.unity`.
- Resources only in `Resources/gc26_minesweeper/`; load them as `Resources.Load("gc26_minesweeper/...")`.
- PlayerPrefs keys through `MicrogameSave.Key(Id, "...")`, never a bare key.
- In code, a hidden red flag is a **mine** (`IsMine`) and the player's yellow flag is a **flag** (`IsFlagged`). On screen, always say "red flag" and "yellow flag".

## Class rules that are easy to break
- No global state: no `DontDestroyOnLoad`, no static fields that outlive the scene, no `Time.timeScale` changes left behind (rule 6).
- A **Lobby** button on the start screen, in pause and on the win/loss panel; it leaves through `exit(score)` once. `Application.Quit()` only when the game runs on its own, behind `MicrogameRunner.IsRunning == false`, as the code does now (rule 9).
- All text in the game is in English (rule 10).
- Pop-up windows close with × in their top-right corner. Two exceptions on purpose: the end-of-round panel (only New game / Menu / Lobby) and the tutorial bubble.
- Keep the How to play (Help) screen, reached with the "?" button: the course requires it.

## How to work
- Plan first, then change; keep each change small and about one thing.
- After changing anything in `Scripts/Core/`, run the EditMode tests and say whether they passed.
- **Version:** for every change to the game itself, bump `Scripts/MinesweeperVersion.cs` (MAJOR.MINOR.PATCH: PATCH = fix, MINOR = new feature, MAJOR = redesign) and add a row to the table in README.md. No bump for documents, presentation or hand-in work.
- Build the Windows / Android player, run the self-test or make the hand-in zip **only when asked**.
- Don't commit or push unless asked. Commit messages start with `minesweeper:` and, when the version was bumped, end with it, e.g. `minesweeper: fix flag on right-click (v0.20.6)`.
- Commits with PNG files need `git lfs push` before `git push`.
- Before pushing, the checks `tools/check_scope.py` and `tools/check_names.py` must pass.

## How to explain
- The owner is not a programmer. Explain every change in plain words: what it does in the game, which file, and why. No unexplained jargon.
- Comments in code say *why*, in simple English, like the existing ones.
