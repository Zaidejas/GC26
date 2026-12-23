# Lines — project rules for Claude

A study project: a phone remake of the classic Lines puzzle (move balls on a 9×9 board, make lines of 5+). Built in Unity 6 with C#, for iOS first and Android second. It is installed directly on our own phones and never published to a store.

Since Nov 18, 2026 the game the player sees is called **Glowcaps** (**Грибочки** in Russian): the menu title (`Texts` key `title`), the splash picture and the name under the app icon. Everything else (code, folders, scene, app id, these docs) still says Lines / gc26_lines.

Lines is also one of the 11 GC26 microgames in one shared Unity project (team rules: `RULES.md` and `GETTING_STARTED.md` in the repository root, from `main`). Everything of ours lives in **`Assets/Microgames/gc26_lines/`** (called "the game folder" below; paths in this file are relative to it unless they start at the project root). For now Lines is built alone as a phone app; later all games are merged into one app with a shared menu.

This file lives in the game folder because our branch may only change that folder. Each machine keeps a local, uncommitted `CLAUDE.md` in the project root containing the single line `@Assets/Microgames/gc26_lines/CLAUDE.md`, so Claude reads this file when it starts in the project root (it is listed in `.git/info/exclude`).

**Only our branch.** We work only in `game/gc26_lines` (called `gc26_lines` until 11 Nov 2026): never create other branches (not even temporary ones in a test copy), never push anything else, never touch `main` or other teams' branches. `main` is only read, for merges the user asks for.

## New machine (or a fresh clone)

Run once, before opening Unity: `Assets/Microgames/gc26_lines/Tools~/setup.sh` (safe to run again). It:
- downloads the pictures and fonts with **Git LFS** (without Git LFS they arrive as text placeholders and the game shows no mushrooms);
- installs one `pre-push` hook in `.git/hooks` that runs the team check *and* the Git LFS upload. Don't use RULES.md's `git config core.hooksPath tools/hooks`: it switches off Git LFS's push step, so pushed pictures never reach GitHub (and its hook file isn't executable, so git skips it anyway);
- keeps local files out of git (`/Builds/`, `.vscode/`, `/Assets/Microgames.meta`, the root `CLAUDE.md`) through `.git/info/exclude`, and creates the root `CLAUDE.md`;
- checks that Unity 6000.5.6f1 is installed.

Then open the folder in Unity Hub. The game's scene opens by itself (`PlayFromMainScene`, only while Lines is the only game in `Assets/Microgames`). Tested on a fresh clone: all tests pass.

Opening the project, Unity changes two of `main`'s files by itself on every machine (`ProjectSettings/EditorBuildSettings.asset`: `SampleScene` → `MainScene`; `ProjectSettings/ShaderGraphSettings.asset`: one added line). They are the organiser's to fix in `main`; never commit them, discard them (`git checkout -- ProjectSettings`).

A global git ignore rule `*~` (on this Mac in `~/.gitignore_global`, common for editor backups) also hides **new** files in `Documentation~/` and `Tools~/`. Files already tracked are fine; add new ones with `git add -f <file>`.

## Read first

- `Documentation~/Lines_Game_Design_Document.md`: the rules, controls, screens, and what is MVP vs later. **The GDD is the source of truth for game behavior.**
- `Documentation~/prototype/lines-prototype.html`: a playable browser prototype (open it in a browser). **The Unity game should look and play the same, as closely as possible**: rules, animation timings, layout, screens and menu flow. When the GDD and the prototype disagree, ask the user. Its JavaScript rule functions (`findPath`, `linesThrough`, `spawn`, `clearLines`, `addScore`) are a useful cross-check for the C# Core. It is also published at https://claude.ai/artifact/6fQXEJVoA8iEaHxpHKtgFL (republish after changing it).
- `Documentation~/Lines_Plan_EN_RU.md`: the 8-week plan and architecture (English and Russian versions; keep both in sync when editing).
- Folders whose names end in `~` (`Documentation~`, `Tools~`) are skipped by Unity, so they don't clutter the project.
- Tasks: the [gc26_lines project board](https://github.com/users/Zaidejas/projects/14). Tasks 01–41 are in work order (Part 1, tasks 16–25: every prototype feature in Unity; Part 2, tasks 26–41: simulators and phones; 32a moved the game into the team layout; 37 became the last L task); L01–L19 are later features: L01 Settings (done), L02 Vibration, L04 New best, L09 Timed mode, then L14–L19 (the rainbow, frozen mushrooms, the puffball bomb, the tutorials on the board, Pause in Timed, small fixes; agreed in the prototype on Nov 17, 2026); several others were cancelled. L13, the playtest with friends, comes after all development (placed after L19 on the board). Then L20 Bug fixes and L21 Improvements, the last two: each collects small items as a checklist in its body (an improvement is agreed in the prototype and the GDD first); a bigger item gets its own task. The prototype's "Test" buttons above the phone are prototype-only. Each task says what to do, when it is done, and which doc section it comes from.

## Working with the user

- The user is new to Unity. They use the editor only to look at the result. Explain in plain words, and say clearly when a step needs them (passwords, their phone, their accounts, judging the look).
- Work one board task at a time. When asked to start a task: set its Status to **In progress**, do it, check it, commit, then set it to **Done**.
- If the GDD doesn't answer a question about game behavior, ask the user, then write the answer into the GDD.

## Team rules (RULES.md) in short

- **Only the game folder.** Our branch changes only `Assets/Microgames/gc26_lines/` and `Assets/Microgames/gc26_lines.meta`. Never commit `ProjectSettings/`, `Packages/`, `Assets/Settings/`, `Assets/Core/`, `Assets/Shared/`, Build Settings, `.gitignore`, `GC26.slnx` or other root files: Unity often changes them by itself, so stage only the game folder (`git add Assets/Microgames/gc26_lines Assets/Microgames/gc26_lines.meta`, never `git add .`) and undo stray changes (`git checkout -- GC26.slnx`). Anything project-wide (a package, a setting, a layer) is a request to the organiser.
- **Names.** Namespaces `GC26.Lines.*`; one code package `GC26.Lines` (the game folder root) for the game, plus only `Editor` and `Tests` packages (`check_names.py` warns about any other; the audit counted it); the scene name starts with `gc26_lines_`; Resources only under `Resources/gc26_lines/` and loaded as `Resources.Load("gc26_lines/...")`; no generic file names such as `GameController`, `Game`, `Menu`, `Settings`, `Player` (prefix them with `Lines`).
- **Saves** only in `MicrogameSave.Folder(LinesMicrogame.Id)` (persistentDataPath/gc26_lines); PlayerPrefs keys start with `gc26_lines_`.
- **No global state:** no `DontDestroyOnLoad`, no session-long static singletons, `Time.timeScale` and `Physics.gravity` put back in `OnDisable`. Everything the game makes lives in its scene.
- **Checks** before pushing (both must show no ERROR; the pre-push hook from `setup.sh` runs them on every push, and they can be run by hand):

```bash
python3 tools/check_scope.py
python3 tools/check_names.py gc26_lines
```

- **Merge `main` into our branch** about once a week: `git fetch && git merge origin/main`.
- **The shared menu** (later): it loads `gc26_lines_Main`, finds the one `IMicrogame` component (`LinesMicrogame`) and calls `Begin(exit)`. The game starts by itself without the menu, so phone builds work alone. The **Lobby** button (team rule 9, GDD → Lobby: the menu, Settings from a game, Pause, game over; `PillButton.CreateLobby`) calls `GameBootstrap.Lobby`, which saves and calls `LinesMicrogame.ExitToMenu(score)`; without the shared menu it only logs. Our tile's icon in that menu is `Resources/gc26_lines/gc26_lines_icon.png` (exactly 256×256, the app icon made smaller). Esc / Android Back (GDD → Esc and Back) is `GameBootstrap.Back`, read as an Input System event (`backKey`; Android's Back arrives as the Esc key, its press and release in the same frame, which a once-per-frame `wasPressedThisFrame` misses). On a phone, EhuOS turns the screen sideways; while our game is open it turns it upright and puts it back in `OnDisable` (`TurnUpright`); `UprightKeeper` asks again if the screen stays sideways (seen once on an emulator, never repeated). The shared menu is now the **EhuOS** desktop (`EHUOS.md` in the project root): games open in windows, but ours opens **full screen** (`"display": "fullscreen"` in `microgame.json`, also set by the organiser in `Assets/Core/Resources/ehuos_display.json`), because our layout is built from `Screen.width`/`Screen.height` and the safe area. There we use the desktop's EventSystem and AudioListener (ours make their own only when none exists). Checked inside the shared menu on Dec 9, 2026, again with EhuOS (`GC26.Core.Editor.MicrogameSync.Sync`, then a temporary play-mode test that loads `Assets/Core/Scenes/GC26_Menu.unity`, taps our tile and leaves by Lobby and by Esc): our tile shows the icon and "Glowcaps", everything we create lands in our scene, and nothing is left behind after leaving. Afterwards undo what Sync changed: `git checkout -- ProjectSettings Assets/Core/Resources/gc26_registry.json GC26.slnx`. In batch mode `WaitForEndOfFrame` never comes, so such a test can't take screenshots. Our branch follows RULES.md: `game/gc26_lines`.

## Code-first: no hand-built scenes

- The game has one scene, `Scenes/gc26_lines_Main.unity`, containing only a camera and the `GameBootstrap` object (with `GameBootstrap` and `LinesMicrogame`). Everything else (board, balls, UI) is created from code at runtime.
- Never hand-edit `.unity`, `.prefab` or `.asset` files as text. If the scene must change, change `Scripts/Editor/ProjectSetup.cs` and run it. ProjectSetup changes nothing outside the game folder.
- Project-wide phone-app settings (name "Glowcaps" under the icon, app id `com.gc26.lines`, portrait only, icon, splash) are **not** committed: `Scripts/Editor/PhoneAppSettings.cs` applies them during a build, and `Tools~/build.sh` puts `ProjectSettings`, `Assets/Settings`, `Packages/packages-lock.json` and `GC26.slnx` back exactly as they were afterwards.
- No third-party packages from the Asset Store. Animations use our own small helper (no DOTween).
- MVP art: the dark magic-forest look from the prototype (GDD → Art), exported from it as PNGs: 7 glowing mushrooms and the rainbow (`Resources/gc26_lines/Mushrooms/mushroom_0…7.png`, the same in every game; `PieceSet.Mushrooms()`, with generated glossy balls as a fallback), the special pieces (`Resources/gc26_lines/Specials/`: ice cube, puffball and its spark, the tutorial hand; `SpecialArt`; rendered from the prototype's SVGs at 512 px with a small Swift script using macOS's own SVG support), two forest backgrounds (`Resources/gc26_lines/Backgrounds/`, each cut into `_top` and `_bottom` halves of 1024×1024 because the exam allows no texture over 1024; `ForestBackground` draws them edge to edge; the menu's has tall mushrooms; the splash uses `Art/AppIcon/splash_background.png`, 512×1024), the fonts (`Resources/gc26_lines/Fonts/`: Mystery Quest, which has only Latin letters, so Russian titles fall back to Kurale; Nunito Regular/ExtraBold with Cyrillic, from Google Fonts) and the app icon and splash logo (`Art/AppIcon/`). Colours live in `Palette`. No texture may be larger than 1024×1024 (exam requirement): imports are capped at 1024 (`ArtImportSettings`) and the font letter images are 1024×1024 pages (`UiFonts.AtlasSize`).
- Every text the player sees is in `UI/Texts.cs` (English and Russian tables, same keys; a test checks both). Screens never hard-code words: they read `Texts.Get(key)` and refresh in `RefreshTexts()` when `Texts.Changed` fires. The language and the Music/Sounds/Vibration switches are `GameSettings`, saved by `SettingsService` in `settings.json`. Play-mode tests start in English (`PlayModeTestBase`); edit-mode tests that switch language set English back.
- Special mushrooms (L14–L19): the rules are Core (`BallColor.Rainbow`, `Board.IsFrozen`/`NoMovesLeft`, `GameState.Burst`/`Puffballs`/`Stuck`/`TutorialsShown`); the screen side is `PuffballButton`, `HintBubble`, `RewardBanner`, `CoachMarks` (the tutorials) and `GameBootstrap` (aiming, tutorials, rescue, Pause).
- Debug panel (GDD → Debug panel): 5 quick taps on the menu's version open `DebugPanel` (on the pop-up canvas, its own English / Russian words, not in `Texts`, with an EN / RU switch); its tools are `GameBootstrap.RunDebug` (`GameBootstrap.Debug.cs`), which edits a copy of the game's save and loads it. Use it to test on the phones instead of special builds.
- Pop-ups share one background, `PopupBackdrop` (on the pop-up canvas, which is on Unity's UI layer so the camera can leave it out): when one opens, the camera draws the screen once, in `LateUpdate` (after Timed mode hides the mushrooms), and the picture is blurred by plain copies, with no shader. `PopupMotion` shows and hides it, so a new pop-up only needs a `PopupMotion` and no dim of its own. `TimeUpOverlay` is "Time's up!".
- The witch (GDD → Art → The witch): `WitchFlight` (on the HUD canvas) flies a new game's entrance on one of 6 paths; `GameBootstrap.PlayBoardEntrance` sows the first mushrooms behind her (`BoardView.PlayEntrance(popDelay, dotsDelay)`), and the Timed clock waits for her. Picture: `Resources/gc26_lines/Specials/witch.png`, "Witch Riding Broom Silhouette" by GDJ (Openclipart 344748, public domain), with its glow drawn in.
- Game screen life (teacher's feedback): `Fireflies` (behind the board), the sway (`BoardView.AdvanceSway`; each ball's picture hangs on a foot hinge, so sway never touches the ball's position or scale), the magic dust and landing pulse (`BoardPresenter.PlayMove`), and the entrance (`BoardView.PlayEntrance`, on every `ShowGame`).

## Code layout (inside the game folder)

```
GC26.Lines.asmdef          GC26.Lines            code package for everything below that has no own asmdef
Scripts/Core/              GC26.Lines            pure C# game rules, no UnityEngine (unit-tested; CoreStaysPureTests checks it)
Scripts/Game/              GC26.Lines            GameBootstrap, LinesGameController, input, LinesMicrogame (link to the shared menu)
Scripts/View/              GC26.Lines            board/ball views, sprite generation, animation helper
Scripts/UI/                GC26.Lines            screens (menu, game HUD, how to play, leaderboard), pop-ups incl. Settings, texts in both languages (uGUI + TextMeshPro, built from code)
Scripts/Services/          GC26.Lines            saving (game in progress, leaderboard, settings)
Scripts/Audio/             GC26.Lines            sounds and music made from code (Synth, SoundBank: the Forest Sounds recipes; LinesAudio plays them)
Scripts/Haptics/           GC26.Lines            vibration (LinesHaptics; LinesHapticsIOS.mm is the iPhone's haptics, included in iPhone builds only; Android through AndroidJavaObject)
Scripts/Editor/            GC26.Lines.Editor     project setup, phone-app settings, build scripts, layout screenshots
Tests/EditMode/            GC26.Lines.Tests.EditMode   (Core rules, Tween driven by Tween.Tick)
Tests/PlayMode/            GC26.Lines.Tests.PlayMode   (things that need real frames)
Resources/gc26_lines/      mushrooms, backgrounds, fonts
Art/AppIcon/               app icon and splash logo (used only by builds)
Scenes/                    gc26_lines_Main.unity
Documentation~/  Tools~/   docs and the build script (skipped by Unity)
microgame.json  README.md  the game's card for the shared menu, and the team README
```

- Namespaces follow the folders: `GC26.Lines.Core`, `GC26.Lines.Game`, `GC26.Lines.View`, `GC26.Lines.UI`, `GC26.Lines.Services`, `GC26.Lines.Audio`, `GC26.Lines.Haptics`, `GC26.Lines.EditorTools`, `GC26.Lines.Tests`.
- Core raises C# events (`OnBallMoved`, `OnMoveBlocked`, `OnLinesCleared`, `OnBallsSpawned`, `OnGameOver`); the view layer listens. Game rules never live in views.
- Every Core rule gets unit tests. Use a seeded random generator so tests are repeatable.
- Play-mode test classes inherit `PlayModeTestBase`, which points saving at a temporary folder, so tests start without a saved game and never touch the real one. They start the game with `LoadGameScene()`, which loads the scene by its path (it isn't in the shared Build Settings).
- Touch input is read as events (`EnhancedTouch` `Touch.onFingerDown`), not checked once per frame: a quick tap can go down and up inside one frame and would be missed.

## Running Unity from the command line

Run these from the project root. Unity must be **closed** while they run: an open editor locks the project. Check first: if `Temp/UnityLockfile` exists or `pgrep -f "Unity.app/Contents/MacOS/Unity"` finds a process, ask the user to close Unity.

```bash
UNITY=/Applications/Unity/Hub/Editor/6000.5.6f1/Unity.app/Contents/MacOS/Unity

# EditMode tests (do not pass -quit with -runTests)
$UNITY -batchmode -nographics -projectPath . -runTests -testPlatform EditMode \
  -testResults <scratchpad>/results.xml -logFile <scratchpad>/tests.log

# PlayMode tests (real frame loop, e.g. animations); no -nographics, no -quit
$UNITY -batchmode -projectPath . -runTests -testPlatform PlayMode \
  -testResults <scratchpad>/results-play.xml -logFile <scratchpad>/tests-play.log

# Layout screenshots at 16:9, 20:9 (with notch) and real iPhone sizes, without building; no -nographics
$UNITY -batchmode -projectPath . -executeMethod GC26.Lines.EditorTools.LayoutScreenshots.Run \
  -quit -shotsDir <scratchpad>/shots -logFile <scratchpad>/shots.log

# Rebuild the game's scene
$UNITY -batchmode -nographics -projectPath . -executeMethod GC26.Lines.EditorTools.ProjectSetup.Run \
  -quit -logFile <scratchpad>/setup.log
```

- Unity version is pinned to **6000.5.6f1** (`ProjectSettings/ProjectVersion.txt`). Don't upgrade it.
- Check results in the XML (`result="Passed"`) and look for `error CS` in the log; the exit code alone isn't enough.
- Unity rewrites `GC26.slnx` and sometimes shared settings during these runs; undo those changes afterwards (`git checkout -- GC26.slnx`, or the file in question) instead of committing them.
- To import a `.unitypackage`, use `-importPackage <path> -quit`. `AssetDatabase.ImportPackage` does not finish before a batch-mode run quits.

Builds (Unity closed; output in `Builds/` at the project root, which is excluded locally; logs in `Builds/logs/`):

```bash
B="Assets/Microgames/gc26_lines/Tools~/build.sh"
"$B" ios-sim      # Unity → Xcode → installs and starts the game in the iOS Simulator (~2 min)
"$B" ios-device   # Xcode project for a real iPhone; with LINES_APPLE_TEAM and the iPhone on the cable: signs, installs, starts (~4 min)
"$B" android      # Builds/Android/Lines.apk; installs and starts it on every running emulator (~3 min)
"$B" windows      # Builds/Windows/Glowcaps.exe and Builds/Glowcaps-Windows.zip (exam; needs Windows Build Support (Mono); can't run on a Mac) (~4 min)
```

- Windows EXE (exam: at most 100 MB; Dec 9, 2026: 92 MB, zip 35 MB): pictures are BC7-compressed for Windows only (`ArtImportSettings.CompressForWindows`; the build re-imports our art first), Medium code stripping, DirectX 11 only. It opens full screen on the EhuOS desktop.
- `LINES_SIM=<name or UDID>` picks the simulated iPhone (default: the running one, else "iPhone 18 Pro"); `LINES_APPLE_TEAM=<team id>` signs the iPhone build with the user's free Apple account (its Personal Team in Xcode → Settings → Accounts; `defaults read com.apple.dt.Xcode IDEProvisioningTeamByIdentifier` shows the ID); `LINES_IPHONE=<UDID>` picks the phone if several are connected.
- Frame rate (task 35): `LINES_FPS=1` before any build command makes a test build with a green "60 fps · slowest 17 ms" line on screen and, every 5 s, a `Lines fps:` log line (average, slowest frame, late frames, new letters drawn, garbage clean-ups); read the iPhone's log with `xcrun devicectl device process launch --device <UDID> --terminate-existing --console com.gc26.lines`. Normal builds don't contain the meter. Measured: 60 fps on the iPhone 14 Pro and the user's Android phone. Keep every-frame code free of garbage (`PerformanceTests`), reuse short-lived objects (the dust and burst sparkles are pooled in `BoardPresenter`), and letters are prepared ahead by `UiFonts.WarmUp` (new letters drawn mid-game caused visible hitches).
- A real iPhone (task 33): the user's iPhone 14 Pro, with Developer Mode on and their developer profile trusted (Settings → General → VPN & Device Management). With a free account the app stops opening after 7 days: run `ios-device` again to reinstall. `xcrun devicectl device capture screenshot --device <UDID> --destination shot.png` takes a screenshot from the phone.
- This Xcode has no separate Simulator app window; watch the game with `mcp__Claude_Code_iOS_Simulator__control` (attach, screenshot).
- Builds start on the **EhuOS desktop** (`Assets/Core/Scenes/GC26_Menu.unity`, then our scene; `BuildScripts.BuildScenes` runs GC26 → Sync Microgames, and `build.sh` puts `Assets/Core/Resources/gc26_registry.json` back afterwards), so Lobby always leads somewhere and the desktop's Shut down gives the exam's "Are you sure?" exit. `LINES_ALONE=1` builds the game alone, as before.
- The app id is `com.gc26.lines` (set in `PhoneAppSettings`, only during builds). Builds switch Unity back to the Mac platform at the end.
- Saves on a phone are in the app's data folder under `gc26_lines/` (`game.json`, `leaderboard.json`, `settings.json`; Timed mode keeps its own `game-timed.json` and `leaderboard-timed.json`, while the player-name memory stays in `leaderboard.json`). In the iOS Simulator: `$(xcrun simctl get_app_container booted com.gc26.lines data)/Documents/gc26_lines/`.
- Android tools come with Unity's Android module (installed through Unity Hub). The Android SDK, with the emulator and an Android 16 arm64 phone image, lives in `/Applications/Unity/Hub/Editor/6000.5.6f1/PlaybackEngines/AndroidPlayer/SDK`, and its Java in `…/AndroidPlayer/OpenJDK`. There are two emulator phones, `Lines_16x9` (1080×1920) and `Lines_20x9` (1080×2400):

```bash
SDK=/Applications/Unity/Hub/Editor/6000.5.6f1/PlaybackEngines/AndroidPlayer/SDK
$SDK/emulator/emulator -avd Lines_16x9 -no-snapshot-save -no-audio &   # opens a phone window
$SDK/platform-tools/adb install -r Builds/Android/Lines.apk
$SDK/platform-tools/adb shell monkey -p com.gc26.lines 1             # starts the game
$SDK/platform-tools/adb exec-out screencap -p > shot.png
```

- The emulator phones run the game full screen with no notch. Their save files are in `/storage/emulated/0/Android/data/com.gc26.lines/files/gc26_lines/` (`adb shell cat …/game.json`). Android's one-time "Viewing full screen" tip is switched off with `adb shell settings put secure immersive_mode_confirmations confirmed`.

## How each task is checked

1. Unit tests pass (for anything in Core).
2. Part 1 (tasks 16–25): play-mode tests, and layout screenshots (`LayoutScreenshots`) shown to the user for anything visible; the user tries it in Unity's Play mode.
   Part 2 (from task 27): the game builds and runs in the iOS Simulator (`mcp__Claude_Code_iOS_Simulator__control`) or Android Emulator, with screenshots.
3. The team checks (`check_scope.py`, `check_names.py`) show no ERROR.
4. The task's "Done when" on the board is met.

## Git and the board

- Commit to the `game/gc26_lines` branch only, and only the game folder (see Team rules). Don't push unless the user asks.
- Commit messages start with the task: `Task 05: Pathfinder`. Changes outside a task get a plain descriptive message.
- `.png`, `.ttf` and other binaries go through Git LFS (see `.gitattributes`).
- Board status changes use `gh` (signed in as `natlaur`, with the `project` scope):

```bash
# find a task's item id
gh project item-list 14 --owner Zaidejas --limit 100 --format json \
  --jq '.items[] | select(.title|startswith("05 ·")) | .id'

# set its Status
gh project item-edit --project-id PVT_kwHOFIAi-M4BpIgp --id <item-id> \
  --field-id PVTSSF_lAHOFIAi-M4BpIgpzhnlegE --single-select-option-id <option>
# options: To do f1a96cd1 · In progress 6ff8e781 · Done e4a0383e · Cancelled 69caede6
```
