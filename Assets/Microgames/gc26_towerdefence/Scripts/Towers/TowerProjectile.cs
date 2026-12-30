using System.Collections.Generic;
using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// Flies to its target (following it while it lives, otherwise to its last position) and hits on arrival:
    /// single-target damage plus optional slow, or splash damage to every ground enemy around the impact,
    /// all at once or by zones while the explosion spreads (TowerData.splashZones).
    /// The PoolManager task (W2) will reuse these instead of creating and destroying them.
    /// </summary>
    public class TowerProjectile : MonoBehaviour
    {
        /// <summary>Tiles per second (prototype CONFIG.projectileSpeed).</summary>
        const float Speed = 9f;
        // The explosion lies on the ground: the order of the slots, a bit nearer to the camera. So it covers grass,
        // road and empty slots, and trees, lanterns, towers, the castle and enemies (3 and more) cover it.
        const int GroundOrder = 1;
        const float GroundNearer = 0.5f;
        const int HitOrder = 31; // over the enemy and the projectiles

        TowerData _data;
        float _damage;
        // With the bonus cards picked when the shot left (LevelPerks).
        float _splash;
        float _slowSeconds;
        int _level; // of the tower when it shot
        EnemyUnit _target;
        int _targetLife;
        Vector3 _aim;
        WaveSpawner _enemies;
        PlaceholderArt _art;
        Transform _effects;
        PoolManager _pool;
        string _key;
        // Drawn shell (TowerData.shotSheet, optional): the cut sheet and the seconds since it left the tower.
        SpriteRenderer _renderer;
        Sprite[] _drawn;
        float _age;
        // After the hit with splashZones: the object stays, hidden, until the explosion is gone, and remembers
        // which share of the damage each enemy has got.
        bool _exploding;
        readonly Dictionary<EnemyUnit, (int life, float share)> _paid = new();
        Vector2 _heading;

        public static void Launch(TowerData data, int level, float damage, Vector3 from, EnemyUnit target, WaveSpawner enemies,
            PlaceholderArt art, Transform effects, PoolManager pool)
        {
            // One pool group per tower type: same size and color.
            string key = "projectile:" + data.name;
            var go = pool.Get(key, effects, () =>
            {
                var drawn = data.ShotFrames(art);
                if (HasFlight(data, drawn))
                {
                    var shell = art.NewShape("Projectile", drawn[data.shotChargeFrames], null, Vector3.zero, 1f, Color.white, 30);
                    shell.gameObject.AddComponent<TowerProjectile>();
                    return shell.gameObject;
                }
                float size = data.splashRadius > 0f ? 0.22f : 0.14f;
                var sr = art.NewShape("Projectile", art.Circle, null, Vector3.zero, size, Color.Lerp(data.color, Color.white, 0.35f), 30);
                sr.gameObject.AddComponent<TowerProjectile>();
                return sr.gameObject;
            });
            go.transform.position = from;
            var p = go.GetComponent<TowerProjectile>();
            p._pool = pool;
            p._key = key;
            p._data = data;
            p._level = level;
            p._damage = damage;
            p._splash = data.splashRadius * (1f + LevelPerks.Sum(PerkEffect.SplashRadius, data));
            p._slowSeconds = data.slowDuration + LevelPerks.Sum(PerkEffect.SlowSeconds, data);
            p._target = target;
            p._targetLife = target.Life;
            p._aim = target.transform.position;
            p._enemies = enemies;
            p._art = art;
            p._effects = effects;
            p._drawn = data.ShotFrames(art);
            if (!HasFlight(data, p._drawn)) p._drawn = null;
            if (p._renderer == null) p._renderer = go.GetComponent<SpriteRenderer>();
            p._renderer.enabled = true;
            p._exploding = false;
            p._heading = (p._aim - from).normalized;
            p._age = 0f;
            p.ShowFlight();
        }

        static bool HasFlight(TowerData data, Sprite[] drawn) =>
            drawn != null && drawn.Length >= data.shotChargeFrames + data.shotFlightFrames;

        /// <summary>The shell's picture for its time in the air; the last flight frame stays.</summary>
        void ShowFlight()
        {
            if (_drawn == null) return;
            int frame = Mathf.FloorToInt(_age * _data.shotFlightFps);
            frame = _data.shotLoops ? frame % _data.shotFlightFrames : Mathf.Min(frame, _data.shotFlightFrames - 1);
            if (_data.shotTurns)
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_heading.y, _heading.x) * Mathf.Rad2Deg - 90f);
            _renderer.sprite = _drawn[_data.shotChargeFrames + frame];
        }

        /// <summary>Still the same living enemy (a pooled enemy that died may already be a new one).</summary>
        bool TargetValid => _target != null && _target.IsAlive && _target.Life == _targetLife;

        void Update()
        {
            if (_exploding)
            {
                _age += Time.deltaTime;
                Explode();
                return;
            }

            if (TargetValid) _aim = _target.transform.position;
            _age += Time.deltaTime;
            ShowFlight();

            Vector3 d = _aim - transform.position;
            float step = Speed * Time.deltaTime;
            if (d.sqrMagnitude > 0.0001f) _heading = ((Vector2)d).normalized;
            if (d.magnitude <= step)
            {
                transform.position = _aim;
                Impact();
                if (!_exploding) _pool.Release(_key, gameObject);
            }
            else
            {
                transform.position += d.normalized * step;
            }
        }

        void Impact()
        {
            if (_splash > 0f)
            {
                GameSounds.Play(_data.hitSound, _data.hitVolume);
                var drawn = _data.ShotFrames(_art);
                int first = _data.shotChargeFrames + _data.shotFlightFrames;
                int smoke = first + _data.shotHitFrames;
                if (drawn != null && _data.shotSmokeFrames > 0)
                    _art.PlaySmoke(drawn, smoke, _data.shotSmokeFrames, _aim + Vector3.back * GroundNearer, _splash, _effects);
                if (drawn != null && _data.shotHitFrames > 0 && first + _data.shotHitFrames <= drawn.Length)
                    _art.PlayOnce(drawn, first, _data.shotHitFrames, _data.shotHitFps, _aim + Vector3.back * GroundNearer,
                        _splash, false, GroundOrder, _effects);
                else
                    _art.FlashRing(_aim, _splash, new Color(1f, 0.67f, 0.25f, 0.9f), 0.2f, _effects);
                // The camera goes back, so the picture jumps the way the shell was flying.
                if (_data.hitKick > 0f && TowerdefenceSettings.CameraShake && FieldCameraFit.Current != null)
                    FieldCameraFit.Current.Kick(-_heading * _data.hitKick, _data.hitKickSeconds);

                if (_data.splashZones != null && _data.splashZones.Length > 0)
                {
                    _exploding = true;
                    _age = 0f;
                    _paid.Clear();
                    _renderer.enabled = false;
                    Explode(); // the center at once
                }
                else
                    foreach (var e in GroundEnemies(_splash))
                        e.TakeDamage(_damage, _data.ignoresArmor);
                return;
            }

            int hit = _data.shotChargeFrames + _data.shotFlightFrames;
            if (_drawn != null && _data.shotHitFrames > 0 && hit + _data.shotHitFrames <= _drawn.Length)
                _art.PlayOnce(_drawn, hit, _data.shotHitFrames, _data.shotHitFps, _aim, 1f, false, HitOrder, _effects);

            if (!TargetValid) return;
            _target.TakeDamage(_damage, _data.ignoresArmor);
            if (_data.slowAmount > 0f && _target != null && _target.IsAlive)
                _target.ApplySlow(_data.slowAmount + _data.slowPerLevel * _level, _slowSeconds, _data, _level);
        }

        /// <summary>
        /// The explosion while it can be seen. Zone n (the center, then the rings) opens with frame n; an enemy in an
        /// open zone gets that zone's share of the damage, whether it was there or walked in later. Every enemy is
        /// paid up only to the best zone it has been in: one that walks on towards the center gets the difference.
        /// </summary>
        void Explode()
        {
            var zones = _data.splashZones;
            float frame = _age * _data.shotHitFps;
            int open = Mathf.Min(zones.Length, Mathf.FloorToInt(frame) + 1);
            foreach (var e in GroundEnemies(_splash * zones[open - 1].radius))
            {
                float distance = Vector2.Distance(e.transform.position, _aim);
                int zone = 0;
                while (zone < open - 1 && distance > _splash * zones[zone].radius) zone++;
                // A pooled enemy that died and came back is a new one (Life).
                float paid = _paid.TryGetValue(e, out var before) && before.life == e.Life ? before.share : 0f;
                if (zones[zone].damage <= paid) continue;
                _paid[e] = (e.Life, zones[zone].damage);
                e.TakeDamage(_damage * (zones[zone].damage - paid), _data.ignoresArmor);
            }
            if (frame >= Mathf.Max(zones.Length, _data.shotHitFrames)) _pool.Release(_key, gameObject);
        }

        /// <summary>Living ground enemies within the radius of the impact; a copy, as a kill changes the spawner's list.</summary>
        List<EnemyUnit> GroundEnemies(float radius)
        {
            var found = new List<EnemyUnit>();
            foreach (var e in _enemies.Alive)
                if (e != null && e.IsAlive && !e.Data.flying && Vector2.Distance(e.transform.position, _aim) <= radius)
                    found.Add(e);
            return found;
        }
    }
}
