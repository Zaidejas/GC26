using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// The boss breaks the map (levels with LevelData.bossSmashes): every few seconds he picks a slot near him, the
    /// danger sign blinks over it while he stands still, then the slot is ruined and its tower sold. Only slots with a tower.
    /// Killing him in time saves the slot. The numbers are on the boss (EnemyData.smash...).
    /// </summary>
    public class BossSmash : MonoBehaviour
    {
        [SerializeField] LevelFlow level;
        [SerializeField] WaveSpawner enemies;
        [SerializeField] BuildManager build;
        [SerializeField] Tunnels tunnels;
        [SerializeField] PlaceholderArt art;

        EnemyUnit _boss;
        int _life;
        float _wait;
        int _left;
        int _slot = -1; // the slot he is about to break
        SpriteRenderer _sign;

        void Awake() => gameObject.AddComponent<BossGrab>().Set(level, enemies, build, tunnels, art);

        void Update()
        {
            var boss = level.Data != null && level.Data.bossSmashes && level.State == LevelState.Wave ? FindBoss() : null;
            if (boss == null)
            {
                Aim(-1);
                _boss = null;
                return;
            }
            if (boss != _boss || boss.Life != _life)
            {
                _boss = boss;
                _life = boss.Life;
                _wait = boss.Data.smashEvery;
                _left = boss.Data.smashCount;
                Aim(-1);
            }
            if (_left <= 0) return;

            _wait -= Time.deltaTime;
            float warning = boss.Data.smashWarning;
            if (_slot < 0)
            {
                if (_wait > warning) return;
                _wait = warning; // nothing near yet: he waits for the next slot on his way
                Aim(build.SlotToSmash(boss.transform.position, boss.Data.smashReach));
                if (_slot >= 0) GameSounds.Danger();
                return;
            }
            ShowSign();
            if (_wait > 0f) return;

            for (int i = 0; i < 5; i++)
                tunnels.PlayBurst(build.SlotPosition(_slot) + (Vector3)(Random.insideUnitCircle * 0.4f), Random.Range(0.35f, 0.7f));
            if (TowerdefenceSettings.CameraShake && FieldCameraFit.Current != null) FieldCameraFit.Current.Shake(0.2f, 0.35f);
            GameSounds.Explosion();
            tunnels.Ruin(_slot, wreck: true);
            Debug.Log($"[{TowerdefenceGame.Id}] the boss ruined slot {_slot + 1}");
            Aim(-1);
            _left--;
            _wait = boss.Data.smashEvery;
        }

        EnemyUnit FindBoss()
        {
            foreach (var e in enemies.Alive)
                if (e != null && e.IsAlive && e.Data.smashEvery > 0f) return e;
            return null;
        }

        void Aim(int slot)
        {
            _slot = slot;
            if (_boss != null) _boss.Held = slot >= 0; // he stands still while he breaks it
            if (slot >= 0) ShowSign();
            else if (_sign != null) _sign.enabled = false;
        }

        void ShowSign()
        {
            if (_sign == null) _sign = art.NewShape("SmashSign", null, transform, transform.position, 1f, Color.white, Tunnels.SignOrder);
            _sign.enabled = true;
            _sign.sprite = tunnels.SignNow;
            _sign.transform.position = build.SlotPosition(_slot) + Vector3.up * (build.SlotTop(_slot) + 0.4f);
        }
    }
}
