using System.Collections.Generic;
using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// A level without towers (LevelData.ways, Level 3.1): enemies come out of the mountain at one of several
    /// places and run along the roads to a base; at a fork they go one way or another. The ways are
    /// picked at random before the wave, and arrows show them. One of the ways has no road:
    /// a Driller always goes there and digs it, slowly, with cracks and flowers ahead of it, and then it is a short
    /// way for everyone until the end of the attempt. The slots of the level are places for mines (BuildManager).
    /// Made and drawn by Tunnels, on the same object; the roads are drawn by EnemyPath.
    /// </summary>
    public class DigField : MonoBehaviour
    {
        const float Ahead = 2.6f;       // tiles the cracks run in front of a Driller
        const float CrackSpeed = 2.5f;  // whole cracks per second, growing and closing
        const float BurstSize = 0.35f;
        const float PackSeconds = 1.3f; // enemies sent closer together than this belong together
        const int DugOrder = -1;        // over the ground, under the roads

        class Edge
        {
            public DigWay way;
            public float length;
            public bool[] open;
            public bool joinedFrom, joinedTo; // the road's edge is gone at this end
            public float[] crack, wanted;
            public SpriteRenderer[] tiles, warns;
        }

        class Route
        {
            public Vector2[] points;
            public Edge[] edges;
        }

        readonly List<Edge> _edges = new();
        readonly List<Edge> _starts = new();
        readonly Dictionary<EnemyUnit, Route> _walkers = new();
        readonly List<EnemyUnit> _gone = new();
        readonly List<Edge> _next = new();
        Tunnels _tunnels;
        EnemyPath _path;
        PlaceholderArt _art;
        LevelData _data;
        GameObject _root;
        int _lastStart = -1, _sameStart; // where the last ones came out, and how many times in a row
        float _lastSent = -100f;
        Route _lastRoute;

        public static DigField Current { get; private set; }

        public void Use(LevelFlow level, Tunnels tunnels, EnemyPath path, PlaceholderArt art)
        {
            _level = level;
            _tunnels = tunnels;
            _path = path;
            _art = art;
        }

        /// <summary>A new attempt; nothing when the level has a usual road.</summary>
        public void Begin(LevelData data)
        {
            Clear();
            if (data == null || !data.HasWays) return;
            _data = data;
            Current = this;
            foreach (var way in data.ways)
            {
                float length = Vector2.Distance(way.from, way.to);
                int count = way.dig ? Mathf.Max(1, Mathf.RoundToInt(length)) : 0;
                _edges.Add(new Edge
                {
                    way = way, length = length,
                    open = new bool[count], crack = new float[count], wanted = new float[count],
                });
            }
            foreach (var e in _edges)
                if (!_edges.Exists(o => o.way.to == e.way.from)) _starts.Add(e);
            Draw();
        }

        public void Clear()
        {
            if (_root != null) Destroy(_root);
            _edges.Clear();
            _starts.Clear();
            _walkers.Clear();
            _data = null;
            _lastRoute = null;
            _lastStart = -1;
            _sameStart = 0;
            _lastSent = -100f;
            _plan.Clear();
            _plannedWave = -1;
            foreach (var arrow in _arrows) if (arrow != null) Destroy(arrow.gameObject);
            _arrows.Clear();
            if (Current == this) Current = null;
        }

        void OnDisable() { if (Current == this) Current = null; }

        /// <summary>
        /// Sends an enemy on its way. Those sent close together go the same way one behind the other, so one mine can
        /// catch them all; `spread` = each of them comes out at another place.
        /// </summary>
        public void Send(EnemyUnit unit, bool spread)
        {
            var data = unit.Data;
            PlanWave();
            Route route = null;
            for (int i = 0; i < _plan.Count && route == null; i++)
            {
                var g = _plan[i];
                if (g.enemy != data || g.sent >= g.count) continue;
                g.sent++;
                route = g.route;
                _clock = Time.time - g.time;
            }
            // One the plan does not know of (none so far): it picks its way now.
            Go(unit, route ?? Choose(data, spread, Time.time));
            if (!data.restless) unit.Boost = _data.enemySpeed;
        }

        // The next wave's ways are picked while the player gets ready, and arrows show them.
        class Group
        {
            public EnemyData enemy;
            public Route route;
            public int count, sent;
            public float time; // of the wave, when its first one comes out
        }

        readonly List<Group> _plan = new();
        readonly List<SpriteRenderer> _arrows = new();
        LevelFlow _level;
        int _plannedWave = -1;
        float _clock, _plannedAt; // when the running wave began; when the arrows started

        /// <summary>Picks the ways of the wave that comes next (or runs), once.</summary>
        void PlanWave()
        {
            int wave = _level.CurrentWave + (_level.State == LevelState.Build ? 1 : 0);
            if (wave == _plannedWave) return;
            _plannedWave = wave;
            _plannedAt = Time.time;
            _plan.Clear();
            var waves = _data.waves;
            if (waves == null || wave < 1 || wave > waves.Length || waves[wave - 1] == null) return;
            var all = new List<(float time, EnemyData enemy, bool spread)>();
            foreach (var g in waves[wave - 1].groups)
                for (int i = 0; g.enemy != null && i < g.count; i++) all.Add((g.startTime + g.interval * i, g.enemy, g.spread));
            all.Sort((x, y) => x.time.CompareTo(y.time));
            _lastSent = -100f;
            foreach (var (time, enemy, spread) in all)
            {
                var route = Choose(enemy, spread, time);
                var last = _plan.FindLast(g => g.enemy == enemy);
                if (last != null && last.route == route) last.count++;
                else _plan.Add(new Group { enemy = enemy, route = route, count = 1, time = time });
            }
        }

        /// <summary>The way of the next enemy; `time` tells who belongs together.</summary>
        Route Choose(EnemyData data, bool spread, float time)
        {
            if (data.restless) return Pick(_starts[Random.Range(0, _starts.Count)], anyWay: true); // on its own
            if (data.digSpeed > 0f)
                foreach (var e in _starts)
                {
                    var way = Pick(e, digs: true);
                    if (System.Array.Exists(way.edges, x => x.way.dig)) return way;
                }
            bool together = time - _lastSent < PackSeconds;
            _lastSent = time;
            if (!together || spread || _lastRoute == null)
            {
                int start = together && spread ? (_lastStart + 1) % _starts.Count : Random.Range(0, _starts.Count);
                // Alone, the same place never comes more than twice in a row.
                if (!together && start == _lastStart && _sameStart >= 2) start = (start + Random.Range(1, _starts.Count)) % _starts.Count;
                _sameStart = start == _lastStart ? _sameStart + 1 : 1;
                _lastStart = start;
                _lastRoute = Pick(_starts[start]);
            }
            return _lastRoute;
        }

        const float ArrowSpeed = 4.5f, ArrowGap = 0.5f; // tiles
        const float GateTiles = 2f, GateSpeed = 2f;     // the arrow of one that runs about, before its gate
        const float ArrowPause = 0.8f;                  // seconds between two groups
        const float SeenAhead = 6f;                     // seconds; during the wave only who comes soon
        const int ArrowOrder = 1;                       // over the roads, under the mines
        static readonly Color ArrowColor = new(1f, 1f, 1f, 0.9f), DigArrowColor = new(1f, 0.25f, 0.2f, 1f), BlastArrowColor = new(1f, 0.85f, 0.1f, 1f);

        /// <summary>
        /// A group = as many arrows, one behind the other, in the order they will come. Red = a Driller. Yellow = a Blast
        /// Cube: only before its gate, all the time; after that it runs as it likes.
        /// </summary>
        void ShowArrows()
        {
            int used = 0;
            bool build = _level.State == LevelState.Build;
            if (_data.wayArrow != null && (build || _level.State == LevelState.Wave))
            {
                var sprite = Arrow();
                float trip = 0f;
                foreach (var g in _plan) trip = Mathf.Max(trip, Length(g.route));
                float cycle = (build ? _plan.Count * ArrowPause : 0f) + trip / ArrowSpeed;
                for (int i = 0; i < _plan.Count; i++)
                {
                    var g = _plan[i];
                    if (g.sent > 0 || (!build && Time.time - _clock + SeenAhead < g.time)) continue;
                    float end = g.enemy.restless ? Mathf.Min(_data.hiddenTiles + GateTiles, g.route.edges[0].length) : Length(g.route);
                    float head = _data.hiddenTiles + (Mathf.Repeat(Time.time - _plannedAt, cycle) - (build ? i * ArrowPause : 0f)) * ArrowSpeed;
                    // So short a way would only flash by: it runs there again and again.
                    if (g.enemy.restless) head = _data.hiddenTiles + Mathf.Repeat((Time.time - _plannedAt) * GateSpeed, end - _data.hiddenTiles);
                    for (int k = 0; k < g.count; k++)
                    {
                        float at = head - k * ArrowGap;
                        if (at < _data.hiddenTiles || at > end) continue;
                        if (used == _arrows.Count) _arrows.Add(_art.NewShape("WayArrow", sprite, transform, Vector3.zero, 1f, Color.white, ArrowOrder));
                        var arrow = _arrows[used++];
                        var (from, to, along) = On(g.route, at);
                        Vector3 a = _path.MapToWorld(from), b = _path.MapToWorld(to);
                        arrow.transform.SetPositionAndRotation(Vector3.Lerp(a, b, along), Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.right, b - a)));
                        var color = g.enemy.restless ? BlastArrowColor : g.enemy.digSpeed > 0f ? DigArrowColor : ArrowColor;
                        color.a *= Mathf.Clamp01(Mathf.Min(at - _data.hiddenTiles, end - at) * 2f);
                        arrow.color = color;
                        arrow.enabled = true;
                    }
                }
            }
            for (int i = used; i < _arrows.Count; i++) _arrows[i].enabled = false;
        }

        Sprite _arrow;

        /// <summary>The first of the running arrows of the wave forecast.</summary>
        Sprite Arrow()
        {
            var sheet = _data.wayArrow;
            if (_arrow == null) _arrow = Sprite.Create(sheet, new Rect(0, 0, 9, sheet.height), new Vector2(0.5f, 0.5f), 32f);
            return _arrow;
        }

        void OnDestroy() { if (_arrow != null) Destroy(_arrow); }

        static float Length(Route route)
        {
            float sum = 0f;
            foreach (var e in route.edges) sum += e.length;
            return sum;
        }

        static (Vector2 from, Vector2 to, float along) On(Route route, float distance)
        {
            int k = 0;
            while (k < route.edges.Length - 1 && distance > route.edges[k].length) distance -= route.edges[k++].length;
            return (route.points[k], route.points[k + 1], distance / route.edges[k].length);
        }

        void Go(EnemyUnit unit, Route route)
        {
            unit.Follow(route.points, _data.hiddenTiles);
            _walkers[unit] = route;
        }

        /// <summary>
        /// From one start to a base: straight on at a fork, or with turnChance another way, where there is a road or it
        /// has been dug. `anyWay` = every way is as likely; `digs` = always straight on, through closed ground too.
        /// </summary>
        Route Pick(Edge edge, bool anyWay = false, bool digs = false)
        {
            var edges = new List<Edge> { edge };
            while (edges.Count <= _edges.Count)
            {
                Edge straight = null;
                _next.Clear();
                foreach (var e in _edges)
                {
                    if (e.way.from != edge.way.to || (!digs && System.Array.Exists(e.open, o => !o))) continue;
                    if (straight == null && Vector2.Angle(e.way.to - e.way.from, edge.way.to - edge.way.from) < 1f) straight = e;
                    else _next.Add(e);
                }
                if (straight == null && _next.Count == 0) break; // the base
                edge = straight == null || (_next.Count > 0 && Random.value < (digs ? 0f : anyWay ? _next.Count / (_next.Count + 1f) : _data.turnChance)) ? _next[Random.Range(0, _next.Count)] : straight;
                edges.Add(edge);
            }
            var points = new Vector2[edges.Count + 1];
            points[0] = edges[0].way.from;
            for (int i = 0; i < edges.Count; i++) points[i + 1] = edges[i].way.to;
            return new Route { points = points, edges = edges.ToArray() };
        }

        // After every enemy's Update, so they are where they will be seen.
        void LateUpdate()
        {
            if (_data == null || _root == null) return;
            foreach (var e in _edges) System.Array.Clear(e.wanted, 0, e.wanted.Length);
            _gone.Clear();
            foreach (var (unit, route) in _walkers)
            {
                if (unit == null || !unit.IsAlive || unit.Route != route.points) { _gone.Add(unit); continue; }
                if (unit.Data.restless) continue;
                unit.Boost = _data.enemySpeed * (Digs(unit.Distance, route) ? _data.digPace : 1f);
            }
            foreach (var unit in _gone) _walkers.Remove(unit);
            foreach (var e in _edges) Show(e);
            PlanWave();
            ShowArrows();
        }

        /// <summary>Opens the tiles it has come to and lets the cracks run ahead; true while it stands before closed ground.</summary>
        bool Digs(float distance, Route route)
        {
            bool digs = false;
            float start = 0f;
            foreach (var e in route.edges)
            {
                for (int k = 0; k < e.open.Length; k++)
                {
                    float left = start + (k + 0.5f) * e.length / e.open.Length - distance; // tiles to the middle of this one
                    if (left > Ahead) break;
                    if (e.open[k]) continue;
                    if (left > 0f)
                    {
                        e.wanted[k] = 1f;
                        digs |= left < 1f;
                        continue;
                    }
                    e.open[k] = true;
                    _tunnels.PlayBurst(e.tiles[k].transform.position, BurstSize);
                }
                start += e.length;
            }
            return digs;
        }

        void Show(Edge e)
        {
            if (e.open.Length > 0)
            {
                if (e.open[0] && !e.joinedFrom) { e.joinedFrom = true; _path.OpenIntoWay(e.way.from, e.way.to); }
                if (e.open[^1] && !e.joinedTo) { e.joinedTo = true; _path.OpenIntoWay(e.way.to, e.way.from); }
            }
            for (int k = 0; k < e.open.Length; k++)
            {
                e.crack[k] = e.open[k] ? 0f : Mathf.MoveTowards(e.crack[k], e.wanted[k], CrackSpeed * Time.deltaTime);
                e.tiles[k].enabled = e.open[k];
                e.warns[k].enabled = e.crack[k] > 0f;
                if (e.crack[k] > 0f) e.warns[k].sprite = _tunnels.Crack(e.crack[k], flowers: e.crack[k] >= 1f);
            }
        }

        /// <summary>The pieces again (a new attempt, or the screen turned); what has been dug stays so.</summary>
        public void Draw()
        {
            if (_root != null) Destroy(_root);
            if (_data == null) return;
            _path.CloseWays();
            _root = new GameObject("DigField");
            _root.transform.SetParent(transform, false);
            var own = _data.dugSheet != null ? _art.Frames(_data.dugSheet, 32, 32, new Vector2(0.5f, 0.5f), 32) : null;
            foreach (var e in _edges)
            {
                Vector3 a = _path.MapToWorld(e.way.from), b = _path.MapToWorld(e.way.to);
                int count = e.open.Length;
                e.joinedFrom = e.joinedTo = false;
                e.tiles = new SpriteRenderer[count];
                e.warns = new SpriteRenderer[count];
                var turn = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.down, b - a)); // drawn downwards
                for (int k = 0; k < count; k++)
                {
                    Vector3 at = Vector3.Lerp(a, b, (k + 0.5f) / count);
                    e.tiles[k] = _art.NewShape("Dug", own != null ? own[k % own.Length] : _tunnels.OpenTile(k), _root.transform, at, 1f, Color.white, DugOrder);
                    e.warns[k] = _art.NewShape("Crack", null, _root.transform, at + Vector3.back * 0.1f, 1f, Color.white, DugOrder);
                    e.tiles[k].transform.rotation = e.warns[k].transform.rotation = turn;
                    e.tiles[k].enabled = e.warns[k].enabled = false;
                }
            }
        }
    }
}
