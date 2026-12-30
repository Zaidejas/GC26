using UnityEngine;

namespace GC26.Towerdefence
{
    public enum TowerAttack
    {
        /// <summary>Fires a projectile that flies to the target (Archer, Cannon, Frost).</summary>
        Projectile,
        /// <summary>Hits the target and jumps to nearby enemies (Tesla).</summary>
        Chain,
        /// <summary>Hits instantly (Sniper).</summary>
        Hitscan,
    }

    /// <summary>One part of an explosion (TowerData.splashZones).</summary>
    [System.Serializable]
    public struct SplashZone
    {
        [Tooltip("Outer edge, as a share of splashRadius.")]
        [Range(0f, 1f)] public float radius;
        [Tooltip("Share of the tower's damage, 1 = all of it.")]
        [Range(0f, 1f)] public float damage;
    }

    /// <summary>
    /// One tower type. Values come from TOWERS in Docs~/towerdefence_prototype/game.js.
    /// Distances are in tiles, fire rate in shots per second.
    /// </summary>
    [CreateAssetMenu(menuName = "GC26/Towerdefence/Tower", fileName = "NewTower")]
    public class TowerData : ScriptableObject
    {
        [Header("Name")]
        public string displayName = "Archer";
        [Tooltip("Letter drawn on the placeholder tower.")]
        public string letter = "A";
        [Tooltip("One or two short sentences for How to play (HandbookView).")]
        [TextArea] public string about;

        [Header("Stats")]
        [Min(0)] public int cost = 100;
        [Min(0f)] public float damage = 10f;
        [Tooltip("Shots per second")]
        [Min(0.01f)] public float fireRate = 1f;
        [Tooltip("Tiles")]
        [Min(0.1f)] public float range = 3.5f;
        [Tooltip("Can shoot flying enemies (Pterosaur).")]
        public bool hitsAir = true;
        [Tooltip("Art/Own/32px/Air_Token: 16x16 frames, appearing (backwards: dissolving), the last one whole. Shown over a tower that cannot hit air while a flying enemy is in " +
                 "its range.")]
        public Texture2D airToken;

        [Header("Attack")]
        public TowerAttack attack = TowerAttack.Projectile;
        [Tooltip("Projectile only: damages every ground enemy within this radius of the impact (Cannon). 0 = single target.")]
        [Min(0f)] public float splashRadius;
        [Tooltip("Splash only: the center and the rings of the explosion, from the center outwards. Zone n opens with " +
                 "explosion frame n (shotHitFps) and stays until the explosion is gone (shotHitFrames): an enemy gets the " +
                 "damage of the zone it is in, also when it walks in later. Empty = full damage at once in the radius.")]
        public SplashZone[] splashZones;
        [Tooltip("Projectile only: speed is reduced by this share, 0..1 (Frost 0.4 = 40% slower).")]
        [Range(0f, 0.9f)] public float slowAmount;
        [Tooltip("So much more with every upgrade (0.05 = 40%, 45%, 50%).")]
        [Range(0f, 0.3f)] public float slowPerLevel;
        [Tooltip("Seconds the slow lasts.")]
        [Min(0f)] public float slowDuration;
        [Tooltip("The colour of enemies slowed by a fully upgraded tower; half of it after the first upgrade, none before.")]
        public Color slowTint = Color.white;
        [Tooltip("Art/Own/32px/Slow_Arrows: square frames, the whole one first, then it melts. " +
                 "They fall over slowed enemies (SlowEffect).")]
        public Texture2D slowSheet;
        [Tooltip("Art/Own/32px/Slow_Flakes: the same, falls with them when the tower is fully upgraded.")]
        public Texture2D slowExtraSheet;
        [Tooltip("Chain only: how many enemies one shot hits in total.")]
        [Min(1)] public int chainCount = 1;
        [Tooltip("Chain only: max distance of each jump, in tiles.")]
        [Min(0f)] public float chainJumpRange = 1.6f;
        [Tooltip("Damage ignores enemy armor (Sniper).")]
        public bool ignoresArmor;

        [Header("Sound (see GameSounds)")]
        public AudioClip shotSound;
        [Range(0f, 1f)] public float shotVolume = 0.3f;
        [Tooltip("Splash towers: the explosion.")]
        public AudioClip hitSound;
        [Range(0f, 1f)] public float hitVolume = 0.5f;

        [Header("Look")]
        [Tooltip("Placeholder color until real art exists.")]
        public Color color = new(0.247f, 0.561f, 0.227f);
        [Tooltip("Frame of this tower's button in the build menu sheet (BuildMenuView, Art/Own/32px/Menu_Build). " +
                 "-1 = a round button in the color above.")]
        public int menuFrame = -1;
        [Tooltip("Frame of this tower's emblem (BuildMenuView emblem sheet, Art/Own/16px/Menu_Emblems), drawn over " +
                 "its button instead of the name; the price moves under the button. -1 = the name on the button.")]
        public int menuEmblem = -1;

        [Header("Sprites (optional; replace the square)")]
        [Tooltip("Tower base: 3 frames side by side, one per level (I, II, III).")]
        public Texture2D baseSheet;
        public int baseFrameWidth = 64;
        public int baseFrameHeight = 128;
        [Tooltip("Pixels of the base and weapon sheets per map tile: 64 for the Spire art, 16 or 32 for small pixel art.")]
        [Min(1)] public int pixelsPerTile = 64;
        [Tooltip("Where the bottom of the base sits, from the slot center, in tiles.")]
        public Vector2 baseOffset = new(0f, -0.45f);
        [Tooltip("-1: the base frames are the levels (I, II, III). 1 or more: the base sheet is the attack animation " +
                 "instead, frame 0 is the rest; when a target comes into range the tower plays frames 1.. (charge) and " +
                 "shoots on this frame, then plays the rest back to the rest frame.")]
        public int baseShotFrame = -1;
        [Tooltip("Frames per second of the base attack animation (baseShotFrame).")]
        [Min(1f)] public float baseShotFps = 10f;
        [Tooltip("Where shots and lightning start, from the slot center, in tiles (0,0 = the tower's center).")]
        public Vector2 shotOrigin;
        [Tooltip("Optional weapon on top, one sheet per level; square frames, frame 0 is the resting pose, the rest is the shot.")]
        public Texture2D[] weaponSheets;
        [Tooltip("Weapon center, from the slot center, in tiles.")]
        public Vector2 weaponOffset = new(0f, 0.75f);
        [Tooltip("The weapon turns towards its target (the sprite points up).")]
        public bool weaponAims = true;
        [Tooltip("1: the sprite itself turns smoothly. 8 (or 4...): the sheet has one column per direction, " +
                 "counter-clockwise from up, and the tower shows the nearest one (see weaponFineTurn); " +
                 "row 0 is the resting pose, the rows below are the shot.")]
        [Min(1)] public int weaponDirections = 1;
        [Tooltip("With several directions: how much of the rest of the angle to the target the sprite still turns " +
                 "(0 = only the drawn directions, 1 = points right at the target).")]
        [Range(0f, 1f)] public float weaponFineTurn;
        [Tooltip("With an even number of directions: how many degrees each straight direction (up, left, down, right) " +
                 "covers; the diagonals share the rest. 0 = all directions cover the same.")]
        [Range(0f, 90f)] public float weaponStraightDegrees;
        [Tooltip("Optional: drawn under the weapon at the same spot and size as a weapon frame, never turns " +
                 "(a platform the weapon stands on).")]
        public Texture2D weaponPlate;
        [Tooltip("-1: the weapon shoots at once, then plays its sheet. 1 or more: it charges first (rows 1..) while it " +
                 "follows the enemy, shoots on this row, then plays the rest back to the resting row.")]
        public int weaponShotFrame = -1;
        [Tooltip("Rows per second of the charge animation (weaponShotFrame).")]
        [Min(1f)] public float weaponShotFps = 10f;
        [Tooltip("Shots start this far from the weapon's center in the direction it points, in tiles. " +
                 "0 = at shotOrigin.")]
        [Min(0f)] public float weaponMuzzle;
        [Header("Shot sprites (optional; replace the round projectile and the splash ring)")]
        [Tooltip("Square frames, left to right and top to bottom, at pixelsPerTile: first the shell gathering inside " +
                 "the weapon (shotChargeFrames), then the shell in flight (shotFlightFrames), then the explosion (shotHitFrames).")]
        public Texture2D shotSheet;
        [Min(1)] public int shotFrameSize = 64;
        [Tooltip("The shell's center in a frame, in pixels from its top left corner.")]
        public Vector2 shotCenter = new(32f, 32f);
        [Tooltip("Shown over the weapon, where the shot starts (weaponMuzzle), while it charges (needs weaponShotFrame). 0 = none.")]
        [Min(0)] public int shotChargeFrames;
        [Tooltip("Played once from the moment the shot leaves (the shell grows on its way); the last one stays until the hit.")]
        [Min(1)] public int shotFlightFrames = 1;
        [Min(1f)] public float shotFlightFps = 12f;
        [Tooltip("The flight frames go round and round instead of staying on the last one.")]
        public bool shotLoops;
        [Tooltip("Drawn pointing up; turned the way it flies (arrow).")]
        public bool shotTurns;
        [Tooltip("The explosion, drawn for a splash radius of 1 tile; it is scaled to splashRadius. Without a splash: " +
                 "the hit on the enemy, as drawn. 0 = none.")]
        [Min(0)] public int shotHitFrames;
        [Min(1f)] public float shotHitFps = 12f;
        [Tooltip("One puff of smoke, after the explosion frames; several are stacked over every explosion. 0 = none.")]
        [Min(0)] public int shotSmokeFrames;

        [Header("Instant shot sprites (optional; Hitscan and Chain, replace the flashing line)")]
        [Tooltip("Frames side by side, at pixelsPerTile, drawn pointing up: the bullet, then the trail (trailFrames, " +
                 "repeats along the way; the later ones are it falling apart), then the mark on the target (markFrames).")]
        public Texture2D trailSheet;
        [Min(1)] public int trailFrameSize = 32;
        [Tooltip("Height of a frame when it is not square (Shot_Tesla 56). 0 = square.")]
        [Min(0)] public int trailFrameHeight;
        [Tooltip("Frame 0 is not a bullet but a ball that stays where the shot starts (Tesla).")]
        public bool trailBall;
        [Min(1)] public int trailFrames = 3;
        [Min(1f)] public float trailFps = 12f;
        [Tooltip("Seconds the bullet takes to the target, however far it is. Only a picture: the damage comes at once.")]
        [Min(0.01f)] public float trailFlight = 0.07f;
        [Tooltip("Stays on the enemy the tower has picked: plays up to the last frame but one when the target changes, " +
                 "and blinks between the last two while the tower charges. 0 = no mark.")]
        [Min(0)] public int markFrames;
        [Tooltip("The spark on every enemy hit, after the mark's frames, at trailFps. 0 = none.")]
        [Min(0)] public int trailHitFrames;

        [Header("Screen kick")]
        [Tooltip("Splash only: the explosion pushes the picture by this many tiles, the way the shell was flying " +
                 "(Settings: Camera shake). 0 = none.")]
        [Min(0f)] public float hitKick;
        [Tooltip("Seconds until the view is back in place.")]
        [Min(0.01f)] public float hitKickSeconds = 0.18f;

        [Header("Taps")]
        [Tooltip("A built tower reacts to taps up to this far above the slot's center, in tiles: the top of its art. " +
                 "0.55 = only the slot itself.")]
        [Min(0.55f)] public float tapTop = 0.55f;

        [Tooltip("Shoots a Driller first, whatever its target mode, as long as there is something left to dig (Sniper).")]
        public bool huntsDrillers;

        /// <summary>The cut trail sheet, the sprites held at their middle; null without one.</summary>
        public Sprite[] TrailFrames(PlaceholderArt art) => trailSheet == null ? null
            : art.Frames(trailSheet, trailFrameSize, trailFrameHeight > 0 ? trailFrameHeight : trailFrameSize, new Vector2(0.5f, 0.5f), pixelsPerTile);

        /// <summary>The cut shot sheet, or null without one.</summary>
        public Sprite[] ShotFrames(PlaceholderArt art) => shotSheet == null ? null
            : art.Frames(shotSheet, shotFrameSize, shotFrameSize,
                new Vector2(shotCenter.x / shotFrameSize, 1f - shotCenter.y / shotFrameSize), pixelsPerTile);
    }
}
