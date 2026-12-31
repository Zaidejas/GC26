using System;
using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// A live enemy on the field: walks the path, takes damage, dies or reaches the castle.
    /// It only reports what happened (Died / ReachedCastle); gold and lives are handled by
    /// whoever listens (EconomyManager and LevelFlow, later tasks).
    /// </summary>
    public class EnemyUnit : MonoBehaviour
    {
        /// <summary>Killed by towers. Give Data.gold to the player.</summary>
        public event Action<EnemyUnit> Died;

        /// <summary>Got to the castle. Take Data.livesLost lives.</summary>
        public event Action<EnemyUnit> ReachedCastle;

        /// <summary>Lost another part of its health (EnemyData.callEvery): so many come out of it. Raised before Died.</summary>
        public event Action<EnemyUnit, int> Called;
        int _calls; // so many times already; healing does not bring them back
        public int CallsMade => _calls;

        /// <summary>How many of its attacks on towers have begun (EnemyData.grabEvery, BossGrab); healing does not bring them back.</summary>
        public int Grabbed { get; set; }

        const float EmergeSeconds = 0.5f;
        const float BehindTall = 0.8f; // tiles
        float _emerging;  // seconds left while it comes out of the dark inside another one

        public EnemyData Data { get; private set; }
        public float Hp { get; private set; }
        public float MaxHp { get; private set; }
        public float Shield { get; private set; }

        /// <summary>Distance walked along the path, in tiles. Larger = closer to the castle ("First" targeting).</summary>
        public float Distance { get; private set; }

        /// <summary>Distance still to go before the castle.</summary>
        public float DistanceLeft => _line == null ? 0f : _line.Length - Distance;

        /// <summary>Share of its own path already walked, 0..1. Towers target the highest ("First").</summary>
        public float Progress => _line == null || _line.Length <= 0f ? 0f : Distance / _line.Length;

        public bool IsAlive { get; private set; }

        /// <summary>Grows every time this (pooled) object starts a new life, so old references can tell.</summary>
        public int Life { get; private set; }

        /// <summary>Multiplies speed; 1 = normal. Set by ApplySlow (Frost).</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        PathLine _line;
        float _digShift;    // tiles it has moved towards the tunnel it digs
        int _tunnels;       // the tunnels its road goes through (EnemyPath.GroundVia)
        EnemyPath _path;
        PlaceholderArt _art;
        Sprite[] _frames;   // sprite-sheet frames, null for the placeholder circle
        int _dir;           // 0 down, 1 up, 2 side; 3 down and sideways, 4 up and sideways (only with diagonal frames)
        bool _flip;
        int _slanting;      // steps in a row it has walked at an angle
        float _animTime;
        float _turnTime = -1f; // seconds it has stood on a corner, while the turning frames play; -1 = walking
        bool _turnLeft;
        bool _turnHalf;        // 45 degrees: half of the turning frames, and half as long
        int _turnFrom;         // the frame it begins with
        float _spawnTime; // seconds since it appeared, while the appearing frames play; -1 = walking
        Vector3 _lastPos;
        Action<EnemyUnit> _release;
        float _moodLeft, _mood = 1f; // a restless one: seconds until it changes its mind, and what it does until then
        float _slowUntil;
        float _cold; // 0..1 how much of the slow colour it has
        const float ColdSeconds = 0.25f;
        float _healGlowUntil;
        float _hitFlashUntil;
        float _burnUntil, _burnPerSecond;
        SpriteRenderer _body;
        EnemyHealthBar _bar;
        static readonly Color HealGlow = new(0.65f, 1f, 0.7f);
        static readonly Color BurnGlow = new(1f, 0.5f, 0.1f);

        /// <summary>
        /// Slows the enemy by `amount` (0.4 = 40% slower) for `seconds`. A new slow replaces the old one
        /// unless it is weaker. The StatusEffect task (W3) can grow this into burn/poison later.
        /// </summary>
        public void ApplySlow(float amount, float seconds, TowerData by = null, int level = 0)
        {
            if (!IsAlive) return;
            // A weaker tower does not take away what a stronger one has done.
            if (IsSlowed && 1f - Mathf.Clamp01(amount) > SpeedMultiplier + 0.001f) return;
            SpeedMultiplier = 1f - Mathf.Clamp01(amount);
            _slowUntil = Time.time + seconds;
            SlowedBy = by;
            SlowLevel = level;
            if (by != null && by.slowSheet != null && _body != null && _art != null) SlowEffect.On(this, _body, _art);
        }

        /// <summary>The tower that slowed it last (its colour and drawings).</summary>
        public TowerData SlowedBy { get; private set; }

        /// <summary>The level of that tower, 0..2: the higher, the more there is to see.</summary>
        public int SlowLevel { get; private set; }

        public bool IsSlowed => IsAlive && Time.time < _slowUntil;

        /// <summary>Damage over time that armor does not stop (a mine). A new fire replaces the old one.</summary>
        public void Burn(float perSecond, float seconds)
        {
            if (!IsAlive || perSecond <= 0f || seconds <= 0f) return;
            _burnPerSecond = perSecond;
            _burnUntil = Time.time + seconds;
        }

        /// <summary>Not faster than this, in tiles per second (a healer keeping to the one it heals, WaveSpawner).</summary>
        public float Pace { get; set; } = float.PositiveInfinity;

        /// <summary>How fast it walks now, slowed or not.</summary>
        public float WalkSpeed => Mathf.Min(Data.speed * Boost * SpeedMultiplier * Rage, Pace);

        /// <summary>Faster or slower than usual on this level (DigField).</summary>
        public float Boost { get; set; } = 1f;

        /// <summary>Its shield is broken and it runs (EnemyData.rageSpeed).</summary>
        float Rage => Data.rageSpeed > 0f && Data.shield > 0f && Shield <= 0f ? Data.rageSpeed : 1f;

        // The marks of anger: over anyone who walks faster than usual, so Frost can calm it down.
        static readonly Vector3 RageAt = new(0.9f, 0.95f, 0f); // tiles, beside the health bar
        const float RageFps = 6f;
        const int RageOrder = 39; // under the health bars
        SpriteRenderer _rage;

        void ShowRage()
        {
            bool angry = IsAlive && !Held && Data.rageSheet != null && _art != null && WalkSpeed > Data.speed * 1.01f;
            if (_rage == null)
            {
                if (!angry) return;
                _rage = _art.NewShape("Rage", null, transform, transform.position, 1f, Color.white, RageOrder);
            }
            _rage.enabled = angry;
            if (!angry) return;
            var frames = _art.Frames(Data.rageSheet, 32, 32, new Vector2(0.5f, 0.5f), 32);
            _rage.sprite = frames[Mathf.FloorToInt(Time.time * RageFps) % frames.Length];
            _rage.transform.localScale = Vector3.one / Mathf.Max(0.0001f, transform.localScale.x);
            _rage.transform.position = transform.position + RageAt;
        }

        /// <summary>How far ahead of this one the other is on the same road; null on different roads.</summary>
        public float? Ahead(EnemyUnit other) =>
            other._tunnels == _tunnels && other.Data.flying == Data.flying ? other.Distance - Distance : null;

        /// <summary>Where it stands on its road, without the shaking.</summary>
        public Vector3 PlaceOnRoad => _line != null ? _line.PositionAt(Distance) : transform.position;

        /// <summary>It stands still and shakes (a boss at work on a slot: BossSmash, BossGrab).</summary>
        public bool Held { get; set; }

        /// <summary>Starts where another one was (it came out of it), `ahead` tiles further along the same road.</summary>
        public void ComeOutOf(EnemyUnit other, float ahead)
        {
            if (!IsAlive || other._line == null) return;
            _tunnels = other._tunnels;
            _line = Data.flying ? _path.Air : _path.GroundVia(_tunnels);
            Distance = Mathf.Clamp(other.Distance + ahead, 0f, Mathf.Max(0f, _line.Length - 0.05f));
            transform.position = _line.PositionAt(Distance);
            _lastPos = transform.position;
            _spawnTime = -1f;
            _dir = Mathf.Min(other._dir, 2);
            _flip = other._flip;
            Animate(); // already looking the right way
        }

        /// <summary>Its own way instead of the road, in map coordinates (DigField); null = the road.</summary>
        public Vector2[] Route { get; private set; }
        float _hidden; // tiles of it behind the mountain
        const int BehindMountain = 3; // the mountain 4 (EnemyPath)
        const float InGate = 1f; // tiles

        /// <summary>Still behind the mountain, or half out of it.</summary>
        public bool Hidden => Route != null && Distance < _hidden;

        public void Follow(Vector2[] route, float hidden)
        {
            Route = route;
            _hidden = hidden;
            _line = _path.Through(route);
            // One that appears out of nothing does so where it is seen: in the opening of the gate.
            if (_spawnTime >= 0f) Distance = Mathf.Max(0f, hidden - InGate);
            transform.position = _line.PositionAt(Distance);
            _lastPos = transform.position;
        }

        /// <summary>Climbs out of a living one: black at first, in front of it, or from behind when that one goes away from us.</summary>
        public void ClimbOutOf(EnemyUnit other, float ahead)
        {
            // Behind a tall one only its health bar would be seen: it starts near his far edge.
            ComeOutOf(other, other._dir == 1 ? ahead + BehindTall : ahead);
            _emerging = EmergeSeconds;
            if (_body != null && other._body != null) _body.sortingOrder = other._body.sortingOrder + (other._dir == 1 ? -1 : 1);
        }

        /// <summary>Thrown back along its path, in tiles (a flying enemy over a mine).</summary>
        public void PushBack(float tiles)
        {
            if (!IsAlive || _line == null) return;
            Distance = Mathf.Max(0f, Distance - tiles);
            transform.position = _line.PositionAt(Distance);
            _lastPos = transform.position;
        }

        /// <summary>
        /// Creates an enemy at the start of its path. Uses data.prefab if set, otherwise a colored circle.
        /// hpMultiplier covers per-wave scaling and the boss's reduced HP. Adds the HP (and shield) bar.
        /// Enemies come from the pool (one group per enemy type) and go back to it when they finish.
        /// </summary>
        public static EnemyUnit Spawn(EnemyData data, EnemyPath path, Transform parent, float hpMultiplier,
            PlaceholderArt art, PoolManager pool)
        {
            string key = "enemy:" + data.name;
            var go = pool.Get(key, parent, () => Build(data, art));
            var unit = go.GetComponent<EnemyUnit>();
            unit._release = u => pool.Release(key, u.gameObject);
            unit._art = art;
            unit.Init(data, path, hpMultiplier);
            return unit;
        }

        /// <summary>Builds the object once per pooled enemy: body, EnemyUnit, HP bar.</summary>
        static GameObject Build(EnemyData data, PlaceholderArt art)
        {
            GameObject go;
            if (data.prefab != null)
            {
                go = Instantiate(data.prefab);
            }
            else
            {
                go = new GameObject();
                var sr = go.AddComponent<SpriteRenderer>();
                // Others pass under the Brute's log, but a healer behind it has to be seen.
                sr.sortingOrder = Order(data);
                if (data.sheet != null)
                {
                    sr.sprite = SheetFrames(data, art)[0];
                    sr.color = Color.white;
                    go.transform.localScale = Vector3.one * data.spriteScale;
                }
                else
                {
                    sr.sprite = art.Circle;
                    sr.color = data.color;
                    // The placeholder sprite is 1 unit wide, size is a radius.
                    go.transform.localScale = Vector3.one * (data.size * 2f);
                }
            }

            go.name = data.displayName;
            var unit = go.GetComponent<EnemyUnit>();
            if (unit == null) unit = go.AddComponent<EnemyUnit>();
            unit.Data = data; // the HP bar reads size and shield from it
            unit._body = go.GetComponent<SpriteRenderer>(); // placeholder circle; null for a prefab
            unit._bar = EnemyHealthBar.Attach(unit, art);
            return go;
        }

        static int Order(EnemyData data) =>
            data.flying ? 21 : data.healPerSecond > 0f ? 12 : data.breaksInto != null || data.Calls ? 11 : 10;

        static Sprite[] SheetFrames(EnemyData data, PlaceholderArt art) =>
            art.Frames(data.sheet, data.frameSize, data.frameSize,
                new Vector2(0.5f, 0.5f - (float)data.liftPixels / data.frameSize), data.pixelsPerTile);

        /// <summary>The pieces it falls apart into (CubeBlast).</summary>
        public static Sprite[] PieceFrames(EnemyData data, PlaceholderArt art)
        {
            if (data.sheet == null || data.pieceFrames <= 0) return Array.Empty<Sprite>();
            var all = SheetFrames(data, art);
            int start = 3 * (data.moveFrames + data.deathFrames) + data.spawnFrames + data.turnFrames + data.digFrames;
            return start + data.pieceFrames <= all.Length ? all[start..(start + data.pieceFrames)] : Array.Empty<Sprite>();
        }

        /// <summary>Takes the enemy off the field without a kill or a castle hit (restart, back to menu).</summary>
        public void Despawn()
        {
            if (!gameObject.activeSelf) return;
            Finish();
        }

        public void Init(EnemyData data, EnemyPath path, float hpMultiplier = 1f)
        {
            // A reused enemy must not keep the listeners of its previous life.
            Died = null;
            ReachedCastle = null;
            Called = null;
            _calls = 0;
            Route = null;
            Grabbed = 0;
            if (_emerging > 0f && _body != null) _body.sortingOrder = Order(data); // taken off the field half out
            _emerging = 0f;
            Life++;
            Data = data;
            MaxHp = data.maxHp * hpMultiplier;
            Hp = MaxHp;
            Shield = data.shield;
            Distance = 0f;
            SpeedMultiplier = 1f;
            _slowUntil = 0f;
            _cold = 0f;
            SlowedBy = null;
            _healGlowUntil = 0f;
            _hitFlashUntil = 0f;
            _burnUntil = 0f;
            KilledByMine = false;
            Held = false;
            Pace = float.PositiveInfinity;
            Boost = 1f;
            BlastBy = 0;
            Combo = 0;
            Paid = 0;
            _mood = 0f; // begins with a dash
            _moodLeft = 0f;
            Unlisten();
            _path = path;
            _path.LayoutChanged += OnLayoutChanged;
            _path.TunnelOpened += OnTunnelOpened;
            _tunnels = path.OpenTunnels;
            _digShift = 0f;
            _line = path.For(data.flying);
            transform.position = _line.Start;
            _lastPos = transform.position;
            _frames = data.sheet != null && data.prefab == null && _art != null ? SheetFrames(data, _art) : null;
            _dir = 0;
            _flip = false;
            _slanting = 0;
            _animTime = UnityEngine.Random.value; // not every enemy on the same frame
            _turnTime = -1f;
            _spawnTime = _frames != null && _body != null && data.spawnFrames > 0 ? 0f : -1f;
            if (_body != null && _frames != null)
            {
                _body.flipX = false;
                if (_spawnTime >= 0f) ShowSpawnFrame();
            }
            IsAlive = true;
            if (_bar != null) _bar.Restart();
        }

        void Update()
        {
            // _line is lost if Unity recompiles scripts during Play; such an enemy just stops instead of throwing.
            if (!IsAlive || _line == null) return;

            if (Time.time < _burnUntil)
            {
                TakeDamage(_burnPerSecond * Time.deltaTime, ignoreArmor: true, flash: false, mine: true);
                if (!IsAlive) return;
            }

            if (_slowUntil > 0f && Time.time >= _slowUntil)
            {
                _slowUntil = 0f;
                SpeedMultiplier = 1f;
            }

            if (_spawnTime >= 0f)
            {
                // Still appearing: stands at the start of the road.
                _spawnTime += Time.deltaTime;
                if (_spawnTime * Data.spawnFps < Data.spawnFrames)
                {
                    ShowSpawnFrame();
                    return;
                }
                _spawnTime = -1f;
            }

            if (_turnTime >= 0f)
            {
                // Turning: stands on the corner until its turning frames are over (slowed = turns slower too).
                _turnTime += Time.deltaTime * SpeedMultiplier;
                if (_turnTime * Data.turnFps < (_turnHalf ? Data.turnFrames / 2f : Data.turnFrames))
                {
                    ShowTurnFrame();
                    return;
                }
                _turnTime = -1f;
                _mood = 0f; // a restless one goes on with a dash
                _moodLeft = 0f;
            }

            if (Held)
            {
                _lastPos = _line.PositionAt(Distance);
                transform.position = _lastPos + new Vector3(Mathf.Sin(Time.time * 45f) * 0.04f, 0f, 0f);
                ShowDigFrame(); // the Bud digs its way to a tower
                return;
            }

            float walked = Distance + WalkSpeed * Time.deltaTime;
            if (Data.restless) walked = Distance + WalkSpeed * Mood() * Time.deltaTime;
            if (Data.digSpeed > 0f && !Data.flying && Dig(walked)) return;
            if (Data.turnFrames > 0 && _frames != null && _body != null &&
                _line.FindCorner(Distance, walked, out float corner, out _turnLeft, out _turnHalf))
            {
                // Off a 45 degree road it goes on from the frame it has there.
                _turnFrom = _turnHalf && _line.SlantAt(Distance, out _) ? Data.turnFrames / 2 : 0;
                Distance = corner;
                transform.position = _line.PositionAt(Distance);
                _lastPos = transform.position;
                _turnTime = 0f;
                ShowTurnFrame();
                return;
            }
            Distance = walked;
            if (Distance >= _line.Length)
            {
                transform.position = _line.End;
                Finish();
                ReachedCastle?.Invoke(this);
                return;
            }
            transform.position = _line.PositionAt(Distance);
            if (Data.brokenRoad != null && Tunnels.Current != null) Tunnels.Current.BreakRoad(Data.brokenRoad, Distance);
            Animate();
        }

        /// <summary>Restless: a dash, then a short stop or a few slow steps, and so on; always forward. About its usual speed on the whole.</summary>
        float Mood()
        {
            _moodLeft -= Time.deltaTime * SpeedMultiplier;
            if (_moodLeft > 0f) return _mood;
            bool dashed = _mood > 1f;
            _mood = !dashed ? 1.5f : UnityEngine.Random.value < 0.5f ? 0f : 0.5f;
            _moodLeft = dashed ? UnityEngine.Random.Range(0.1f, 0.3f) : UnityEngine.Random.Range(0.5f, 1.1f);
            return _mood;
        }

        const float DigShift = 0.16f; // 5 pixels

        /// <summary>
        /// Driller: at the entry of a free tunnel it stands and digs until the tunnel is open (slowed = digs slower).
        /// False when there is nothing to dig on the next step.
        /// </summary>
        bool Dig(float walked)
        {
            var tunnels = Tunnels.Current;
            if (tunnels == null) return false;
            int spot = tunnels.FreeEntry(_line, Distance, walked, out float entry);
            if (spot < 0) return false;
            Distance = entry;
            // It leans towards the tunnel, so its tentacles reach the cracks, and shakes with the work.
            _digShift = Mathf.MoveTowards(_digShift, DigShift, Time.deltaTime);
            Vector3 at = _line.PositionAt(entry) + tunnels.Direction(spot) * _digShift;
            transform.position = at + new Vector3(Mathf.Sin(Time.time * 45f) * 0.03f, 0f, 0f);
            _lastPos = at;
            ShowDigFrame();
            tunnels.Dig(spot, Data.digSpeed * SpeedMultiplier * Time.deltaTime);
            return true;
        }

        void ShowDigFrame()
        {
            if (_frames == null || _body == null || Data.digFrames <= 0) return;
            _animTime += Time.deltaTime * SpeedMultiplier;
            int index = 3 * (Data.moveFrames + Data.deathFrames) + Data.spawnFrames + Data.turnFrames
                        + Mathf.FloorToInt(_animTime * Data.framesPerSecond) % Data.digFrames;
            if (index < _frames.Length) _body.sprite = _frames[index];
            _body.flipX = false;
        }

        /// <summary>A tunnel opened: whoever has not passed its entry yet goes through it.</summary>
        void OnTunnelOpened(int tunnel)
        {
            if (!IsAlive || Data.flying || _line == null) return;
            float entry = _path.EntryDistance(_line, tunnel);
            if (entry < 0f || Distance > entry + EnemyPath.EntrySlack) return;
            _tunnels |= 1 << tunnel;
            _line = _path.GroundVia(_tunnels);
            // The one that dug it goes on from where it stood, a bit inside the tunnel.
            if (_digShift > 0f) { Distance = entry + _digShift; _digShift = 0f; }
        }

        void ShowSpawnFrame()
        {
            int index = 3 * (Data.moveFrames + Data.deathFrames)
                        + Mathf.Min(Mathf.FloorToInt(_spawnTime * Data.spawnFps), Data.spawnFrames - 1);
            if (index < _frames.Length) _body.sprite = _frames[index];
        }

        /// <summary>The turning frames are drawn for a left turn; a right turn plays them backwards.</summary>
        void ShowTurnFrame()
        {
            int step = Mathf.Min(_turnFrom + Mathf.FloorToInt(_turnTime * Data.turnFps), Data.turnFrames - 1);
            ShowTurned(step, _turnLeft);
        }

        void ShowTurned(int step, bool left)
        {
            int index = 3 * (Data.moveFrames + Data.deathFrames) + Data.spawnFrames
                        + (left ? step : Data.turnFrames - 1 - step);
            if (index < _frames.Length) _body.sprite = _frames[index];
            _body.flipX = false;
        }

        /// <summary>Picks the walking frames for the direction it moves (down, up or sideways) and steps them.</summary>
        void Animate()
        {
            if (_frames == null || _body == null) return;
            Vector3 d = transform.position - _lastPos;
            _lastPos = transform.position;
            if (Data.turnLength > 0f && _line != null) // the way its two ends lie on the road
                d = _line.PositionAt(Distance + Data.turnLength / 2f) - _line.PositionAt(Distance - Data.turnLength / 2f);
            if (d.sqrMagnitude > 1e-8f)
            {
                float across = Mathf.Abs(d.x), along = Mathf.Abs(d.y);
                bool slanting = Mathf.Min(across, along) > 0.5f * Mathf.Max(across, along);
                // On a 45 degree road both are equal: always the side there, or it would jump between two drawings.
                _slanting = slanting ? _slanting + 1 : 0;
                // One slanting step is only a corner being cut: it keeps the drawing it had.
                if (_slanting == 1) { }
                else if (slanting || across > along)
                {
                    _dir = !slanting || !Data.diagonalFrames ? 2 : d.y < 0f ? 3 : 4;
                    _flip = d.x > 0f != Data.sideFacesRight; // mirror when it walks the other way
                }
                else _dir = d.y < 0f ? 0 : 1;
            }
            // Turned by half on a 45 degree road, for as long as it is on it.
            if (Data.turnFrames > 1 && _line != null && _line.SlantAt(Distance, out bool left))
            {
                ShowTurned(Data.turnFrames / 2 - 1, left);
                return;
            }
            _animTime += Time.deltaTime * SpeedMultiplier * Rage;
            int frame = Mathf.FloorToInt(_animTime * Data.framesPerSecond) % Data.moveFrames;
            int index = (_dir < 3 ? _dir * Data.moveFrames : DiagonalStart + (_dir - 3) * Data.moveFrames) + frame;
            if (Data.stageFrames && _calls > 0 && _dir < 3)
            {
                int stage = DiagonalStart + (Data.diagonalFrames ? 2 * (Data.moveFrames + Data.deathFrames) : 0)
                            + ((_calls - 1) * 3 + _dir) * Data.moveFrames + frame;
                if (stage < _frames.Length) index = stage;
            }
            if (index < _frames.Length) _body.sprite = _frames[index];
            _body.flipX = _dir >= 2 && _flip;
        }

        /// <summary>The first diagonal frame: they are the last ones of the sheet.</summary>
        int DiagonalStart => 3 * (Data.moveFrames + Data.deathFrames) + Data.spawnFrames + Data.turnFrames + Data.digFrames;

        /// <summary>A mine finished it, or anyone else while the mine's fire was on it. For the lock of a special level.</summary>
        public bool KilledByMine { get; private set; }

        /// <summary>The number of the last explosion of a mine that hit it; 0 = none.</summary>
        public int BlastBy { get; set; }
        /// <summary>Destroyed: so many the same mine has destroyed by now, this one included; 0 = not counted (LevelFlow).</summary>
        public int Combo { get; set; }
        /// <summary>Destroyed: crystals paid for it.</summary>
        public int Paid { get; set; }

        /// <summary>Shield absorbs first, then armor reduces what is left (unless ignoreArmor, e.g. Sniper).</summary>
        public void TakeDamage(float amount, bool ignoreArmor = false, bool flash = true, bool mine = false)
        {
            if (!IsAlive || amount <= 0f) return;

            if (Shield > 0f)
            {
                float absorbed = Mathf.Min(Shield, amount);
                Shield -= absorbed;
                amount -= absorbed;
            }

            if (!ignoreArmor) amount *= 1f - Data.armor;
            if (flash) _hitFlashUntil = Time.time + 0.08f;

            Hp -= amount;
            if (flash && _bar != null) _bar.Hurt();
            if (Data.Calls) CallOthers();
            if (Hp <= 0f)
            {
                Hp = 0f;
                KilledByMine = mine || Time.time < _burnUntil;
                PlayDeath();
                if (_bar != null) _bar.PlayDeath();
                Finish();
                Died?.Invoke(this);
            }
        }

        /// <summary>One hit may pass several steps: then all of them come at once.</summary>
        void CallOthers()
        {
            int steps = Mathf.RoundToInt(1f / Data.callEvery), count = 0;
            while (_calls < steps && Hp <= MaxHp * (1f - (_calls + 1f) / steps) + 0.001f) count += ++_calls;
            if (count > 0) Called?.Invoke(this, count);
        }

        /// <summary>Restores HP up to the maximum (Shaman). A wounded enemy being healed glows green.</summary>
        public void Heal(float amount, EnemyData by)
        {
            if (!IsAlive || amount <= 0f || Hp >= MaxHp) return;
            Hp = Mathf.Min(MaxHp, Hp + amount);
            _healGlowUntil = Time.time + 0.15f;
            HealedBy = by;
        }

        /// <summary>Who healed it last.</summary>
        public EnemyData HealedBy { get; private set; }

        /// <summary>True while a healer is restoring this enemy's HP (for the green glow).</summary>
        public bool IsBeingHealed => IsAlive && Time.time < _healGlowUntil;

        void LateUpdate()
        {
            ShowRage();
            if (_body == null) return;
            // Sprites keep their own colors (white tint); the placeholder circle uses the data color.
            Color baseColor = _frames != null ? Color.white : Data.color;
            if (SlowedBy != null)
            {
                _cold = Mathf.MoveTowards(_cold, IsSlowed ? (float)SlowLevel / TowerUnit.MaxLevel : 0f, Time.deltaTime / ColdSeconds);
                baseColor = Color.Lerp(baseColor, baseColor * SlowedBy.slowTint, _cold);
            }
            // Pulse towards light green while healed, back to the normal color otherwise.
            float pulse = IsBeingHealed ? 0.55f + 0.25f * Mathf.Sin(Time.time * 18f) : 0f;
            var color = Color.Lerp(baseColor, HealGlow, pulse);
            if (Time.time < _burnUntil) color = Color.Lerp(color, BurnGlow, 0.45f + 0.25f * Mathf.Sin(Time.time * 22f));
            // A hit shows as a short flash: white on the circle, red on a sprite (white would not show).
            if (Time.time < _hitFlashUntil)
                color = _frames != null ? new Color(1f, 0.45f, 0.45f) : Color.Lerp(color, Color.white, 0.75f);
            if (_emerging > 0f)
            {
                _emerging -= Time.deltaTime;
                color = Color.Lerp(color, Color.black, Mathf.Clamp01(_emerging / EmergeSeconds));
                color.a = 1f;
                if (_emerging <= 0f) _body.sortingOrder = Order(Data);
            }
            if (Route != null) _body.sortingOrder = Hidden ? BehindMountain : Order(Data);
            _body.color = color;
        }

        const int DeathOverEnemies = 2; // ground enemies 10, the summoning 11, towers 15-19 (TowerUnit), lanterns 20

        /// <summary>The death frames for its current direction, played by a separate pooled object.</summary>
        void PlayDeath()
        {
            if (_frames == null || _art == null) return;
            int start = _dir < 3
                ? 3 * Data.moveFrames + _dir * Data.deathFrames
                : DiagonalStart + 2 * Data.moveFrames + (_dir - 3) * Data.deathFrames;
            float fps = Data.deathSeconds > 0f ? Data.deathFrames / Data.deathSeconds : Data.framesPerSecond * 1.5f;
            int order = _body.sortingOrder;
            if (Data.breaksInto != null || Data.Calls) order += DeathOverEnemies; // the pieces fly over those who come out
            if (Data.deathCoverFrame > 0)
            {
                // The body as it was, for as long as it takes to be covered (half a frame more, to be safe).
                _art.PlayOnce(new[] { _body.sprite }, 0, 1, fps / (Data.deathCoverFrame + 0.5f), transform.position,
                    transform.localScale.x, _body.flipX, order, transform.parent);
                order += DeathOverEnemies;
            }
            _art.PlayOnce(_frames, start, Data.deathFrames, fps, transform.position,
                transform.localScale.x, Data.mirrorDeath && _dir >= 2 && _flip, order, transform.parent);
        }

        /// <summary>The screen turned: same distance walked, on the turned line.</summary>
        void OnLayoutChanged()
        {
            _line = Route != null ? _path.Through(Route) : Data.flying ? _path.Air : _path.GroundVia(_tunnels);
            transform.position = _line.PositionAt(Distance);
            _lastPos = transform.position;
        }

        void OnDestroy() => Unlisten();

        void Unlisten()
        {
            if (_path == null) return;
            _path.LayoutChanged -= OnLayoutChanged;
            _path.TunnelOpened -= OnTunnelOpened;
        }

        void Finish()
        {
            IsAlive = false;
            Unlisten();
            if (_release != null) _release(this);
            else Destroy(gameObject);
        }
    }
}
