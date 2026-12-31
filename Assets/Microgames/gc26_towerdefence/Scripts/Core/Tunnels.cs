using System.Collections.Generic;
using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// The destruction of the map: tunnel spots (LevelData.tunnels). A Driller (EnemyData.digSpeed above 0) stops
    /// at the entry of a free spot and digs; every Driller there adds its speed. Cracks grow from it tile by tile
    /// to the exit, then red flowers open on them; when nobody digs any more (killed), the cracks draw back.
    /// When the work is done the flowers blow up here and there and leave an open tunnel until the end of the
    /// level: ground enemies that have not passed its entry take the short way (EnemyPath), and the tower slots on
    /// its way are ruined, their towers sold for the usual price (BuildManager.RuinSlot).
    /// A danger sign blinks over those slots before a wave with a Driller and while one digs.
    /// </summary>
    public class Tunnels : MonoBehaviour
    {
        [SerializeField] LevelFlow level;
        [SerializeField] EnemyPath path;
        [SerializeField] BuildManager build;
        [SerializeField] PlaceholderArt art;
        [SerializeField] FieldCameraFit cameraFit;
        [SerializeField] GameFeel feel;

        [Header("Art (32 pixels per tile)")]
        [Tooltip("Art/Own/32px/Tunnel, drawn downwards: 5 frames of a crack growing through a tile, the crack with " +
                 "flowers, then the open tunnel (2 variants).")]
        [SerializeField] Texture2D tunnelSheet;
        [Tooltip("Art/Own/32px/Foundation_Broken: a slot broken by the boss (48x48, the slot in the middle, " +
                 "the earth around it goes over its edge).")]
        [SerializeField] Texture2D brokenSheet;
        [Tooltip("Art/Own/32px/Sign_Danger: frames side by side, blinking.")]
        [SerializeField] Texture2D signSheet;
        [SerializeField, Min(0.1f)] float signFps = 2f;
        [Tooltip("The flowers' explosions: 64x64 frames (Art/Own/32px/Shot_Cannon), first frame and how many.")]
        [SerializeField] Texture2D burstSheet;
        [SerializeField] Vector2Int burstFrames = new(10, 8);
        [SerializeField, Min(1f)] float burstFps = 14f;
        [Tooltip("The puff of smoke right after the explosion's frames. 0 = none.")]
        [SerializeField, Min(0)] int smokeFrames = 5;

        [Header("Tuning")]
        [Tooltip("Share of the digging time in which the cracks grow; the flowers open in the rest.")]
        [SerializeField, Range(0.1f, 1f)] float crackShare = 0.7f;
        [SerializeField, Min(1)] int burstsPerTile = 4;
        [Tooltip("Smallest and biggest explosion; 1 = the Cannon's, two tiles wide.")]
        [SerializeField] Vector2 burstSize = new(0.3f, 0.55f);
        [Tooltip("How many times faster than digging the cracks draw back when the Driller is gone.")]
        [SerializeField, Min(1f)] float drawBack = 8f;
        [Tooltip("Slots whose center is closer than this to the tunnel's line are ruined, in tiles.")]
        [SerializeField, Min(0f)] float ruinDistance = 0.6f;
        [SerializeField, Min(0f)] float shakeStrength = 0.15f;
        [SerializeField, Min(0f)] float shakeSeconds = 0.4f;

        const float FallDelay = 0.1f; // seconds after the explosions start, when they hide the tiles
        const int Pixels = 32, BrokenPixels = 48;
        const int CrackFrames = 5, FlowerFrame = 5, OpenFrame = 6, OpenVariants = 2, FramesInSheet = 8;
        const int UnderRoad = -1;  // over the grass, under the road: the ends go in under its edge
        const int GroundOrder = 1; // like the slots: over grass and road, under trees, towers and enemies
        public const int SignOrder = 44;  // over everything on the field, under the floating numbers

        class Spot
        {
            public float seconds;   // dug so far
            public bool dug;        // somebody dug it this frame
            public bool active;     // ... or the frame before: a Driller is at work
            public bool open;       // the short way can be used
            public float burstTime; // seconds since it opened
            public bool[] fallen;
            public Vector3 along;   // direction of the tunnel, 1 long
            public GameObject root;
            public SpriteRenderer[] tiles;   // between the two road tiles
            public SpriteRenderer head, tail; // the short pieces that join it to the road
            public SpriteRenderer sign;      // over the Driller
            public readonly List<(int slot, int tile, SpriteRenderer sign)> slots = new(); // on its way
        }

        DigField _field; // the level with several roads

        Spot[] _spots = System.Array.Empty<Spot>();

        public static Tunnels Current { get; private set; }

        /// <summary>At least one tunnel of this level is not open yet.</summary>
        public bool AnyFree
        {
            get
            {
                foreach (var s in _spots) if (!s.open) return true;
                return false;
            }
        }

        /// <summary>At least one tunnel of this level is open.</summary>
        public bool AnyOpen
        {
            get
            {
                foreach (var s in _spots) if (s.open) return true;
                return false;
            }
        }

        /// <summary>A slot in a tunnel without a mine on it (for the hint).</summary>
        public bool FreeMineSpot => build != null && build.HasFreeMineSpot;

        /// <summary>The danger sign's frame at this moment; null without its sheet.</summary>
        public Sprite SignNow
        {
            get
            {
                if (signSheet == null) return null;
                var frames = art.Frames(signSheet, Pixels, Pixels, new Vector2(0.5f, 0.5f), Pixels);
                return frames[Mathf.FloorToInt(Time.time * signFps) % frames.Length];
            }
        }

        public IEnumerable<SpriteRenderer> RoadNear(Vector3 at, float reach) => path.RoadNear(at, reach);

        /// <summary>The crack growing through a tile, drawn downwards, at the end with its flowers; for the Bud, which digs to a tower.</summary>
        public Sprite Crack(float grown, bool flowers) => tunnelSheet == null ? null
            : art.Frames(tunnelSheet, Pixels, Pixels, new Vector2(0.5f, 0.5f), Pixels)[flowers ? FlowerFrame : Mathf.Clamp((int)(grown * CrackFrames), 0, CrackFrames - 1)];

        /// <summary>A tile of an open tunnel, drawn downwards.</summary>
        public Sprite OpenTile(int number) => tunnelSheet == null ? null
            : art.Frames(tunnelSheet, Pixels, Pixels, new Vector2(0.5f, 0.5f), Pixels)[OpenFrame + number % OpenVariants];

        /// <summary>Shot_Cannon, for the Bud's attack: its explosions and, from SmokeStart, the smoke.</summary>
        public Texture2D BurstSheet => burstSheet;
        public int SmokeStart => burstFrames.x + burstFrames.y;

        /// <summary>One explosion on the ground; size 1 = the Cannon's, two tiles wide.</summary>
        public void PlayBurst(Vector3 at, float size)
        {
            if (burstSheet == null) return;
            at.z = path.transform.position.z - 0.5f;
            var frames = art.Frames(burstSheet, 64, 64, new Vector2(0.5f, 0.5f), Pixels);
            art.PlayOnce(frames, burstFrames.x, burstFrames.y, burstFps * Random.Range(0.8f, 1.3f), at, size,
                Random.value < 0.5f, GroundOrder, transform);
            if (smokeFrames > 0) art.PlaySmoke(frames, burstFrames.x + burstFrames.y, smokeFrames, at, size, transform);
        }

        /// <summary>Ruins a slot and shows the crystals paid back for its tower. `wreck` leaves the broken slot to be seen.</summary>
        public void Ruin(int slot, bool wreck)
        {
            if (build == null) return;
            int refund = build.RuinSlot(slot, wreck ? WreckPicture : null, tunnel: !wreck);
            if (refund > 0 && feel != null) feel.ShowGold(refund, build.SlotPosition(slot) + Vector3.up * 0.5f);
        }

        /// <summary>For How to play: a tile of an open tunnel, a slot broken by the boss, the danger sign.</summary>
        public Sprite TunnelPicture => tunnelSheet != null
            ? art.Frames(tunnelSheet, Pixels, Pixels, new Vector2(0.5f, 0.5f), Pixels)[OpenFrame] : null;
        public Sprite WreckPicture => brokenSheet != null
            ? art.Frames(brokenSheet, BrokenPixels, BrokenPixels, new Vector2(0.5f, 0.5f), Pixels)[0] : null;
        public Sprite[] SignFrames => signSheet != null
            ? art.Frames(signSheet, Pixels, Pixels, new Vector2(0.5f, 0.5f), Pixels) : null;

        // The road torn up by the Stump, in halves of a tile; a corner is one whole piece.
        const int BrokenStraight = 2, BrokenCorner = 2, BrokenEnd = 3, BrokenInSheet = 4;
        readonly List<GameObject> _broken = new();
        Texture2D _brokenSheet;
        int _brokenHalves; // how many halves of a tile are torn up

        /// <summary>The road is torn up to where he stands; it happens under him.</summary>
        public void BreakRoad(Texture2D sheet, float distance)
        {
            // The road's points are in the middle of tiles: the first half ends at distance 0.
            int halves = Mathf.FloorToInt(distance * 2f) + 1;
            if (sheet == null || art == null || path == null || halves <= _brokenHalves) return;
            _brokenSheet = sheet;
            _brokenHalves = halves;
            ShowBroken();
        }

        void ShowBroken()
        {
            foreach (var piece in _broken) if (piece != null) Destroy(piece);
            _broken.Clear();
            if (_brokenSheet == null || _brokenHalves == 0) return;
            var line = path.Ground;
            var whole = art.Frames(_brokenSheet, Pixels, Pixels, new Vector2(0.5f, 0.5f), Pixels);
            var halves = art.Frames(_brokenSheet, Pixels, Pixels / 2, new Vector2(0.5f, 0.5f), Pixels);
            // Also the piece of road behind him, where he came out of the forest.
            Vector3 onward = (line.PositionAt(0.3f) - line.Start).normalized;
            Vector3 On(float distance) => distance < 0f ? line.Start + onward * distance : line.PositionAt(distance);
            for (int half = -2 * path.RoadBefore; half < _brokenHalves; half++)
            {
                bool second = (half & 1) == 1;
                int tile = (half - (second ? 1 : 0)) / 2;
                Vector3 at = On(tile), before = at - On(tile - 0.3f), after = On(tile + 0.3f) - at;
                float side = before.x * after.y - before.y * after.x;
                bool corner = Mathf.Abs(side) > 0.01f, last = half == _brokenHalves - 1;
                if (corner && second) { Put(whole[BrokenCorner], at, before, side < 0f); continue; }
                Vector3 along = before.sqrMagnitude > 0.0001f && !second ? before : after;
                int frame = last ? BrokenEnd : corner ? 0 : Mathf.Abs(tile * 7 + 3) % 5 % BrokenStraight;
                Put(halves[(second ? BrokenInSheet : 0) + frame], On(half * 0.5f - 0.25f), along, false);
            }

            void Put(Sprite sprite, Vector3 at, Vector3 along, bool mirrored)
            {
                var piece = art.NewShape("BrokenRoad", sprite, transform, at, 1f, Color.white, GroundOrder);
                piece.transform.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.down, along)); // drawn downwards
                piece.flipX = mirrored;
                _broken.Add(piece.gameObject);
            }
        }

        /// <summary>A Driller is at work right now.</summary>
        public bool Digging
        {
            get
            {
                foreach (var s in _spots) if (s.active) return true;
                return false;
            }
        }

        TunnelSpot[] Data => level != null && level.Data != null && level.Data.tunnels != null
            ? level.Data.tunnels : System.Array.Empty<TunnelSpot>();

        void OnEnable()
        {
            Current = this;
            if (level != null) { level.LevelBegun += Begin; level.LevelClosed += Clear; }
            if (path != null) path.LayoutChanged += Draw;
        }

        void OnDisable()
        {
            if (Current == this) Current = null;
            if (level != null) { level.LevelBegun -= Begin; level.LevelClosed -= Clear; }
            if (path != null) path.LayoutChanged -= Draw;
        }

        void Begin()
        {
            Clear();
            _spots = new Spot[Data.Length];
            for (int i = 0; i < _spots.Length; i++) _spots[i] = new Spot();
            if (_field == null)
            {
                _field = gameObject.AddComponent<DigField>();
                _field.Use(level, this, path, art);
            }
            _field.Begin(level.Data);
            Draw();
        }

        void Clear()
        {
            foreach (var s in _spots) if (s.root != null) Destroy(s.root);
            _spots = System.Array.Empty<Spot>();
            if (_field != null) _field.Clear();
            _brokenHalves = 0;
            ShowBroken();
            if (path != null) path.CloseTunnels();
        }

        /// <summary>
        /// The free spot whose entry a walker meets on `line` between the distances `from` and `to`; -1 = none.
        /// `at` is where the entry lies on the line.
        /// </summary>
        public int FreeEntry(PathLine line, float from, float to, out float at)
        {
            int best = -1;
            at = 0f;
            for (int i = 0; i < _spots.Length && i < Data.Length; i++)
            {
                if (_spots[i].open) continue;
                float d = path.EntryDistance(line, i);
                // A little slack: a Driller standing on the entry must still find it after the screen turned.
                if (d < 0f || d < from - EnemyPath.EntrySlack || d > to) continue;
                if (best >= 0 && d >= at) continue;
                best = i;
                at = d;
            }
            return best;
        }

        /// <summary>`work` more seconds of digging at a spot. Opens the tunnel when it is enough.</summary>
        public void Dig(int spot, float work)
        {
            if (spot < 0 || spot >= _spots.Length || _spots[spot].open) return;
            var s = _spots[spot];
            s.dug = true;
            s.seconds += work * Mathf.Max(0.1f, 1f - LevelPerks.Sum(PerkEffect.DigSlow, null));
            if (s.seconds >= Data[spot].seconds) Open(spot);
        }

        /// <summary>Direction of a tunnel from its entry, 1 long.</summary>
        public Vector3 Direction(int spot) => _spots[spot].along;

        /// <summary>Debug: opens the first free tunnel.</summary>
        public void DebugOpen()
        {
            if (level == null || level.IsOver) return;
            for (int i = 0; i < _spots.Length; i++)
                if (!_spots[i].open) { Open(i); return; }
        }

        /// <summary>The way is free at once; the flowers blow up and the tiles fall in under the explosions (LateUpdate).</summary>
        void Open(int spot)
        {
            var s = _spots[spot];
            s.open = true;
            s.active = false;
            GameSounds.Explosion();
            Burst(s);
            path.OpenTunnel(spot);
            if (cameraFit != null && TowerdefenceSettings.CameraShake)
                cameraFit.Shake(shakeStrength, shakeSeconds);
            Debug.Log($"[{TowerdefenceGame.Id}] tunnel {spot + 1} opened on wave {level.CurrentWave}");
        }

        /// <summary>The flowers blow up all at once: many small explosions, each at a random place on the tunnel.</summary>
        void Burst(Spot s)
        {
            s.burstTime = 0f;
            for (int k = 0; k < s.tiles.Length; k++)
                for (int n = 0; n < burstsPerTile; n++)
                    PlayBurst(s, new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(-0.5f, 0.5f)), k);
        }

        void PlayBurst(Spot s, Vector3 offset, int tile)
        {
            var piece = s.tiles[tile].transform;
            PlayBurst(piece.position + piece.rotation * offset, Random.Range(burstSize.x, burstSize.y));
        }

        /// <summary>A tile of the tunnel falls in, with the slot on it.</summary>
        void FallIn(Spot s, int tile)
        {
            s.fallen[tile] = true;
            foreach (var (slot, on, _) in s.slots)
            {
                if (on == tile) Ruin(slot, wreck: false);
            }
        }

        static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        // After every enemy's Update, so the digging of this frame is known.
        void LateUpdate()
        {
            for (int i = 0; i < _spots.Length && i < Data.Length; i++)
            {
                var s = _spots[i];
                if (s.root == null) continue;
                if (s.open)
                {
                    s.burstTime += Time.deltaTime;
                    for (int k = 0; k < s.tiles.Length; k++)
                        if (!s.fallen[k] && s.burstTime >= FallDelay) FallIn(s, k);
                }
                else
                {
                    s.active = s.dug;
                    if (!s.dug) s.seconds = Mathf.Max(0f, s.seconds - Time.deltaTime * drawBack);
                    s.dug = false;
                }
                Show(s, Mathf.Clamp01(s.seconds / Mathf.Max(0.01f, Data[i].seconds)));
            }
        }

        /// <summary>Sets every piece of a spot to how far it is dug (0..1) or blown up.</summary>
        void Show(Spot s, float dug)
        {
            int count = s.tiles.Length;
            float grown = dug / crackShare * count * CrackFrames;            // in frames, over all tiles
            float flowers = (dug - crackShare) / Mathf.Max(0.01f, 1f - crackShare) * count; // in tiles

            var whole = art.Frames(tunnelSheet, Pixels, Pixels, new Vector2(0.5f, 0.5f), Pixels);
            for (int k = 0; k < count; k++)
            {
                int frame = Frame(k);
                var tile = s.tiles[k];
                tile.enabled = frame >= 0;
                if (frame >= 0) tile.sprite = whole[frame];
                // Cracks run over a slot that is still there; everything else lies under the road's edge.
                bool overSlot = false;
                if (frame < OpenFrame) foreach (var slot in s.slots) overSlot |= slot.tile == k;
                tile.sortingOrder = overSlot ? GroundOrder : UnderRoad;
                var at = tile.transform.position; // same order as the slot: nearer to the camera is on top
                tile.transform.position = new Vector3(at.x, at.y, path.transform.position.z - (overSlot ? 0.1f : 0f));
            }

            // The ends: the last pixel rows of a tile go on over the edge of the first road tile (the Driller's
            // tentacles reach them there), the first rows go on under the road at the exit.
            int first = Frame(0), last = Frame(count - 1);
            s.head.enabled = first >= 0;
            if (first >= 0) s.head.sprite = End(Mathf.Max(first, CrackFrames - 1), 3, 0f);
            s.tail.enabled = last >= CrackFrames - 1;
            if (last >= CrackFrames - 1) s.tail.sprite = End(last, 0, 1f);

            // Signs: over the slots before a wave with a Driller and while one digs, over the Driller while it digs.
            bool warn = !s.open && (s.active || (level.State == LevelState.Build && level.NextWaveDigs && !level.Choosing));
            var now = SignNow;
            s.sign.enabled = s.active;
            s.sign.sprite = now;
            foreach (var (slot, _, sign) in s.slots)
            {
                sign.enabled = warn;
                sign.sprite = now;
                if (warn && build != null) sign.transform.position = build.SlotPosition(slot) + Vector3.up * (build.SlotTop(slot) + 0.4f);
            }

            int Frame(int k)
            {
                if (s.fallen[k]) return OpenFrame + k % OpenVariants;
                if (s.open || flowers > k) return FlowerFrame;
                if (grown <= k * CrackFrames) return -1;
                return Mathf.Min(CrackFrames - 1, Mathf.FloorToInt(grown - k * CrackFrames));
            }
        }

        /// <summary>A quarter of a tile (8 pixel rows; row 0 is the top one), held at its lower (0) or upper (1) edge.</summary>
        Sprite End(int frame, int row, float pivotY) =>
            art.Frames(tunnelSheet, Pixels, Pixels / 4, new Vector2(0.5f, pivotY), Pixels)[row * FramesInSheet + frame];

        /// <summary>Creates the pieces of every spot again (a new attempt, or the screen turned); Show sets how they look.</summary>
        void Draw()
        {
            if (art == null || path == null || tunnelSheet == null) return;
            ShowBroken();
            if (_field != null) _field.Draw();
            for (int i = 0; i < _spots.Length && i < Data.Length; i++)
            {
                var s = _spots[i];
                if (s.root != null) Destroy(s.root);
                s.slots.Clear();
                s.root = new GameObject($"Tunnel {i + 1}");
                s.root.transform.SetParent(transform, false);
                Vector3 a = path.MapToWorld(Data[i].entry), b = path.MapToWorld(Data[i].exit);
                s.along = (b - a).normalized;
                var turn = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.down, s.along)); // drawn downwards

                SpriteRenderer Piece(string name, Vector3 at, int order)
                {
                    var sr = art.NewShape(name, null, s.root.transform, at, 1f, Color.white, order);
                    sr.transform.rotation = turn;
                    sr.enabled = false;
                    return sr;
                }
                // Whole tiles between the road tiles of the entry and the exit.
                s.tiles = new SpriteRenderer[Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, b)) - 1)];
                // The screen can turn in the middle of it: what has fallen in stays so.
                if (s.fallen == null) s.fallen = new bool[s.tiles.Length];
                for (int k = 0; k < s.tiles.Length; k++) s.tiles[k] = Piece("Tile", a + s.along * (k + 1), UnderRoad);
                s.head = Piece("Head", a + s.along * 0.5f, GroundOrder);
                s.tail = Piece("Tail", b - s.along * 0.5f, UnderRoad);

                s.sign = art.NewShape("Sign", null, s.root.transform, a + Vector3.up, 1f, Color.white, SignOrder);
                s.sign.enabled = false;
                var slots = level.Data.slots;
                for (int j = 0; slots != null && j < slots.Length; j++)
                {
                    if (DistanceToSegment(slots[j], Data[i].entry, Data[i].exit) > ruinDistance) continue;
                    int tile = Mathf.RoundToInt(Vector3.Dot(path.MapToWorld(slots[j]) - a, s.along)) - 1;
                    var sign = art.NewShape("SlotSign", null, s.root.transform, path.MapToWorld(slots[j]), 1f, Color.white, SignOrder);
                    sign.enabled = false;
                    s.slots.Add((j, Mathf.Clamp(tile, 0, s.tiles.Length - 1), sign));
                }
            }
        }
    }
}
