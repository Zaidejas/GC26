using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// The mine: the only thing that can be put on a slot a tunnel went through (GDD 5.1). The first ground enemy that comes to it
    /// sets it off; then it is gone and another one can be put there. Distances are in tiles.
    /// </summary>
    [CreateAssetMenu(menuName = "GC26/Towerdefence/Mine", fileName = "NewMine")]
    public class MineData : ScriptableObject
    {
        public string displayName = "Mine";
        [Tooltip("For How to play, and on the card shown once when the first tunnel is open.")]
        [TextArea] public string about;
        [Min(0)] public int cost = 60;
        [Tooltip("Seconds before it can go off, so it is a trap and not a bomb thrown under their feet.")]
        [Min(0f)] public float armSeconds = 1.5f;
        [Tooltip("How close a ground enemy must come. A slot beside the road adds its distance from the road.")]
        [Min(0.05f)] public float triggerDistance = 0.35f;

        [Header("Explosion")]
        [Min(0.1f)] public float radius = 1.5f;
        [Min(0f)] public float damage = 90f;
        [Tooltip("Ground enemies go on burning: damage per second, ignoring armor, and for how long.")]
        [Min(0f)] public float burnPerSecond = 10f;
        [Min(0f)] public float burnSeconds = 3f;
        [Tooltip("Flying enemies do not burn; they are thrown back this far instead.")]
        [Min(0f)] public float airPushBack = 1f;

        [Header("Look")]
        [Tooltip("Square frames side by side: 0 lying and waiting, the rest play once when an enemy comes, then it " +
                 "explodes. Empty = a plain circle that explodes at once.")]
        public Texture2D sheet;
        [Min(1)] public int frameSize = 16;
        [Min(1)] public int pixelsPerTile = 32;
        [Min(0.1f)] public float fuseFps = 5f;
        [Tooltip("The hole it leaves on a level where its place must rest: square frames side by side, from whole to gone; " +
                 "it stays whole while the place is closed, then they play once. " +
                 "Empty = a dark circle that shrinks.")]
        public Texture2D craterSheet;
        [Min(0.1f)] public float craterFps = 6f;
        [Tooltip("Circles on the field and in the menu without the sheet.")]
        public Color color = new(0.16f, 0.15f, 0.17f);
        public Color menuColor = new(0.75f, 0.3f, 0.12f);
        [Tooltip("Its button in the build menu: two square frames side by side, ready and greyed out " +
                 "(Art/Own/32px/Menu_Mine). Empty = the mine itself.")]
        public Texture2D menuButton;
    }
}
