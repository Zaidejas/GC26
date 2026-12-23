using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>What a bonus card changes. Assets store the number, so new ones go at the end.</summary>
    public enum PerkEffect
    {
        /// <summary>Splash radius, amount 0.25 = +25%.</summary>
        SplashRadius,
        /// <summary>Shots per second, amount 0.2 = +20%.</summary>
        FireRate,
        /// <summary>Seconds added to the slow.</summary>
        SlowSeconds,
        /// <summary>Enemies added to one lightning shot.</summary>
        ChainTargets,
        /// <summary>Damage of instant shots (Sniper) to enemies with at least strongHp, amount 0.5 = +50%.</summary>
        StrongDamage,
        /// <summary>Crystals paid at once.</summary>
        Crystals,
        /// <summary>Tower upgrades cost this share less, amount 0.2 = -20%.</summary>
        UpgradeDiscount,
        /// <summary>Lost lives given back at once, up to the level's starting lives.</summary>
        Lives,
        /// <summary>Damage of mines, amount 0.5 = +50%.</summary>
        MineDamage,
        /// <summary>Mines cost this share less, amount 0.5 = half.</summary>
        MineDiscount,
        /// <summary>Drillers dig this share slower, amount 0.4 = -40%.</summary>
        DigSlow,
    }

    /// <summary>One bonus card: between some waves the player picks one of three (LevelPerks). It lasts until the level ends.</summary>
    [CreateAssetMenu(menuName = "GC26/Towerdefence/Perk", fileName = "NewPerk")]
    public class PerkData : ScriptableObject
    {
        public string title = "Big charge";
        [TextArea] public string text = "Cannon: explosions are 25% wider";
        [Tooltip("The tower this card is for; offered only on levels that have it. Empty = for everything.")]
        public TowerData tower;
        public PerkEffect effect;
        public float amount = 0.25f;
        [Tooltip("StrongDamage only: enemies whose type has at least this much HP count as strong (Brute 250, Shaman 80).")]
        [Min(0f)] public float strongHp = 100f;

        [Header("Icon (cards without a tower; a tower's card shows its build menu button)")]
        [Tooltip("Picture of the card (Art/Own/32px/Perk_Icons). Empty on a tower's card = that tower's button.")]
        public Texture2D icon;
        [Min(1)] public int iconFrameSize = 32;
        [Min(0)] public int iconFrame;
    }
}
