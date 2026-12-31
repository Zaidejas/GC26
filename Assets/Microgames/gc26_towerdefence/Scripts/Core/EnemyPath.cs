using System;
using System.Collections.Generic;
using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// The road enemies walk along, on the 16x9 tile field.
    /// Points are typed in prototype map coordinates (x right, y down, tile centers at .5),
    /// exactly as PATH in Docs~/towerdefence_prototype/game.js, and turned into world space here:
    /// one tile = one unit, y pointing up.
    /// Horizontal screen: the field covers x 0..16, y 0..9, the road comes in on the left.
    /// Upright screen (as in the prototype): the map is turned 90 degrees clockwise onto a 9x16 field,
    /// the road comes in at the top and the castle is at the bottom. Distances stay the same, so balance does too.
    /// Only positions turn, not sprites, so letters and HP bars stay level. When the screen turns,
    /// LayoutChanged fires and everything that stores a position moves to the new one.
    /// LayoutChanged also fires when the level's Path or Slots are edited in the Inspector during Play,
    /// so a level can be tuned live. The road and the castle are drawn as placeholder shapes.
    /// Ground enemies follow every point; flying ones go straight from the first point to the last (the castle).
    /// </summary>
    public class EnemyPath : MonoBehaviour
    {
        public const int Columns = 16;
        public const int Rows = 9;

        [Tooltip("The road comes from the level being played (LevelData.path).")]
        [SerializeField] LevelFlow level;

        /// <summary>Waypoints in prototype map coordinates (x right, y down). The last one is the castle.</summary>
        Vector2[] mapPoints => level != null && level.Data != null ? level.Data.path : null;

        [Tooltip("Turn the map for upright screens. Off = always horizontal.")]
        [SerializeField] bool allowVertical = true;

        [Tooltip("Draws the road and the castle. Empty = nothing drawn.")]
        [SerializeField] PlaceholderArt art;
        [Tooltip("Optional tile repeated over the whole field.")]
        [SerializeField] Sprite grassTile;
        [Tooltip("Optional road tile, repeated along the road (its edges on the left and right).")]
        [SerializeField] Sprite roadTile;
        [Tooltip("Color multiplied over the grass and road tiles: lower = darker, calmer map.")]
        [SerializeField] Color tileTint = new(0.62f, 0.68f, 0.62f);
        [Tooltip("Road width in tiles: 0.72 as in the prototype, 1 for road tiles drawn to fill a whole tile.")]
        [SerializeField, Range(0.3f, 1f)] float roadWidth = 0.72f;

        [Header("Own road (optional; replaces Road Tile where the road runs along the grid)")]
        [Tooltip("Road tiles side by side, square (e.g. Art/Own/32px/Road_01): straight ones running top to bottom, " +
                 "then corners joining the bottom and the right side. Rotated in code for every direction.")]
        [SerializeField] Texture2D roadSheet;
        [Tooltip("Straight road tiles: first frame and how many (one is picked at random per tile).")]
        [SerializeField] Vector2Int roadStraightFrames = new(0, 3);
        [Tooltip("Corner tiles (bottom to right): first frame and how many.")]
        [SerializeField] Vector2Int roadCornerFrames = new(3, 2);

        [Header("Own grass (optional; replaces Grass Tile)")]
        [Tooltip("Grass variants, each a sheet of square frames side by side (e.g. from Art/Own/32px). " +
                 "Every tile of the field gets one of them at random; Weight = how often.")]
        [SerializeField] GrassVariant[] grassVariants;
        [Tooltip("Optional plain grass for the tiles under tower slots. Empty = the first variant.")]
        [SerializeField] Texture2D plainGrass;
        [SerializeField, Min(1)] int grassFrameSize = 32;
        [Tooltip("Pixels of the sheet per map tile (16 or 32 for own pixel art).")]
        [SerializeField, Min(1)] int grassPixelsPerTile = 32;
        [SerializeField, Min(0.1f)] float grassFps = 1f;
        [Tooltip("Color over the animated grass (white = as drawn).")]
        [SerializeField] Color grassTint = Color.white;

        [System.Serializable]
        public class GrassVariant
        {
            public Texture2D sheet;
            [Min(0f)] public float weight = 1f;
        }

        // One renderer per field tile, each with its own frames and animation offset.
        readonly List<(SpriteRenderer renderer, Sprite[] frames, float phase)> _grassTiles = new();
        SpriteRenderer _grass; // the single tiled grass when no own grass is set

        static readonly Color RoadColor = new(0.55f, 0.44f, 0.29f);
        static readonly Color CastleColor = new(0.62f, 0.62f, 0.66f);


        int _layoutHash;
        SpriteRenderer _castle;
        float _castleFlash;

        [Header("Base art (optional; replaces the grey castle square)")]
        [Tooltip("Default base frames side by side, one tile each, drawn on the road's last tile (door at the bottom). " +
                 "A level's own Base Sheet (LevelData) wins. Empty = the grey square.")]
        [SerializeField] Texture2D baseSheet;
        [SerializeField, Min(1)] int baseFrameSize = 32;
        [SerializeField, Min(1)] int basePixelsPerTile = 32;
        [Tooltip("Damage stages from whole to burning. A stage shows while lives left / start lives is at or below " +
                 "its Lives Share; one frame = still, several = animation at Base Fps.")]
        [SerializeField] BaseStage[] baseStages =
        {
            new() { livesShare = 1f, firstFrame = 0, frameCount = 1 },
            new() { livesShare = 0.85f, firstFrame = 1, frameCount = 1 },
            new() { livesShare = 0.65f, firstFrame = 2, frameCount = 1 },
            new() { livesShare = 0.5f, firstFrame = 3, frameCount = 1 },
            new() { livesShare = 0.35f, firstFrame = 4, frameCount = 2 },
            new() { livesShare = 0.2f, firstFrame = 6, frameCount = 2 },
        };
        [Tooltip("Frame shown when the level is lost (0 lives). -1 = keep the last stage.")]
        [SerializeField] int baseDefeatFrame = 8;
        [SerializeField, Min(0.1f)] float baseFps = 4f;

        [System.Serializable]
        public class BaseStage
        {
            [Range(0f, 1f)] public float livesShare = 1f;
            [Min(0)] public int firstFrame;
            [Min(1)] public int frameCount = 1;
        }

        Sprite[] _baseFrames;

        [Header("Decorations (optional)")]
        [Tooltip("Decoration frames side by side, standing on the bottom row (Art/Own/32px/Decor). Empty = none.")]
        [SerializeField] Texture2D decorSheet;
        [SerializeField, Min(1)] int decorFrameWidth = 32;
        [SerializeField, Min(1)] int decorFrameHeight = 48;
        [Tooltip("Tree frames: first frame and how many.")]
        [SerializeField] Vector2Int treeFrames = new(0, 3);
        [Tooltip("Lantern post frame (lantern on the left, post on the right); stands right of the road. -1 = none.")]
        [SerializeField] int lanternFrame = 3;
        [Tooltip("Stone frame. -1 = none.")]
        [SerializeField] int stoneFrame = 4;
        [Tooltip("Share of the free field tiles that get a tree.")]
        [SerializeField, Range(0f, 1f)] float treeChance = 0.35f;
        [Tooltip("Share of the free field tiles that get a stone.")]
        [SerializeField, Range(0f, 1f)] float stoneChance = 0.08f;
        [Tooltip("Lantern posts along the road per level (at most).")]
        [SerializeField, Min(0)] int lanterns = 3;
        [Tooltip("Tiles of grass and thick forest drawn around the field (behind the HUD and the screen edges). " +
                 "The road comes out of the forest. 0 = none.")]
        [SerializeField, Min(0)] int forestDepth = 4;
        [Tooltip("Chance of a second tree on a forest tile.")]
        [SerializeField, Range(0f, 1f)] float forestSecondTree = 0.6f;

        [Header("Route hint (optional)")]
        [Tooltip("Dots that march along the road to show where enemies will walk: frame 0 big, frame 1 small " +
                 "(Art/Own/16px/Route_Dots). Shown when the player has waited Route Delay seconds between waves " +
                 "without calling the next one. Empty = never.")]
        [SerializeField] Texture2D routeSheet;
        [SerializeField, Min(1)] int routeFrameSize = 16;
        [SerializeField, Min(0f)] float routeDelay = 10f;
        [Tooltip("Tiles between dots; every Big Every-th dot is the big one.")]
        [SerializeField, Min(0.1f)] float routeSpacing = 0.5f;
        [SerializeField, Min(1)] int routeBigEvery = 4;
        [Tooltip("Tiles per second the dots move towards the base.")]
        [SerializeField, Min(0f)] float routeSpeed = 1.2f;
        [Tooltip("Tiles before the end of the road where the dots fade away (so they never cover the base).")]
        [SerializeField, Min(0f)] float routeEndFade = 1.5f;
        readonly List<SpriteRenderer> _routeDots = new();
        Sprite[] _routeFrames;
        float _buildTime, _routeShow, _routeTime;

        /// <summary>Flashes the castle red for a moment (an enemy got in).</summary>
        public void FlashCastle() => _castleFlash = 1f;

        /// <summary>Several bases: the one nearest to this place.</summary>
        public void FlashCastle(Vector3 at)
        {
            foreach (var c in _castles)
                if (_castle == null || (c.transform.position - at).sqrMagnitude < (_castle.transform.position - at).sqrMagnitude)
                {
                    if (_castle != null) _castle.color = Color.white;
                    _castle = c;
                }
            FlashCastle();
        }

        readonly List<SpriteRenderer> _castles = new(); // every base of a level with several roads

        /// <summary>Upright screens: how far the level wants the field lower on screen (LevelData.viewShiftDown).</summary>
        public float ViewShiftDown => level != null && level.Data != null ? level.Data.viewShiftDown : 0f;

        SpriteRenderer _gate;
        Sprite[] _gateFrames;
        Vector3 _summonAt;
        Sprite[] _gateCloseFrames;
        float _gateClosing = -1f; // seconds since the gate began to fade away; -1 = open

        /// <summary>
        /// An enemy comes out at the start of the road: the level's gate plays its summon frames once over itself
        /// (above the enemy, so it steps out of the portal). Nothing without a gate.
        /// </summary>
        public void PlaySummon()
        {
            var data = level != null ? level.Data : null;
            if (_gate == null || _gateFrames == null || data == null || data.gateSummonFrames.y <= 0) return;
            int first = Mathf.Clamp(data.gateSummonFrames.x, 0, _gateFrames.Length - 1);
            int count = Mathf.Clamp(data.gateSummonFrames.y, 1, _gateFrames.Length - first);
            art.PlayOnce(_gateFrames, first, count, data.gateSummonFps, _summonAt, 1f, false, SummonOrder, transform);
        }

        // Gate on the road, or behind the island (over the void, under the ground); the summon over a ground enemy (10).
        /// <summary>No more enemies will come: the gate plays its fading frames once (LevelData.gateCloseSheet).</summary>
        public void CloseGate()
        {
            var data = level != null ? level.Data : null;
            if (_gate == null || data == null || data.gateCloseSheet == null || _gateClosing >= 0f) return;
            _gateCloseFrames = art.Frames(data.gateCloseSheet, grassFrameSize, grassFrameSize, new Vector2(0.5f, 0.5f), grassPixelsPerTile);
            _gateClosing = 0f;
        }

        /// <summary>
        /// Seconds from the start of the summon until its last frame (the enemy stepping out): the spawner starts
        /// each summon this much before its enemy appears. 0 without a gate.
        /// </summary>
        public float SummonLead
        {
            get
            {
                var data = level != null ? level.Data : null;
                if (_gate == null || _gateFrames == null || data == null || data.gateSummonFrames.y <= 1) return 0f;
                int first = Mathf.Clamp(data.gateSummonFrames.x, 0, _gateFrames.Length - 1);
                int count = Mathf.Clamp(data.gateSummonFrames.y, 1, _gateFrames.Length - first);
                return (count - 1) / Mathf.Max(0.1f, data.gateSummonFps);
            }
        }

        const int GateOrder = 1, GateBehindOrder = -15, SummonOrder = 11;

        void LateUpdate()
        {
            UpdateRouteHint();
            // Own grass: each tile steps its frames at grassFps, shifted by its own phase,
            // so flowers do not all move at the same moment.
            foreach (var (renderer, frames, phase) in _grassTiles)
                if (renderer != null && frames.Length > 1)
                    renderer.sprite = frames[Mathf.FloorToInt(Time.time * grassFps + phase) % frames.Length];

            if (_gate != null && _gateClosing >= 0f && _gateCloseFrames != null && _gateCloseFrames.Length > 0)
            {
                _gateClosing += Time.deltaTime;
                int frame = Mathf.Min(Mathf.FloorToInt(_gateClosing * level.Data.gateCloseFps), _gateCloseFrames.Length - 1);
                _gate.sprite = _gateCloseFrames[frame];
            }
            else if (_gate != null && _gateFrames != null && level.Data != null)
            {
                var idle = level.Data.gateIdleFrames;
                int count = Mathf.Max(1, idle.y);
                int frame = idle.x + Mathf.FloorToInt(Time.time * level.Data.gateFps) % count;
                _gate.sprite = _gateFrames[Mathf.Clamp(frame, 0, _gateFrames.Length - 1)];
            }

            if (_castle == null) return;
            if (_baseFrames != null)
            {
                _castle.sprite = _baseFrames[BaseFrame()];
                foreach (var c in _castles) c.sprite = _castle.sprite;
            }
            if (_castleFlash <= 0f) return;
            _castleFlash = Mathf.Max(0f, _castleFlash - Time.deltaTime * 3f);
            // Drawn base flashes towards red from white; the grey square from its grey.
            Color normal = _baseFrames != null ? Color.white : CastleColor;
            _castle.color = Color.Lerp(normal, new Color(1f, 0.3f, 0.3f), _castleFlash);
        }
        readonly List<GameObject> _roadView = new();

        readonly Dictionary<int, PathLine> _grounds = new(); // the road, by which tunnels it uses (bit i = tunnel i)
        PathLine _air;

        /// <summary>True when the map is turned for an upright screen (9 wide, 16 tall).</summary>
        public bool IsVertical { get; private set; }

        /// <summary>Raised after the map turned (screen rotated). Positions from before are out of date.</summary>
        public event Action LayoutChanged;

        public float FieldWidth => IsVertical ? Rows : Columns;
        public float FieldHeight => IsVertical ? Columns : Rows;

        void Awake()
        {
            IsVertical = WantVertical();
            _layoutHash = LayoutHash();
        }

        void Start() => DrawRoad();

        // A restart of the same level does not redraw the map: open the gate again.
        void OnEnable() { if (level != null) level.LevelBegun += ReopenGate; }
        void OnDisable() { if (level != null) level.LevelBegun -= ReopenGate; }
        void ReopenGate() => _gateClosing = -1f;

        void Update()
        {
            // Rebuild when the screen turns or the level's points were edited.
            bool vertical = WantVertical();
            int hash = LayoutHash();
            if (vertical == IsVertical && hash == _layoutHash) return;
            IsVertical = vertical;
            _layoutHash = hash;
            _grounds.Clear();
            _air = null;
            DrawRoad();
            LayoutChanged?.Invoke();
        }

        /// <summary>The tutorial shows the dots at once (still only between waves).</summary>
        public bool ShowRouteNow { get; set; }

        /// <summary>
        /// Between waves, after Route Delay seconds without the next wave called, dots march along the road
        /// (big, small, small...) and fade in; they go as soon as the wave starts.
        /// </summary>
        void UpdateRouteHint()
        {
            bool can = !HasWays && routeSheet != null && art != null && level != null && mapPoints != null && mapPoints.Length >= 2;
            bool waiting = can && level.State == LevelState.Build;
            if (waiting) _buildTime += Time.deltaTime;
            // Half a second in after the wait, half a second out when the wave starts (the dots keep moving).
            float target = waiting && (_buildTime >= routeDelay || ShowRouteNow) ? 1f : 0f;
            _routeShow = Mathf.MoveTowards(_routeShow, target, Time.deltaTime / 0.5f);
            if (_routeShow <= 0f)
            {
                if (!waiting) _buildTime = 0f;
                foreach (var dot in _routeDots) dot.gameObject.SetActive(false);
                return;
            }
            if (!can) return;

            _routeFrames ??= art.Frames(routeSheet, routeFrameSize, routeFrameSize, new Vector2(0.5f, 0.5f), grassPixelsPerTile);
            var line = Ground;
            int count = Mathf.FloorToInt(line.Length / routeSpacing) + 1;
            while (_routeDots.Count < count)
                _routeDots.Add(art.NewShape("Route", null, transform, transform.position, 1f, Color.white, RouteOrder));
            _routeTime += Time.deltaTime;
            float travelled = _routeTime * routeSpeed / routeSpacing; // in dots
            int shift = Mathf.FloorToInt(travelled);
            float part = (travelled - shift) * routeSpacing;
            // A base drawn on the field covers the end of the road: the dots are gone before its upper edge.
            float baseReach = _castle != null ? _castle.bounds.max.y - _castle.transform.position.y : 0f;
            for (int k = 0; k < _routeDots.Count; k++)
            {
                var dot = _routeDots[k];
                float d = k * routeSpacing + part;
                // Fade out over the last tiles of the road, so the dots do not run over the base.
                float end = Mathf.Clamp01((line.Length - baseReach - d) / Mathf.Max(0.01f, routeEndFade));
                bool on = k < count && d <= line.Length && end > 0f;
                dot.gameObject.SetActive(on);
                if (!on) continue;
                bool big = ((k - shift) % routeBigEvery + routeBigEvery) % routeBigEvery == 0;
                dot.sprite = _routeFrames[Mathf.Min(big ? 0 : 1, _routeFrames.Length - 1)];
                dot.transform.position = line.PositionAt(d);
                dot.color = new Color(1f, 1f, 1f, _routeShow * end * end);
            }
        }

        const int RouteOrder = 9; // over the road and trees, under ground enemies and lanterns

        /// <summary>The base frame for the lives left: a damage stage (animated if it has several frames), or the ruin.</summary>
        int BaseFrame()
        {
            int last = _baseFrames.Length - 1;
            if (level == null || level.State == LevelState.Waiting) return 0; // whole behind the menu
            if (level.State == LevelState.Lost && baseDefeatFrame >= 0) return Mathf.Min(baseDefeatFrame, last);
            if (baseStages == null || baseStages.Length == 0 || level.StartLives <= 0) return 0;

            float share = (float)level.Lives / level.StartLives;
            BaseStage stage = baseStages[0];
            foreach (var s in baseStages)
                if (share <= s.livesShare + 0.0001f) stage = s;   // the most damaged stage that applies
            int frame = stage.firstFrame;
            if (stage.frameCount > 1) frame += Mathf.FloorToInt(Time.time * baseFps) % stage.frameCount;
            return Mathf.Clamp(frame, 0, last);
        }

        /// <summary>Changes whenever a road or slot point of the current level changes.</summary>
        int LayoutHash()
        {
            if (level == null || level.Data == null) return 0;
            int h = 17;
            if (level.Data.path != null) foreach (var p in level.Data.path) h = h * 31 + p.GetHashCode();
            h = h * 31 + 7;
            if (level.Data.slots != null) foreach (var s in level.Data.slots) h = h * 31 + s.GetHashCode();
            if (level.Data.ways != null)
                foreach (var w in level.Data.ways) h = (h * 31 + w.from.GetHashCode()) * 31 + w.to.GetHashCode();
            if (level.Data.tunnels != null)
                foreach (var t in level.Data.tunnels) h = (h * 31 + t.entry.GetHashCode()) * 31 + t.exit.GetHashCode();
            return h;
        }

        /// <summary>
        /// One tile per field cell: a random grass variant (fixed per level, so a restart looks the same),
        /// plain grass under the tower slots. Returns false when no own grass is set.
        /// </summary>
        bool DrawOwnGrass()
        {
            if (grassVariants == null) return false;
            var variants = new List<(Sprite[] frames, float weight)>();
            foreach (var v in grassVariants)
                if (v != null && v.sheet != null && v.weight > 0f)
                    variants.Add((Sheet(v.sheet), v.weight));
            if (variants.Count == 0) return false;

            Sprite[] plain = plainGrass != null ? Sheet(plainGrass) : variants[0].frames;
            var slotCells = new HashSet<Vector2Int>();
            if (level != null && level.Data != null && level.Data.slots != null)
                foreach (var s in level.Data.slots)
                    slotCells.Add(new Vector2Int(Mathf.FloorToInt(s.x), Mathf.FloorToInt(s.y)));

            float total = 0f;
            foreach (var v in variants) total += v.weight;
            // Seed from the level name with a fixed formula (string.GetHashCode differs between runtimes).
            int seed = 17;
            if (level != null && level.Data != null)
                foreach (char c in level.Data.name) seed = seed * 31 + c;
            var random = new System.Random(seed);

            for (int y = 0; y < Rows; y++)
            for (int x = 0; x < Columns; x++)
            {
                Sprite[] frames = plain;
                double pick = random.NextDouble() * total;
                if (!slotCells.Contains(new Vector2Int(x, y)))
                {
                    foreach (var v in variants)
                    {
                        frames = v.frames;
                        pick -= v.weight;
                        if (pick <= 0) break;
                    }
                }
                float phase = (float)random.NextDouble() * frames.Length;
                var tile = art.NewShape("Grass", frames[0], transform, MapToWorld(new Vector2(x + 0.5f, y + 0.5f)), 1f, grassTint, -10);
                _grassTiles.Add((tile, frames, phase));
                _roadView.Add(tile.gameObject);
            }

            // Grass around the field under the forest; its own random, so the field looks as before.
            var around = new System.Random(seed + 1);
            for (int y = -forestDepth; y < Rows + forestDepth; y++)
            for (int x = -forestDepth; x < Columns + forestDepth; x++)
            {
                if (x >= 0 && x < Columns && y >= 0 && y < Rows) continue;
                Sprite[] frames = variants[0].frames;
                double pick = around.NextDouble() * total;
                foreach (var v in variants)
                {
                    frames = v.frames;
                    pick -= v.weight;
                    if (pick <= 0) break;
                }
                float phase = (float)around.NextDouble() * frames.Length;
                var tile = art.NewShape("Grass", frames[0], transform, MapToWorld(new Vector2(x + 0.5f, y + 0.5f)), 1f, grassTint, -10);
                _grassTiles.Add((tile, frames, phase));
                _roadView.Add(tile.gameObject);
            }
            return true;
        }

        /// <summary>
        /// Own road tiles on every grid cell the road passes through, for runs of segments that go straight along
        /// the grid between tile centers. Straight tiles turn with the road, corners turn to join their two sides.
        /// With Match Joints (LevelData) the tiles also pick the turn or mirror that lines up the stone joints, and
        /// 45 degree segments get the diagonal tiles (see DiagonalFits).
        /// Returns the segments drawn this way; the others (other diagonals, points off the grid) keep the old band.
        /// </summary>
        HashSet<int> DrawOwnRoad()
        {
            var done = new HashSet<int>();
            var data = level != null ? level.Data : null;
            Texture2D sheet = data != null && data.roadSheet != null ? data.roadSheet : roadSheet;
            if (sheet == null || mapPoints == null) return done;
            var frames = Sheet(sheet);
            if (frames.Length == 0) return done;
            bool joints = data != null && data.roadSheet != null && data.roadMatchJoints;
            int diagonalFirst = roadCornerFrames.x + roadCornerFrames.y;
            bool diagonals = joints && frames.Length >= diagonalFirst + DiagonalFrames;

            static bool OnGrid(float v) => Mathf.Abs(Mathf.Repeat(v, 1f) - 0.5f) < 0.01f;
            static Vector2Int CellOf(Vector2 p) => new(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
            bool Straight(int i) => i >= 0 && i < mapPoints.Length - 1 && GridSegment(i) &&
                (Mathf.Approximately(mapPoints[i].x, mapPoints[i + 1].x) || Mathf.Approximately(mapPoints[i].y, mapPoints[i + 1].y));
            bool GridSegment(int i) => OnGrid(mapPoints[i].x) && OnGrid(mapPoints[i].y) && OnGrid(mapPoints[i + 1].x) && OnGrid(mapPoints[i + 1].y);
            Vector2Int Step(int i) => new(System.Math.Sign(CellOf(mapPoints[i + 1]).x - CellOf(mapPoints[i]).x),
                                          System.Math.Sign(CellOf(mapPoints[i + 1]).y - CellOf(mapPoints[i]).y));

            // One chain of cells per run; diagonal cells carry their fixed frame, the others are picked below.
            var runs = new List<List<RoadCell>>();
            var pieces = new List<(Vector2Int cell, int frame)>();
            List<RoadCell> run = null;
            for (int i = 0; i < mapPoints.Length - 1; i++)
            {
                Vector2Int from = CellOf(mapPoints[i]), to = CellOf(mapPoints[i + 1]);
                bool diagonal = diagonals && DiagonalFits(i, Straight, Step);
                if (!Straight(i) && !diagonal) { run = null; continue; }
                done.Add(i);
                if (run == null) { run = new List<RoadCell> { new RoadCell(from) }; runs.Add(run); }
                var step = Step(i);
                if (!diagonal)
                {
                    for (var c = from; c != to;) { c += step; run.Add(new RoadCell(c)); }
                    continue;
                }
                // In, diagonal tiles, the joint change, out; corner pieces on both sides of every cell but the last.
                int steps = to.x - from.x;
                for (int k = 0; k <= steps; k++)
                {
                    int frame = k == 0 ? DiagonalIn : k == steps ? DiagonalOut : k == steps - 1 ? DiagonalChange : DiagonalTile;
                    var c = from + step * k;
                    if (k == 0) run[^1] = new RoadCell(c, diagonalFirst + frame);
                    else run.Add(new RoadCell(c, diagonalFirst + frame));
                    if (k == steps) break;
                    bool late = k == steps - 1;
                    // Upright screen: right of the cell = map y - 1, below the cell = map x + 1.
                    pieces.Add((c + new Vector2Int(0, -1), diagonalFirst + (late ? DiagonalChangeRight : DiagonalRight)));
                    pieces.Add((c + new Vector2Int(1, 0), diagonalFirst + (late ? DiagonalChangeBelow : DiagonalBelow)));
                }
            }

            // The road comes out of the forest around the field: the first run goes on straight to its edge.
            // An island (LevelData.islandSheet) has no forest around it: the road stays on the island.
            bool island = data != null && data.islandSheet != null;
            if (RoadBefore > 0 && runs.Count > 0 && runs[0].Count >= 2 && runs[0][0].frame < 0)
            {
                var first = runs[0];
                var outward = first[0].cell - first[1].cell;
                for (int k = 0; k < RoadBefore; k++) first.Insert(0, new RoadCell(first[0].cell + outward));
            }

            // Same seed idea as the grass, other start number, so the road looks the same every time.
            int seed = 29;
            if (data != null)
                foreach (char ch in data.name) seed = seed * 31 + ch;
            var random = new System.Random(seed);
            Sprite Pick(Vector2Int range) =>
                frames[Mathf.Clamp(range.x + random.Next(Mathf.Max(1, range.y)), 0, frames.Length - 1)];
            // Tiles are chosen as seen on an upright screen (the art is drawn for it); a horizontal screen
            // shows the same picture turned a quarter counter-clockwise, so every tile turns with it.
            float screenTurn = IsVertical ? 0f : 90f;

            int edge = island ? 0 : forestDepth;
            bool InField(Vector2Int cell) => cell.x >= -edge && cell.x < Columns + edge && cell.y >= -edge && cell.y < Rows + edge;
            void Place(Sprite sprite, Vector2Int cell, float angle, bool flip)
            {
                if (!InField(cell)) return;
                var tile = art.NewShape("Road", sprite, transform, CellCenter(cell), 1f, grassTint, 0);
                tile.transform.rotation = Quaternion.Euler(0f, 0f, angle + screenTurn);
                tile.flipX = flip;
                _roadView.Add(tile.gameObject);
            }

            foreach (var cells in runs)
            {
                if (cells.Count < 2) continue;
                var mortarIn = joints ? EntryJoints(cells) : null;
                for (int k = 0; k < cells.Count; k++)
                {
                    var cell = cells[k].cell;
                    if (!InField(cell)) continue;
                    if (cells[k].frame >= 0) { Place(frames[cells[k].frame], cell, 0f, false); continue; }
                    // Neighbours along the road; the ends continue straight (into the edge, or under the castle).
                    var prev = k > 0 ? cells[k - 1].cell : cell - (cells[1].cell - cells[0].cell);
                    var next = k < cells.Count - 1 ? cells[k + 1].cell : cell + (cell - cells[k - 1].cell);
                    Vector2Int a = UprightDir(prev - cell), b = UprightDir(next - cell);
                    bool straight = a == -b;
                    if (island && straight && k == 0 && cells == runs[0])
                    {
                        // The island's edge is a one pixel black line: the road starts after it. A straight tile
                        // without its lowest pixel row, that side turned to the edge.
                        int rest = grassFrameSize - 1;
                        var starts = art.Frames(sheet, grassFrameSize, rest, new Vector2(0.5f, (grassFrameSize / 2f - 1f) / rest), grassPixelsPerTile);
                        Place(starts[Mathf.Clamp(roadStraightFrames.x, 0, starts.Length - 1)], cell,
                            Vector2.SignedAngle(Vector2.down, a), false);
                        continue;
                    }
                    if (island && straight && k == cells.Count - 1 && cells == runs[^1])
                    {
                        // The base on an island may not cover its whole tile: the road ends in the middle, under it.
                        // Upper half of a straight tile, its lower edge on the tile center, turned to where it comes from.
                        var halves = art.Frames(sheet, grassFrameSize, grassFrameSize / 2, new Vector2(0.5f, 0f), grassPixelsPerTile);
                        Place(halves[Mathf.Clamp(roadStraightFrames.x, 0, halves.Length - 1)], cell,
                            Vector2.SignedAngle(Vector2.up, a), false);
                        continue;
                    }
                    var sprite = Pick(straight ? roadStraightFrames : roadCornerFrames);
                    if (joints)
                    {
                        var (quarters, flip) = FitJoints(straight ? StraightJoints : CornerJoints, a, b, mortarIn[k], random);
                        Place(sprite, cell, quarters * 90f, flip);
                    }
                    else if (straight)
                        Place(sprite, cell, (a.x != 0 ? 90f : 0f) + (random.Next(2) == 0 ? 0f : 180f), false); // drawn top to bottom
                    else
                        Place(sprite, cell, CornerAngle(a, b), false);
                }
            }
            foreach (var (cell, frame) in pieces) Place(frames[frame], cell, 0f, false);
            return done;
        }

        // Road_Brick: the 8 diagonal frames after the corners. Cut from two 64x64 drawings, see
        // Art/Own/Source~/build_road_brick.py. Drawn for an upright screen: the road comes in from the left,
        // runs down to the right at 45 degrees, and leaves at the bottom.
        const int DiagonalFrames = 8;
        const int DiagonalIn = 0, DiagonalRight = 1, DiagonalBelow = 2, DiagonalTile = 3;
        const int DiagonalChange = 4, DiagonalChangeRight = 5, DiagonalChangeBelow = 6, DiagonalOut = 7;

        /// <summary>
        /// A 45 degree segment can use the diagonal tiles when it runs as they are drawn (upright screen: down to the
        /// right), is at least 2 tiles long, comes in from the left and goes on downwards along the grid.
        /// </summary>
        bool DiagonalFits(int i, Func<int, bool> straight, Func<int, Vector2Int> step)
        {
            Vector2 d = mapPoints[i + 1] - mapPoints[i];
            if (!Mathf.Approximately(Mathf.Abs(d.x), Mathf.Abs(d.y)) || Mathf.Abs(d.x) < 1.99f) return false;
            if (UprightDir(step(i)) != new Vector2Int(1, -1)) return false;
            if (!straight(i - 1) || UprightDir(step(i - 1)) != new Vector2Int(1, 0)) return false;
            return straight(i + 1) && UprightDir(step(i + 1)) == new Vector2Int(0, -1);
        }

        readonly struct RoadCell
        {
            public readonly Vector2Int cell;
            public readonly int frame; // fixed frame (diagonal tiles), -1 = straight or corner, picked when drawn
            public RoadCell(Vector2Int cell, int frame = -1) { this.cell = cell; this.frame = frame; }
        }

        // Stone joints, read off Road_Brick: for each road side of the tile as drawn (y up), true = the tile ends
        // there in a mortar line, false = in stones. Neighbours must differ at a shared side, so there is always
        // exactly one line of mortar. Straight: mortar at the top. Corner: mortar on the right, stones at the bottom.
        static readonly (Vector2Int side, bool mortar)[] StraightJoints = { (new Vector2Int(0, 1), true), (new Vector2Int(0, -1), false) };
        static readonly (Vector2Int side, bool mortar)[] CornerJoints = { (new Vector2Int(0, -1), false), (new Vector2Int(1, 0), true) };
        const bool DiagonalInMortar = true;  // the "in" tile ends in mortar on its left
        const bool DiagonalOutMortar = true; // the "out" tile ends in mortar at the bottom

        /// <summary>
        /// The joint each free tile needs on the side it comes in from. A straight or corner tile always ends in the
        /// other joint than it starts, so along free tiles this is the same value; it is set by the diagonal tiles
        /// next to them (the tile before "in", the one after "out"). Between two diagonals the "out" one wins.
        /// </summary>
        static bool[] EntryJoints(List<RoadCell> cells)
        {
            var need = new bool?[cells.Count];
            bool? carry = null;
            for (int k = 0; k < cells.Count; k++)
            {
                int f = cells[k].frame;
                if (f < 0) need[k] = carry;
                else if (k + 1 < cells.Count && cells[k + 1].frame < 0) carry = !DiagonalOutMortar; // tile after "out"
            }
            carry = null;
            for (int k = cells.Count - 1; k >= 0; k--)
            {
                if (cells[k].frame < 0) need[k] ??= carry;
                else carry = DiagonalInMortar; // tiles before "in"
            }
            var result = new bool[cells.Count];
            for (int k = 0; k < cells.Count; k++) result[k] = need[k] ?? true;
            return result;
        }

        /// <summary>A quarter-turn count and mirror that put the tile's road sides on a and b with the wanted joint at a.</summary>
        static (int quarters, bool flip) FitJoints((Vector2Int side, bool mortar)[] sides, Vector2Int a, Vector2Int b,
            bool mortarAtA, System.Random random)
        {
            var fits = new List<(int, bool)>();
            for (int q = 0; q < 4; q++)
            for (int m = 0; m < 2; m++)
            {
                Vector2Int s0 = Turn(sides[0].side, q, m == 1), s1 = Turn(sides[1].side, q, m == 1);
                bool? atA = s0 == a && s1 == b ? sides[0].mortar : s1 == a && s0 == b ? sides[1].mortar : (bool?)null;
                if (atA == mortarAtA) fits.Add((q, m == 1));
            }
            return fits.Count == 0 ? (0, false) : fits[random.Next(fits.Count)];
        }

        /// <summary>A side of the sprite after mirroring (flipX) and quarter turns counter-clockwise.</summary>
        static Vector2Int Turn(Vector2Int v, int quarters, bool flip)
        {
            if (flip) v.x = -v.x;
            for (int i = 0; i < quarters; i++) v = new Vector2Int(-v.y, v.x);
            return v;
        }

        /// <summary>A map step (x right, y down) as seen on an upright screen, y up: map x runs down, map y runs left.</summary>
        static Vector2Int UprightDir(Vector2Int map) => new(-map.y, -map.x);

        Vector3 CellCenter(Vector2Int cell) => MapToWorld(new Vector2(cell.x + 0.5f, cell.y + 0.5f));

        /// <summary>The corner art joins down and right; each quarter turn (counter-clockwise) moves both sides on.</summary>
        static float CornerAngle(Vector2Int a, Vector2Int b)
        {
            Vector2Int p = new(0, -1), q = new(1, 0);
            for (int k = 0; k < 4; k++)
            {
                if ((p == a && q == b) || (p == b && q == a)) return k * 90f;
                p = new Vector2Int(-p.y, p.x);
                q = new Vector2Int(-q.y, q.x);
            }
            return 0f;
        }

        Sprite[] Sheet(Texture2D sheet) =>
            art.Frames(sheet, grassFrameSize, grassFrameSize, new Vector2(0.5f, 0.5f), grassPixelsPerTile);

        /// <summary>The road's pieces nearer than `reach` tiles to a place, as they lie now.</summary>
        public IEnumerable<SpriteRenderer> RoadNear(Vector3 at, float reach)
        {
            foreach (var go in _roadView)
                if (go != null && go.name == "Road" && Vector2.Distance(go.transform.position, at) < reach)
                    yield return go.GetComponent<SpriteRenderer>();
        }

        /// <summary>Brown bands along the road and a grey square for the castle (placeholder art).</summary>
        void DrawRoad()
        {
            foreach (var go in _roadView) if (go != null) Destroy(go);
            _roadView.Clear();
            if (art == null || mapPoints == null || mapPoints.Length < 2) return;

            _grass = null;
            _grassTiles.Clear();
            bool island = level != null && level.Data != null && level.Data.islandSheet != null;
            if (_waysTexture != null) Destroy(_waysTexture);
            _castles.Clear();
            if (island && level.Data.mountainTiles > 0) DrawMountain(level.Data.islandSheet);
            else if (island) DrawIsland(level.Data.islandSheet);
            else if (!DrawOwnGrass() && grassTile != null)
            {
                var grass = art.NewShape("Grass", grassTile, transform,
                    transform.position + new Vector3(FieldWidth / 2f, FieldHeight / 2f), 1f, tileTint, -10);
                grass.drawMode = SpriteDrawMode.Tiled;
                grass.size = new Vector2(FieldWidth, FieldHeight);
                _grass = grass;
                _roadView.Add(grass.gameObject);
            }

            if (HasWays) DrawWays();
            var tiled = HasWays ? null : DrawOwnRoad();
            for (int i = 0; tiled != null && i < mapPoints.Length - 1; i++)
            {
                if (tiled.Contains(i)) continue;
                Vector3 a = MapToWorld(mapPoints[i]), b = MapToWorld(mapPoints[i + 1]);
                Vector3 d = b - a;
                float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                SpriteRenderer band;
                if (roadTile != null)
                {
                    // The tile runs up and down, so the band is turned a quarter more than the segment.
                    band = art.NewShape("Road", roadTile, transform, (a + b) / 2f, 1f, tileTint, 0);
                    band.drawMode = SpriteDrawMode.Tiled;
                    band.size = new Vector2(roadWidth, d.magnitude + roadWidth);
                    band.transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);
                }
                else
                {
                    band = art.NewShape("Road", art.Rect, transform, (a + b) / 2f, 1f, RoadColor, 0);
                    // + width so the bands overlap into clean corners.
                    band.transform.localScale = new Vector3(d.magnitude + roadWidth, roadWidth, 1f);
                    band.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                }
                _roadView.Add(band.gameObject);
            }
            // The level's own base art first, then the default one set here.
            bool ownBase = level != null && level.Data != null && level.Data.baseSheet != null;
            Texture2D sheet = ownBase ? level.Data.baseSheet : baseSheet;
            int baseHeight = ownBase && level.Data.baseFrameHeight > 0 ? level.Data.baseFrameHeight : baseFrameSize;
            float pivotY = ownBase ? level.Data.basePivotY : 0.5f;
            _baseFrames = sheet != null
                ? art.Frames(sheet, baseFrameSize, baseHeight, new Vector2(0.5f, pivotY), basePixelsPerTile)
                : null;
            // The level's gate where the road starts, when that is on the field.
            _gate = null;
            _gateFrames = null;
            _gateClosing = -1f;
            Vector2 begin = mapPoints[0];
            if (level != null && level.Data != null && level.Data.gateSheet != null &&
                begin.x >= 0f && begin.x <= Columns && begin.y >= 0f && begin.y <= Rows)
            {
                _gateFrames = art.Frames(level.Data.gateSheet, grassFrameSize, grassFrameSize, new Vector2(0.5f, 0.5f), grassPixelsPerTile);
                var data = level.Data;
                _summonAt = MapToWorld(begin);
                Vector3 outward = (MapToWorld(begin) - MapToWorld(mapPoints[1])).normalized;
                _gate = art.NewShape("Gate", _gateFrames[0], transform, _summonAt + outward * data.gateBehind,
                    data.gateScale, Color.white, data.gateBehind > 0f ? GateBehindOrder : GateOrder);
                _roadView.Add(_gate.gameObject);
            }

            // A road that runs off the field (levels 1 and 2) leads to a base far away: nothing is drawn for it.
            _castle = null;
            Vector2 end = mapPoints[^1];
            if (HasWays)
            {
                if (_baseFrames != null)
                    foreach (var w in level.Data.ways)
                    {
                        if (System.Array.Exists(level.Data.ways, o => o.from == w.to) || _castles.Exists(c => c.transform.position == MapToWorld(w.to))) continue;
                        var b = art.NewShape("Base", _baseFrames[0], transform, MapToWorld(w.to), level.Data.baseScale, Color.white, 3);
                        _castles.Add(b);
                        _roadView.Add(b.gameObject);
                        _castle = b;
                    }
            }
            else if (end.x >= 0f && end.x <= Columns && end.y >= 0f && end.y <= Rows)
            {
                var castle = _baseFrames != null
                    ? art.NewShape("Base", _baseFrames[0], transform, MapToWorld(end), ownBase ? level.Data.baseScale : 1f, Color.white, 3)
                    : art.NewShape("Castle", art.Square, transform, MapToWorld(end), 1.1f, CastleColor, 3);
                _castle = castle;
                _roadView.Add(castle.gameObject);
            }
            if (!island) DrawDecor();
        }

        const int RoadHalf = 10, RoadPixels = 32; // half the width of Road_Tutorial in pixels, its edge included
        const int AroundMountain = 6;             // tiles of ground around the field
        const int MountainOrder = 4;              // over enemies still behind it (EnemyUnit)
        static readonly Color32 WayColor = new(71, 71, 71, 255), WayEdge = new(135, 135, 135, 255); // as in Road_Tutorial
        Texture2D _waysTexture;
        Color32[] _waysPixels; // as drawn, with every edge

        bool HasWays => level != null && level.Data != null && level.Data.HasWays;

        /// <summary>The field covers the screen, its start at the very edge (LevelData.mountainTiles).</summary>
        public bool FillsScreen => level != null && level.Data != null && level.Data.islandSheet != null && level.Data.mountainTiles > 0;

        /// <summary>
        /// All roads of LevelData.ways in one picture, in the look of Road_Tutorial: no seams between tiles, and the
        /// links at 45 degrees are as wide as the rest. Ways that have to be dug are left out (DigField).
        /// </summary>
        void DrawWays()
        {
            int w = Mathf.RoundToInt(FieldWidth) * RoadPixels, h = Mathf.RoundToInt(FieldHeight) * RoadPixels;
            var pixels = new Color32[w * h];
            var far = new float[w * h];
            System.Array.Fill(far, float.MaxValue);
            foreach (var way in level.Data.ways)
            {
                if (way.dig) continue;
                Vector2 a = (MapToWorld(way.from) - transform.position) * RoadPixels, ab = (Vector2)(MapToWorld(way.to) - transform.position) * RoadPixels - a;
                Vector2 b = a + ab;
                int x0 = Mathf.Max(0, (int)Mathf.Min(a.x, b.x) - RoadHalf), x1 = Mathf.Min(w - 1, (int)Mathf.Max(a.x, b.x) + RoadHalf);
                int y0 = Mathf.Max(0, (int)Mathf.Min(a.y, b.y) - RoadHalf), y1 = Mathf.Min(h - 1, (int)Mathf.Max(a.y, b.y) + RoadHalf);
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = Vector2.Distance(p, a + ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude));
                    if (d < far[y * w + x]) far[y * w + x] = d;
                }
            }
            for (int i = 0; i < pixels.Length; i++)
                if (far[i] < RoadHalf) pixels[i] = far[i] < RoadHalf - 1 ? WayColor : WayEdge;
            _waysTexture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            _waysTexture.SetPixels32(pixels);
            _waysTexture.Apply(false);
            _waysPixels = pixels;
            var sprite = Sprite.Create(_waysTexture, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), RoadPixels, 0, SpriteMeshType.FullRect);
            var road = art.NewShape("Ways", sprite, transform, transform.position + new Vector3(FieldWidth / 2f, FieldHeight / 2f), 1f, Color.white, 0);
            _roadView.Add(road.gameObject);
        }

        /// <summary>
        /// The road has no edge where a dug way opens into it: `at` = where they meet, `inside` = the way's other end, in
        /// map coordinates.
        /// </summary>
        public void OpenIntoWay(Vector2 at, Vector2 inside)
        {
            if (_waysTexture == null || !HasWays) return;
            Vector2 a = (MapToWorld(at) - transform.position) * RoadPixels, along = ((Vector2)(MapToWorld(inside) - MapToWorld(at))).normalized;
            int reach = 2 * RoadHalf, w = _waysTexture.width, h = _waysTexture.height;
            for (int y = Mathf.Max(0, (int)a.y - reach); y < Mathf.Min(h, a.y + reach); y++)
            for (int x = Mathf.Max(0, (int)a.x - reach); x < Mathf.Min(w, a.x + reach); x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - a;
                float across = Mathf.Abs(p.x * along.y - p.y * along.x);
                if (Vector2.Dot(p, along) > 0f && across < RoadHalf && _waysPixels[y * w + x].Equals(WayEdge)) _waysTexture.SetPixel(x, y, WayColor);
            }
            _waysTexture.Apply(false);
        }

        /// <summary>All edges again (a new attempt).</summary>
        public void CloseWays()
        {
            if (_waysTexture == null || _waysPixels == null || !HasWays) return;
            _waysTexture.SetPixels32(_waysPixels);
            _waysTexture.Apply(false);
        }

        /// <summary>
        /// The island's ground on the whole screen, and before the start of the road a mountain made of the island's
        /// wall: rows of blocks up to the edge of the screen. At both ends its striped side begins with a slanted corner
        /// and goes on up, one tile wider with every row.
        /// On a wide screen it stands on the left: the ground on its top and a slanted side at its lower end.
        /// </summary>
        void DrawMountain(Texture2D sheet)
        {
            var frames = art.Frames(sheet, grassFrameSize, grassFrameSize, new Vector2(0.5f, 0.5f), grassPixelsPerTile);
            if (frames.Length < 10) return;
            var own = level.Data.mountainSheet != null ? Sheet(level.Data.mountainSheet) : null;
            if (own != null && own.Length < 13) own = null;
            int last = level.Data.mountainTiles - 1;
            DrawMountainDecor(last);
            var random = new System.Random(31); // the same every time
            void Put(Sprite sprite, int x, int y, int order, bool flip = false)
            {
                var sr = art.NewShape("Ground", sprite, transform, CellCenter(new Vector2Int(x, y)), 1f, Color.white, order);
                sr.flipX = flip;
                _roadView.Add(sr.gameObject);
            }
            for (int y = -AroundMountain; y < Rows + AroundMountain; y++)
            for (int x = -AroundMountain; x < Columns + AroundMountain; x++)
            {
                bool wall = x < last || (x == last && y >= 0 && y < Rows);
                bool corner = x == last && (y == 0 || y == Rows - 1), side = false;
                if (IsVertical && x <= last)
                {
                    int outside = Mathf.Max(-y, y - (Rows - 1)), up = last - x; // tiles beyond the corner; rows above it
                    wall = outside <= up;
                    corner = outside == up;
                    side = outside >= 0 && outside < up;
                }
                bool light = (x + y) % 2 == 0;
                int pick = random.Next(1000); // drawn for every tile, so one change does not move all the others
                if (!IsVertical && x <= last)
                {
                    // Ground up to its edge; at the lower end three slanted panels: cut off, whole, running out into
                    // the ground. The upper end is one row down: the first row is under the HUD. All of it lies over
                    // those who are still behind it.
                    const int top = 1, foot = Rows - 1;
                    const int dark = 3, darkEdge = 4; // its ground is all dark, so it stands out from the checker below
                    // The edge is drawn where nothing else of it follows: above the cut corner and under the side.
                    if (x < last) Put(frames[x == last - 1 && (y < top || y > foot) ? darkEdge : dark], x, y, MountainOrder, true);
                    else if (y > top && y < foot - 2) Put(frames[darkEdge], x, y, MountainOrder, true);
                    else if (y == foot - 1) Put(own != null ? own[8] : frames[9], x, y, MountainOrder);
                    else if (y == foot - 2) Put(own != null ? own[11] : frames[9], x, y, MountainOrder);
                    else
                    {
                        Put(frames[light ? 0 : 3], x, y, -10);
                        if (own != null && y == foot) Put(own[10], x, y, MountainOrder);
                        else if (own != null && y == top) Put(own[9], x, y, MountainOrder);
                    }
                    continue;
                }
                if (!wall || corner)
                {
                    bool thing = own != null && !wall && pick < GroundThings && FreeGround(x, y);
                    Put(thing ? own[light ? pick % 2 : 2] : frames[light ? 0 : 3], x, y, -10);
                }
                if (corner) Put(frames[8], x, y, MountainOrder, y <= 0);
                else if (side) Put(own != null ? own[12] : frames[9], x, y, MountainOrder, y <= 0);
                else if (wall && own != null && x == last && IsGate(y))
                {
                    Put(own[4], x, y, GateDarkOrder);
                    Put(own[3], x, y, MountainOrder);
                }
                // Between the gates every block has somebody in it, higher up some.
                else if (wall && own != null && (x == last || pick < 350)) Put(own[5 + pick % 3], x, y, MountainOrder);
                else if (wall) Put(frames[9], x, y, MountainOrder);
            }
        }

        /// <summary>
        /// LevelData.mountainDecor. Wide screens see the mountain from above: trees and stones on it, cells standing out of
        /// its wall. On the field lanterns along the outer roads and a few stones.
        /// </summary>
        void DrawMountainDecor(int last)
        {
            if (level.Data.mountainDecor == null) return;
            var frames = art.Frames(level.Data.mountainDecor, decorFrameWidth, decorFrameHeight, new Vector2(0.5f, 0f), grassPixelsPerTile);
            if (frames.Length < 9) return;
            var random = new System.Random(DecorSeed); // the same every time
            void Put(int frame, Vector3 foot, int order, bool flip = false)
            {
                foot.z = transform.position.z + foot.y * 0.01f; // lower on the screen = in front
                var sr = art.NewShape("Decor", frames[frame], transform, foot, 1f, Color.white, order);
                sr.flipX = flip;
                _roadView.Add(sr.gameObject);
            }

            float first = float.MaxValue, final = float.MinValue; // rows of the outer roads
            if (HasWays) foreach (var w in level.Data.ways) { first = Mathf.Min(first, w.from.y); final = Mathf.Max(final, w.from.y); }
            var lamps = new HashSet<Vector2Int>();
            if (HasWays)
                for (int i = 0, x = last + 2; x < level.Data.path[^1].x - 2f; i++, x += LanternStep)
                {
                    bool low = i % 2 == 0; // one side, then the other
                    float row = low ? final : first;
                    var cell = new Vector2Int(x, Mathf.FloorToInt(row) + (low ? 1 : -1));
                    lamps.Add(cell);
                    Vector3 road = MapToWorld(new Vector2(x + 0.5f, row));
                    // Beside the road, the lamp over it: seen from the side, on wide screens from the front or from behind.
                    if (IsVertical) Put(4, road + new Vector3(low ? -LanternAside : LanternAside, -0.4f), LanternOrder, low);
                    else if (low) Put(8, road + new Vector3(0f, -0.55f), LanternOrder);
                    else Put(7, road + new Vector3(0f, 0.22f), MountainOrder);
                }

            if (!IsVertical)
                for (int y = 2; y < Rows - 1; y++) // the straight part of the wall
                    if (!IsGate(y))
                        for (int k = -1; k <= 1; k += 2) // two in a tile; the lowest one stands at the last road instead
                        {
                            float at = y == Rows - 2 && k < 0 && HasWays ? final : y + 0.5f - k * CellApart;
                            Put(0, MapToWorld(new Vector2(last + 1f, at)) + new Vector3(CellOut, -0.25f), MountainOrder);
                        }

            for (int y = -AroundMountain; y < Rows + AroundMountain; y++)
            for (int x = -AroundMountain; x < Columns + AroundMountain; x++)
            {
                int pick = random.Next(1000), kind = random.Next(1000);
                var shift = new Vector3((float)random.NextDouble() * 0.4f - 0.2f, (float)random.NextDouble() * 0.3f - 0.45f);
                if (x >= last - 1) shift.x = -Mathf.Abs(shift.x) - 0.1f; // whole on the mountain, not over its edge
                var c = CellCenter(new Vector2Int(x, y));
                if (x > last)
                {
                    if (pick < FieldStones && FreeGround(x, y) && !lamps.Contains(new Vector2Int(x, y))) Put(5 + kind % 2, c + new Vector3(0f, -0.3f), MountainOrder);
                }
                else if (IsVertical) continue;
                else if (x < last || (y > 1 && y < Rows - 3)) // its top; not on the slanted panels
                {
                    if (pick < MountainTrees) Put(1 + kind % 3, c + shift, MountainOrder + 1);
                    else if (pick < MountainTrees + MountainStones) Put(5 + kind % 2, c + shift, MountainOrder + 1);
                }
            }
        }

        const int DecorSeed = 7;
        const float CellApart = 0.32f;      // from the middle of the tile, up and down
        const float CellOut = 2f / 32f;     // the cell is 4 pixels wide, its left side at the wall
        const int MountainTrees = 420, MountainStones = 120, FieldStones = 60; // of 1000 tiles
        const int LanternStep = 3;          // tiles from one to the next, on the other side of the field
        const float LanternAside = 0.12f; // from the middle of the road to the middle of the picture
        const int GroundThings = 130; // of 1000 free tiles
        const int GateDarkOrder = 1;  // over the road, under those who come out

        /// <summary>One of the ways starts in this row of the map.</summary>
        bool IsGate(int y) => HasWays && System.Array.Exists(level.Data.ways, w =>
            Mathf.FloorToInt(w.from.y) == y && !System.Array.Exists(level.Data.ways, o => o.to == w.from));

        /// <summary>No way, base or mine touches this tile.</summary>
        bool FreeGround(int x, int y)
        {
            var c = new Vector2(x + 0.5f, y + 0.5f);
            if (HasWays)
                foreach (var w in level.Data.ways)
                {
                    Vector2 ab = w.to - w.from;
                    float t = Mathf.Clamp01(Vector2.Dot(c - w.from, ab) / ab.sqrMagnitude);
                    if (Vector2.Distance(c, w.from + ab * t) < 0.95f) return false;
                }
            return true;
        }

        /// <summary>A line through points in map coordinates (DigField).</summary>
        public PathLine Through(Vector2[] points)
        {
            var world = new List<Vector3>();
            foreach (var p in points) world.Add(MapToWorld(p));
            return new PathLine(world);
        }

        /// <summary>
        /// The level as an island floating in the void (LevelData.islandSheet): its open tiles in a checker of the
        /// light and dark ground, a black edge where the island ends, and under its lower edge (as seen on screen)
        /// the wall it stands on, with slanted ends under the corners like the side of a block.
        /// </summary>
        void DrawIsland(Texture2D sheet)
        {
            var frames = art.Frames(sheet, grassFrameSize, grassFrameSize, new Vector2(0.5f, 0.5f), grassPixelsPerTile);
            if (frames.Length < 10) return;

            // Black behind everything: the void.
            var voidBack = art.NewShape("Void", art.Rect, transform,
                transform.position + new Vector3(FieldWidth / 2f, FieldHeight / 2f), 1f, Color.black, -20);
            voidBack.transform.localScale = new Vector3(FieldWidth + 60f, FieldHeight + 60f, 1f);
            _roadView.Add(voidBack.gameObject);
            if (level.Data.voidSheet != null)
            {
                // One repeated sprite, in step with the island's checker: its center is on a tile corner with an
                // even x + y (light tile up and right of it) and it reaches an odd number of 2x2 blocks' halves out,
                // so the pattern is the same whether the engine repeats it from the middle or from a corner.
                const float reach = 35f;
                var sheetVoid = level.Data.voidSheet;
                var pattern = art.Frames(sheetVoid, sheetVoid.width, sheetVoid.height, new Vector2(0.5f, 0.5f), grassPixelsPerTile)[0];
                int cx = Mathf.FloorToInt(FieldWidth / 2f), cy = Mathf.FloorToInt(FieldHeight / 2f);
                if ((cx + cy) % 2 != 0) cx++;
                var checker = art.NewShape("VoidChecker", pattern, transform, transform.position + new Vector3(cx, cy), 1f, Color.white, -19);
                checker.drawMode = SpriteDrawMode.Tiled;
                checker.size = new Vector2(reach * 2f, reach * 2f);
                _roadView.Add(checker.gameObject);
            }

            // Open tiles by their place on screen (the field may be turned), so "below" is always down the screen.
            var open = new HashSet<Vector2Int>();
            Vector2Int OnScreen(Vector3 world) => new(Mathf.FloorToInt(world.x - transform.position.x), Mathf.FloorToInt(world.y - transform.position.y));
            for (int y = 0; y < Rows; y++)
            for (int x = 0; x < Columns; x++)
                if (!IsVoid(x, y)) open.Add(OnScreen(CellCenter(new Vector2Int(x, y))));

            void Put(int frame, Vector2Int cell, bool flip, float turn = 0f)
            {
                var at = transform.position + new Vector3(cell.x + 0.5f, cell.y + 0.5f);
                var sr = art.NewShape("Island", frames[frame], transform, at, 1f, Color.white, -10);
                sr.flipX = flip;
                sr.transform.rotation = Quaternion.Euler(0f, 0f, turn);
                _roadView.Add(sr.gameObject);
            }

            foreach (var c in open)
            {
                bool left = open.Contains(c + Vector2Int.left), right = open.Contains(c + Vector2Int.right);
                bool up = open.Contains(c + Vector2Int.up), down = open.Contains(c + Vector2Int.down);
                int shade = (c.x + c.y) % 2 == 0 ? 0 : 3; // checker: light, dark
                if (!down && (!left || !right))
                    Put(shade == 0 ? 6 : 7, c, !right && left); // lower corner: the edge turns down into the wall
                else if (!up && (!left || !right)) Put(2 + shade, c, !right && left);
                else if (!left) Put(1 + shade, c, false);
                else if (!right) Put(1 + shade, c, true);
                else if (!up) Put(1 + shade, c, false, -90f); // the left edge turned to the top
                else Put(shade, c, false);

                if (down) continue;
                // The wall under the lower edge; slanted under the corners.
                var below = c + Vector2Int.down;
                if (!left && right) Put(8, below, false);
                else if (!right && left) Put(8, below, true);
                else Put(9, below, false);
            }
            DrawIslandDecor(open);
        }

        /// <summary>A few trees and stones on the island (LevelData.mountainDecor), away from the road and the towers.</summary>
        void DrawIslandDecor(HashSet<Vector2Int> open)
        {
            Vector2Int OnScreen(Vector3 world) => new(Mathf.FloorToInt(world.x - transform.position.x), Mathf.FloorToInt(world.y - transform.position.y));
            if (level.Data.mountainDecor == null) return;
            var frames = art.Frames(level.Data.mountainDecor, decorFrameWidth, decorFrameHeight, new Vector2(0.5f, 0f), grassPixelsPerTile);
            if (frames.Length < 9) return;
            var road = new List<Vector3>();
            foreach (var p in mapPoints) road.Add(MapToWorld(p));
            var line = new PathLine(road);
            // Nobody walks behind a tree, and no tower stands in front of one: the tile above it stays free too.
            bool Free(Vector3 c, float up)
            {
                var b = c - road[^1]; // the base is taller than its tile
                if (Mathf.Abs(b.x) < 1.1f && b.y > -0.9f && b.y < 1.9f) return false;
                foreach (var s in level.Data.slots)
                {
                    var d = c - MapToWorld(s);
                    if (Mathf.Abs(d.x) < 0.9f && d.y > -1.1f - up && d.y < 1.6f) return false;
                }
                for (float at = 0f; at <= line.Length; at += 0.25f)
                {
                    var d = line.PositionAt(at) - c;
                    if (Mathf.Abs(d.x) < 0.9f && d.y > -0.9f && d.y < 0.9f + up) return false;
                }
                return true;
            }
            var random = new System.Random(DecorSeed); // the same every time
            for (int y = 0; y < Rows; y++)
            for (int x = 0; x < Columns; x++)
            {
                int pick = random.Next(100), kind = random.Next(3);
                var c = CellCenter(new Vector2Int(x, y));
                var cell = OnScreen(c);
                if (!open.Contains(cell) || !open.Contains(cell + Vector2Int.down)) continue; // not at the edge over the wall
                int frame = pick < IslandTrees ? (Free(c, 0.7f) ? 1 + kind : -1)
                    : pick < IslandTrees + IslandStones && Free(c, 0f) ? 5 + kind % 2 : -1;
                if (frame < 0) continue;
                var foot = c + new Vector3(0f, -0.3f);
                foot.z = transform.position.z + foot.y * 0.01f; // lower on the screen = in front
                _roadView.Add(art.NewShape("Decor", frames[frame], transform, foot, 1f, Color.white, MountainOrder).gameObject);
            }
        }

        const int IslandTrees = 34, IslandStones = 12; // of 100 tiles

        /// <summary>
        /// Trees and stones on free field tiles, lantern posts right of the road, thick forest around the field.
        /// Free = off the road, away from tower slots and the castle; trees also keep off the tile under the road,
        /// as they grow up into it. Fixed per level (seeded by its name), so a restart looks the same.
        /// </summary>
        const int LanternOrder = 20; // ground enemies 10, flying 21 (EnemyUnit), towers 15-19 (TowerUnit)

        void DrawDecor()
        {
            if (decorSheet == null || mapPoints == null || mapPoints.Length < 2) return;
            var frames = art.Frames(decorSheet, decorFrameWidth, decorFrameHeight, new Vector2(0.5f, 0f), grassPixelsPerTile);
            if (frames.Length == 0) return;

            // The road in world space, with its way in through the forest.
            var road = new List<Vector3>();
            Vector3 start = MapToWorld(mapPoints[0]), next = MapToWorld(mapPoints[1]);
            road.Add(start + (start - next).normalized * (forestDepth + 2));
            foreach (var p in mapPoints) road.Add(MapToWorld(p));
            float RoadDistance(Vector3 p)
            {
                float best = float.MaxValue;
                for (int i = 0; i < road.Count - 1; i++)
                {
                    Vector3 a = road[i], ab = road[i + 1] - a;
                    float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
                    best = Mathf.Min(best, Vector3.Distance(p, a + ab * t));
                }
                return best;
            }
            // Tunnel spots stay free too, so their cracks can be seen.
            bool OverTunnel(Vector3 p, bool tree)
            {
                if (level.Data.tunnels == null) return false;
                foreach (var t in level.Data.tunnels)
                {
                    Vector3 a = MapToWorld(t.entry), ab = MapToWorld(t.exit) - a;
                    for (int up = 0; up <= (tree ? 1 : 0); up++)
                    {
                        Vector3 q = p + Vector3.up * up;
                        float k = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(q - a, ab) / ab.sqrMagnitude) : 0f;
                        if (Vector3.Distance(q, a + ab * k) < 0.8f) return true;
                    }
                }
                return false;
            }
            var slots = new List<Vector3>();
            if (level.Data.slots != null) foreach (var s in level.Data.slots) slots.Add(MapToWorld(s));
            // A tower stands two tiles tall on its slot: nothing on its tile or the one above it,
            // and no tree on the tile below either (the tree would grow up over the tower's foot).
            bool UnderTower(Vector3 p, bool tree)
            {
                foreach (var s in slots)
                    if (Mathf.Abs(p.x - s.x) < 0.5f && p.y - s.y > (tree ? -1.5f : -0.5f) && p.y - s.y < 1.5f) return true;
                return false;
            }
            Vector3 castle = MapToWorld(mapPoints[^1]);

            int seed = 41;
            foreach (char ch in level.Data.name) seed = seed * 31 + ch;
            var random = new System.Random(seed);
            float Jitter(float range) => ((float)random.NextDouble() * 2f - 1f) * range;
            Sprite Tree() => frames[Mathf.Clamp(treeFrames.x + random.Next(Mathf.Max(1, treeFrames.y)), 0, frames.Length - 1)];
            void Put(Sprite sprite, Vector3 ground, int order = 4, bool flip = false)
            {
                // Lower on the screen = in front: same order, nearer to the camera.
                ground.z = transform.position.z + ground.y * 0.01f;
                var sr = art.NewShape("Decor", sprite, transform, ground, 1f, grassTint, order);
                sr.flipX = flip;
                _roadView.Add(sr.gameObject);
            }

            // Lantern posts first: a free tile with the road right next to it on the left or the right
            // (as seen on screen); the lantern hangs over the road, so it is mirrored on the road's left side.
            var taken = new HashSet<Vector2Int>();
            if (lanternFrame >= 0 && lanternFrame < frames.Length && lanterns > 0)
            {
                var spots = new List<(Vector2Int cell, Vector3 center, bool roadRight)>();
                for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Columns; x++)
                {
                    var c = CellCenter(new Vector2Int(x, y));
                    if (RoadDistance(c) < 0.8f || RoadDistance(c + Vector3.up) < 0.8f) continue;
                    if (IsVoid(x, y) || UnderTower(c, true) || OverTunnel(c, true) || Vector3.Distance(c, castle) < 1.5f) continue;
                    if (RoadDistance(c + Vector3.left) < 0.1f) spots.Add((new Vector2Int(x, y), c, false));
                    else if (RoadDistance(c + Vector3.right) < 0.1f) spots.Add((new Vector2Int(x, y), c, true));
                }
                var placed = new List<Vector3>();
                while (spots.Count > 0 && placed.Count < lanterns)
                {
                    int i = random.Next(spots.Count);
                    var (cell, c, roadRight) = spots[i];
                    spots.RemoveAt(i);
                    bool crowded = false;
                    foreach (var p in placed) crowded |= Vector3.Distance(p, c) < 3.5f;
                    if (crowded) continue;
                    placed.Add(c);
                    taken.Add(cell);
                    // The post stands near the road's side of the tile, the lantern hangs over the road.
                    // Above ground enemies (they walk under it), below flying ones.
                    Put(frames[lanternFrame], c + new Vector3(roadRight ? 0.6f : -0.6f, -0.25f), LanternOrder, roadRight);
                }
            }

            for (int y = -forestDepth; y < Rows + forestDepth; y++)
            for (int x = -forestDepth; x < Columns + forestDepth; x++)
            {
                var cell = new Vector2Int(x, y);
                var c = CellCenter(cell);
                bool inField = x >= 0 && x < Columns && y >= 0 && y < Rows && !IsVoid(x, y);
                double roll = random.NextDouble();
                if (taken.Contains(cell) || RoadDistance(c) < 0.8f) continue;
                bool treeFits = RoadDistance(c + Vector3.up) >= 0.8f && !UnderTower(c, true) && !OverTunnel(c, true) &&
                                Vector3.Distance(c, castle) > 1.3f;
                if (!inField)
                {
                    // Thick forest: one or two trees per tile, shifted so they do not stand in rows.
                    if (!treeFits) continue;
                    Put(Tree(), c + new Vector3(Jitter(0.3f), -0.3f + Jitter(0.25f)));
                    if (random.NextDouble() < forestSecondTree)
                        Put(Tree(), c + new Vector3(Jitter(0.45f), -0.3f + Jitter(0.45f)));
                    continue;
                }
                if (roll < treeChance)
                {
                    if (treeFits) Put(Tree(), c + new Vector3(Jitter(0.15f), -0.3f + Jitter(0.1f)));
                }
                else if (stoneFrame >= 0 && stoneFrame < frames.Length && roll < treeChance + stoneChance &&
                         !UnderTower(c, false) && !OverTunnel(c, false) && Vector3.Distance(c, castle) > 0.9f)
                    Put(frames[stoneFrame], c + new Vector3(Jitter(0.2f), -0.3f + Jitter(0.15f)));
            }
        }

        /// <summary>A field tile the level marks as not part of it (LevelData.voidMap): grown over with forest.</summary>
        bool IsVoid(int x, int y)
        {
            var map = level != null && level.Data != null ? level.Data.voidMap : null;
            return map != null && y < map.Length && map[y] != null && x < map[y].Length && map[y][x] == '#';
        }

        bool WantVertical() => allowVertical && GameView.IsPortrait;

        /// <summary>The road as it is now: through every open tunnel.</summary>
        public PathLine Ground => GroundVia(OpenTunnels);

        /// <summary>Distance by which an enemy standing on a tunnel's entry may be off it and still turn in.</summary>
        public const float EntrySlack = 0.01f;

        /// <summary>Open tunnels, one bit each in the order of LevelData.tunnels.</summary>
        public int OpenTunnels { get; private set; }
        /// <summary>Raised with the number of a tunnel that has just opened.</summary>
        public event Action<int> TunnelOpened;

        public void OpenTunnel(int index)
        {
            OpenTunnels |= 1 << index;
            TunnelOpened?.Invoke(index);
        }

        /// <summary>A new attempt: the whole road again.</summary>
        public void CloseTunnels() => OpenTunnels = 0;

        /// <summary>
        /// The road through the given tunnels only: an enemy already past an entry keeps the old road there.
        /// Up to an entry both roads are the same, so a distance walked stays valid when the enemy changes over.
        /// </summary>
        public PathLine GroundVia(int tunnels)
        {
            if (!_grounds.TryGetValue(tunnels, out var line)) _grounds[tunnels] = line = Build(false, tunnels);
            return line;
        }

        /// <summary>Where a tunnel's entry lies on a line; -1 when the line does not pass it.</summary>
        public float EntryDistance(PathLine line, int tunnel) => line.DistanceOf(MapToWorld(level.Data.tunnels[tunnel].entry));

        /// <summary>
        /// Replaces the part of a road between two points on it with the straight line. False (nothing changed)
        /// when one of them is not on the road or the exit does not come after the entry.
        /// </summary>
        public static bool CutAcross(List<Vector2> road, Vector2 entry, Vector2 exit)
        {
            const float near = 0.05f;
            static bool On(Vector2 p, Vector2 a, Vector2 b)
            {
                Vector2 ab = b - a;
                float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
                return Vector2.Distance(p, a + ab * t) < near;
            }
            int first = -1, last = -1;
            for (int i = 0; i < road.Count - 1 && first < 0; i++) if (On(entry, road[i], road[i + 1])) first = i;
            if (first < 0) return false;
            for (int i = road.Count - 2; i > first && last < 0; i--) if (On(exit, road[i], road[i + 1])) last = i;
            if (last < 0) return false;

            var cut = road.GetRange(0, first + 1);
            void Add(Vector2 p) { if (Vector2.Distance(cut[^1], p) > near) cut.Add(p); } // no point twice
            Add(entry);
            Add(exit);
            for (int i = last + 1; i < road.Count; i++) Add(road[i]);
            road.Clear();
            road.AddRange(cut);
            return true;
        }

        public PathLine Air => _air ??= Build(true);

        /// <summary>The line an enemy follows: straight for flyers, the road for everyone else.</summary>
        public PathLine For(bool flying) => flying ? Air : Ground;

        /// <summary>Castle position in world space.</summary>
        public Vector3 CastlePosition => Ground.End;

        /// <summary>Where a leak shows: the castle, or the last field tile when the road leads off the field.</summary>
        public Vector3 LeakPosition => mapPoints == null || mapPoints.Length == 0 ? CastlePosition : MapToWorld(new Vector2(
            Mathf.Clamp(mapPoints[^1].x, 0.5f, Columns - 0.5f), Mathf.Clamp(mapPoints[^1].y, 0.5f, Rows - 0.5f)));

        /// <summary>Prototype map coordinates (y down) to world space (y up), relative to this object.</summary>
        /// <summary>So many tiles of road are drawn before the point where enemies come out (an upright screen shows some).</summary>
        public int RoadBefore => forestDepth > 0 && !(level != null && level.Data != null && level.Data.islandSheet != null)
            ? forestDepth + 1 : 0;

        public Vector3 MapToWorld(Vector2 map) => transform.position + (IsVertical
            ? new Vector3(Rows - map.y, Columns - map.x, 0f)  // turned: map x runs down the screen
            : new Vector3(map.x, Rows - map.y, 0f));

        PathLine Build(bool straight, int tunnels = 0)
        {
            var world = new List<Vector3>();
            if (mapPoints == null || mapPoints.Length < 2)
            {
                Debug.LogError($"[{TowerdefenceGame.Id}] EnemyPath needs at least 2 points", this);
                world.Add(transform.position);
                world.Add(transform.position);
                return new PathLine(world);
            }

            if (straight)
            {
                world.Add(MapToWorld(mapPoints[0]));
                world.Add(MapToWorld(mapPoints[^1]));
            }
            else
            {
                var road = new List<Vector2>(mapPoints);
                var spots = level.Data.tunnels;
                for (int i = 0; spots != null && i < spots.Length; i++)
                    if ((tunnels & (1 << i)) != 0) CutAcross(road, spots[i].entry, spots[i].exit);
                foreach (var p in road)
                    world.Add(MapToWorld(p));
            }
            return new PathLine(world);
        }

        void OnValidate()
        {
            // Rebuild after the points are edited in the Inspector.
            _grounds.Clear();
            _air = null;
        }

        void OnDrawGizmos()
        {
            if (mapPoints == null || mapPoints.Length < 2) return;

            Gizmos.color = new Color(0.85f, 0.7f, 0.4f);
            for (int i = 0; i < mapPoints.Length - 1; i++)
                Gizmos.DrawLine(MapToWorld(mapPoints[i]), MapToWorld(mapPoints[i + 1]));

            Gizmos.color = new Color(0.6f, 0.5f, 1f, 0.5f);
            Gizmos.DrawLine(MapToWorld(mapPoints[0]), MapToWorld(mapPoints[^1]));

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(MapToWorld(mapPoints[^1]), 0.4f);

            // Field border, so the play area is visible in the Scene view.
            Gizmos.color = new Color(1f, 1f, 1f, 0.25f);
            var origin = transform.position;
            Gizmos.DrawWireCube(origin + new Vector3(FieldWidth / 2f, FieldHeight / 2f), new Vector3(FieldWidth, FieldHeight));
        }
    }

    /// <summary>A polyline measured by distance: PositionAt(d) is the point d units from the start.</summary>
    public class PathLine
    {
        readonly Vector3[] _points;
        readonly float[] _startDistance;

        public float Length { get; }
        public Vector3 Start => _points[0];
        public Vector3 End => _points[^1];

        /// <summary>Distance from a point to the nearest place on the line.</summary>
        public float DistanceFrom(Vector3 point)
        {
            float best = float.MaxValue;
            for (int i = 1; i < _points.Length; i++)
            {
                Vector3 a = _points[i - 1], ab = _points[i] - a;
                float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(point - a, ab) / ab.sqrMagnitude) : 0f;
                best = Mathf.Min(best, Vector2.Distance(point, a + ab * t));
            }
            return best;
        }

        /// <summary>How far along the line a point on it lies; -1 when the line does not pass it.</summary>
        public float DistanceOf(Vector3 point)
        {
            for (int i = 1; i < _points.Length; i++)
            {
                Vector3 a = _points[i - 1], ab = _points[i] - a;
                float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(point - a, ab) / ab.sqrMagnitude) : 0f;
                if (Vector3.Distance(point, a + ab * t) < 0.05f) return _startDistance[i - 1] + ab.magnitude * t;
            }
            return -1f;
        }

        public PathLine(IReadOnlyList<Vector3> points)
        {
            _points = new Vector3[points.Count];
            _startDistance = new float[points.Count];
            float total = 0f;
            for (int i = 0; i < points.Count; i++)
            {
                _points[i] = points[i];
                if (i > 0) total += Vector3.Distance(points[i - 1], points[i]);
                _startDistance[i] = total;
            }
            Length = total;
        }

        /// <summary>
        /// The first corner after `from` and up to `to` (distances along the line): where it is and whether
        /// the line turns left there, as seen by the walker. False when the line goes straight in between.
        /// </summary>
        public bool FindCorner(float from, float to, out float at, out bool left, out bool half)
        {
            half = false;
            for (int i = 1; i < _points.Length - 1; i++)
            {
                at = _startDistance[i];
                if (at <= from) continue;
                if (at > to) break;
                Vector3 a = _points[i] - _points[i - 1], b = _points[i + 1] - _points[i];
                float side = a.x * b.y - a.y * b.x;
                if (Mathf.Abs(side) < 0.001f) continue; // a point on a straight run
                left = side > 0f;
                half = Vector2.Angle(a, b) < 60f;
                return true;
            }
            at = 0f;
            left = false;
            return false;
        }

        /// <summary>This place is on a 45 degree piece of the road; `left` = it was a left turn that led onto it.</summary>
        public bool SlantAt(float distance, out bool left)
        {
            left = false;
            for (int i = 1; i < _points.Length; i++)
            {
                if (distance >= _startDistance[i] && i < _points.Length - 1) continue;
                Vector3 b = _points[i] - _points[i - 1];
                float across = Mathf.Abs(b.x), along = Mathf.Abs(b.y);
                if (Mathf.Min(across, along) <= 0.5f * Mathf.Max(across, along)) return false;
                Vector3 a = i > 1 ? _points[i - 1] - _points[i - 2] : b;
                left = a.x * b.y - a.y * b.x > 0f;
                return true;
            }
            return false;
        }

        public Vector3 PositionAt(float distance)
        {
            if (distance <= 0f) return Start;
            for (int i = 1; i < _points.Length; i++)
            {
                if (distance <= _startDistance[i])
                {
                    float segment = _startDistance[i] - _startDistance[i - 1];
                    float k = segment > 0f ? (distance - _startDistance[i - 1]) / segment : 1f;
                    return Vector3.Lerp(_points[i - 1], _points[i], k);
                }
            }
            return End;
        }
    }
}
