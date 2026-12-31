using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// One enemy type. Values come from ENEMIES in Docs~/towerdefence_prototype/game.js.
    /// Distances are in tiles, speed in tiles per second.
    /// </summary>
    [CreateAssetMenu(menuName = "GC26/Towerdefence/Enemy", fileName = "NewEnemy")]
    public class EnemyData : ScriptableObject
    {
        [Header("Name")]
        public string displayName = "Grunt";
        [Tooltip("Shown on a card before the first wave with this enemy (EnemyIntroView). Empty = no card.")]
        [TextArea] public string introText;
        [Tooltip("Boss: shown instead, once more, on a level where he breaks towers (LevelData.bossSmashes).")]
        [TextArea] public string introSmashText;
        [Tooltip("Only for How to play: the text of an enemy that has no card before its wave.")]
        [TextArea] public string handbookText;
        [Tooltip("The same enemy in another look: in How to play it shares the page of this one, with arrows between them.")]
        public EnemyData versionOf;

        [Header("Stats")]
        [Min(1f)] public float maxHp = 50f;
        [Tooltip("Tiles per second")]
        [Min(0f)] public float speed = 1f;
        [Tooltip("Share of damage blocked, 0..1 (0.3 = 30%). Sniper ignores it.")]
        [Range(0f, 0.9f)] public float armor;
        [Tooltip("Absorbs this much damage before HP is hit (boss).")]
        [Min(0f)] public float shield;
        [Tooltip("The emblem next to the bar while the shield holds (EnemyHealthBar): 6 frames from white to black, then it breaks apart.")]
        public Texture2D shieldEmblem;
        [Tooltip("HP per second given to other enemies within the healing radius (Shaman).")]
        [Min(0f)] public float healPerSecond;
        [Tooltip("Tiles. Other enemies this close are healed (prototype CONFIG.shamanRadius).")]
        [Min(0f)] public float healRadius = 1.5f;
        [Tooltip("The circle around a healer (HealAura): square frames, 4 in a row. None = a plain green ring.")]
        public Texture2D healAura;
        [Tooltip("Art/Own/32px/Heal_Token: 18x18 frames over a healer: whole, then breaking when it dies.")]
        public Texture2D healToken;
        [Tooltip("Art/Own/32px/Heal_Pulse: square frames in a row, played over everyone it heals.")]
        public Texture2D healPulse;
        [Tooltip("Flies straight to the castle; only towers that hit air can shoot it.")]
        public bool flying;
        [Tooltip("Driller: digs the level's tunnel spots (LevelData.tunnels) at this speed; 1 = as many seconds as " +
                 "the spot asks for. 0 = does not dig.")]
        [Min(0f)] public float digSpeed;

        [Header("Boss: breaks slots near him (only on levels with Boss Smashes, see BossSmash)")]
        [Tooltip("Seconds between two slots. 0 = does not break any.")]
        [Min(0f)] public float smashEvery;
        [Tooltip("Seconds the danger sign blinks over the slot before it breaks.")]
        [Min(0.1f)] public float smashWarning = 3f;
        [Tooltip("How many slots he can break.")]
        [Min(0)] public int smashCount = 3;
        [Tooltip("How far from him a slot may be, in tiles.")]
        [Min(0f)] public float smashReach = 2f;

        [Header("Shell: breaks and lets others out (Brute)")]
        [Tooltip("The enemy that comes out when this one is killed. Its HP is then a shell: the bar is grey. None = nobody.")]
        public EnemyData breaksInto;
        [Tooltip("How many come out.")]
        [Min(0)] public int breakCount = 2;
        [Tooltip("Tiles of road between them.")]
        [Min(0f)] public float breakGap = 0.6f;

        [Header("Boss: calls others as he loses health (Stump)")]
        [Tooltip("Who comes out of him. None = nobody.")]
        public EnemyData calls;
        [Tooltip("Share of his health between two calls (0.2 = at every 20% lost, the last call when he dies). " +
                 "The first call brings one, every next one more: 1, 2, 3...")]
        [Range(0f, 1f)] public float callEvery;
        [Tooltip("Art/Own/32px/Stump_Token: 33x18 frames beside the bar: how many come out next (1, 2... 5), then the flash with 1, 2... 5, then two of it breaking.")]
        public Texture2D callToken;
        [Tooltip("Tiles of road between those who come out.")]
        [Min(0f)] public float callGap = 0.4f;
        [Tooltip("Seconds between those who climb out of him while he lives. When he dies the rest come at once.")]
        [Min(0f)] public float callPause = 0.45f;
        [Tooltip("Art/Own/32px/Road_Broken: the road is torn up behind him and stays so until the end of the level " +
                 "(Tunnels.BreakRoad; only a look). 32x32 frames drawn downwards: 2 straight, a corner, the torn end.")]
        public Texture2D brokenRoad;

        [Header("Boss: drags towers under the ground (Bud, see BossGrab)")]
        [Tooltip("Share of its health between two attacks on the nearest tower (0.25 = at 75, 50 and 25% left; none when it dies). 0 = never.")]
        [Range(0f, 1f)] public float grabEvery;
        [Tooltip("Seconds the danger sign blinks over the tower before the hands come.")]
        [Min(0f)] public float grabSeconds = 3f;
        [Tooltip("Tiles. A tower further away than this gets more time ...")]
        [Min(0f)] public float grabReach = 3f;
        [Tooltip("... so many seconds for every tile more.")]
        [Min(0f)] public float grabSecondsPerTile = 0.5f;
        [Tooltip("Art/Own/32px/Bud_Hands: 48x64 frames, 7 drawn and 2 for the shaking grip.")]
        public Texture2D grabSheet;
        [Tooltip("Art/Own/32px/Bud_Trail: 80x80 frames, the ground trembling; the last one stays.")]
        public Texture2D grabTrail;
        [Tooltip("Art/Own/32px/Bar_Bud: 6 pictures 33x16 its health bar is put together from (build_bud.py). Must be readable.")]
        public Texture2D grabBar;
        [Tooltip("Art/Own/32px/Bud_Token: 33x18 frames beside the bar: 3, 2, 1 attacks left, the flash with 2, 1, 0, then the used up one.")]
        public Texture2D grabToken;

        [Header("Blast Cube: explodes some time after it is destroyed (CubeBlast)")]
        [Tooltip("Tiles. Every enemy this close to it is hurt by the explosion, on the last death frame. 0 = does not explode.")]
        [Min(0f)] public float blastRadius;
        [Min(0f)] public float blastDamage = 110f;
        [Tooltip("The death frame (counted from 0) from which it shines and shows how far it will reach.")]
        [Min(0)] public int blastShineFrame = 6;
        [Tooltip("Frames after the turning and digging ones: a piece of it, turning over as it flies.")]
        [Min(0)] public int pieceFrames;
        [Tooltip("Runs about: dashes, stops and slows down for a moment, and at a fork takes any open road (DigField). " +
                 "Its speed is its own, LevelData.enemySpeed does not change it.")]
        public bool restless;

        /// <summary>He has the boss's card, sign, music and handbook page.</summary>
        public bool IsBoss => boss || smashEvery > 0f || Calls;

        public bool Calls => calls != null && callEvery > 0f;

        [Header("Berserk")]
        [Tooltip("A boss even without breaking towers or calling others (the Beetle).")]
        public bool boss;
        [Tooltip("When its shield is broken it gets angry and walks this many times faster. 0 = never.")]
        [Min(0f)] public float rageSpeed;
        [Tooltip("Art/Own/32px/Rage_Marks: 32x32 frames, over it while it walks faster than its usual speed.")]
        public Texture2D rageSheet;

        [Header("Reward and cost")]
        [Min(0)] public int gold = 5;
        [Tooltip("Lives the castle loses when this enemy reaches it.")]
        [Min(0)] public int livesLost = 1;

        [Header("Look")]
        [Tooltip("Radius in tiles. Used for the placeholder circle and for hit checks.")]
        [Min(0.05f)] public float size = 0.26f;
        [Tooltip("Placeholder color until real art exists.")]
        public Color color = new(0.486f, 0.702f, 0.259f);
        [Tooltip("Optional. Leave empty to use a colored circle.")]
        public GameObject prefab;

        [Header("Sprite sheet (optional; replaces the circle)")]
        [Tooltip("Frames left to right, top to bottom: move down, move up, move side, then death down, up, side.")]
        public Texture2D sheet;
        [Min(8)] public int frameSize = 64;
        [Tooltip("Pixels of the sheet per map tile: 64 for the Spire art, 16 or 32 for small pixel art.")]
        [Min(1)] public int pixelsPerTile = 64;
        [Min(1)] public int moveFrames = 8;
        [Min(1)] public int deathFrames = 8;
        [Min(1f)] public float framesPerSecond = 10f;
        [Tooltip("Tick if the side frames look to the right (they are mirrored for the other way).")]
        public bool sideFacesRight;
        [Tooltip("Extra size multiplier on top of Pixels Per Tile (1 = as drawn).")]
        [Min(0.1f)] public float spriteScale = 1f;
        [Tooltip("Draws the sprite (and its HP bar) this many sheet pixels higher, so a tall enemy stands on the road " +
                 "instead of hanging over its lower edge.")]
        [Min(0)] public int liftPixels;
        [Tooltip("How long the death plays, in seconds. 0 = its frames go 1.5 times faster than the walking ones.")]
        [Min(0f)] public float deathSeconds;
        [Tooltip("Mirror the side death frames with the walking direction. Off for death frames with text in them.")]
        public bool mirrorDeath = true;
        [Tooltip("Death frames that grow over the enemy instead of replacing it: its body stays in place under them " +
                 "until this frame (counted from 0) covers it, then it is gone. They play over living enemies. 0 = off.")]
        [Min(0)] public int deathCoverFrame;
        [Tooltip("Frames after the death frames, played once where the enemy appears, before it starts walking. 0 = none.")]
        [Min(0)] public int spawnFrames;
        [Min(0.1f)] public float spawnFps = 6f;
        [Tooltip("Frames after the appearing frames, played once at each corner of the road while the enemy stands on it: drawn for a left turn, " +
                 "played backwards for a right turn. 0 = none.")]
        [Min(0)] public int turnFrames;
        [Min(0.1f)] public float turnFps = 8f;
        [Tooltip("Driller: frames after the turning frames, looped while it digs (at Frames Per Second). 0 = its walking frame.")]
        [Min(0)] public int digFrames;
        [Tooltip("The sheet ends with frames for 45 degree roads, looking the same way as the side ones: walking down, up " +
                 "(Move Frames each), then death down, up (Death Frames each). Off: the side frames are used there.")]
        public bool diagonalFrames;
        [Tooltip("The sheet ends with one more set of walking frames (down, up, side) for every call but the last: how it " +
                 "looks after each of them (Stump).")]
        public bool stageFrames;
        [Tooltip("For a long enemy with diagonal frames: it looks along this many tiles of the road around it, so on a corner " +
                 "it is slanting for a moment. 0 = it turns at once.")]
        [Min(0f)] public float turnLength;
    }
}
