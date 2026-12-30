using System.Collections.Generic;
using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// The Bud's attack: at every part of its health lost (EnemyData.grabEvery) it takes the nearest tower. It
    /// stops and digs until the tower is gone: a crack like the Driller's grows from it to the tower, under a danger sign,
    /// for EnemyData.grabSeconds, longer for a far one; then the ground bursts in four places,
    /// hands come out, grip the tower and drag it down in smoke. The slot is ruined (its tower sold for the usual price) and
    /// a dark trail stays on the grass until the next attempt. Nothing stops it once it has begun, not even the Bud's death.
    /// Added by BossSmash, which has the references.
    /// </summary>
    public class BossGrab : MonoBehaviour
    {
        // Seconds from the first burst.
        const float HandsAt = 0.16f, FrameSeconds = 0.07f, GripSeconds = 0.3f, PullSeconds = 0.4f;
        const float GripAt = HandsAt + 2f * FrameSeconds, PullAt = GripAt + GripSeconds, EndAt = PullAt + PullSeconds + 0.3f;
        const float Fall = 2.2f;          // tiles a tower goes down: more than the tallest one
        const float TrailStep = 0.1f;     // seconds between the trail's frames
        const float SmokeEvery = 0.05f, SmokeFps = 9f, ShakeFps = 20f;
        const int Pixels = 32, SmokeFrames = 5;
        const float CrackBack = 0.5f;     // seconds the crack takes to draw back
        const int Trail = -1, OnRoad = 1, Crack = 1, Broken = 1, SmokeBehind = 14, Front = 20; // the tower is 15-19
        static readonly int[] BurstFrames = { 6, 8, 10, 11 };           // of Shot_Cannon: small ones only
        // Where the hands come out, in pixels of Bud_Hands (48x64, the slot's center at 24, 40).
        static readonly Vector2[] Holes = { new(5, 16), new(4, 57), new(43, 17), new(43, 50) };

        class Grab
        {
            public int slot;
            public float wait;      // seconds before the first burst
            public float age = -1f; // seconds since it
            public float smoke;
            public bool danger, ruined;
            public TowerUnit tower;
            public SpriteRenderer sign, hands, broken, trail;
            public SpriteMask mask;
            public SpriteRenderer roadTrail; // the trail in the road's colour, seen only on the road
            public Vector3 roadAt;           // where the slot was when the road's masks were made
            public readonly List<GameObject> road = new();
            public Vector3 from;    // where the Bud digs
            public float all, back; // the whole wait; seconds since the crack began to draw back
            public readonly List<SpriteRenderer> cracks = new();
        }

        LevelFlow _level;
        WaveSpawner _enemies;
        BuildManager _build;
        Tunnels _tunnels;
        PlaceholderArt _art;
        readonly List<Grab> _grabs = new();
        EnemyUnit _boss;
        int _life, _done;

        public void Set(LevelFlow level, WaveSpawner enemies, BuildManager build, Tunnels tunnels, PlaceholderArt art)
        {
            (_level, _enemies, _build, _tunnels, _art) = (level, enemies, build, tunnels, art);
            level.LevelBegun += Clear;
            level.LevelClosed += Clear;
        }

        void OnDestroy()
        {
            if (_level == null) return;
            _level.LevelBegun -= Clear;
            _level.LevelClosed -= Clear;
        }

        void Clear()
        {
            foreach (var g in _grabs)
            {
                foreach (var part in new Component[] { g.sign, g.hands, g.broken, g.trail, g.roadTrail, g.mask })
                    if (part != null) Destroy(part.gameObject);
                foreach (var crack in g.cracks) Destroy(crack.gameObject);
                foreach (var piece in g.road) Destroy(piece);
            }
            _grabs.Clear();
            _boss = null;
        }

        void Update()
        {
            if (_level == null || _level.Data == null) return;
            foreach (var e in _enemies.Alive)
                if (e != null && e.IsAlive && e.Data.grabEvery > 0f) { Watch(e); break; }
            bool digs = false;
            foreach (var g in _grabs)
            {
                Step(g);
                digs |= !g.ruined;
                ShowCrack(g);
            }
            if (AtWork) _boss.Held = digs;
        }

        /// <summary>The Bud of these attacks is still alive.</summary>
        bool AtWork => _boss != null && _boss.IsAlive && _boss.Life == _life;

        /// <summary>It grows from the Bud and reaches the tower and flowers when the hands come; afterwards it draws back.</summary>
        void ShowCrack(Grab g)
        {
            if (g.back > CrackBack) return;
            if (g.ruined) g.back += Time.deltaTime;
            else if (AtWork) g.from = _boss.PlaceOnRoad; // the screen may turn
            Vector3 way = _build.SlotPosition(g.slot) - g.from;
            way.z = 0f;
            // Whole tiles from the Bud; the last one ends under the slot.
            int count = Mathf.Max(1, Mathf.CeilToInt(way.magnitude - 0.7f));
            while (g.cracks.Count < count) g.cracks.Add(Shape("Crack", null, g.from, Crack));
            float grown = count * (g.ruined ? 1f - g.back / CrackBack : g.age >= 0f ? 1f : 1f - Mathf.Clamp01(g.wait / g.all));
            for (int i = 0; i < g.cracks.Count; i++)
            {
                var crack = g.cracks[i];
                crack.enabled = i < count && grown > i;
                if (!crack.enabled) continue;
                crack.sprite = _tunnels.Crack(grown - i, g.age >= 0f && !g.ruined);
                crack.transform.position = g.from + way.normalized * (i + 0.5f) + Vector3.back * 0.02f;
                crack.transform.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.down, way)); // drawn downwards
            }
        }

        /// <summary>Has it lost another part of its health? One hit may pass several: then it takes several towers.</summary>
        void Watch(EnemyUnit boss)
        {
            if (boss != _boss || boss.Life != _life) (_boss, _life, _done) = (boss, boss.Life, 0);
            int parts = Mathf.RoundToInt(1f / boss.Data.grabEvery);
            while (_done < parts - 1 && boss.Hp <= boss.MaxHp * (1f - (_done + 1f) / parts) + 0.001f)
            {
                boss.Grabbed = ++_done;
                int slot = Nearest(boss.transform.position);
                if (slot < 0) continue; // no towers left: this one is lost
                float far = Vector2.Distance(_build.SlotPosition(slot), boss.transform.position) - boss.Data.grabReach;
                float wait = boss.Data.grabSeconds + Mathf.Max(0f, far) * boss.Data.grabSecondsPerTile;
                _grabs.Add(new Grab { slot = slot, wait = wait, all = wait, from = boss.PlaceOnRoad });
                GameSounds.Danger();
            }
        }

        int Nearest(Vector3 from) => _build.SlotToSmash(from, float.MaxValue, slot => _grabs.Exists(g => g.slot == slot));

        Vector3 At(Grab g, float x, float y, float z = 0f) =>
            _build.SlotPosition(g.slot) + new Vector3((x - 24f) / Pixels, (40f - y) / Pixels, z);

        void Step(Grab g)
        {
            var center = _build.SlotPosition(g.slot);
            if (g.trail != null) PlaceTrail(g, center);
            if (g.age > EndAt) return;
            if (g.age < 0f)
            {
                if (_level.IsOver) { if (g.sign != null) g.sign.enabled = false; return; }
                g.wait -= Time.deltaTime;
                if (g.sign == null) g.sign = Shape("GrabSign", null, center, Tunnels.SignOrder);
                g.sign.sprite = _tunnels.SignNow;
                g.sign.transform.position = center + Vector3.up * (_build.SlotTop(g.slot) + 0.4f);
                if (g.wait > 0f) return;
                g.sign.enabled = false;
                g.tower = _build.TowerAt(g.slot);
                g.age = 0f;
                Burst(g, 0);
                Burst(g, 2);
                GameSounds.Explosion();
                return;
            }

            float before = g.age;
            g.age += Time.deltaTime;
            if (before < 0.05f && g.age >= 0.05f) { Burst(g, 1); Burst(g, 3); }

            bool gripping = g.age >= GripAt && g.age < PullAt;
            int way = Mathf.FloorToInt(g.age * ShakeFps) % 2 == 0 ? -1 : 1;
            var hands = _art.Frames(_boss != null ? _boss.Data.grabSheet : null, 48, 64, new Vector2(0.5f, 24f / 64f), Pixels);
            if (g.hands == null) g.hands = Shape("Hands", null, center, Front);
            g.hands.transform.position = center + Vector3.back * 0.3f;
            int frame = g.age < HandsAt ? -1
                : g.age < GripAt ? Mathf.FloorToInt((g.age - HandsAt) / FrameSeconds)
                : gripping ? way < 0 ? 7 : 8
                : g.age < PullAt + 0.16f ? 3
                : g.age < PullAt + 0.36f ? 4
                : g.age < PullAt + 0.48f ? 5
                : g.age < PullAt + 0.6f ? 6 : -1;
            g.hands.enabled = frame >= 0;
            if (frame >= 0) g.hands.sprite = hands[frame];

            float pull = g.age - PullAt;
            if (pull >= 0f && g.trail == null) StartPull(g);
            if (g.trail != null)
            {
                var trail = _art.Frames(_boss.Data.grabTrail, 80, 80, new Vector2(0.5f, 0.5f), Pixels);
                int step = Mathf.Min(trail.Length / 2 - 1, Mathf.FloorToInt(pull / TrailStep)); // the second half is for the road
                g.trail.sprite = trail[step];
                g.roadTrail.sprite = trail[trail.Length / 2 + step];
                if (pull < PullSeconds)
                    foreach (var part in new[] { g.trail, g.roadTrail })
                        part.transform.position += Vector3.right * (way < 0 ? 0f : 1f / Pixels);
            }
            if (g.tower != null && !g.ruined)
            {
                float down = pull < 0f ? 0f : pull / PullSeconds * Fall;
                float aside = gripping ? way / (float)Pixels : 0f;
                g.tower.Seize(center + new Vector3(aside, -Mathf.Round(down * Pixels) / Pixels, 0f), pull >= 0f);
            }
            if (pull >= 0f && pull < PullSeconds)
            {
                g.smoke -= Time.deltaTime;
                if (g.smoke <= 0f) { g.smoke += SmokeEvery; Smoke(g); }
            }
            if (pull >= PullSeconds && !g.ruined)
            {
                g.ruined = true;
                _tunnels.Ruin(g.slot, wreck: true);
                Destroy(g.broken.gameObject);
                Destroy(g.mask.gameObject);
                Debug.Log($"[{TowerdefenceGame.Id}] the Bud took slot {g.slot + 1}");
            }
            if (g.age > EndAt) g.hands.enabled = false;
        }

        /// <summary>From here the tower goes down: it is seen only above its slot's lower edge, over the broken slot.</summary>
        void StartPull(Grab g)
        {
            var center = _build.SlotPosition(g.slot);
            g.trail = Shape("Trail", null, center, Trail);
            g.roadTrail = Shape("Trail", null, center, OnRoad);
            g.roadTrail.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            CoverRoad(g, center);
            g.broken = Shape("Broken", _tunnels.WreckPicture, center + Vector3.back * 0.05f, Broken);
            g.mask = new GameObject("GrabMask").AddComponent<SpriteMask>();
            g.mask.transform.SetParent(transform, false);
            Only(g.mask, SmokeBehind + 1, Front - 1); // the tower
            g.mask.sprite = _art.Square; // 1 tile
            g.mask.transform.localScale = new Vector3(2f, 3f, 1f);
            g.mask.transform.position = center + Vector3.up * 1f; // from the slot's lower edge up
            if (TowerdefenceSettings.CameraShake && FieldCameraFit.Current != null) FieldCameraFit.Current.Shake(0.2f, 0.4f);
            GameSounds.Explosion();
        }

        /// <summary>The screen may turn: the trail goes with its slot, the masks are cut from the road as it lies now.</summary>
        void PlaceTrail(Grab g, Vector3 center)
        {
            g.trail.transform.position = g.roadTrail.transform.position = center;
            if (center != g.roadAt) CoverRoad(g, center);
        }

        void CoverRoad(Grab g, Vector3 center)
        {
            foreach (var piece in g.road) Destroy(piece);
            g.road.Clear();
            g.roadAt = center;
            foreach (var tile in _tunnels.RoadNear(center, 2.3f)) // the trail is 2.5 tiles wide
            {
                var mask = new GameObject("RoadMask").AddComponent<SpriteMask>();
                mask.transform.SetParent(transform, false);
                mask.sprite = tile.sprite;
                mask.transform.SetPositionAndRotation(tile.transform.position, tile.transform.rotation);
                mask.transform.localScale = new Vector3(tile.flipX ? -1f : 1f, 1f, 1f);
                Only(mask, OnRoad, OnRoad);
                g.road.Add(mask.gameObject);
            }
        }

        /// <summary>The mask works only on these sorting orders.</summary>
        static void Only(SpriteMask mask, int from, int to)
        {
            mask.isCustomRangeActive = true;
            mask.backSortingOrder = from - 1;
            mask.frontSortingOrder = to;
        }

        void Burst(Grab g, int hole)
        {
            var all = _art.Frames(_tunnels.BurstSheet, 64, 64, new Vector2(0.5f, 0.5f), Pixels);
            var frames = new Sprite[BurstFrames.Length];
            for (int i = 0; i < frames.Length; i++) frames[i] = all[BurstFrames[i]];
            _art.PlayOnce(frames, 0, frames.Length, ShakeFps, At(g, Holes[hole].x, Holes[hole].y, -0.4f), 1f, false, Front, transform);
        }

        /// <summary>Puffs before and behind the tower, so it goes down inside the cloud.</summary>
        void Smoke(Grab g)
        {
            var all = _art.Frames(_tunnels.BurstSheet, 64, 64, new Vector2(0.5f, 0.5f), Pixels);
            for (int i = 0; i < 3; i++)
            {
                Puff(Random.Range(4f, 44f), Random.Range(50f, 60f), Front);
                Puff(Random.Range(2f, 46f), Random.Range(20f, 38f), SmokeBehind);
            }
            float side = Random.value < 0.5f ? 4f : 44f;
            Puff(side, Random.Range(40f, 48f), Front);
            Puff(side, Random.Range(26f, 34f), SmokeBehind);

            void Puff(float x, float y, int order) =>
                _art.PlayOnce(all, _tunnels.SmokeStart, SmokeFrames, SmokeFps * Random.Range(0.85f, 1.15f),
                    At(g, x, y, -0.1f - Random.value * 0.1f), 1f, Random.value < 0.5f, order, transform);
        }

        SpriteRenderer Shape(string name, Sprite sprite, Vector3 at, int order) =>
            _art.NewShape(name, sprite, transform, at, 1f, Color.white, order);
    }
}
