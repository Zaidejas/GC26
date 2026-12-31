using System;
using System.Collections.Generic;
using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// Bonus cards: after wave 1 and then every 3 waves (4, 7...) the player picks one of three; the next wave waits
    /// for it (LevelFlow.Choosing). A picked card works until the level ends and is not offered again. Not in the
    /// tutorial and not after the last wave. Towers ask Sum for what the picked cards add; PerkChoiceView draws the cards.
    /// </summary>
    public class LevelPerks : MonoBehaviour
    {
        [SerializeField] LevelFlow level;
        [SerializeField] EconomyManager economy;
        [Tooltip("All cards of the game. A level offers those for its own towers and those without a tower.")]
        [SerializeField] PerkData[] perks;
        [Tooltip("The first choice comes after this wave, the next ones every so many waves.")]
        [SerializeField, Min(1)] int firstWave = 1;
        [SerializeField, Min(1)] int everyWaves = 3;
        [SerializeField, Min(1)] int cardsOffered = 3;
        [Tooltip("Seconds between the end of the wave and the cards (the wave's crystals are shown meanwhile).")]
        [SerializeField, Min(0f)] float delay = 1.5f;

        /// <summary>For How to play.</summary>
        public IReadOnlyList<PerkData> All => perks;
        public int FirstWave => firstWave;
        public int EveryWaves => everyWaves;

        /// <summary>The running game's cards; null without this component (then nothing is added).</summary>
        public static LevelPerks Current { get; private set; }

        /// <summary>Show these cards; the answer is Pick.</summary>
        public event Action<IReadOnlyList<PerkData>> Offered;
        /// <summary>The choice is over (picked, or the level ended): hide the cards.</summary>
        public event Action Closed;

        readonly List<PerkData> _picked = new();
        readonly List<PerkData> _offer = new();
        float _wait = -1f; // seconds until the cards appear, < 0 = none on the way

        void OnEnable()
        {
            Current = this;
            if (level == null) return;
            level.LevelBegun += ResetPerks;
            level.LevelClosed += ResetPerks;
            level.WaveCleared += OnWaveCleared;
            level.StateChanged += OnStateChanged;
        }

        void OnDisable()
        {
            if (Current == this) Current = null;
            if (level == null) return;
            level.LevelBegun -= ResetPerks;
            level.LevelClosed -= ResetPerks;
            level.WaveCleared -= OnWaveCleared;
            level.StateChanged -= OnStateChanged;
        }

        /// <summary>What the picked cards add for this effect and tower (null = cards for everything); 0 without any.</summary>
        public static float Sum(PerkEffect effect, TowerData tower)
        {
            if (Current == null) return 0f;
            float sum = 0f;
            var data = Current.level != null ? Current.level.Data : null;
            if (effect == PerkEffect.MineDamage && data != null && data.CountsMines) sum += data.mineBonus;
            foreach (var perk in Current._picked)
                if (perk.effect == effect && (perk.tower == null || perk.tower == tower)) sum += perk.amount;
            return sum;
        }

        /// <summary>Damage multiplier of an instant shot at this enemy (StrongDamage).</summary>
        public static float DamageFactor(TowerData tower, EnemyData enemy)
        {
            float factor = 1f;
            if (Current == null) return factor;
            foreach (var perk in Current._picked)
                if (perk.effect == PerkEffect.StrongDamage && (perk.tower == null || perk.tower == tower) && enemy.maxHp >= perk.strongHp)
                    factor += perk.amount;
            return factor;
        }

        /// <summary>The player's choice.</summary>
        public void Pick(PerkData perk)
        {
            if (!_offer.Contains(perk)) return;
            _picked.Add(perk);
            if (perk.effect == PerkEffect.Crystals) economy.Add(Mathf.RoundToInt(perk.amount));
            if (perk.effect == PerkEffect.Lives) level.RestoreLives(Mathf.RoundToInt(perk.amount));
            Debug.Log($"[{TowerdefenceGame.Id}] bonus card: {perk.title}");
            Close();
        }

        /// <summary>Debug: a choice right now; only between waves.</summary>
        public void DebugOffer()
        {
            if (level.State == LevelState.Build && !level.Choosing && !level.Introducing) Begin(0f);
        }

        void OnWaveCleared(int wave)
        {
            if (level.Data == null || level.Data.isTutorial || level.Data.CountsMines || wave >= level.TotalWaves) return;
            if (wave >= firstWave && (wave - firstWave) % everyWaves == 0) Begin(delay);
        }

        void Begin(float seconds)
        {
            level.Choosing = true;
            _wait = seconds;
        }

        void Update()
        {
            if (_wait < 0f || Time.timeScale == 0f) return;
            _wait -= Time.deltaTime;
            if (_wait > 0f) return;
            _wait = -1f;
            Offer();
        }

        void Offer()
        {
            var pool = new List<PerkData>();
            if (perks != null)
                foreach (var perk in perks)
                    if (perk != null && CanOffer(perk)) pool.Add(perk);
            _offer.Clear();
            while (_offer.Count < cardsOffered && pool.Count > 0)
            {
                int i = UnityEngine.Random.Range(0, pool.Count);
                _offer.Add(pool[i]);
                pool.RemoveAt(i);
            }
            if (_offer.Count == 0 || Offered == null) Close(); // nothing to show: never block the next wave
            else Offered.Invoke(_offer);
        }

        bool CanOffer(PerkData perk)
        {
            if (_picked.Contains(perk)) return false;
            if (perk.effect == PerkEffect.Lives && level.Lives >= level.StartLives) return false;
            // Cards about destruction: mines only with a tunnel or a Driller to come, the digging one only while there is something to dig.
            var tunnels = Tunnels.Current;
            bool digging = tunnels != null && tunnels.AnyFree && level.DiggersAhead;
            bool mines = digging || level.Data.HasWays || (tunnels != null && tunnels.AnyOpen);
            if (perk.effect is PerkEffect.MineDamage or PerkEffect.MineDiscount && !mines) return false;
            if (perk.effect == PerkEffect.UpgradeDiscount && level.Data.HasWays) return false; // no towers there
            if (perk.effect == PerkEffect.DigSlow && !digging) return false;
            return perk.tower == null || (level.Data.towers != null && Array.IndexOf(level.Data.towers, perk.tower) >= 0);
        }

        void OnStateChanged(LevelState state)
        {
            if (level.IsOver) Close();
        }

        void ResetPerks()
        {
            _picked.Clear();
            Close();
        }

        void Close()
        {
            _wait = -1f;
            _offer.Clear();
            level.Choosing = false;
            Closed?.Invoke();
        }
    }
}
