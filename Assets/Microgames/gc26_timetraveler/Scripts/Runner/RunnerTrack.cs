using System.Collections.Generic;
using UnityEngine;

namespace GC26.Timetraveler
{
    /// <summary>
    /// Greybox track for the endless test run. Builds obstacle patterns ahead of the camera and
    /// removes them behind it. New obstacle types unlock with distance, so each mechanic is met alone first:
    ///   0 m+   rock (jump), small gap, log (slide)
    ///   40+    steps, floating ledge, tall wall (double jump)
    ///   70+    world-only pieces: bridge over a wide gap, a wall that exists in one timeline, split path
    ///   110+   moving: bobbing blade, flyer, falling boulders, crusher (slide always works; time slow helps)
    /// Ground at the same height is merged into one long box, so the traveler never catches on seams.
    /// Later replaced by hand-made chunk prefabs with Tilemaps (see the GDD).
    /// </summary>
    public class RunnerTrack : MonoBehaviour
    {
        const float GroundDepth = 30f;
        const float MaxGroundY = 7.5f;
        const float StepHeight = 2.5f;
        const float SafeStartLength = 40f;
        /// <summary>Hazard hitboxes are this much smaller than their drawing on every side,
        /// so touching the very edge of a red block does not kill.</summary>
        const float HazardInset = 0.2f;
        // Bottom of everything you slide under (logs, flyer, lowest blade / crusher): above the sliding traveler
        // (1.2 high), below the standing one (3).
        const float LowBottom = 2.0f;

        // Distances (units from the start) where obstacle groups unlock.
        const float UnlockMedium = 40f / MetersPerUnit;
        const float UnlockWorlds = 70f / MetersPerUnit;
        const float UnlockMoving = 110f / MetersPerUnit;
        const float MetersPerUnit = RunnerSession.MetersPerUnit;

        public float KillY => -12f;
        public float StartX => 0f;
        /// <summary>X of the finish line once it is built (levels only); +infinity in endless mode.</summary>
        public float FinishX { get; private set; } = float.PositiveInfinity;

        const float CoinSize = 0.75f;

        // World pieces use the world's colour (same as the traveler in that world).
        // Solids are full colour; world walls are a darker shade of it.
        static Color SolidColor(RunnerWorld w) => RunnerWorldState.ColorOf(w);
        static Color WallColor(RunnerWorld w) => RunnerWorldState.ColorOf(w) * new Color(0.75f, 0.75f, 0.75f, 1f);

        /// <summary>First time each obstacle type appears in a run, a hint is shown before it.</summary>
        readonly List<(string key, float x, string text)> _hints = new List<(string, float, string)>();
        readonly HashSet<string> _taught = new HashSet<string>();

        RunnerShapes _shapes;
        RunnerWorldState _worlds;
        Transform _target;
        System.Random _rng;
        float _cursorX;
        float _groundY;
        Transform _openGround;          // last ground box, extended while the height stays the same
        float _openGroundStartX;
        float _groundEndX, _groundEndY;  // where the ground built so far ends: a gap is everything up to the next box
        string _lastPattern;
        int _tier = -1;                 // levels: obstacle groups 0..tier; endless (-1): unlocked by distance
        float _density = 1f;            // levels: < 1 = less ground between patterns
        bool _hard;                     // levels: triple and mixed combos
        int _era;                       // timeline: 0 dinosaurs, 1 exploration (islands, gaps), 2 renaissance (machines)
        int _patternCount;              // every few patterns a calm "breather" with a coin wave
        float _plannedCheckpointX = float.PositiveInfinity;
        bool _checkpointBuilt;

        /// <summary>Levels: where a death sends you back to (half way). +infinity until built / in endless.</summary>
        public float CheckpointX { get; private set; } = float.PositiveInfinity;
        public float CheckpointGroundY { get; private set; }
        /// <summary>Levels: checkpoint distance in metres (for the progress bar), 0 in endless.</summary>
        public float CheckpointMeters { get; private set; }
        float _plannedFinishX = float.PositiveInfinity;
        bool _finishBuilt;

        // ---- boss level (1-5): normal run, then a chase with the boss behind, then endless tiers for the fight ----
        bool _boss;
        /// <summary>Boss level: the chase starts here (also the checkpoint). +infinity otherwise.</summary>
        public float ChaseStartX { get; private set; } = float.PositiveInfinity;
        /// <summary>Boss level: the fight starts here (the decks begin a little further). +infinity until built.</summary>
        public float ArenaX { get; private set; } = float.PositiveInfinity;
        public float ArenaGroundY { get; private set; }
        public bool HasBoss => _boss;
        /// <summary>Set by the session: heavy moving traps shake its camera.</summary>
        public RunnerCamera Shaker { get; set; }
        /// <summary>Dev hotkeys: build only this pattern (with the usual breathers); null = the normal mix.</summary>
        internal string DevPattern { get; set; }
        readonly List<Transform> _pieces = new List<Transform>();
        /// <summary>Tests: every live track piece (ground, hazards, coins...).</summary>
        internal IReadOnlyList<Transform> Pieces => _pieces;
        // Pieces (solids and hazards) that exist in only one world, for the world-switch safety check.
        readonly List<RunnerWorldMember> _worldPieces = new List<RunnerWorldMember>();

        delegate void Pattern();

        /// <param name="tier">Levels: which obstacle groups appear (0 basic, 1 +steps/ledge/wall, 2 +worlds, 3 +moving).
        /// -1 = endless: groups unlock with distance.</param>
        /// <param name="finishMeters">Levels: distance of the finish line; 0 = endless.</param>
        public void Build(RunnerShapes shapes, RunnerWorldState worlds, Transform target, int seed,
            int tier = -1, float finishMeters = 0f, float density = 1f, bool hard = false, int era = 0, bool boss = false)
        {
            _era = era;
            _boss = boss && finishMeters > 0f;
            ArenaX = float.PositiveInfinity;
            _shapes = shapes;
            _worlds = worlds;
            _target = target;
            Clear();
            _rng = new System.Random(seed);
            _hints.Clear();
            _taught.Clear();
            _cursorX = _groundEndX = StartX - 20f;
            _groundY = 0f;
            _lastPattern = null;
            _tier = tier;
            _density = density;
            _hard = hard;
            _patternCount = 0;
            _checkpointBuilt = false;
            CheckpointX = float.PositiveInfinity;
            // Boss level: the checkpoint is where the chase begins, so a death in the chase does not cost the whole level.
            CheckpointMeters = finishMeters > 0f ? finishMeters * (_boss ? 0.7f : 0.5f) : 0f;
            _plannedCheckpointX = finishMeters > 0f ? StartX + CheckpointMeters / MetersPerUnit : float.PositiveInfinity;
            ChaseStartX = _boss ? _plannedCheckpointX : float.PositiveInfinity;
            _finishBuilt = false;
            FinishX = float.PositiveInfinity;
            _plannedFinishX = finishMeters > 0f ? StartX + finishMeters / MetersPerUnit : float.PositiveInfinity;
            Flat(SafeStartLength);
        }

        public void Extend(float untilX)
        {
            while (_cursorX < untilX)
            {
                if (!_checkpointBuilt && _cursorX >= _plannedCheckpointX) BuildCheckpoint();
                else if (_cursorX < _plannedFinishX)
                {
                    if (_boss && _cursorX >= ChaseStartX) AddChasePattern();
                    else AddPattern();
                }
                else if (!_finishBuilt)
                {
                    if (_boss) BuildArena();
                    else BuildFinish();
                }
                else if (_boss) ExtendArena();
                else Flat(20f);
            }
        }

        public void Trim(float behindX)
        {
            for (var i = _pieces.Count - 1; i >= 0; i--)
            {
                var piece = _pieces[i];
                if (piece == null) { _pieces.RemoveAt(i); continue; }
                if (piece == _openGround) continue;
                var right = piece.position.x + Mathf.Abs(piece.localScale.x) / 2f;
                if (right < behindX)
                {
                    var member = piece.GetComponent<RunnerWorldMember>();
                    if (member != null) _worldPieces.Remove(member);
                    Destroy(piece.gameObject);
                    _pieces.RemoveAt(i);
                }
            }
        }

        /// <summary>True if a piece (solid or hazard) that only exists in <paramref name="world"/> overlaps the box.
        /// Used to refuse a world switch that would put the traveler inside a wall (instead of killing him).</summary>
        public bool SolidOverlaps(Bounds box, RunnerWorld world)
        {
            foreach (var member in _worldPieces)
            {
                if (member == null || member.World != world) continue;
                var t = member.transform;
                var b = new Bounds(t.position, new Vector3(Mathf.Abs(t.localScale.x), Mathf.Abs(t.localScale.y), 1f));
                if (b.Intersects(box)) return true;
            }
            return false;
        }

        /// <summary>The hint for the next taught obstacle, if the traveler is approaching it.</summary>
        public string HintFor(float travelerX) => CurrentHint(travelerX, out _, out var text, out _) ? text : null;

        /// <summary>The hint the traveler is approaching: its key (obstacle type), text and how far ahead it is.</summary>
        public bool CurrentHint(float travelerX, out string key, out string text, out float ahead)
        {
            foreach (var (k, x, t) in _hints)
            {
                ahead = x - travelerX;
                if (ahead > -1f && ahead < 18f)
                {
                    key = k;
                    text = t;
                    return true;
                }
            }
            key = text = null;
            ahead = 0f;
            return false;
        }

        /// <summary>Adds a hint at the current build position, once per obstacle type per run. Three words at most.</summary>
        void Teach(string key, string text)
        {
            if (!_taught.Add(key)) return;
            _hints.Add((key, _cursorX, text));
        }

        static string Name(RunnerWorld w) => RunnerWorldState.NameOf(w);
        static string Other(RunnerWorld w) => RunnerWorldState.NameOf(w == RunnerWorld.Past ? RunnerWorld.Future : RunnerWorld.Past);

        void Clear()
        {
            foreach (var piece in _pieces)
                if (piece != null) Destroy(piece.gameObject);
            _pieces.Clear();
            _worldPieces.Clear();
            _openGround = null;
        }

        float Distance => _cursorX - StartX;
        float Range(float min, float max) => min + (float)_rng.NextDouble() * (max - min);
        bool Coin() => _rng.NextDouble() < 0.5;
        RunnerWorld RandomWorld() => Coin() ? RunnerWorld.Past : RunnerWorld.Future;

        /// <summary>Levels unlock groups by tier; endless unlocks them by distance.</summary>
        bool Unlocked(int group, float endlessDistance) =>
            _tier >= 0 ? _tier >= group : Distance > endlessDistance;

        void AddPattern()
        {
            // Rhythm: a burst of obstacles, then a short calm stretch with a coin wave to breathe and collect.
            _patternCount++;
            if (_patternCount % 6 == 0)
            {
                Breather();
                return;
            }
            if (DevPattern != null && DevBuild(DevPattern))
            {
                Ground(Mathf.Max(2f, Range(3f, 5f) * _density));
                return;
            }

            // Weighted list of what is unlocked at this distance.
            // In a level, the level's newest group is featured and plain flat ground is gone after level 1.
            var options = new List<(string name, Pattern build, float weight)>
            {
                ("rock", Rock, 2f),
                ("gap", () => Gap(Range(3f, 4.5f)), 1.6f),
                ("log", Log, 1.6f),
            };
            if (_tier <= 0) options.Add(("flat", () => Flat(Range(6f, 9f)), 0.5f));
            if (Unlocked(1, UnlockMedium))
            {
                options.Add(("stepup", StepUp, 1f));
                options.Add(("stepdown", StepDown, 1f));
                options.Add(("ledge", Ledge, 1f));
                options.Add(("tallwall", TallWall, 1.2f));
                // Combos: two basic obstacles back to back (12 units apart: enough even at top speed).
                options.Add(("rockrock", RockRock, 1.1f));
                options.Add(("rocklog", RockLog, 1.1f));
                options.Add(("gaprock", GapRock, 1f));
                options.Add(("logrock", LogRock, 1f));
                options.Add(("stairs", Stairs, 0.9f));
                options.Add(("spring", SpringWall, 0.9f));
                options.Add(("tunnel", Tunnel, 1f));
                options.Add(("tiers", Tiers, 1f));
                options.Add(("portal", Portal, 0.8f));
            }
            if (_hard)
            {
                options.Add(("rock3", RockRockRock, 1.2f));
                options.Add(("worldwallrock", WorldWallRock, 1.2f));
                options.Add(("rocklogrock", RockLogRock, 1f));
            }
            if (Unlocked(2, UnlockWorlds))
            {
                options.Add(("worldbridge", WorldBridge, 1.6f));
                options.Add(("worldwall", WorldWall, 1.6f));
                options.Add(("worldsplit", WorldSplit, 1.2f));
            }
            if (Unlocked(3, UnlockMoving))
            {
                options.Add(("blade", Blade, 1.3f));
                options.Add(("flyer", Flyer, 1.3f));
                options.Add(("boulders", Boulders, 1.1f));
                options.Add(("crusher", Crusher, 1.1f));
                if (_era == 0) options.Add(("ptero", Ptero, 1.2f));
            }

            // Each later timeline has its own flavour: new patterns and its own favourites.
            if (_era == 1 && _tier >= 1)
            {
                options.Add(("islands", Islands, 1.6f));
                options.Add(("shipdeck", ShipDeck, 1.2f));
            }
            if (_era == 2 && _tier >= 3)
            {
                options.Add(("gears", Gears, 1.4f));
                options.Add(("press", PressRow, 1.1f));
            }

            for (var i = 0; i < options.Count; i++)
            {
                var weight = options[i].weight * EraWeight(options[i].name);
                if (_era == 0 && _tier >= 1 && GroupOf(options[i].name) == _tier) weight *= 1.6f;
                options[i] = (options[i].name, options[i].build, weight);
            }

            float total = 0f;
            foreach (var o in options) if (o.name != _lastPattern) total += o.weight;
            var roll = (float)_rng.NextDouble() * total;
            foreach (var o in options)
            {
                if (o.name == _lastPattern) continue;
                roll -= o.weight;
                if (roll > 0f) continue;
                _lastPattern = o.name;
                o.build();
                // Breathing room between patterns, shrinking as the run goes on, sometimes with coins.
                var tighten = Mathf.Lerp(1f, 0.6f, Mathf.Clamp01(Distance / 600f));
                var rest = Range(2f, 4.5f) * tighten * _density;
                if (rest > 3f && Coin()) CoinRow(_cursorX + 0.5f, _groundY + 1.5f, 3, 1.3f);
                Ground(Mathf.Max(1.5f, rest));   // every pattern already starts and ends with its own run-up
                return;
            }
        }

        // ---------- basic patterns ----------

        void Flat(float length) => Ground(Mathf.Max(3f, length));

        void Gap(float width)
        {
            Flat(5f);
            Teach("gap", "Jump the gap!");
            CoinArc(_cursorX + width / 2f, _groundY);
            _cursorX += width;
            _openGround = null;
            Flat(7f);
        }

        void Rock()
        {
            Flat(4f);
            Teach("rock", "Jump over it!");
            Hazard("TrackRock", _cursorX, _groundY, 1.5f, 1.5f, TimetravelerArt.Rock);
            CoinArc(_cursorX + 0.75f, _groundY);
            Flat(6f);
        }

        void Log()
        {
            // Overhead log: standing (3 units) hits it, sliding (1.2 units) passes under.
            Flat(4f);
            Teach("log", "Slide under it!");
            Hazard("TrackLog", _cursorX, _groundY + LowBottom, 2.5f, 14f, TimetravelerArt.Log);
            CoinRow(_cursorX - 1f, _groundY + 0.6f, 4, 1.2f);   // low coins reward the slide
            Flat(6f);
        }

        static int GroupOf(string pattern)
        {
            switch (pattern)
            {
                case "stepup": case "stepdown": case "ledge": case "tallwall":
                case "rockrock": case "rocklog": case "gaprock": case "logrock": case "stairs":
                case "spring": case "tunnel": case "tiers": case "portal": return 1;
                case "worldbridge": case "worldwall": case "worldsplit": case "worldwallrock": return 2;
                case "blade": case "flyer": case "boulders": case "crusher": case "ptero": return 3;
                default: return 0;
            }
        }

        // ---------- combos ----------

        const float ComboGap = 12f;

        void RockRock()
        {
            Flat(4f);
            Teach("rockrock", "Jump, jump again!");
            Hazard("TrackRock", _cursorX, _groundY, 1.5f, 1.5f, TimetravelerArt.Rock);
            CoinArc(_cursorX + 0.75f, _groundY);
            Flat(ComboGap);
            Hazard("TrackRock", _cursorX, _groundY, 1.5f, 1.5f, TimetravelerArt.Rock);
            CoinArc(_cursorX + 0.75f, _groundY);
            Flat(6f);
        }

        void RockLog()
        {
            Flat(4f);
            Teach("rocklog", "Jump, then slide!");
            Hazard("TrackRock", _cursorX, _groundY, 1.5f, 1.5f, TimetravelerArt.Rock);
            Flat(ComboGap);
            Hazard("TrackLog", _cursorX, _groundY + LowBottom, 2.5f, 14f, TimetravelerArt.Log);
            CoinRow(_cursorX - 1f, _groundY + 0.6f, 4, 1.2f);
            Flat(6f);
        }

        void LogRock()
        {
            // Slide under, stand up, jump: jumping is allowed as soon as nothing is overhead.
            Flat(4f);
            Teach("logrock", "Slide, then jump!");
            Hazard("TrackLog", _cursorX, _groundY + LowBottom, 2.5f, 14f, TimetravelerArt.Log);
            CoinRow(_cursorX - 1f, _groundY + 0.6f, 4, 1.2f);
            Flat(ComboGap + 2.5f);
            Hazard("TrackRock", _cursorX, _groundY, 1.5f, 1.5f, TimetravelerArt.Rock);
            CoinArc(_cursorX + 0.75f, _groundY);
            Flat(6f);
        }

        float EraWeight(string pattern)
        {
            if (_era == 1)
                switch (pattern)
                {
                    case "gap": case "gaprock": return 2f;
                    case "worldbridge": case "ledge": return 1.6f;
                    case "stairs": case "stepup": case "stepdown": return 1.3f;
                    case "log": case "crusher": case "boulders": return 0.6f;
                }
            if (_era == 2)
                switch (pattern)
                {
                    case "blade": case "crusher": return 1.8f;
                    case "flyer": case "worldwall": case "rocklogrock": return 1.4f;
                    case "gap": case "islands": return 0.7f;
                }
            return 1f;
        }

        /// <summary>Dev hotkeys: build a pattern by name, whether or not this level unlocks it.</summary>
        bool DevBuild(string pattern)
        {
            switch (pattern)
            {
                case "tiers": Tiers(); break;
                case "portal": Portal(); break;
                case "spring": SpringWall(); break;
                case "tunnel": Tunnel(); break;
                case "ptero": Ptero(); break;
                case "gears": Gears(); break;
                case "rocklog": RockLog(); break;
                case "worldwall": WorldWall(); break;
                case "boulders": Boulders(); break;
                default: return false;
            }
            return true;
        }

        // ---------- more obstacles ----------

        /// <summary>A spring pad in front of a wall far too high to jump: the spring throws you over it.</summary>
        void SpringWall()
        {
            // Long run-up: a jump over whatever came before must land before the pad, not past it.
            Flat(12f);
            Teach("spring", "Run onto it!");
            var pad = _shapes.Box(transform, "TrackSpring", _cursorX, _groundY, 2f, 0.6f, SpringColor, isTrigger: true,
                sortingOrder: 1, slot: TimetravelerArt.Spring);
            pad.AddComponent<RunnerSpring>().height = SpringHeight;
            _pieces.Add(pad.transform);
            // Coins up the flight path.
            for (var i = 0; i < 4; i++) CoinAt(_cursorX + 2f + i * 1.6f, _groundY + 10f + i * 2.5f);   // above the wall's top (12)
            Flat(5.5f);
            // Too high for a double jump (6.5 + 5 = 11.5); the spring flight peaks around 16-17
            // and is still above 14 where it crosses the wall, at any speed (checked by the bot tests).
            Hazard("TrackGiantWall", _cursorX, _groundY, 1.5f, 12f, TimetravelerArt.GiantWall);
            // The spring flight lands 8 (slow) to 16 (fast) units after the pad: clear ground.
            Flat(16f);
        }

        /// <summary>A long low tunnel: hold the slide all the way through, coins inside.</summary>
        void Tunnel()
        {
            Flat(4f);
            Teach("tunnel", "Slide through!");
            var length = Range(9f, 13f);
            Hazard("TrackTunnel", _cursorX, _groundY + LowBottom, length, 14f, TimetravelerArt.Tunnel, tile: true);
            CoinRow(_cursorX + 1f, _groundY + 0.8f, Mathf.FloorToInt(length / 1.5f), 1.5f);
            Flat(length + 6f);
        }

        /// <summary>Dinosaurs: a pterodactyl dives from the sky down to head height: slide under it.</summary>
        void Ptero()
        {
            Flat(22f);
            Teach("ptero", "Slide under it!");
            var ptero = Hazard("TrackPtero", _cursorX, _groundY + 9f, 2.4f, 1.2f, TimetravelerArt.Flyer);
            var mover = AddMover(ptero, RunnerMover.Mode.Swoop, low: _groundY + LowBottom + 0.6f, high: _groundY + 9.6f, period: 0.8f);
            mover.speed = 6f;
            mover.triggerDistance = 26f;
            Flat(6f);
        }

        /// <summary>
        /// Two floors for a while: rocks on the ground, a long deck up high with coins (and one rock).
        /// A double jump gets her up (a single one does not reach), swipe down drops her back through it.
        /// The ground way alone always works.
        /// </summary>
        void Tiers()
        {
            Flat(8f);
            Teach("tiers", "Double jump up!");
            var start = _cursorX;
            var length = Range(36f, 46f);
            const float deckBottom = 7f;            // single jump: feet reach 6.5, so only a double jump lands on it
            var deckTop = _groundY + deckBottom + 1f;
            OneWayPlatform(start + 4f, _groundY + deckBottom, length, RunnerShapes.LedgeColor);
            CoinRow(start + 6f, deckTop + 1.5f, Mathf.FloorToInt(length * 0.45f / 1.6f), 1.6f);
            Hazard("TrackRock", start + 4f + length * 0.72f, deckTop, 1.5f, 1.5f, TimetravelerArt.Rock);
            CoinArc(start + 4f + length * 0.72f + 0.75f, deckTop);
            for (var x = start + 10f; x < start + length - 2f; x += Range(13f, 16f))
            {
                Hazard("TrackRock", x, _groundY, 1.5f, 1.5f, TimetravelerArt.Rock);   // no coin arc: it would reach the deck
            }
            Flat(length + 12f);
        }

        /// <summary>
        /// A time portal in front of a wall nobody can jump, with a pit behind it: run in, come out past it all.
        /// </summary>
        void Portal()
        {
            Flat(10f);
            Teach("portal", "Run into it!");
            var entry = _cursorX;
            Flat(5f);
            Hazard("TrackGiantWall", _cursorX, _groundY, 1.5f, 12f, TimetravelerArt.GiantWall);
            Flat(3f);
            _cursorX += 10f;                         // the pit behind the wall
            _openGround = null;
            Flat(4f);
            var exit = new Vector2(_cursorX, _groundY);
            var portal = _shapes.Box(transform, "TrackPortal", entry, _groundY, 1.6f, 4.2f, PortalColor, isTrigger: true,
                sortingOrder: 1, slot: TimetravelerArt.Portal);
            portal.AddComponent<RunnerPortal>().exit = exit;
            _pieces.Add(portal.transform);
            // The way out: the same colour, not a trigger with a component (harmless to touch).
            _pieces.Add(_shapes.Box(transform, "TrackPortalExit", exit.x - 1.6f, _groundY, 1.6f, 4.2f, PortalColor * 0.8f,
                isTrigger: true, sortingOrder: 0, slot: TimetravelerArt.Portal).transform);
            for (var i = 0; i < 5; i++) CoinAt(exit.x + 2f + i * 1.4f, _groundY + 1.5f);
            Flat(14f);
        }

        static readonly Color PortalColor = new Color(0.65f, 0.35f, 1f);

        // ---------- boss level ----------

        /// <summary>The chase: only quick basic obstacles (the boss is right behind you).</summary>
        void AddChasePattern()
        {
            _patternCount++;
            Teach("chase", "T-REX! RUN!");
            switch (_rng.Next(5))
            {
                case 0: Rock(); break;
                case 1: Gap(Range(3f, 4.2f)); break;
                case 2: Log(); break;
                case 3: RockRock(); break;
                default: RockLog(); break;
            }
            Ground(Mathf.Max(2f, Range(3f, 5f) * _density));
        }

        public const int ArenaTiers = 3;               // the ground and two decks
        public const float ArenaTierHeight = 5.5f;     // a single jump (6.5) reaches the next tier
        const float DeckThickness = 1f;
        readonly Transform[] _arenaDecks = new Transform[ArenaTiers - 1];
        float _arenaDecksX;

        /// <summary>The boss fight: no more obstacles, two decks above the ground, going on for as long as it takes.</summary>
        void BuildArena()
        {
            Flat(10f);
            ArenaX = _cursorX;
            ArenaGroundY = _groundY;
            _finishBuilt = true;
            Flat(14f);
            _arenaDecksX = _cursorX;
            for (var i = 0; i < _arenaDecks.Length; i++)
                _arenaDecks[i] = OneWayPlatform(_cursorX, _groundY + (i + 1) * ArenaTierHeight - DeckThickness, 1f, RunnerShapes.LedgeColor);
            ExtendArena();
        }

        void ExtendArena()
        {
            const float length = 20f;
            for (var i = 0; i < _arenaDecks.Length; i++)
            {
                // Stretched, not added piece by piece: no seams to trip over.
                var deck = _arenaDecks[i];
                var width = _cursorX + length - _arenaDecksX;
                deck.localScale = new Vector3(width, DeckThickness, 1f);
                deck.position = new Vector3(_arenaDecksX + width / 2f, deck.position.y, 0f);
                if (TimetravelerArt.Sprite(TimetravelerArt.Ledge) == null)
                    for (var x = _cursorX + 2f; x < _cursorX + length; x += 4f) Mark(x, deck.position.y, 1.6f);
            }
            CoinRow(_cursorX + 4f, _groundY + _rng.Next(ArenaTiers) * ArenaTierHeight + 1.5f, 5, 1.6f);
            Flat(length);
        }

        /// <summary>The way out after the boss: a portal as high as all the tiers, so she cannot miss it. The boss
        /// takes her through it (no RunnerPortal here: it leads out of the level, not further along it).</summary>
        internal void BuildExitPortal(float x)
        {
            const float height = ArenaTiers * ArenaTierHeight + 1f;
            _pieces.Add(_shapes.Box(transform, "TrackExitPortal", x, ArenaGroundY, 4f, height, PortalColor, isTrigger: true,
                sortingOrder: 3, slot: TimetravelerArt.PortalBig).transform);
        }

        // ---------- timeline patterns ----------

        /// <summary>Exploration: three short islands over the sea, a coin on each.</summary>
        void Islands()
        {
            Flat(5f);
            Teach("islands", "Jump each island!");
            for (var i = 0; i < 3; i++)
            {
                var gap = Range(3f, 4f);
                CoinArc(_cursorX + gap / 2f, _groundY);
                _cursorX += gap;
                _openGround = null;
                Flat(i < 2 ? Range(6f, 7.5f) : 7f);
            }
        }

        /// <summary>Exploration: up onto a ship's deck (one step), a rock on deck, then back down.</summary>
        void ShipDeck()
        {
            if (_groundY + StepHeight > MaxGroundY) { StepDown(); return; }
            Flat(5f);
            Teach("shipdeck", "Jump the crate!");
            _groundY += StepHeight;
            _openGround = null;
            Flat(ComboGap);   // a jump up onto the deck at top speed lands ~10 units on: the crate must be further
            Hazard("TrackRock", _cursorX, _groundY, 1.5f, 1.5f, TimetravelerArt.Rock);
            CoinArc(_cursorX + 0.75f, _groundY);
            Flat(9f);
            _groundY -= StepHeight;
            _openGround = null;
            Flat(7f);
        }

        /// <summary>Renaissance: two blades of a gear machine, out of step with each other.</summary>
        void Gears()
        {
            Flat(8f);
            Teach("gears", "Slide under both!");
            for (var i = 0; i < 2; i++)
            {
                var blade = Hazard("TrackBlade", _cursorX, _groundY + LowBottom, 1.5f, 1.5f, TimetravelerArt.Blade);
                AddMover(blade, RunnerMover.Mode.Bob, low: _groundY + LowBottom + 0.75f, high: _groundY + 11f, period: 2.4f,
                    phase: i * 0.5f);
                CoinRow(_cursorX - 0.5f, _groundY + 0.8f, 3, 1.2f);
                // 14 apart: one slide (0.6 s), stand up (0.25 s), slide again, even at top speed.
                Flat(i == 0 ? 14f : 10f);
            }
        }

        /// <summary>Renaissance: a printing press, a long block slamming down: SLIDE all the way.</summary>
        void PressRow()
        {
            Flat(8f);
            Teach("press", "Slide under it!");
            var press = Hazard("TrackCrusher", _cursorX, _groundY + LowBottom, 6f, 8f, TimetravelerArt.Press);
            AddMover(press, RunnerMover.Mode.Crush, low: _groundY + LowBottom + 4f, high: _groundY + 14f, period: 2.6f,
                phase: (float)_rng.NextDouble());
            CoinRow(_cursorX + 0.5f, _groundY + 0.8f, 4, 1.4f);
            Flat(12f);
        }

        void RockLogRock()
        {
            // jump - slide - jump
            Flat(4f);
            Teach("rocklogrock", "Jump, slide, jump!");
            Hazard("TrackRock", _cursorX, _groundY, 1.5f, 1.5f, TimetravelerArt.Rock);
            Flat(ComboGap);
            Hazard("TrackLog", _cursorX, _groundY + LowBottom, 2.5f, 14f, TimetravelerArt.Log);
            CoinRow(_cursorX - 1f, _groundY + 0.6f, 4, 1.2f);
            Flat(ComboGap + 2.5f);
            Hazard("TrackRock", _cursorX, _groundY, 1.5f, 1.5f, TimetravelerArt.Rock);
            CoinArc(_cursorX + 0.75f, _groundY);
            Flat(6f);
        }

        /// <summary>Up two steps and down again, with coins following the climb.</summary>
        void Stairs()
        {
            if (_groundY + StepHeight * 2f > MaxGroundY) { StepDown(); return; }
            Flat(5f);
            for (var i = 0; i < 2; i++)
            {
                _groundY += StepHeight;
                _openGround = null;
                CoinRow(_cursorX + 2f, _groundY + 1.5f, 4, 1.6f);
                // A jump at top speed is ~9.6 units long: land on this step before the next one starts.
                Flat(12f);
            }
            CoinArc(_cursorX + 2f, _groundY - StepHeight * 2f);
            _groundY -= StepHeight * 2f;
            _openGround = null;
            Flat(8f);
        }

        /// <summary>Calm stretch: a wave of coins over flat ground.</summary>
        void Breather()
        {
            Flat(3f);
            for (var i = 0; i < 9; i++)
                CoinAt(_cursorX + i * 1.3f, _groundY + 1.5f + Mathf.Sin(i * 0.8f) * 1.6f + 1.6f);
            Flat(14f);
        }

        void BuildCheckpoint()
        {
            Flat(4f);
            CheckpointX = _cursorX;
            CheckpointGroundY = _groundY;
            _checkpointBuilt = true;
            // A flag the traveler runs through (trigger without a component: not deadly).
            _pieces.Add(_shapes.Box(transform, "TrackCheckpoint", _cursorX, _groundY, 0.6f, 5f, new Color(0.4f, 0.9f, 1f),
                isTrigger: true, sortingOrder: 0, slot: TimetravelerArt.Checkpoint).transform);
            Flat(10f);
        }

        void RockRockRock()
        {
            Flat(4f);
            Teach("rock3", "Jump three times!");
            for (var i = 0; i < 3; i++)
            {
                Hazard("TrackRock", _cursorX, _groundY, 1.5f, 1.5f, TimetravelerArt.Rock);
                CoinArc(_cursorX + 0.75f, _groundY);
                Flat(i < 2 ? ComboGap : 6f);
            }
        }

        void WorldWallRock()
        {
            // Switch through a one-world wall, then jump a rock right behind it.
            var world = RandomWorld();
            Flat(9f);
            Teach("worldwallrock", "Switch, then jump!");
            WorldHazard("TrackWorldWall", world, _cursorX, _groundY, 1.5f, 16f);
            Flat(ComboGap);
            Hazard("TrackRock", _cursorX, _groundY, 1.5f, 1.5f, TimetravelerArt.Rock);
            Flat(6f);
        }

        void GapRock()
        {
            Flat(4f);
            var width = Range(3f, 4f);
            CoinArc(_cursorX + width / 2f, _groundY);
            _cursorX += width;
            _openGround = null;
            Flat(ComboGap);
            Hazard("TrackRock", _cursorX, _groundY, 1.5f, 1.5f, TimetravelerArt.Rock);
            Flat(6f);
        }

        void StepUp()
        {
            if (_groundY + StepHeight > MaxGroundY) { StepDown(); return; }
            Flat(5f);
            _groundY += StepHeight;
            _openGround = null;
            Flat(9f);
        }

        void StepDown()
        {
            if (_groundY - StepHeight < 0f) { Rock(); return; }
            Flat(5f);
            _groundY -= StepHeight;
            _openGround = null;
            Flat(9f);
        }

        void Ledge()
        {
            // A one-way floating platform above a rock: jump onto it, or jump the rock below.
            var startX = _cursorX;
            Flat(16f);
            OneWayPlatform(startX + 3f, _groundY + 4.5f, 9f, RunnerShapes.LedgeColor);
            Hazard("TrackRock", startX + 9f, _groundY, 1.5f, 1.5f, TimetravelerArt.Rock);
        }

        void TallWall()
        {
            // A double-jump wall: one jump only just scrapes over it, two jumps clear it easily.
            Flat(6f);
            Teach("tallwall", "Jump twice!");
            Hazard("TrackTallWall", _cursorX, _groundY, 1.2f, 4.5f, TimetravelerArt.TallWall);
            // A double jump at top speed carries the traveler ~13 units past the wall: land on clear ground.
            Flat(16f);
        }

        // ---------- world patterns ----------

        void WorldBridge()
        {
            // A gap too wide to jump; a bridge spans it in only one timeline.
            var world = RandomWorld();
            Flat(6f);
            Teach("worldbridge", $"{Name(world)} world only!");
            var width = Range(13f, 16f);
            WorldSolid("TrackBridge", world, _cursorX, _groundY - 1f, width, 1f);
            CoinRow(_cursorX + 2f, _groundY + 1.5f, 5, 2f);   // coins over the bridge: only for the right world
            _cursorX += width;
            _openGround = null;
            Flat(8f);
        }

        void WorldWall()
        {
            // A wall too tall to jump that exists in only one timeline: be in the other one.
            var world = RandomWorld();
            Flat(9f);
            Teach("worldwall", $"{Other(world)} world only!");
            WorldHazard("TrackWorldWall", world, _cursorX, _groundY, 1.5f, 16f);
            Flat(9f);
        }

        void WorldSplit()
        {
            // Same spot, different obstacle in each timeline: an unjumpable wall in one,
            // a log to slide under in the other.
            var wallWorld = RandomWorld();
            var logWorld = wallWorld == RunnerWorld.Past ? RunnerWorld.Future : RunnerWorld.Past;
            Flat(9f);
            Teach("worldsplit", $"{Name(logWorld)}, then slide!");
            WorldHazard("TrackSplitWall", wallWorld, _cursorX, _groundY, 1.5f, 16f);
            WorldHazard("TrackSplitLog", logWorld, _cursorX - 0.5f, _groundY + LowBottom, 2.5f, 14f);
            Flat(9f);
        }

        // ---------- moving patterns ----------

        void Blade()
        {
            // Bobs between head height and high above. At its lowest it is still above a sliding
            // traveler, so SLIDE always works; standing works only while it is up.
            Flat(8f);
            Teach("blade", "Slide under it!");
            var blade = Hazard("TrackBlade", _cursorX, _groundY + LowBottom, 1.5f, 1.5f, TimetravelerArt.Blade);
            AddMover(blade, RunnerMover.Mode.Bob, low: _groundY + LowBottom + 0.75f, high: _groundY + 11f, period: 2.4f);
            Flat(10f);
        }

        void Flyer()
        {
            // Flies at head height toward the traveler: slide under it (or jump over early).
            Flat(20f);
            Teach("flyer", "Slide under it!");
            var flyer = Hazard("TrackFlyer", _cursorX, _groundY + LowBottom, 2.2f, 1.2f, TimetravelerArt.Flyer);
            var mover = AddMover(flyer, RunnerMover.Mode.Fly, 0f, 0f, 1f);
            mover.speed = 5f;
            mover.triggerDistance = 22f;
            Flat(6f);
        }

        void Boulders()
        {
            // Two or three boulders fall when the traveler gets close (they flash first).
            var count = Coin() ? 2 : 3;
            Flat(6f);
            Teach("boulders", "Jump the rocks!");
            for (var i = 0; i < count; i++)
            {
                var boulder = Hazard("TrackBoulder", _cursorX, _groundY + 18f, 1.8f, 1.8f, TimetravelerArt.Boulder);
                var mover = AddMover(boulder, RunnerMover.Mode.Drop, low: _groundY + 0.9f, high: 0f, period: 1f);
                // Falls early enough to be on the ground well before the traveler gets there.
                mover.triggerDistance = 22f;
                // 12 apart: a jump at top speed (13.5) lands before the next boulder, not on it.
                Flat(ComboGap);
            }
            Flat(4f);
        }

        void Crusher()
        {
            // Slams down to just above a sliding traveler and slowly rises: SLIDE always works,
            // running upright works only while it is up.
            Flat(8f);
            Teach("crusher", "Slide under it!");
            var crusher = Hazard("TrackCrusher", _cursorX, _groundY + LowBottom, 3f, 8f, TimetravelerArt.Crusher);
            AddMover(crusher, RunnerMover.Mode.Crush, low: _groundY + LowBottom + 4f, high: _groundY + 14f, period: 2.4f,
                phase: (float)_rng.NextDouble());
            Flat(10f);
        }

        // ---------- building blocks ----------

        void Ground(float length)
        {
            var top = _groundY;
            if (_openGround != null)
            {
                // Same height as the last box: stretch it instead of adding a seam.
                var width = _cursorX + length - _openGroundStartX;
                _openGround.localScale = new Vector3(width, GroundDepth, 1f);
                _openGround.position = new Vector3(_openGroundStartX + width / 2f, top - GroundDepth / 2f, 0f);
            }
            else
            {
                if (_cursorX > _groundEndX + 0.01f) PitPicture(_groundEndX, _cursorX, Mathf.Min(top, _groundEndY));
                var box = _shapes.Box(transform, "TrackGround", _cursorX, top - GroundDepth, length, GroundDepth,
                    RunnerShapes.GroundColor, slot: TimetravelerArt.Ground, tile: true);
                _openGround = box.transform;
                _openGroundStartX = _cursorX;
                _pieces.Add(box.transform);
            }
            // Darker streaks in the soil: without them a plain floor does not show how fast she runs.
            // Placed on a fixed grid (no _rng: the levels must stay the same).
            if (TimetravelerArt.Sprite(TimetravelerArt.Ground) == null)
                for (var n = Mathf.CeilToInt(_cursorX / 2.5f); n * 2.5f < _cursorX + length; n++)
                {
                    var width = 1.1f + (n * 5 & 3) * 0.4f;
                    if (n * 2.5f - width / 2f > _openGroundStartX && n * 2.5f + width / 2f < _cursorX + length)   // not out over a gap
                        Mark(n * 2.5f, top - 0.8f - (n * 7 & 3) * 1.7f, width);
                }
            else if (_era == 0) Decorate(_cursorX, _cursorX + length, top);
            _cursorX += length;
            _groundEndX = _cursorX;
            _groundEndY = top;
        }

        /// <summary>A dark cleft with lava at the bottom, behind a gap in the ground (looks only).</summary>
        void PitPicture(float from, float to, float top)
        {
            var end = new GameObject("TrackPit").transform;   // at the right end, so it is not trimmed while still in view
            end.SetParent(transform, false);
            end.position = new Vector3(to, top - 0.6f, 0f);
            _pieces.Add(end);
            var sr = _shapes.Picture(end, TimetravelerArt.Pit, 0f, 0f, -60);
            if (sr == null) return;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(to - from, sr.sprite.bounds.size.y);
            sr.transform.localPosition = new Vector3((from - to) / 2f, -sr.size.y / 2f, 0f);
        }

        /// <summary>Ferns, horsetails and old bones behind the path (looks only; fixed places, no _rng).</summary>
        void Decorate(float from, float to, float top)
        {
            for (var n = Mathf.CeilToInt(from / 3.7f); n * 3.7f < to; n++)
            {
                var kind = (n * n * 7 + n * 3) % 11;         // 1..5 = a picture, the rest stay empty
                if (kind < 1 || kind > 5 || n * 3.7f < _openGroundStartX + 1.5f || n * 3.7f > to - 1.5f) continue;
                var decor = _shapes.Picture(transform, TimetravelerArt.Decor + kind, n * 3.7f, top - 0.12f, -1);
                if (decor != null) _pieces.Add(decor.transform);
            }
        }

        /// <summary>A dark streak on a floor (looks only).</summary>
        void Mark(float x, float y, float width)
        {
            var mark = _shapes.Visual(transform, "TrackMark", new Vector2(width, 0.3f), new Color(0f, 0f, 0f, 0.22f), 1).transform;
            mark.position = new Vector3(x, y, 0f);
            _pieces.Add(mark);
        }

        GameObject Hazard(string name, float x, float y, float width, float height, string slot = null, bool tile = false)
        {
            // The age of dinosaurs has three kinds of "rock": a boulder, a horned skull, an ammonite.
            if (slot == TimetravelerArt.Rock && _era == 0 && (int)x % 3 != 0) slot += (int)x % 3 == 1 ? "_2" : "_3";
            var go = _shapes.Box(transform, name, x, y, width, height, RunnerShapes.HazardColor, isTrigger: true,
                sortingOrder: 1, slot: slot, tile: tile);
            go.AddComponent<RunnerHazard>();
            Inset(go, width, height);
            _pieces.Add(go.transform);
            return go;
        }

        Transform OneWayPlatform(float x, float y, float width, Color color)
        {
            var go = _shapes.Box(transform, "TrackLedge", x, y, width, 1f, color, slot: TimetravelerArt.Ledge, tile: true);
            // Solid only from above: no deaths from bumping its side or underside.
            go.GetComponent<BoxCollider2D>().usedByEffector = true;
            var effector = go.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 100f;   // solid only from (nearly) straight above: edges never stop her
            _pieces.Add(go.transform);
            return go.transform;
        }

        void WorldSolid(string name, RunnerWorld world, float x, float y, float width, float height)
        {
            var color = SolidColor(world);
            var go = _shapes.Box(transform, name, x, y, width, height, color, slot: TimetravelerArt.Bridge, tile: true,
                tint: true);
            var member = go.AddComponent<RunnerWorldMember>();
            member.Init(world, _worlds);
            _worldPieces.Add(member);
            _pieces.Add(go.transform);
        }

        void WorldHazard(string name, RunnerWorld world, float x, float y, float width, float height)
        {
            var color = WallColor(world);
            var go = _shapes.Box(transform, name, x, y, width, height, color, isTrigger: true, sortingOrder: 1,
                slot: TimetravelerArt.WorldWall, tile: true, tint: true);
            go.AddComponent<RunnerHazard>();
            Inset(go, width, height);
            var member = go.AddComponent<RunnerWorldMember>();
            member.Init(world, _worlds);
            _worldPieces.Add(member);
            _pieces.Add(go.transform);
        }

        /// <summary>Shrinks a hazard's hitbox by HazardInset on each side (the drawing stays full size).</summary>
        static void Inset(GameObject go, float width, float height)
        {
            var col = go.GetComponent<BoxCollider2D>();
            col.size = new Vector2(Mathf.Max(0.2f, (width - 2f * HazardInset) / width),
                Mathf.Max(0.2f, (height - 2f * HazardInset) / height));
        }

        // ---------- coins and finish ----------

        static readonly Color CoinColor = new Color(1f, 0.85f, 0.25f);
        static readonly Color FinishColor = new Color(0.95f, 0.95f, 0.95f);

        void CoinAt(float centerX, float centerY)
        {
            var go = _shapes.Box(transform, "TrackCoin", centerX - CoinSize / 2f, centerY - CoinSize / 2f, CoinSize, CoinSize,
                CoinColor, isTrigger: true, sortingOrder: 2, slot: TimetravelerArt.Coin);
            go.AddComponent<RunnerCoin>();
            _pieces.Add(go.transform);
        }

        /// <summary>A straight row of coins (centre heights).</summary>
        void CoinRow(float startX, float centerY, int count, float spacing)
        {
            for (var i = 0; i < count; i++) CoinAt(startX + i * spacing, centerY);
        }

        // Coin heights along a full jump (the 3-unit tall body passes through all of them).
        static readonly float[] ArcHeights = { 2.5f, 6f, 7f, 6f, 2.5f };

        /// <summary>Five coins along the path of a jump centred on <paramref name="centerX"/>.</summary>
        void CoinArc(float centerX, float groundY)
        {
            for (var i = 0; i < ArcHeights.Length; i++)
                CoinAt(centerX + (i - 2) * 1.3f, groundY + ArcHeights[i]);
        }

        const float SpringHeight = 20f;
        static readonly Color SpringColor = new Color(0.3f, 0.85f, 0.45f);

        void BuildFinish()
        {
            Flat(4f);
            FinishX = _cursorX;
            _finishBuilt = true;
            // A tall gate the traveler runs through (no collider effect: it is a trigger with no component).
            _pieces.Add(_shapes.Box(transform, "TrackFinish", _cursorX, _groundY, 2f, 6f, FinishColor, isTrigger: true,
                sortingOrder: 0, slot: TimetravelerArt.Finish).transform);
            Flat(40f);
        }

        RunnerMover AddMover(GameObject go, RunnerMover.Mode mode, float low, float high, float period, float phase = 0f)
        {
            go.AddComponent<Rigidbody2D>();
            var mover = go.AddComponent<RunnerMover>();
            mover.mode = mode;
            mover.lowY = low;
            mover.highY = high;
            mover.period = period;
            mover.phase = phase;
            mover.shaker = Shaker;
            mover.Init(_target);
            return mover;
        }
    }
}
