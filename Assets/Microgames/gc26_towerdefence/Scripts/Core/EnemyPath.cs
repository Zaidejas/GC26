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

        /// <summary>Flashes the castle red for a moment (an enemy got in).</summary>
        public void FlashCastle() => _castleFlash = 1f;

        void LateUpdate()
        {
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
            return true;
        }

        /// <summary>
        /// Own road tiles on every grid cell the road passes through, for runs of segments that go straight along
        /// the grid between tile centers. Straight tiles turn with the road, corners turn to join their two sides.
        /// Returns the segments drawn this way; the others (diagonals, points off the grid) keep the old band.
        /// </summary>
        HashSet<int> DrawOwnRoad()
        {
            var done = new HashSet<int>();
            if (roadSheet == null || mapPoints == null) return done;
            var frames = Sheet(roadSheet);
            if (frames.Length == 0) return done;

            static bool OnGrid(float v) => Mathf.Abs(Mathf.Repeat(v, 1f) - 0.5f) < 0.01f;
            static Vector2Int CellOf(Vector2 p) => new(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
            var runs = new List<List<Vector2Int>>();
            List<Vector2Int> run = null;
            for (int i = 0; i < mapPoints.Length - 1; i++)
            {
                Vector2 a = mapPoints[i], b = mapPoints[i + 1];
                bool fits = OnGrid(a.x) && OnGrid(a.y) && OnGrid(b.x) && OnGrid(b.y) && (Mathf.Approximately(a.x, b.x) || Mathf.Approximately(a.y, b.y));
                if (!fits) { run = null; continue; }
                done.Add(i);
                Vector2Int from = CellOf(a), to = CellOf(b);
                if (run == null) { run = new List<Vector2Int> { from }; runs.Add(run); }
                var step = new Vector2Int(System.Math.Sign(to.x - from.x), System.Math.Sign(to.y - from.y));
                for (var c = from; c != to;) { c += step; run.Add(c); }
            }

            // Same seed idea as the grass, other start number, so the road looks the same every time.
            int seed = 29;
            if (level != null && level.Data != null)
                foreach (char ch in level.Data.name) seed = seed * 31 + ch;
            var random = new System.Random(seed);
            Sprite Pick(Vector2Int range) =>
                frames[Mathf.Clamp(range.x + random.Next(Mathf.Max(1, range.y)), 0, frames.Length - 1)];

            foreach (var cells in runs)
            {
                if (cells.Count < 2) continue;
                for (int k = 0; k < cells.Count; k++)
                {
                    var cell = cells[k];
                    if (cell.x < 0 || cell.x >= Columns || cell.y < 0 || cell.y >= Rows) continue;
                    // Neighbours along the road; the ends continue straight (into the edge, or under the castle).
                    var prev = k > 0 ? cells[k - 1] : cell - (cells[1] - cells[0]);
                    var next = k < cells.Count - 1 ? cells[k + 1] : cell + (cell - cells[k - 1]);
                    Vector3 here = CellCenter(cell);
                    Vector2Int a = WorldDir(CellCenter(prev) - here), b = WorldDir(CellCenter(next) - here);

                    Sprite sprite;
                    float angle;
                    if (a == -b)
                    {
                        sprite = Pick(roadStraightFrames);
                        angle = (a.x != 0 ? 90f : 0f) + (random.Next(2) == 0 ? 0f : 180f); // drawn top to bottom
                    }
                    else
                    {
                        sprite = Pick(roadCornerFrames);
                        angle = CornerAngle(a, b);
                    }
                    var tile = art.NewShape("Road", sprite, transform, here, 1f, grassTint, 0);
                    tile.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                    _roadView.Add(tile.gameObject);
                }
            }
            return done;
        }

        Vector3 CellCenter(Vector2Int cell) => MapToWorld(new Vector2(cell.x + 0.5f, cell.y + 0.5f));

        static Vector2Int WorldDir(Vector3 d) =>
            Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2Int(d.x > 0 ? 1 : -1, 0) : new Vector2Int(0, d.y > 0 ? 1 : -1);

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
            var castle = _baseFrames != null
                ? art.NewShape("Base", _baseFrames[0], transform, MapToWorld(mapPoints[^1]), 1f, Color.white, 3)
                : art.NewShape("Castle", art.Square, transform, MapToWorld(mapPoints[^1]), 1.1f, CastleColor, 3);
            _castle = castle;
            _roadView.Add(castle.gameObject);
        }

        bool WantVertical() => allowVertical && Screen.height > Screen.width;

        public PathLine Ground => _ground ??= Build(false);
        public PathLine Air => _air ??= Build(true);

        /// <summary>The line an enemy follows: straight for flyers, the road for everyone else.</summary>
        public PathLine For(bool flying) => flying ? Air : Ground;

        /// <summary>Castle position in world space.</summary>
        public Vector3 CastlePosition => Ground.End;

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
