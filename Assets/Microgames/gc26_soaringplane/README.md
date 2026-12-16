# gc26_soaringplane: Soaring Plane

A 1919 exhibition biplane flies through gaps between cliffs, clouds and towers. Tap or press Space to climb, let go to sink. Coins buy new planes, explosions and smoke trails, and open new regions on five continents.

Author: Nikita Zhdankin

## How it is made

The game lives in its own repository (soaring-plane). Art, sounds, data and texts are baked there from `soaring-plane.html` into `Resources/gc26_soaringplane/Baked/`. The C# in `Scripts/` is the same code as the standalone Android and Windows app, built here with the `GC26_MICROGAME` define (set in `GC26.Soaringplane.asmdef`). That define adds the Lobby buttons, starts in English, saves to `MicrogameSave.Folder("gc26_soaringplane")` and leaves frame rate and sleep settings as it found them.

This folder is written by `tools/gc26_sync.py` in the game's repository. Change the game there, not here.

## Controls

- Tap, click, Space, Up or W: climb.
- Esc or Android Back: pause during a flight (with Lobby), back on other screens, Lobby on the start screen.

`Prototype~/` holds the early HTML prototype and the first design documents. Unity ignores that folder.
