using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// Everything that makes one level different: the road, the build slots, the towers on offer,
    /// the waves, and the starting gold and lives. Game rules that are the same for every level
    /// (bonuses, stars, upgrades) stay in code. A new level = a copy of this asset with other values.
    /// Points use prototype map coordinates on the 16x9 field (x right, y down, tile centers at .5),
    /// like PATH and SLOTS in Docs~/towerdefence_prototype/game.js.
    /// </summary>
    [CreateAssetMenu(menuName = "GC26/Towerdefence/Level", fileName = "NewLevel")]
    public class LevelData : ScriptableObject
    {
        public string displayName = "Level 1";

        [Header("Start")]
        [Min(0)] public int startGold = 250;
        [Min(1)] public int startLives = 20;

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

        [Header("Base")]
        [Tooltip("Optional base art for this level (e.g. Art/Own/32px/Church_01): frames side by side, one tile each, " +
                 "door at the bottom. Damage stages and the ruin frame are set on EnemyPath. Empty = the default base.")]
        public Texture2D baseSheet;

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
            var problems = new System.Text.StringBuilder();
            if (slots != null)
                for (int i = 0; i < slots.Length; i++)
                {
                    var s = slots[i];
                    if (!OnGrid(s.x) || !OnGrid(s.y)) problems.Append($" slot {i} ({s.x}, {s.y}) is not in a tile center;");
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
