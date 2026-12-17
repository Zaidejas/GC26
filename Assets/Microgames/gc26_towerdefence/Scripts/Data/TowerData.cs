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

        [Header("Stats")]
        [Min(0)] public int cost = 100;
        [Min(0f)] public float damage = 10f;
        [Tooltip("Shots per second")]
        [Min(0.01f)] public float fireRate = 1f;
        [Tooltip("Tiles")]
        [Min(0.1f)] public float range = 3.5f;
        [Tooltip("Can shoot flying enemies (Bat).")]
        public bool hitsAir = true;

        [Header("Attack")]
        public TowerAttack attack = TowerAttack.Projectile;
        [Tooltip("Projectile only: damages every ground enemy within this radius of the impact (Cannon). 0 = single target.")]
        [Min(0f)] public float splashRadius;
        [Tooltip("Projectile only: speed is reduced by this share, 0..1 (Frost 0.4 = 40% slower).")]
        [Range(0f, 0.9f)] public float slowAmount;
        [Tooltip("Seconds the slow lasts.")]
        [Min(0f)] public float slowDuration;
        [Tooltip("Chain only: how many enemies one shot hits in total.")]
        [Min(1)] public int chainCount = 1;
        [Tooltip("Chain only: max distance of each jump, in tiles.")]
        [Min(0f)] public float chainJumpRange = 1.6f;
        [Tooltip("Damage ignores enemy armor (Sniper).")]
        public bool ignoresArmor;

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
        [Tooltip("A built tower reacts to taps up to this far above the slot's center, in tiles: the top of its art. " +
                 "0.55 = only the slot itself.")]
        [Min(0.55f)] public float tapTop = 0.55f;
    }
}
