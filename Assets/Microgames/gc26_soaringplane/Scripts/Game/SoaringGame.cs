using System.Collections.Generic;
using UnityEngine;

namespace GC26.Soaringplane
{
    public enum State { Menu, Ready, Playing, Over }

    public sealed class Obstacle
    {
        public float x, gap, gapTop, gapBot, next, mid, @base, amp, w, ph, wake, t0, topLen, botLen; public string kind; public bool passed, hasT0;
    }
    public sealed class Coin { public float x, y, dy, spin; public Obstacle ob; public bool gold, taken; }
    public sealed class Spark { public float x, y, vx, vy, life; }
    public sealed class Pop { public float x, y, life, size; public string s; }
    public sealed class Bolt { public List<Vector2> main = new(); public List<List<Vector2>> branches = new(); public float life = .45f; }
    public sealed class Drop { public float x, y, z, w; }
    public sealed class Cloud { public float x, y, s, r, sx, sy; }
    public sealed class Fog { public float x, y, w, h, s; public bool front; }
    public sealed class Ambient { public string kind; public float x, y, vx, vy, t; public int n; }

    /// <summary>Debug switches (v1.4); nothing here is saved.</summary>
    public static class Dbg
    {
        public static bool fps, god, boxes, gold; public static int? weather, quality; public static int startScore;
    }

    /// <summary>The flight: a port of G, reset(), spawn(), update(), collides() and crash() from the HTML.</summary>
    public sealed class Game
    {
        public static Game I { get; private set; }
        public Game() { I = this; }

        public State state = State.Menu; public RegionDef region; public float px = 120, py, pvy, angle, prop;
        public readonly List<Obstacle> obs = new(); public readonly List<Coin> coins = new(); public readonly List<Spark> sparks = new();
        public readonly List<Pop> pops = new(); public readonly List<Bolt> bolts = new(); public readonly List<Drop> drops = new(), petals = new();
        public Boom boom; public Trail trail; public int score, runCoins, mult = 1; public float time, flash, hit, shake, weather, scroll, gun, gunX; public Color gunCol;
        public bool overShown, hold, newBest; public int wTarget; public float wTimer; public int quality;
        Pattern pattern; int spawned;
        public readonly List<Cloud> far = new(), near = new(); public readonly List<Fog> fogs = new(); public Ambient amb; float ambT = 4;
        public System.Action OnOver;

        static readonly float[] FAR_Y = { 30, Data.H * .46f }, NEAR_Y = { 40, Data.H * .56f }, FAR_R = { 12, 72 }, NEAR_R = { 20, 112 };
        public static readonly float[] Q_PARTICLES = { 1, .7f, .45f };
        public const float MENU_PLANE_Y = 372;

        public void Init()
        {
            for (int i = 0; i < 10; i++) far.Add(Shape(new Cloud { x = U.Rnd(0, Data.W), y = U.Rnd(FAR_Y[0], FAR_Y[1]), s = U.Rnd(10, 18) }, FAR_R));
            for (int i = 0; i < 7; i++) near.Add(Shape(new Cloud { x = U.Rnd(0, Data.W), y = U.Rnd(NEAR_Y[0], NEAR_Y[1]), s = U.Rnd(28, 40) }, NEAR_R));
            for (int i = 0; i < 12; i++) fogs.Add(new Fog { x = U.Rnd(-60, Data.W + 60), y = U.Rnd(80, Data.GROUND), w = U.Rnd(130, 240), h = U.Rnd(26, 60), s = U.Rnd(22, 70), front = i % 3 == 0 });
            quality = Application.isMobilePlatform ? 1 : 0;
            Reset();
        }

        static Cloud Shape(Cloud h, float[] rr) { float k = Random.value; h.r = rr[0] + (rr[1] - rr[0]) * k * k; h.sx = U.Rnd(.8f, 2.1f); h.sy = U.Rnd(.65f, 1.15f); return h; }

        public float EventLevel => U.Clamp((weather - 1.15f) / .85f, 0, 1);
        public float Speed => 190 + Mathf.Min(score, 50) * 1.8f;

        public void Reset()
        {
            var save = Save.Now; region = Data.RegionById.TryGetValue(save.region, out var r) ? r : Data.Regions[0];
            px = 120; py = Data.H / 2 - 20; pvy = 0; angle = 0; prop = 0;
            obs.Clear(); coins.Clear(); sparks.Clear(); pops.Clear(); bolts.Clear(); drops.Clear(); petals.Clear();
            boom = null; score = 0; runCoins = 0; mult = 1; time = 0; weather = 0; flash = 0; hit = 0; shake = 0; overShown = false; gun = 0; wTarget = 0; wTimer = U.Rnd(8, 12); hold = false; pattern = null; spawned = 0;
            trail = new Trail(save.trail);
            amb = null; ambT = U.Rnd(3, 7);
            if (Dbg.startScore > 0) { score = Dbg.startScore; mult = Data.CoinMult(score); }
            Spawn(Data.W + 160); for (int i = 0; i < 2; i++) { var l = obs[obs.Count - 1]; Spawn(l.x + l.next); }
        }

        // ---- obstacle patterns (v1.6): gate, drift, slalom, single
        sealed class Pattern { public string k; public int left, i; public float ph, c0; }
        static readonly (string k, float w, int lo, int hi, int from)[] PATTERNS = { ("gate", 2.4f, 2, 3, 0), ("single", 1.3f, 1, 2, 3), ("drift", 3.2f, 2, 4, 2), ("slalom", 1.5f, 4, 5, 9) };

        Pattern NextPattern(int lvl)
        {
            var ok = new List<(string k, float w, int lo, int hi, int from)>();
            foreach (var q in PATTERNS) if (lvl >= q.from && (pattern == null || q.k == "gate" || q.k != pattern.k)) ok.Add(q);
            float sum = 0; foreach (var q in ok) sum += q.w;
            float r = Random.value * sum; var pick = ok[0];
            foreach (var q in ok) { if ((r -= q.w) <= 0) { pick = q; break; } }
            return new Pattern { k = pick.k, left = pick.lo + (int)(Random.value * (pick.hi - pick.lo + 1)), i = 0, ph = U.Rnd(0, U.TAU) };
        }

        void GateCoin(Obstacle o, float y, bool gold) => coins.Add(new Coin { x = o.x, y = y, ob = o.amp != 0 ? o : null, dy = y - o.gapTop, spin = U.Rnd(0, U.TAU), gold = Dbg.gold || (gold && Random.value < Data.GOLD_CHANCE) });

        void Spawn(float x)
        {
            int lvl = Mathf.Max(spawned, score); if (pattern == null || pattern.left <= 0) pattern = NextPattern(lvl);
            var P = pattern; P.left--; P.i++; spawned++;
            float GROUND = Data.GROUND, H = Data.H, W = Data.W;
            float gap = Mathf.Max(158, 196 - lvl * 1.1f), margin = 80; var pr = obs.Count > 0 ? obs[obs.Count - 1] : null; float pc = pr != null ? pr.mid : H / 2 - 20;
            float lo = Mathf.Max(margin, pc - Data.MAX_SHIFT - gap / 2), hi = Mathf.Min(GROUND - margin - gap, pc + Data.MAX_SHIFT - gap / 2);
            float gapTop = lo + Random.value * Mathf.Max(0, hi - lo), gapBot = gapTop + gap, next = Data.SPACING, amp = 0;
            var o = new Obstacle { x = x, kind = P.k, gap = gap };
            if (P.k == "gate" && lvl >= 2 && Random.value < Mathf.Min(.5f, .22f + lvl * .012f))
            {   // v1.7: a plain gate may wake up and start sliding when the plane is already close
                amp = U.Rnd(26, 44); float g = gap + 14, mid = U.Clamp(gapTop + gap / 2, margin + g / 2 + amp, GROUND - margin - g / 2 - amp);
                gapTop = mid - g / 2; gapBot = gapTop + g; o.@base = gapTop; o.amp = amp; o.gap = g; o.w = U.Rnd(1, 1.45f); o.ph = 0; o.wake = U.Rnd(W * .55f, W * .9f);
            }
            if (P.k == "slalom")
            {
                float g = gap + 16, A = 80; if (P.i == 1) P.c0 = U.Clamp(pc, margin + g / 2 + A, GROUND - margin - g / 2 - A);
                gapTop = P.c0 + Mathf.Sin(P.ph + P.i * 1.2f) * A - g / 2; gapBot = gapTop + g; next = P.left > 0 ? 205 : Data.SPACING + 20;
            }
            else if (P.k == "drift")
            {
                amp = U.Rnd(36, 62); float g = gap + 12, mid = U.Clamp(gapTop + gap / 2, margin + g / 2 + amp, GROUND - margin - g / 2 - amp);
                gapTop = mid - g / 2; gapBot = gapTop + g; o.@base = gapTop; o.amp = amp; o.gap = g; o.w = U.Rnd(.8f, 1.35f); o.ph = U.Rnd(0, U.TAU); o.wake = Random.value < .45f ? U.Rnd(W * .5f, W * .85f) : 0;
            }
            else if (P.k == "single")
            {
                float pass = gap + 80;
                if (pc > GROUND / 2) { gapTop = U.Clamp(GROUND - pass - U.Rnd(0, 150), 200, pc + 110); gapBot = GROUND + 400; }
                else { gapBot = U.Clamp(pass + 20 + U.Rnd(0, 150), pc - 110, GROUND - 200); gapTop = -400; }
                next = Data.SPACING + 30;
            }
            float midLine = P.k != "single" ? (gapTop + gapBot) / 2 : gapTop > 0 ? gapTop + 75 : gapBot - 75;
            o.gapTop = gapTop; o.gapBot = gapBot; o.next = next; o.mid = midLine;
            o.topLen = gapTop + amp + 12; o.botLen = GROUND - (gapBot - amp) + 4;
            obs.Add(o);
            if (P.k == "slalom" || Random.value < .7f) GateCoin(o, o.mid + (P.k == "single" || P.k == "slalom" ? 0 : U.Rnd(-gap * .2f, gap * .2f)), lvl > 2);
            if (pr != null && P.k != "slalom" && Random.value < .3f) coins.Add(new Coin { x = x - pr.next / 2, y = (pr.mid + o.mid) / 2, spin = U.Rnd(0, U.TAU) });
        }

        Bolt MakeBolt()
        {
            float x = U.Rnd(30, Data.W - 30), y = -5, end = U.Rnd(260, 520); var b = new Bolt(); b.main.Add(new Vector2(x, y));
            while (y < end)
            {
                y += U.Rnd(16, 34); x += U.Rnd(-22, 22); b.main.Add(new Vector2(x, y));
                if (Random.value < .22f) { var br = new List<Vector2> { new(x, y) }; float bx = x, by = y, d = Random.value < .5f ? -1 : 1; for (int k = 0; k < 4; k++) { bx += d * U.Rnd(8, 20); by += U.Rnd(12, 24); br.Add(new Vector2(bx, by)); } b.branches.Add(br); }
            }
            return b;
        }

        bool Collides(Obstacle o)
        {
            var ob = region.obst;
            bool Test(float depth, bool top)
            {
                if (depth <= 0) return false;
                for (float d = Mathf.Max(0, depth - 18); d <= depth; d += 3) { float hw = (top ? ob.TopP(d) : ob.BotP(d)) - 3; if (px + 22 > o.x - hw && px - 22 < o.x + hw) return true; }
                return false;
            }
            return Test(o.gapTop - (py - 9) - 4, true) || Test(py + 9 - o.gapBot - 4, false);
        }

        // ---- input (v1.6: hold to climb)
        public void Flap() { if (state == State.Ready) state = State.Playing; if (state == State.Playing) { if (!hold) Snd.Flap(); hold = true; } }
        public void Release() => hold = false;

        public void Crash()
        {
            var save = Save.Now;
            state = State.Over; time = 0; shake = .5f; hit = .6f; boom = new Boom(save.boom, px, py); Snd.Boom(save.boom);
            save.bests.TryGetValue(region.id, out int prev); newBest = score > prev; if (newBest) save.bests[region.id] = score; save.best = Mathf.Max(save.best, score); save.Persist();
        }

        void WeatherDirector(float dt)
        {
            if (state != State.Playing) return;
            if (Dbg.weather.HasValue) { wTarget = Dbg.weather.Value; return; }
            wTimer -= dt; if (wTimer > 0) return;
            float storm = score < 6 ? 0 : Mathf.Min(.5f, .22f + score * .006f), cloud = .35f, r = Random.value; int prev = wTarget;
            wTarget = r < storm ? 2 : r < storm + cloud ? 1 : 0;
            if (prev == 2 && wTarget == 2) wTarget = 1;
            wTimer = wTarget == 2 ? U.Rnd(9, 15) : wTarget == 1 ? U.Rnd(6, 10) : U.Rnd(7, 12);
        }

        static readonly Dictionary<string, float> AMB_SPEED = new() { ["balloon"] = -28, ["zeppelin"] = -42, ["eagle"] = -55, ["stunt"] = -60, ["swallows"] = -170, ["storks"] = -70, ["cranes"] = -80, ["whitecranes"] = -75, ["vultures"] = -45, ["kites"] = -60, ["geese"] = -95, ["hornbills"] = -90, ["cockatoos"] = -120, ["albatross"] = -70, ["ravens"] = -100, ["egrets"] = -80, ["frigates"] = -50 };
        void UpdateAmbient(float dt)
        {
            if (amb != null) { amb.t += dt; amb.x += amb.vx * dt; amb.y += amb.vy * dt; if (amb.x < -260) amb = null; return; }
            if ((ambT -= dt) > 0 || weather > 1.2f) return;
            ambT = U.Rnd(8, 16); string kind = region.ambient; if (string.IsNullOrEmpty(kind)) return;
            amb = new Ambient { kind = kind, x = Data.W + 120, y = U.Rnd(90, Data.H * .38f), vx = AMB_SPEED.TryGetValue(kind, out var s) ? s : -110, vy = kind == "balloon" ? -6 : 0, n = Data.Flock.TryGetValue(kind, out var n) ? n : 1 };
        }

        static readonly Color[] GunCols = { Col.Rgb(255, 190, 90), Col.Rgb(255, 120, 150), Col.Rgb(150, 200, 255), Col.Rgb(190, 255, 150) };

        public void Update(float dt)
        {
            var save = Save.Now;
            time += dt; float speed = Speed; bool moving = state != State.Over; prop += dt * 42; if (moving) scroll += speed * dt;
            WeatherDirector(dt); int tw = state == State.Playing || state == State.Over ? wTarget : 0; weather += Mathf.Sign(tw - weather) * Mathf.Min(Mathf.Abs(tw - weather), dt * .3f);
            float e = EventLevel; var wx = region.wx; float gust = 1 + .35f * Mathf.Sin(time * 1.7f) + .2f * Mathf.Sin(time * 4.3f);
            foreach (var h in far) { if (moving) h.x -= h.s * dt; if (h.x < -h.r * 2 * h.sx - 20) { Shape(h, FAR_R); h.x = Data.W + h.r * 2 * h.sx + 20; h.y = U.Rnd(FAR_Y[0], FAR_Y[1]); } }
            foreach (var h in near) { if (moving) h.x -= h.s * dt; if (h.x < -h.r * 2 * h.sx - 20) { Shape(h, NEAR_R); h.x = Data.W + h.r * 2 * h.sx + 20; h.y = U.Rnd(NEAR_Y[0], NEAR_Y[1]); } }
            if (wx.fog) foreach (var f in fogs) { f.x -= f.s * dt; if (f.x < -f.w) { f.x = Data.W + f.w; f.y = U.Rnd(80, Data.GROUND); } }
            if (wx.bolts && e > .4f && Random.value < dt * 1.1f * e) { bolts.Add(MakeBolt()); flash = .8f; Snd.Thunder(); }
            foreach (var b in bolts) b.life -= dt; bolts.RemoveAll(b => b.life <= 0);
            gun -= dt * 2.5f; if (wx.guns && e > .2f && gun < 0 && Random.value < dt * 1.6f) { gun = 1; gunX = U.Rnd(20, Data.W - 20); gunCol = GunCols[Random.Range(0, 4)]; }
            if (flash > 0) flash -= dt * 3; if (hit > 0) hit -= dt * 3; if (shake > 0) shake -= dt;
            // weather particles
            int q = Dbg.quality ?? quality;
            int want = Mathf.RoundToInt(wx.n * e * Q_PARTICLES[q]); while (drops.Count < want) drops.Add(new Drop { x = U.Rnd(-40, Data.W + 260), y = U.Rnd(-60, Data.H), z = U.Rnd(.55f, 1.25f), w = U.Rnd(0, U.TAU) }); if (drops.Count > want) drops.RemoveRange(want, drops.Count - want);
            foreach (var d in drops)
            {
                d.x += wx.vx * d.z * (wx.wind > .3f ? gust : 1) * dt + (wx.k == "snow" || wx.k == "ash" ? Mathf.Sin(time * 2 + d.w) * 22 * dt : 0);
                d.y += wx.vy * d.z * dt + (wx.k == "sand" ? Mathf.Sin(time * 3 + d.w) * 40 * dt : 0);
                if (d.y > Data.H + 10) { d.y = U.Rnd(-40, 0); d.x = U.Rnd(0, Data.W + 260); }
                if (d.x < -50) { d.x = Data.W + U.Rnd(10, 60); d.y = U.Rnd(-40, Data.H); }
            }
            int wantP = Mathf.RoundToInt(wx.petals * Mathf.Max(e, wx.petalBase) * Q_PARTICLES[q]); if (petals.Count > wantP) petals.RemoveRange(wantP, petals.Count - wantP);
            while (petals.Count < wantP) petals.Add(new Drop { x = U.Rnd(0, Data.W), y = U.Rnd(0, Data.H), z = U.Rnd(.6f, 1.3f), w = U.Rnd(0, U.TAU) });
            foreach (var p in petals) { p.x -= (70 + 360 * e * gust) * p.z * dt; p.y += (36 + 60 * e) * p.z * dt; p.w += dt * 5; if (p.x < -10 || p.y > Data.H) { p.x = Data.W + U.Rnd(0, 80); p.y = U.Rnd(-60, Data.H * .8f); } }
            Snd.Wind(state == State.Menu ? 0 : e * wx.wind * .42f, wx.k);
            foreach (var cn in coins) cn.spin += dt * 4;
            foreach (var s in sparks) { s.x += s.vx * dt; s.y += s.vy * dt; s.life -= dt; } sparks.RemoveAll(s => s.life <= 0);
            foreach (var s in pops) { s.y -= 46 * dt; s.life -= dt; } pops.RemoveAll(s => s.life <= 0);
            if (boom != null) { boom.Update(dt); if (boom.Done) boom = null; }
            UpdateAmbient(dt);
            if (trail != null) { var tp = Trail.TailOf(px, py, angle); trail.Update(dt, tp.x, tp.y, moving ? speed : 0, state != State.Over); }

            if (state == State.Menu) { px = Data.W / 2 + 10; py = MENU_PLANE_Y + Mathf.Sin(time * 2.2f) * 9; angle = Mathf.Sin(time * 2.2f) * .05f; return; }
            if (state == State.Ready) { py = Data.H / 2 - 20 + Mathf.Sin(time * 3) * 10; angle = Mathf.Sin(time * 3) * .05f; return; }
            if (state == State.Over) { if (!overShown && time > 1.5f) { overShown = true; OnOver?.Invoke(); } return; }

            pvy = U.Clamp(pvy + (hold ? Data.GRAVITY - Data.LIFT : Data.GRAVITY) * dt, -Data.MAX_RISE, Data.MAX_FALL); py += pvy * dt; angle += (U.Clamp(pvy / 420, -.4f, .6f) - angle) * Mathf.Min(1, dt * 6);
            if (py < 12) { py = 12; pvy = Mathf.Max(0, pvy); }
            if (py > Data.GROUND - 14) { py = Data.GROUND - 14; if (Dbg.god) pvy = Data.FLAP_V; else { Crash(); return; } }
            foreach (var o in obs)
            {
                o.x -= speed * dt;
                if (o.amp != 0)
                {
                    if (o.wake != 0 && !o.hasT0 && o.x < o.wake) { o.t0 = time; o.hasT0 = true; }
                    float tt = o.wake != 0 ? (o.hasT0 ? time - o.t0 : 0) : time, k = o.wake != 0 ? Mathf.Min(1, tt / 1.4f) : 1, off = o.amp * Mathf.Sin(tt * o.w + o.ph) * k * k * (3 - 2 * k);
                    o.gapTop = o.@base + off; o.gapBot = o.@base + o.gap + off; o.mid = o.gapTop + o.gap / 2;
                }
                if (!o.passed && o.x + Data.CLIFF_W / 2 < px - 20)
                {
                    o.passed = true; score++; int m = Data.CoinMult(score);
                    if (m > mult) { mult = m; pops.Add(new Pop { x = Data.W / 2, y = 150, life = 1.4f, s = L.T("multUp", "n", m), size = 30 }); Snd.Coin(); }
                }
            }
            foreach (var cn in coins)
            {
                cn.x -= speed * dt; if (cn.ob != null) cn.y = cn.ob.gapTop + cn.dy;
                if (Mathf.Sqrt((cn.x - px) * (cn.x - px) + (cn.y - py) * (cn.y - py)) < 28)
                {
                    cn.taken = true; int v = region.value * mult * (cn.gold ? (int)Data.GOLD_VALUE : 1); if (cn.gold) Snd.Gold();
                    runCoins += v; save.coins += v; Snd.Coin(); pops.Add(new Pop { x = cn.x, y = cn.y - 12, life = .8f, s = "+" + v });
                    for (int i = 0; i < 10; i++) { float a = U.Rnd(0, U.TAU), qq = U.Rnd(60, 160); sparks.Add(new Spark { x = cn.x, y = cn.y, vx = Mathf.Cos(a) * qq, vy = Mathf.Sin(a) * qq, life = U.Rnd(.25f, .5f) }); }
                }
            }
            coins.RemoveAll(cn => cn.taken || cn.x <= -40); if (obs[0].x < -Data.CLIFF_W) obs.RemoveAt(0);
            var lastO = obs[obs.Count - 1]; if (lastO.x + lastO.next < Data.W + 160) Spawn(lastO.x + lastO.next);
            if (!Dbg.god) foreach (var o in obs) if (Collides(o)) { Crash(); break; }
        }
    }
}
