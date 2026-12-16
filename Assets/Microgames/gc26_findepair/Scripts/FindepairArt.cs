using System;
using UnityEngine;

namespace GC26.Findepair
{
    /// <summary>All pictures the game uses. Filled in on the FindepairGame object in the scene.</summary>
    [Serializable]
    public class FindepairArt
    {
        [Header("Cards")]
        public CardData[] cards = Array.Empty<CardData>();
        public Sprite cardBack;
        [Tooltip("Prefabs/FindepairCard.prefab: what one card on the board looks like.")]
        public Card cardPrefab;

        [Header("Backgrounds")]
        public Sprite menuWall;
        public Sprite boardCork;

        [Header("Effects")]
        public Sprite sparkle;
        public Sprite flash;
        public Sprite heart;
        public Sprite star;
        public Sprite bolt;

        [Header("Decor (menu wall and cork board; drawn in code if empty)")]
        public Sprite graffitiXoxo;
        public Sprite graffitiNeverGrowUp;
        public Sprite flyerBandWanted;
        public Sprite flyerGig;
        public Sprite flyerMixtape;
        public Sprite noteMemoryTournament;
        public Sprite noteGameOfTheWeek;
        public Sprite noteMp3;

        [Header("UI shapes (white, tinted in code)")]
        public Sprite rounded;
        public Sprite frame;
        public Sprite glow;
        public Sprite circle;
    }
}
