using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>A tunnel that can be dug: entry and exit are points on the road, in map coordinates, entry first.</summary>
    [System.Serializable]
    public class TunnelSpot
    {
        public Vector2 entry;
        public Vector2 exit;
        [Tooltip("Seconds one Driller needs.")]
        [Min(0.1f)] public float seconds = 6f;
    }

    /// <summary>A piece of a level with several roads, in map coordinates: from one crossing to the next, the way enemies walk it.</summary>
    [System.Serializable]
    public class DigWay
    {
        public Vector2 from;
        public Vector2 to;
        [Tooltip("No road here: the first enemy digs it, then it is open to all.")]
        public bool dig;
    }

    /// <summary>
    /// Everything that makes one level different: the road, the build slots, the towers on offer,
    /// the waves, and the starting gold and lives. Game rules that are the same for every level
    /// (bonuses, upgrades) stay in code. A new level = a copy of this asset with other values.
    /// Points use prototype map coordinates on the 16x9 field (x right, y down, tile centers at .5),
    /// like PATH and SLOTS in Docs~/towerdefence_prototype/game.js.
    /// </summary>
    [CreateAssetMenu(menuName = "GC26/Towerdefence/Level", fileName = "NewLevel")]
    public class LevelData : ScriptableObject
    {
        public string displayName = "Level 1";
        [Tooltip("How to play, section Map: what kind of place this is, in simple words.")]
        [TextArea] public string about;
        [Tooltip("How to play, section Map: picture of the whole field, 16:9 (Art/Own/Maps). A new one is needed when the map changes.")]
        public Texture2D mapPicture;
        [Tooltip("The tutorial: TutorialGuide walks the player through it, not counted in the score.")]
        public bool isTutorial;

        [Tooltip("Optional: another level at the same place (Level 3.1); its button stands beside this one's.")]
        public LevelData special;
        [Tooltip("Special level: its button in the level menu (Art/Own/32px/Button_Special). Empty = green.")]
        public Texture2D menuButton;
        [Tooltip("Special level: the lock on its button until the task is done (Art/Own/32px/Lock): square frames side by side, " +
                 "0 closed, the rest play once when it opens. Empty = always open.")]
        public Texture2D lockSheet;
        [Tooltip("What opens the lock, shown in the window over the level list.")]
        public string lockTask = "Destroy enemies with mines on Level 3";
        [Tooltip("So many enemies have to be destroyed with mines on the level it belongs to, in any number of attempts.")]
        [Min(1)] public int lockKills = 5;

        [Header("Start")]
        [Min(0)] public int startGold = 250;
        [Min(1)] public int startLives = 20;
        [Tooltip("Share of the crystals for a cleared wave (LevelFlow: 40 + 5 x wave). 0.5 = half; the tutorial pays them in full.")]
        [Min(0f)] public float waveBonusShare = 0.5f;

        [Tooltip("Crystals for every enemy destroyed on this level; 0 = what the enemy itself gives.")]
        [Min(0)] public int killGold;

        [Header("Only mines (optional)")]
        [Tooltip("Not empty: no towers, the slots are places for mines, and the enemies run along these pieces of road instead " +
                 "of Path (DigField). A place no piece leads to = enemies come out there; a place no piece leaves = a base.")]
        public DigWay[] ways;
        [Tooltip("The arrow that shows before a wave where its enemies will go (the first 9 pixels of Art/Own/16px/Wave_Arrows).")]
        public Texture2D wayArrow;
        [Tooltip("How often an enemy leaves the straight way at a fork.")]
        [Range(0f, 1f)] public float turnChance = 0.5f;
        [Tooltip("Tiles from its start an enemy is behind the mountain.")]
        [Min(0f)] public float hiddenTiles = 1.1f;
        [Tooltip("Enemies on this level are so many times faster.")]
        [Min(0.1f)] public float enemySpeed = 1f;
        [Tooltip("... and so much slower than that while they dig.")]
        [Range(0.1f, 1f)] public float digPace = 0.5f;
        [Tooltip("Seconds no new mine can be put where one has gone off; 0 = at once.")]
        [Min(0f)] public float craterSeconds;
        [Tooltip("Enemies destroyed by one mine pay more: two of them twice as much each, three of them three times.")]
        public bool mineCombo;
        [Tooltip("Above 0: no crystals here. So many mines may lie on the map at once; one that goes off or is taken back " +
                 "can be put again, and no bonus cards are offered. (The number of mines left is kept as the crystals.)")]
        [Min(0)] public int mineLimit;
        [Tooltip("With a limit: where a mine has gone off, no new one for the rest of this wave and so many waves more.")]
        [Min(0)] public int restWaves = 1;
        [Tooltip("With a limit: a mine that destroys so many leaves its place open; 0 = never. One that destroys a Blast Cube always does.")]
        [Min(0)] public int freeFromKills = 3;
        [Tooltip("With a limit: mines do this share more damage from the start (0.5 = +50%).")]
        [Min(0f)] public float mineBonus;
        [Tooltip("With a limit: the panel with these rules, shown before the first wave until the player has read it.")]
        public Texture2D rulesPanel;
        public bool CountsMines => mineLimit > 0;
        public bool HasWays => ways != null && ways.Length > 0;

        [Header("Map")]
        [Tooltip("Ground road, in map coordinates. The last point is the castle. Flyers go straight from the first to the last.")]
        public Vector2[] path =
        {
            new(-0.5f, 1.5f), new(3.5f, 1.5f), new(3.5f, 6.5f), new(7.5f, 6.5f),
            new(7.5f, 2.5f), new(11.5f, 2.5f), new(11.5f, 6.5f), new(15f, 6.5f),
        };

        [Tooltip("Build slots, in map coordinates.")]
        public Vector2[] slots =
        {
            new(1.5f, 3f), new(2f, 5.5f), new(5.5f, 3f), new(5.5f, 5f), new(5.5f, 8f), new(9.5f, 1f),
            new(9.5f, 4.5f), new(9.5f, 7.8f), new(13.5f, 1.5f), new(13.5f, 4.5f), new(13.5f, 8f),
        };

        [Tooltip("Places where a Driller can dig a short way between two points of the road (see Tunnels). " +
                 "Tower slots on the straight line between them are ruined when it opens.")]
        public TunnelSpot[] tunnels;
        [Tooltip("The boss breaks slots near him on this level (EnemyData.smashEvery, BossSmash).")]
        public bool bossSmashes;

        [Tooltip("Tiles of the field that are not part of the level, drawn as thick forest: one line per map row " +
                 "(y = 0 first), one character per column (x = 0 first), '#' = forest. Empty = the whole field is open.")]
        public string[] voidMap;

        [Tooltip("Optional: the level is an island in the void instead of grass and forest (Art/Own/32px/Island). " +
                 "The open tiles (not '#' in Void Map) are drawn with it, nothing is drawn around them. Frames, 32x32: " +
                 "0 ground, 1 ground with its edge on the left, 2 corner top-left, 3-5 the same in the darker shade " +
                 "(laid in a checker), 6 / 7 bottom-left corner turning down into the wall (light / dark), " +
                 "8 the wall's slanted end under that corner, 9 the wall under the island.")]
        public Texture2D islandSheet;
        [Tooltip("Island only: 2x2 tiles of checker repeated over the void around it (e.g. Art/Own/32px/Void, 64x64), " +
                 "the lighter tile at the bottom left. Empty = plain black.")]
        public Texture2D voidSheet;

        [Tooltip("Island only: no void; its ground covers the whole screen, and so many tiles before the start of the road are a " +
                 "mountain made of its wall, up to the very edge of the screen. 0 = an island.")]
        [Min(0)] public int mountainTiles;
        [Tooltip("Mountain only (Art/Own/32px/Mountain), 32x32 frames: 0, 1 light ground with something on it, 2 the same dark, " +
                 "3 the gate enemies come out of, 4 the dark behind it, 5-7 blocks with the tutorial's enemies in them, and for wide screens 8 the slanted side, 9 the ground with its corner cut off, 10, 11 the side's lower and upper end; 12 the side above the corners on upright screens. Empty = plain.")]
        public Texture2D mountainSheet;
        [Tooltip("Island or mountain: decorations (Art/Own/32px/Decor_Task), 32x48 frames standing on the bottom row: 0 a cell " +
                 "standing out of the wall, 1-3 trees, 4 lantern (lamp on the left), 5, 6 stones, 7, 8 lantern from the front and from behind. An island gets only trees and stones. Empty = none.")]
        public Texture2D mountainDecor;
        [Tooltip("Level with ways: the tiles of the way a Driller digs, 32x32 frames drawn downwards. Empty = the usual tunnel.")]
        public Texture2D dugSheet;

        [Header("Base")]
        [Tooltip("Optional base art for this level (e.g. Art/Own/32px/Church_01): frames side by side, one tile each, " +
                 "door at the bottom. Damage stages and the ruin frame are set on EnemyPath. Empty = the default base.")]
        public Texture2D baseSheet;
        [Tooltip("Height of one base frame in pixels when it is taller than wide (e.g. 64 for a 32x64 block); 0 = square.")]
        [Min(0)] public int baseFrameHeight;
        [Tooltip("Height of the base's tile center in its frame, 0 = bottom, 1 = top (0.5 for a square frame). " +
                 "For Base_Tutorial (32x64, front face on rows 24..55) 0.375 puts the front face on the road's last tile.")]
        [Range(0f, 1f)] public float basePivotY = 0.5f;
        [Tooltip("Size of this level's base compared with one tile per frame width (0.8 = a fifth smaller).")]
        [Min(0.1f)] public float baseScale = 1f;

        [Tooltip("Upright screens: tiles the field sits lower than the middle (more room above it, e.g. for a big " +
                 "gate behind the island). It moves into the room kept for the bottom HUD.")]
        public float viewShiftDown;

        [Header("Gate (optional)")]
        [Tooltip("Gate where the road starts (e.g. Art/Own/32px/Gate_Tutorial), square frames side by side, one tile each. " +
                 "Drawn only when the road starts on the field. Empty = no gate.")]
        public Texture2D gateSheet;
        [Tooltip("Frames the gate loops while it waits (first, count) and how fast.")]
        public Vector2Int gateIdleFrames = new(0, 6);
        [Min(0.1f)] public float gateFps = 4f;
        [Tooltip("Frames played once over the gate each time an enemy comes out (first, count; 0 = none) and how fast.")]
        public Vector2Int gateSummonFrames = new(7, 4);
        [Min(0.1f)] public float gateSummonFps = 4f;
        [Tooltip("Size of the gate's looping drawing compared with one tile (3 = three tiles wide).")]
        [Min(0.1f)] public float gateScale = 1f;
        [Tooltip("Tiles the looping drawing moves out past the start of the road, away from the field. More than 0 " +
                 "puts it behind the island (under the ground tiles); the summon still plays where the road starts.")]
        [Min(0f)] public float gateBehind;
        [Tooltip("Optional: the gate fading away once the last wave has sent its last enemy (e.g. " +
                 "Art/Own/32px/Gate_Tutorial_Close), square frames side by side, played once; the last frame stays.")]
        public Texture2D gateCloseSheet;
        [Min(0.1f)] public float gateCloseFps = 4f;

        [Header("Road")]
        [Tooltip("Optional road tiles for this level (e.g. Art/Own/32px/Road_Brick), laid out like the default road " +
                 "sheet on EnemyPath. Empty = the default road.")]
        public Texture2D roadSheet;
        [Tooltip("Stones with joints (Road_Brick): tiles turn and mirror so the joints line up from tile to tile, " +
                 "and 45 degree segments get the 8 diagonal tiles at the end of the sheet.")]
        public bool roadMatchJoints;

        [Header("Content")]
        [Tooltip("Towers offered in the build menu, in this order.")]
        public TowerData[] towers;

        [Tooltip("Waves in play order. The level is won after the last one.")]
        public WaveData[] waves;

#if UNITY_EDITOR
        /// <summary>
        /// Map art is a grid of tiles, so slots and road corners belong in tile centers (x.5, y.5) inside the
        /// 16x9 field. Points elsewhere cut the grass tiles; this warns in the Console when you edit the level.
        /// </summary>
        void OnValidate()
        {
            static bool OnGrid(float v) => Mathf.Abs(Mathf.Repeat(v, 1f) - 0.5f) < 0.01f;
            // A slot may stand up to 8 pixels aside on purpose (Level 3: room for the Bud's hands beside the road).
            static bool NearGrid(float v) => Mathf.Abs(Mathf.Repeat(v, 1f) - 0.5f) < 0.26f;
            var problems = new System.Text.StringBuilder();
            if (slots != null)
                for (int i = 0; i < slots.Length; i++)
                {
                    var s = slots[i];
                    if (!HasWays && (!NearGrid(s.x) || !NearGrid(s.y))) problems.Append($" slot {i} ({s.x}, {s.y}) is too far from a tile center;");
                    if (s.x < 0f || s.x > 16f || s.y < 0f || s.y > 9f) problems.Append($" slot {i} ({s.x}, {s.y}) is outside the 16x9 field;");
                }
            if (path != null)
                for (int i = 0; i < path.Length; i++)
                    if (!OnGrid(path[i].x) || !OnGrid(path[i].y))
                        problems.Append($" road point {i} ({path[i].x}, {path[i].y}) is not in a tile center;");
            if (problems.Length > 0)
                Debug.LogWarning($"[gc26_towerdefence] {name}:{problems}", this);
        }
#endif
    }
}
