using System.Collections.Generic;
using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// Plays the waves: when LevelFlow starts wave N, sends the enemies of LevelData.waves[N-1] on their schedule,
    /// registers each one with LevelFlow, and calls FinishSpawning after the last one.
    /// Enemy HP grows with the wave number: x (1 + hpPerWave x (wave - 1)), as in the prototype.
    /// </summary>
    public class WaveSpawner : MonoBehaviour
    {
        [SerializeField] LevelFlow level;
        [SerializeField] EnemyPath path;
        [SerializeField] PlaceholderArt art;
        [SerializeField] PoolManager pool;
        [Tooltip("Enemy HP x (1 + this x (wave - 1)). Prototype: 0.08.")]
        [SerializeField, Min(0f)] float hpPerWave = 0.08f;

        [Header("Testing (until towers exist)")]
        [Tooltip("Damage per second dealt to every enemy, to test kills and gold. Keep 0 in the real game.")]
        [SerializeField, Min(0f)] float debugDamagePerSecond;

        struct PendingSpawn
        {
            public float time;
            public EnemyData enemy;
            public float hpMultiplier;
            public bool spread;
        }

        readonly List<PendingSpawn> _schedule = new();
        readonly List<EnemyUnit> _alive = new();
        readonly List<(EnemyUnit boss, int life, float at)> _inside = new(); // called, still climbing out of a living boss
        readonly List<EnemyUnit> _cameOut = new(); // join the others in the next Update: towers may be going through _alive now
        int _next, _nextSummon;
        float _waveTime, _lead;
        int _wave;
        bool _running;

        public IReadOnlyList<EnemyUnit> Alive => _alive;

        void OnEnable()
        {
            if (level == null) return;
            level.WaveStarted += OnWaveStarted;
            level.StateChanged += OnStateChanged;
            level.LevelBegun += ClearEnemies;
            level.LevelClosed += ClearEnemies;
        }

        void OnDisable()
        {
            if (level == null) return;
            level.WaveStarted -= OnWaveStarted;
            level.StateChanged -= OnStateChanged;
            level.LevelBegun -= ClearEnemies;
            level.LevelClosed -= ClearEnemies;
        }

        void OnWaveStarted(int wave)
        {
            _schedule.Clear();
            _next = _nextSummon = 0;
            // With a gate, each summon starts early enough that its enemy appears on the summon's last frame;
            // the wave clock starts that much before 0, so the first enemy is summoned too.
            _lead = path != null ? path.SummonLead : 0f;
            _waveTime = -_lead;
            _wave = wave;
            _running = false;

            var waves = level.Data != null ? level.Data.waves : null;
            var data = waves != null && wave - 1 < waves.Length ? waves[wave - 1] : null;
            if (path == null || data == null)
            {
                Debug.LogError($"[{TowerdefenceGame.Id}] WaveSpawner: no path or no data for wave {wave}", this);
                level.FinishSpawning();
                return;
            }

            foreach (var g in data.groups)
            {
                if (g.enemy == null) continue;
                for (int i = 0; i < g.count; i++)
                    _schedule.Add(new PendingSpawn { time = g.startTime + g.interval * i, enemy = g.enemy, hpMultiplier = g.hpMultiplier, spread = g.spread });
            }
            _schedule.Sort((a, b) => a.time.CompareTo(b.time));
            _running = true;
        }

        /// <summary>Debug: kills every enemy on the field (gold is paid as for a normal kill).</summary>
        public void KillAll()
        {
            do
            {
                JoinCameOut(); // those inside a shell too
                foreach (var unit in _alive.ToArray())
                    if (unit != null && unit.IsAlive) unit.TakeDamage(float.MaxValue / 4f, ignoreArmor: true);
            } while (_cameOut.Count > 0);
        }

        /// <summary>Restart or back to the menu: stop sending and remove every enemy on the field.</summary>
        void ClearEnemies()
        {
            _running = false;
            _inside.Clear();
            JoinCameOut();
            foreach (var unit in _alive.ToArray())
                if (unit != null) unit.Despawn();
            _alive.Clear();
            foreach (var blast in GetComponentsInChildren<CubeBlast>()) Destroy(blast.gameObject);
        }

        // Restart or game over: stop sending the rest of the wave.
        void OnStateChanged(LevelState state)
        {
            if (state != LevelState.Wave) _running = false;
        }

        void Update()
        {
            if (_running)
            {
                _waveTime += Time.deltaTime;
                float waveScale = 1f + hpPerWave * (_wave - 1);
                while (_nextSummon < _schedule.Count && _schedule[_nextSummon].time - _lead <= _waveTime)
                {
                    _nextSummon++;
                    path.PlaySummon();
                }
                while (_next < _schedule.Count && _schedule[_next].time <= _waveTime)
                {
                    var s = _schedule[_next++];
                    Spawn(s.enemy, waveScale * s.hpMultiplier, s.spread);
                    if (level.IsOver) { _running = false; break; }
                }
                if (_running && _next >= _schedule.Count)
                {
                    _running = false;
                    if (_wave >= level.TotalWaves) path.CloseGate(); // the last enemy of the level is out
                    level.FinishSpawning();
                }
            }

            JoinCameOut();
            _alive.RemoveAll(u => u == null || !u.IsAlive);
            LetClimbOut();
            HealAroundHealers();
            KeepHealersBehind();
            if (debugDamagePerSecond > 0f)
                foreach (var unit in _alive.ToArray())
                    unit.TakeDamage(debugDamagePerSecond * Time.deltaTime);
        }

        void Spawn(EnemyData enemy, float hpMultiplier, bool spread)
        {
            var unit = EnemyUnit.Spawn(enemy, path, transform, hpMultiplier, art, pool);
            // Before LevelFlow hears of its death: the wave is not over while somebody comes out of it.
            if (enemy.breaksInto != null) unit.Died += LetOut;
            if (enemy.Calls) unit.Called += Call;
            if (enemy.blastRadius > 0f) unit.Died += LeaveBlast;
            if (DigField.Current != null) DigField.Current.Send(unit, spread);
            level.RegisterEnemy(unit);
            _alive.Add(unit);

            // Healers (Shaman) show their healing radius: an aura, or a faint green ring without its art.
            if (enemy.healPerSecond > 0f && enemy.healRadius > 0f && enemy.prefab == null
                && unit.transform.Find("HealRadius") == null) // a reused Shaman already has it
            {
                if (enemy.healAura != null)
                {
                    HealAura.Attach(unit, art);
                    return;
                }
                var ring = art.NewShape("HealRadius", art.Ring, unit.transform, unit.transform.position, 1f,
                    new Color(0.4f, 0.9f, 0.6f, 0.45f), 9);
                ring.transform.localScale = Vector3.one * (enemy.healRadius * 2f / unit.transform.localScale.x);
            }
        }

        void LeaveBlast(EnemyUnit cube) => CubeBlast.Leave(cube, this, art);

        /// <summary>A shell broke (Brute): the ones inside go on from there, one behind the other, as strong as others of this wave.</summary>
        void LetOut(EnemyUnit shell) => ComeOut(shell, shell.Data.breaksInto, shell.Data.breakCount, shell.Data.breakGap);

        void ComeOut(EnemyUnit from, EnemyData who, int count, float gap)
        {
            if (level.IsOver || who == from.Data) return;
            float hpMultiplier = from.MaxHp / from.Data.maxHp;
            for (int i = 0; i < count; i++)
            {
                var unit = EnemyUnit.Spawn(who, path, transform, hpMultiplier, art, pool);
                unit.ComeOutOf(from, ((count - 1) / 2f - i) * gap);
                level.RegisterEnemy(unit);
                _cameOut.Add(unit);
            }
        }

        /// <summary>A boss lost another part of his health: they climb out one after another, or all at once when he dies.</summary>
        void Call(EnemyUnit boss, int count)
        {
            if (boss.Hp <= 0f)
            {
                count += _inside.RemoveAll(e => e.boss == boss && e.life == boss.Life);
                ComeOut(boss, boss.Data.calls, count, boss.Data.callGap);
                return;
            }
            float at = Time.time;
            foreach (var e in _inside) if (e.boss == boss) at = Mathf.Max(at, e.at + boss.Data.callPause);
            for (int i = 0; i < count; i++) _inside.Add((boss, boss.Life, at + i * boss.Data.callPause));
        }

        void LetClimbOut()
        {
            for (int i = 0; i < _inside.Count; i++)
            {
                var (boss, life, at) = _inside[i];
                bool gone = boss == null || !boss.IsAlive || boss.Life != life; // got to the castle: they are in with him
                if (!gone && Time.time < at) continue;
                _inside.RemoveAt(i--);
                if (gone || level.IsOver) continue;
                var unit = EnemyUnit.Spawn(boss.Data.calls, path, transform, boss.MaxHp / boss.Data.maxHp, art, pool);
                unit.ClimbOutOf(boss, 0.15f);
                level.RegisterEnemy(unit);
                _alive.Add(unit);
            }
        }

        void JoinCameOut()
        {
            _alive.AddRange(_cameOut);
            _cameOut.Clear();
        }

        /// <summary>
        /// Every living healer restores healPerSecond HP per second to every other enemy within its healRadius
        /// (not to itself). Several healers do not stack: the strongest one counts.
        /// </summary>
        void HealAroundHealers()
        {
            foreach (var e in _alive)
            {
                float best = 0f;
                EnemyData by = null;
                foreach (var healer in _alive)
                    if (healer != e && healer.Data.healPerSecond > best && healer.IsAlive && Near(healer, e))
                        (best, by) = (healer.Data.healPerSecond, healer.Data);
                if (best > 0f && e.IsAlive) e.Heal(best * Time.deltaTime, by);
            }
        }

        static bool Near(EnemyUnit healer, EnemyUnit e) =>
            (e.transform.position - healer.transform.position).sqrMagnitude <= healer.Data.healRadius * healer.Data.healRadius;

        const float HealerGap = 0.9f;  // tiles between a healer and the one it walks behind
        const float HealerWait = 0.5f; // it lets a slower one pass at this share of that one's speed

        /// <summary>
        /// A healer does not run away from those it can heal: near a slower enemy it lets that one pass and walks
        /// right behind it. Alone, or among faster ones, it walks at its own speed.
        /// </summary>
        void KeepHealersBehind()
        {
            foreach (var healer in _alive)
            {
                if (healer.Data.healPerSecond <= 0f || !healer.IsAlive) continue;
                float pace = float.PositiveInfinity, nearest = float.PositiveInfinity;
                foreach (var e in _alive)
                {
                    if (e == healer || !e.IsAlive || e.Data.healPerSecond > 0f || e.Data.speed >= healer.Data.speed) continue;
                    if (!Near(healer, e) || healer.Ahead(e) is not float ahead) continue;
                    if (Mathf.Abs(ahead - HealerGap) >= nearest) continue;
                    nearest = Mathf.Abs(ahead - HealerGap);
                    pace = ahead > HealerGap + 0.05f ? float.PositiveInfinity
                        : e.WalkSpeed * (ahead < HealerGap - 0.05f ? HealerWait : 1f);
                }
                healer.Pace = pace;
            }
        }
    }
}
