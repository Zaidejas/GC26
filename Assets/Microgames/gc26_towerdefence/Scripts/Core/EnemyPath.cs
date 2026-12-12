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

        void LateUpdate()
        {
            UpdateRouteHint();
            // Own grass: each tile steps its frames at grassFps, shifted by its own phase,
            // so flowers do not all move at the same moment.
            foreach (var (renderer, frames, phase) in _grassTiles)
                if (renderer != null && frames.Length > 1)
                    renderer.sprite = frames[Mathf.FloorToInt(Time.time * grassFps + phase) % frames.Length];

            if (_castle == null) return;
            if (_baseFrames != null) _castle.sprite = _baseFrames[BaseFrame()];
            if (_castleFlash <= 0f) return;
            _castleFlash = Mathf.Max(0f, _castleFlash - Time.deltaTime * 3f);
            // Drawn base flashes towards red from white; the grey square from its grey.
            Color normal = _baseFrames != null ? Color.white : CastleColor;
            _castle.color = Color.Lerp(normal, new Color(1f, 0.3f, 0.3f), _castleFlash);
        }
        readonly List<GameObject> _roadView = new();

        PathLine _ground;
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

        void Update()
        {
            // Rebuild when the screen turns or the level's points were edited.
            bool vertical = WantVertical();
            int hash = LayoutHash();
            if (vertical == IsVertical && hash == _layoutHash) return;
            IsVertical = vertical;
            _layoutHash = hash;
            _ground = null;
            _air = null;
            DrawRoad();
            LayoutChanged?.Invoke();
        }

        /// <summary>
        /// Between waves, after Route Delay seconds without the next wave called, dots march along the road
        /// (big, small, small...) and fade in; they go as soon as the wave starts.
        /// </summary>
        void UpdateRouteHint()
        {
            bool can = routeSheet != null && art != null && level != null && mapPoints != null && mapPoints.Length >= 2;
            bool waiting = can && level.State == LevelState.Build;
            if (waiting) _buildTime += Time.deltaTime;
            // Half a second in after the wait, half a second out when the wave starts (the dots keep moving).
            float target = waiting && _buildTime >= routeDelay ? 1f : 0f;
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
            for (int k = 0; k < _routeDots.Count; k++)
            {
                var dot = _routeDots[k];
                float d = k * routeSpacing + part;
                // Fade out over the last tiles of the road, so the dots do not run over the base.
                float end = routeEndFade > 0f ? Mathf.Clamp01((line.Length - d) / routeEndFade) : 1f;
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
            if (forestDepth > 0 && runs.Count > 0 && runs[0].Count >= 2 && runs[0][0].frame < 0)
            {
                var first = runs[0];
                var outward = first[0].cell - first[1].cell;
                for (int k = 0; k < forestDepth + 1; k++) first.Insert(0, new RoadCell(first[0].cell + outward));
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

            int edge = forestDepth;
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

        /// <summary>Brown bands along the road and a grey square for the castle (placeholder art).</summary>
        void DrawRoad()
        {
            foreach (var go in _roadView) if (go != null) Destroy(go);
            _roadView.Clear();
            if (art == null || mapPoints == null || mapPoints.Length < 2) return;

            _grass = null;
            _grassTiles.Clear();
            if (!DrawOwnGrass() && grassTile != null)
            {
                var grass = art.NewShape("Grass", grassTile, transform,
                    transform.position + new Vector3(FieldWidth / 2f, FieldHeight / 2f), 1f, tileTint, -10);
                grass.drawMode = SpriteDrawMode.Tiled;
                grass.size = new Vector2(FieldWidth, FieldHeight);
                _grass = grass;
                _roadView.Add(grass.gameObject);
            }

            var tiled = DrawOwnRoad();
            for (int i = 0; i < mapPoints.Length - 1; i++)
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
            Texture2D sheet = level != null && level.Data != null && level.Data.baseSheet != null ? level.Data.baseSheet : baseSheet;
            _baseFrames = sheet != null
                ? art.Frames(sheet, baseFrameSize, baseFrameSize, new Vector2(0.5f, 0.5f), basePixelsPerTile)
                : null;
            // A road that runs off the field (levels 1 and 2) leads to a base far away: nothing is drawn for it.
            _castle = null;
            Vector2 end = mapPoints[^1];
            if (end.x >= 0f && end.x <= Columns && end.y >= 0f && end.y <= Rows)
            {
                var castle = _baseFrames != null
                    ? art.NewShape("Base", _baseFrames[0], transform, MapToWorld(end), 1f, Color.white, 3)
                    : art.NewShape("Castle", art.Square, transform, MapToWorld(end), 1.1f, CastleColor, 3);
                _castle = castle;
                _roadView.Add(castle.gameObject);
            }
            DrawDecor();
        }

        /// <summary>
        /// Trees and stones on free field tiles, lantern posts right of the road, thick forest around the field.
        /// Free = off the road, away from tower slots and the castle; trees also keep off the tile under the road,
        /// as they grow up into it. Fixed per level (seeded by its name), so a restart looks the same.
        /// </summary>
        const int LanternOrder = 15; // ground enemies 10, flying 20 (EnemyUnit)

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
                    if (UnderTower(c, true) || Vector3.Distance(c, castle) < 1.5f) continue;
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
                bool inField = x >= 0 && x < Columns && y >= 0 && y < Rows;
                double roll = random.NextDouble();
                if (taken.Contains(cell) || RoadDistance(c) < 0.8f) continue;
                bool treeFits = RoadDistance(c + Vector3.up) >= 0.8f && !UnderTower(c, true) &&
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
                         !UnderTower(c, false) && Vector3.Distance(c, castle) > 0.9f)
                    Put(frames[stoneFrame], c + new Vector3(Jitter(0.2f), -0.3f + Jitter(0.15f)));
            }
        }

        bool WantVertical() => allowVertical && Screen.height > Screen.width;

        public PathLine Ground => _ground ??= Build(false);
        public PathLine Air => _air ??= Build(true);

        /// <summary>The line an enemy follows: straight for flyers, the road for everyone else.</summary>
        public PathLine For(bool flying) => flying ? Air : Ground;

        /// <summary>Castle position in world space.</summary>
        public Vector3 CastlePosition => Ground.End;

        /// <summary>Where a leak shows: the castle, or the last field tile when the road leads off the field.</summary>
        public Vector3 LeakPosition => mapPoints == null || mapPoints.Length == 0 ? CastlePosition : MapToWorld(new Vector2(
            Mathf.Clamp(mapPoints[^1].x, 0.5f, Columns - 0.5f), Mathf.Clamp(mapPoints[^1].y, 0.5f, Rows - 0.5f)));

        /// <summary>Prototype map coordinates (y down) to world space (y up), relative to this object.</summary>
        public Vector3 MapToWorld(Vector2 map) => transform.position + (IsVertical
            ? new Vector3(Rows - map.y, Columns - map.x, 0f)  // turned: map x runs down the screen
            : new Vector3(map.x, Rows - map.y, 0f));

        PathLine Build(bool straight)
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
                foreach (var p in mapPoints)
                    world.Add(MapToWorld(p));
            }
            return new PathLine(world);
        }

        void OnValidate()
        {
            // Rebuild after the points are edited in the Inspector.
            _ground = null;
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
