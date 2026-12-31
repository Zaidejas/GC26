# Last Bastion — Credits and licenses / Авторы и лицензии

Everything not made by the team is listed here with its source and license.
All files in `Art/ThirdParty/` were downloaded on **2026-12-02**; the original readme with the license is kept next to them in `Art/ThirdParty/FoozleSpire/Licenses/`.

Всё, что сделано не нами, перечислено здесь с источником и лицензией.

## Art / Графика

| Asset | Author | Source | License | Used for |
|---|---|---|---|---|
| Spire – Enemy Pack 1 (Flying) | Baldur, distributed by Foozle | https://foozlecc.itch.io/spire-enemy-pack-1 | [CC0 1.0](http://creativecommons.org/publicdomain/zero/1.0/) — free for any use, attribution not required | Warlord (Clampbeetle); Voidbutterfly is no longer used |
| Spire – Enemy Pack 2 (Ground) | Baldur, distributed by Foozle | https://foozlecc.itch.io/spire-enemy-pack-2 | CC0 1.0 | Magma Crab (the first Brute), no longer used |
| Spire – Tower Pack 1 | Baldur, distributed by Foozle | https://foozlecc.itch.io/spire-tower-pack-1 | CC0 1.0 | Archer and Frost towers (earlier versions, not used right now) |
| Spire – Tileset 1 | Baldur, distributed by Foozle | https://foozlecc.itch.io/spire-tileset-1 | CC0 1.0 | Grass and road tiles (alternative, not used right now) |
| Tiny Town | Kenney (kenney.nl) | https://kenney.nl/assets/tiny-town | [CC0 1.0](http://creativecommons.org/publicdomain/zero/1.0/) — free for any use, credit optional | Grass and road tiles (enlarged 4x without smoothing) |

The sprite sheets were cut and repacked (only the frames the game uses, at most 1024×1024), which CC0 allows.
Листы кадров переупакованы (только нужные кадры, не больше 1024×1024) — CC0 это разрешает.

## Music and sounds / Музыка и звуки

All by Juhani Junkala (SubspaceAudio), [CC0 1.0](http://creativecommons.org/publicdomain/zero/1.0/), downloaded on 2026-12-21. The files were only renamed.

| Asset | Source | Used for |
|---|---|---|
| 4 Chiptunes (Adventure) | https://opengameart.org/content/4-chiptunes-adventure | `Music_Menu` ("Boss Fight"), `Music_Tutorial` ("Stage Select") |
| 5 Chiptunes (Action) | https://opengameart.org/content/5-chiptunes-action | `Music_Wave` ("Level 3"), `Music_Boss` ("Level 2") |
| 512 Sound Effects (8-bit style) | https://opengameart.org/content/512-sound-effects-8-bit-style | everything in `Audio/Sfx` |

## Fonts / Шрифты

| Asset | Source | License |
|---|---|---|
| Liberation Sans (TextMesh Pro default font) | Unity TextMesh Pro package | SIL Open Font License 1.1 |
| monogram by datagoblin (all game texts) | https://datagoblin.itch.io/monogram (downloaded 2026-12-23) | [CC0 1.0](Fonts/Monogram/LICENSE.txt) |
| Pixelify Sans by Stefie Justprince (the game's texts until v0.6, kept in the folder) | https://github.com/eifetx/Pixelify-Sans, file from https://github.com/google/fonts/tree/main/ofl/pixelifysans (downloaded 2026-12-04) | [SIL Open Font License 1.1](Fonts/PixelifySans/OFL.txt), the license is kept next to the font |

## Made by the team / Сделано нами

Code, game design, levels, waves and all shapes drawn in code (circles, squares, stars, the play triangle).
Pixel art in `Art/Own/` (sources in `Art/Own/Source~/*.piskel`): grass tiles `Grass_01`, `Grass_02`, `GrassPlain_01..03`; tower foundations `Foundation_01..06`, broken by the boss `Foundation_Broken`; the base (church) `Church_01`; the lives icon `Icon_Lives`; the crystals icon `Icon_Crystals`; the game icon `Resources/gc26_towerdefence/gc26_towerdefence_icon.png` (source `Game_Icon.piskel`, 32x32 enlarged 8 times); the HUD panel `Panel_Plain`; the hourglass `Icon_Hourglass`; the start wave button `Button_Go`; the build menu buttons and slot ring `Menu_Build`, tower emblems `Menu_Emblems`, the interface buttons `UI_Buttons`, the stars `Icon_Stars` and the victory stars panel `Panel_Stars`; the Archer tower `Tower_Archer_Base`, `Tower_Archer_Platform` and `Tower_Archer_Weapon` (8 directions, built by `Source~/build_tower_archer.py`); the Tesla tower `Tower_Tesla` (charge and discharge animation); the Frost tower `Tower_Frost` (charge and shot animation); the guns of the Cannon and Sniper towers `Tower_Cannon` and `Tower_Sniper` (charge, shot and recoil, built by `Source~/build_tower_guns.py`); the Cannon's shell, explosion and smoke `Shot_Cannon` (built by `Source~/build_shot_cannon.py`); the Grunt `Enemy_Grunt` (built by `Source~/build_grunt.py`); the Brute `Enemy_Brute`, two Grunts under a log (built by `Source~/build_brute.py`); the raptor `Enemy_Raptor` (built by `Source~/build_raptor.py`); the pterosaur `Enemy_Pterosaur` (made from the raptor by `Source~/build_pterosaur.py`); the Shaman `Enemy_Shaman` and its healing aura `Heal_Aura` (built by `Source~/build_shaman.py`); the healing cross `Heal_Pulse`, the healer's token `Heal_Token` and the Stump's token `Stump_Token` (`Source~/Heal_And_Call.piskel` and `Source~/Heal_Aura_And_Flash.piskel`, built by `Source~/build_tokens.py`); the Cannon's sign for flying enemies `Air_Token` (`Source~/Air_Token.piskel`, the same script); the arrows and snowflakes over slowed enemies `Slow_Arrows`, `Slow_Flakes` (`Source~/Slow.piskel`, the same script); the shield emblem `Shield_Emblem` (built by `Source~/build_shield_emblem.py`); the Stump `Enemy_Stump` (built by `Source~/build_stump.py`) and the road it breaks `Road_Broken` (built by `Source~/build_road_broken.py`); the Beetle `Enemy_Beetle`, drawn over the Clampbeetle by Baldur (CC0), and the marks of anger `Rage_Marks` (both built by `Source~/build_beetle.py`); the bosses' health bars (`Source~/Bar_Boss.piskel`, drawn by code); the Bud `Enemy_Bud` (made from the Driller), its hands `Bud_Hands`, the trail they leave `Bud_Trail` (made from `Shot_Cannon`), its health bar `Bar_Bud` and token `Bud_Token` (built by `Source~/build_bud.py`); the Driller `Enemy_Driller`, the mine `Mine`, the danger sign `Sign_Danger` and the cracks and tunnel `Tunnel` (built by `Source~/build_driller.py`); the Archer's arrow `Shot_Archer` and the Frost snowball `Shot_Frost` (built by `Source~/build_shots_small.py`); the Tesla lightning `Shot_Tesla` (built by `Source~/build_shot_tesla.py`); the icons of How to play `Handbook_Icons` (built by `Source~/build_handbook_icons.py`); the backs of the cards `Cards` (built by `Source~/build_cards.py`); pictures of the levels `Maps/Map_*` (taken in the game itself, 1024x576); the Sniper's bullet, trail and target mark `Shot_Sniper` (built by `Source~/build_shot_sniper.py`); map decorations `Decor` (firs, lantern post, stone; built by `Source~/build_decor.py`); the empty tap cross `Tap_Cross`; tower buttons `Menu_Towers`, digits `Digits` for every number (built by `Source~/build_digits.py`; the signs + - / . x drawn in that script for now) the route dots `Route_Dots`; the tutorial island `Island` (built by `Source~/build_island.py`); the mountain of Level 3.1 with its gates and the tutorial's enemies in its wall, and the slabs on its ground `Mountain` (built by `Source~/build_mountain.py`); the trees, stones, lanterns and wall parts of the simulation `Decor_Task` (`Source~/Decor_Task.piskel` and `Source~/Lantern_Task.piskel`, built by `Source~/build_decor_task.py`); the way dug there `Tunnel_Task` (exported from `Source~/Tunnel_Task.piskel`); the void around it `Void` (built by `Source~/build_void.py`); its road `Road_Tutorial` (built by `Source~/build_road_tutorial.py`); the tutorial base `Base_Tutorial` (source `Source~/Base_Tutorial.piskel`); the tutorial gate `Gate_Tutorial` and its fading `Gate_Tutorial_Close` (sources in `Source~`); the tutorial's text box, NEXT, corners and arrows `UI_Tutorial`; its button in the level menu `Button_Simulation` (`UI_Buttons` in blue, built by `Source~/build_button_simulation.py`); the button of the special level `Button_Special` (`UI_Buttons` in yellow) and its lock `Lock`, the panel with its rules `Panel_Mines` (exported from `Source~/Panel_Mines.piskel`), the hole a mine leaves there `Mine_Crater` (exported from `Source~/Mine_Crater.piskel`) (`Source~/Lock.piskel`, both built by `Source~/build_special_button.py`); the tutorial enemy `Enemy_Task` (built by `Source~/build_enemy_task.py`); the Blast Cube `Enemy_Blast` (built by `Source~/build_enemy_blast.py`); the Driller of the simulation `Enemy_Driller_Task` (the Driller in the cube's colours, built by `Source~/build_driller_task.py`); road tiles `Road_01` and the brick road `Road_Brick` (straight, corner and 45 degree tiles; built by `Source~/build_road_brick.py`).
Код, геймдизайн, уровни, волны и все фигуры, нарисованные кодом.
