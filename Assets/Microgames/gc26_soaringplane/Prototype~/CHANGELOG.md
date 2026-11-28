# Soaring Plane: changelog

Browser prototype of the `gc26_soaringplane` microgame. Open `soaring-plane.html` in any browser. It is one self-contained file.
Unity ignores this `Prototype~` folder.

All aircraft, makers, stories and melodies are fictional and original.

## 1.4.0 (2026-11-28)

### New
- **Debug menu (Settings → Debug menu):**
  - Live information: version, platform, language, canvas size and quality.
  - Display: FPS counter, hitboxes and a quality setting.
  - Gameplay: invincibility, gold-only coins, forced weather (clear, clouds or storm) and a starting gate of 10–40.
  - Save data: +1000 coins, unlock everything, show the tutorial again, and reset progress (tap twice).
  - The switches are not saved.
- **Screenshot mode:** `?shot=menu|play|store|regions|settings` opens one screen directly. `play` flies on autopilot. It was used to capture the Full HD screenshots.
- **Unity Editor:** pressing Play opens the game in the browser.

### Changed
- The **app icon** and the **loading screen** now show a neutral red-and-cream exhibition racer with race number 1 and white smoke, with no national colours.
- **Snowy maps** (Poland and Russia) have a soft, low wind instead of the hiss that sounded like rain.
- The **amber** in the Grand Duchy of Lithuania is darker, so it no longer looks like honey.

### Documents
- The file names have no spaces: `Soaring_Plane_Concept.docx` (new, 1 page), `Soaring_Plane_GDD.docx` and `Soaring_Plane_TDD.docx`.

## 1.3.1 (2026-11-28)

### Fixed: the quit question did not appear
- **Browser:** browsers skip history entries that were added without a tap, so the back arrow left the page. The game now sets up its back-arrow entry on the next tap or key press, so the back arrow opens the question.
- **Android:**
  - One back press could reach the game twice, from the WebView and from Unity, which opened the question and closed it again at once.
  - All back presses now go through one new activity (`SoaringActivity`): the Back key, the back button on older phones, and the back gesture on Android 13 and newer.
  - The game also ignores a second back press that arrives within 0.35 s.
- **Windows:** Escape, Alt+Left and the mouse's back button open the question.
- The question appears in all 13 languages and works on the menu, during a flight (the game pauses) and on the game-over screen. Pressing back again, or **No**, closes it.

## 1.3.0 (2026-11-28)

### Speed
- **Android:** Unity's activity had hardware acceleration switched off, so the game was drawn on the CPU. A build step and a window flag now switch the GPU back on, and Unity itself draws only a few frames per second underneath.
- **Lower canvas resolution on phones:** the game draws about 10 times fewer pixels than before.
- **Automatic quality step:** if a run stays below about 42 frames per second, the game lowers its resolution and weather particles by itself.
- **Faster ribbon trails and lightning.**

### Gameplay
- **Changing weather:** clear sky, clouds and the region's storm now come and go during a flight, every 6–15 seconds. Storms become more likely the further you fly, and two storms never come in a row.
- **Tutorial:** it opens by itself only at the first launch. On Android the save is now also stored by the app, so progress and the tutorial setting survive even if the app is closed straight away.

### Look
- **Loading screen:** shown at every launch. A red biplane loops the loop and paints a ribbon in the sky over a turning sunburst while a striped brass bar fills. Tap to skip.
- **App icon:** a red biplane climbing out of a golden sunburst with a yellow-green-red ribbon, used for both the Android app and the Windows program.

### Texts
These texts that read oddly were rewritten in all 13 languages:
- 10 plane stories
- 6 region descriptions
- 2 explosion descriptions
- The "Night-mail giant" plane class
- The tutorial step about the weather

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
