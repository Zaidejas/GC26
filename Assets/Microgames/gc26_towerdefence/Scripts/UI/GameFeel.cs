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
        static readonly Color TaskColor = new(1f, 0.84f, 0.2f); // like the button of the special level
        static readonly Color ComboColor = new(1f, 0.45f, 0.1f); // seen on the light ground too
        const string TextKey = "floating-text";

        void OnEnable()
        {
            if (level == null) return;
            level.EnemyKilled += OnEnemyKilled;
            level.EnemyLeaked += OnEnemyLeaked;
            level.TaskCounted += OnTaskCounted;
        }

        void OnDisable()
        {
            if (level == null) return;
            level.EnemyKilled -= OnEnemyKilled;
            level.EnemyLeaked -= OnEnemyLeaked;
            level.TaskCounted -= OnTaskCounted;
        }

        void OnEnemyKilled(EnemyUnit enemy)
        {
            Vector3 at = enemy.transform.position;
            if (art != null)
                art.FlashRing(at, Mathf.Max(0.3f, enemy.Data.size * 1.6f), enemy.Data.color, 0.25f, transform);
            if (enemy.Paid > 0 && TowerdefenceSettings.FloatingNumbers)
                Float($"+{enemy.Paid}", GoldColor, at + Vector3.up * 0.3f);
            bool free = enemy.KilledByMine && level.Data != null && level.Data.CountsMines && level.LeavesPlaceOpen(enemy.BlastBy);
            if (enemy.Combo < 2 && !free) return;
            _taskText = (enemy.Combo < 2 ? "" : $"Combo x{enemy.Combo}! ") + (free ? "Place is free" : "");
            _taskColor = ComboColor;
            _taskSeconds = 1.6f;
            _taskAt = at + Vector3.up * 0.85f;
        }

        /// <summary>One more for the lock of the special level: how many of them, over the enemy.</summary>
        void OnTaskCounted(EnemyUnit enemy, int done, int of)
        {
            _taskColor = TaskColor;
            _taskText = done < of ? $"Mines {done}/{of}" : $"{level.Data.special.displayName} is open!";
            _taskSeconds = done < of ? 1.4f : 3f;
            _taskAt = enemy.transform.position + Vector3.up * 0.85f;
        }

        string _taskText;
        Color _taskColor;
        float _taskSeconds;
        Vector3 _taskAt;

        // One mine may destroy several at once: only the last count is shown.
        void LateUpdate()
        {
            if (_taskText == null) return;
            Float(_taskText, _taskColor, _taskAt, _taskSeconds);
            _taskText = null;
        }

        void OnEnemyLeaked(EnemyUnit enemy)
        {
            bool severalBases = level.Data != null && level.Data.HasWays;
            Vector3 castle = path != null && !severalBases ? path.LeakPosition : enemy.transform.position;
            if (enemy.Data.livesLost > 0 && TowerdefenceSettings.FloatingNumbers)
                Float($"-{enemy.Data.livesLost}", LifeColor, castle + Vector3.up * 0.6f);
            if (path != null && severalBases) path.FlashCastle(castle);
            else if (path != null) path.FlashCastle();
            if (cameraFit != null && TowerdefenceSettings.CameraShake) cameraFit.Shake(shakeStrength, shakeSeconds);
        }

        /// <summary>"+25" in the crystals' color (a tower sold by a tunnel).</summary>
        public void ShowGold(int gold, Vector3 position)
        {
            if (TowerdefenceSettings.FloatingNumbers) Float($"+{gold}", GoldColor, position);
        }

        void Float(string text, Color color, Vector3 position, float seconds = 0f)
        {
            FloatingText ft;
            if (pool != null)
                ft = pool.Get(TextKey, transform, () => FloatingText.Create().gameObject).GetComponent<FloatingText>();
            else
                ft = FloatingText.Create();
            ft.Show(text, color, position, seconds > 0f ? seconds : textSeconds, pool, TextKey);
            if (cameraFit != null) ft.KeepOnScreen(cameraFit.View);
        }
    }
}
