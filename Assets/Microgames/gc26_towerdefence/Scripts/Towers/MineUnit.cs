using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>A mine lying in a tunnel, on the slot it ruined (MineData). BuildManager puts it there and forgets it once it went off.</summary>
    public class MineUnit : MonoBehaviour
    {
        const int Order = 2; // on the ground, over the tunnel, under the enemies

        public int SlotIndex { get; private set; }
        /// <summary>Crystals paid for it.</summary>
        public int Spent { get; private set; }

        MineData _data;
        WaveSpawner _enemies;
        PlaceholderArt _art;
        System.Action<MineUnit> _gone;
        SpriteRenderer _body;
        Sprite[] _frames; // null = the plain circle
        float _reach;
        float _age;
        float _fuse = -1f; // seconds since an enemy set it off; below 0 = waiting

        /// <summary>The drawn frames of a mine; null without its sheet.</summary>
        public static Sprite[] Frames(MineData data, PlaceholderArt art) => data.sheet == null ? null
            : art.Frames(data.sheet, data.frameSize, data.frameSize, new Vector2(0.5f, 0.5f), data.pixelsPerTile);

        /// <param name="offRoad">Distance from the slot to the road (0 in a tunnel).</param>
        public static MineUnit Put(MineData data, int slot, int spent, Vector3 at, float offRoad, Transform parent,
            WaveSpawner enemies, PlaceholderArt art, System.Action<MineUnit> gone)
        {
            var frames = Frames(data, art);
            var body = frames != null
                ? art.NewShape(data.displayName, frames[0], parent, at, 1f, Color.white, Order)
                : art.NewShape(data.displayName, art.Circle, parent, at, 0.5f, data.color, Order);
            var mine = body.gameObject.AddComponent<MineUnit>();
            mine._data = data;
            mine.SlotIndex = slot;
            mine.Spent = spent;
            mine._enemies = enemies;
            mine._art = art;
            mine._gone = gone;
            // Beside the road it must reach the road, but never farther than its explosion does.
            mine._reach = Mathf.Min(offRoad + data.triggerDistance, data.radius * 0.95f);
            mine._body = body;
            mine._frames = frames;
            mine.ShowArming();
            return mine;
        }

        void Update()
        {
            // Lost when Unity recompiles during Play.
            if (_data == null || _enemies == null) return;
            if (_fuse >= 0f)
            {
                // Set off: it heats up frame by frame, then nothing stops it.
                _fuse += Time.deltaTime;
                int frame = 1 + Mathf.FloorToInt(_fuse * _data.fuseFps);
                if (_frames == null || frame >= _frames.Length) Explode();
                else _body.sprite = _frames[frame];
                return;
            }
            _age += Time.deltaTime;
            ShowArming();
            if (_age < _data.armSeconds) return;

            foreach (var e in _enemies.Alive)
            {
                if (e == null || !e.IsAlive || e.Data.flying) continue;
                if (Vector2.Distance(e.transform.position, transform.position) > _reach) continue;
                _fuse = 0f;
                if (_frames == null || _frames.Length < 2) Explode();
                else _body.sprite = _frames[1];
                return;
            }
        }

        /// <summary>Dark until it can go off.</summary>
        void ShowArming()
        {
            Color full = _frames != null ? Color.white : _data.color;
            _body.color = _age >= _data.armSeconds ? full : Color.Lerp(Color.black, full, 0.5f);
        }

        static int _blasts;
        /// <summary>Its number once it has gone off (EnemyUnit.BlastBy).</summary>
        public int Blast { get; private set; }

        void Explode()
        {
            GameSounds.Explosion();
            Vector3 at = transform.position;
            float damage = _data.damage * (1f + LevelPerks.Sum(PerkEffect.MineDamage, null));
            var all = _enemies.Alive;
            Blast = ++_blasts;
            for (int i = 0; i < all.Count; i++)
            {
                var e = all[i];
                if (e == null || !e.IsAlive || Vector2.Distance(e.transform.position, at) > _data.radius) continue;
                if (e.Data.flying) e.PushBack(_data.airPushBack);
                else e.Burn(_data.burnPerSecond, _data.burnSeconds);
                e.BlastBy = _blasts;
                e.TakeDamage(damage, mine: true);
            }

            if (Tunnels.Current != null) Tunnels.Current.PlayBurst(at, _data.radius);
            else _art.FlashRing(at, _data.radius, new Color(1f, 0.6f, 0.2f), 0.3f, transform.parent);
            if (TowerdefenceSettings.CameraShake && FieldCameraFit.Current != null) FieldCameraFit.Current.Shake(0.12f, 0.25f);
            _gone?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
