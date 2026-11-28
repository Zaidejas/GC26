# Soaring Plane: changelog

Browser prototype of the `gc26_soaringplane` microgame. Open `soaring-plane.html` in any browser. It is one self-contained file.
Unity ignores this `Prototype~` folder.

All aircraft, makers, stories and melodies are fictional and original.

## 1.2.0 (2026-11-28)

### Gameplay
- **Gold coins.** About 7% of gate coins are gold after gate 3. They glow, have their own chime and are worth 5 silver.
- **Back arrow and Escape:**
  - From the store, regions or settings, they return to the menu.
  - Everywhere else, they ask "Are you sure you want to quit?" with a red **Yes** and a green **No**.
  - The game pauses while the question is open.
  - There is still no Quit button in the main menu.

### Content
- The Lithuania region and its plane country are now the **Grand Duchy of Lithuania**.

### Languages
These descriptions now change with the selected language, in all 13 languages:
- Plane stories, classes and countries
- Region names, descriptions, weather and obstacles
- Explosion and trail names and descriptions
- The tutorial's note about gold coins

### Documents and builds
- `Soaring Plane - GDD.docx` and `Soaring Plane - TDD.docx` are short game design and technical design documents.
- Android APK and Windows EXE builds are made with a small Unity 6 wrapper project, described in the TDD:
  - **Android:** the game runs in a full-screen WebView, and the system Back button opens the quit dialog.
  - **Windows:** the game opens in its own Microsoft Edge app window.
- The builds are not stored in git.

## 1.1.0 (2026-11-28)

### Theme: the Grand Aerial Exhibition
- The game is now an air race and exhibition between nations, set between 1910 and 1920, instead of a war.
- Plane classes were renamed. For example, "Fighter biplane" became "Racing biplane" and "Day bomber" became "Long-distance tourer".
- Stories that mentioned guns or generals were rewritten.
- Planes have windscreens and passenger pennants instead of guns, and carry mail sacks instead of bombs.
- The game-over panel says "Out of the race!" and shows "Gates passed" and "Prize purse".

### New region: Lithuania (Lakes of Trakai)
- The landscape has an island castle of red brick on a lake, pine woods and a stork's nest.
- The obstacles are carved oak wayside shrines with a sun-cross, and giant hanging amber with an insect inside.
- The weather is a Baltic squall with rain, lightning and falling oak leaves.
- The region has its own music: a kanklės-style melody, with a reed voice that answers it one bar later.

### New Lithuanian planes
These are fictional, from invented workshops in Kaunas, Vilnius and Trakai:
- Nemunas Gandras ("Stork")
- Trakai Gulbė ("Swan")
- Vilnius Works Gediminas
- Vilnius Works Geležinis Vilkas ("Iron Wolf")

### Store
- Planes are listed in order of price, cheapest first.
- New third tab, **Trails**, with smoke behind the plane:
  - Exhaust Smoke (standard, free)
  - Exhibition White
  - Candy Floss
  - Tricolour Ribbon
  - Lithuanian Sash
  - Golden Sparks
  - Confetti Parade
  - Rainbow
  - Comet Tail

  Each trail has an animated preview, and the selected trail follows the plane in flight and in the menu.

### Gameplay
- The coin multiplier grows by 1 every 10 gates (×2, ×3 and so on, up to ×5). It is shown under the coin counter.
- The screen is now taller, like a phone: 480 × 960 (1:2) instead of 480 × 720.
- Each gate stays within reach of the previous one, so the taller screen stays fair.

### Menu, settings and tutorial
- The **Language** button was replaced by **Settings**. It has:
  - 13 languages, each with a flag: English, Spanish, German, Russian, Japanese, French, Portuguese, Italian, Turkish, Dutch, Chinese, Korean and Lithuanian.
  - A sound on/off switch.
  - Separate volume sliders for music and effects.
- **How to play**: a new illustrated tutorial in 5 steps. It opens automatically the first time someone plays.
- The menu music is slower, in a minor key, and darker.
- The version number is shown in the menu and in Settings.

### Notes
- The interface is translated. Plane names and stories, region descriptions and store item names stay in English, like a museum catalogue.
- Saves from 1.0 are kept: coins, planes, regions and records carry over.

## 1.0.0 (2026-11-25)
- First version uploaded to the repository: 12 regions, 42 fictional planes, 9 explosion styles, weather and synthesised music.
