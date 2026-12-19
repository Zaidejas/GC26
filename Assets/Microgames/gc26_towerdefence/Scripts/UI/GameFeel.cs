using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// "Juice": small reactions that make hits and losses readable. Listens to LevelFlow and shows
    /// "+gold" over killed enemies with a puff in their color, "-lives" over the castle with a
    /// red castle flash and a light camera shake. Hit flashes (EnemyUnit), tower pops (TowerUnit),
    /// zigzag lightning (PlaceholderArt) and HUD pulses (LevelHud) live with their own objects.
    /// </summary>
    public class GameFeel : MonoBehaviour
    {
        [SerializeField] LevelFlow level;
        [SerializeField] EnemyPath path;
        [SerializeField] FieldCameraFit cameraFit;
        [SerializeField] PlaceholderArt art;
        [SerializeField] PoolManager pool;

        [Header("Tuning")]
        [SerializeField, Min(0f)] float textSeconds = 0.9f;
        [SerializeField, Min(0f)] float shakeStrength = 0.12f;
        [SerializeField, Min(0f)] float shakeSeconds = 0.25f;

        static readonly Color GoldColor = new(0.35f, 0.92f, 0.95f); // crystals
        static readonly Color LifeColor = new(1f, 0.32f, 0.32f);
        const string TextKey = "floating-text";

        void OnEnable()
        {
            if (level == null) return;
            level.EnemyKilled += OnEnemyKilled;
            level.EnemyLeaked += OnEnemyLeaked;
        }

        void OnDisable()
        {
            if (level == null) return;
            level.EnemyKilled -= OnEnemyKilled;
            level.EnemyLeaked -= OnEnemyLeaked;
        }

        void OnEnemyKilled(EnemyUnit enemy)
        {
            Vector3 at = enemy.transform.position;
            if (art != null)
                art.FlashRing(at, Mathf.Max(0.3f, enemy.Data.size * 1.6f), enemy.Data.color, 0.25f, transform);
            if (enemy.Data.gold > 0 && TowerdefenceSettings.FloatingNumbers)
                Float($"+{enemy.Data.gold}", GoldColor, at + Vector3.up * 0.3f);
        }

        void OnEnemyLeaked(EnemyUnit enemy)
        {
            Vector3 castle = path != null ? path.LeakPosition : enemy.transform.position;
            if (TowerdefenceSettings.FloatingNumbers)
                Float($"-{enemy.Data.livesLost}", LifeColor, castle + Vector3.up * 0.6f);
            if (path != null) path.FlashCastle();
            if (cameraFit != null && TowerdefenceSettings.CameraShake) cameraFit.Shake(shakeStrength, shakeSeconds);
        }

        /// <summary>"+25" in the crystals' color (a tower sold by a tunnel).</summary>
        public void ShowGold(int gold, Vector3 position)
        {
            if (TowerdefenceSettings.FloatingNumbers) Float($"+{gold}", GoldColor, position);
        }

        void Float(string text, Color color, Vector3 position)
        {
            FloatingText ft;
            if (pool != null)
                ft = pool.Get(TextKey, transform, () => FloatingText.Create().gameObject).GetComponent<FloatingText>();
            else
                ft = FloatingText.Create();
            ft.Show(text, color, position, textSeconds, pool, TextKey);
        }
    }
}
