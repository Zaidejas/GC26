using System.Collections.Generic;
using UnityEngine;

namespace GC26.Soaringplane
{
    public static class U
    {
        public static float Rnd(float a, float b) => a + Random.value * (b - a);
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public const float TAU = Mathf.PI * 2;
    }

    /// <summary>The crash explosions (class Boom in the HTML): one class, several recipes.</summary>
    public sealed class Boom
    {
        sealed class Part { public float x, y, vx, vy, rot, vr, delay, g, drag = 1.5f, age, r, life; public string kind; public Color col; }
        public readonly string id; public float x, y, t; readonly List<Part> parts = new();
        static readonly Color[] ChipCols = { Col.Parse("#4a3a26"), Col.Parse("#5f6a45"), Col.Parse("#2a2a2a"), Col.Parse("#a0743f") };

        public Boom(string id, float x, float y)
        {
            this.id = id; this.x = x; this.y = y;
            if (id != "feathers" && id != "silver") Burst(9, (a, i, p) => { Vel(p, a, 90, 240); p.g = 520; p.drag = .4f; p.kind = "chip"; p.r = U.Rnd(3, 7); p.life = U.Rnd(.8f, 1.3f); p.col = ChipCols[Random.Range(0, 4)]; });
            switch (id)
            {
                case "standard":
                    Burst(22, (a, i, p) => { Vel(p, a, 20, 120); p.kind = "fire"; p.r = U.Rnd(12, 24); p.life = U.Rnd(.4f, .75f); p.drag = 3; });
                    Burst(12, (a, i, p) => { Vel(p, a, 10, 60); p.kind = "puff"; p.r = U.Rnd(12, 22); p.life = U.Rnd(.9f, 1.5f); p.g = -60; p.delay = .12f; p.col = Col.Rgb(70, 66, 62); });
                    break;
                case "oil":
                    Burst(8, (a, i, p) => { Vel(p, a, 20, 80); p.kind = "fire"; p.r = U.Rnd(10, 16); p.life = .4f; p.drag = 3; });
                    Burst(34, (a, i, p) => { p.vx = U.Rnd(-26, 26); p.vy = U.Rnd(-150, -60); p.kind = "puff"; p.r = U.Rnd(14, 28); p.life = U.Rnd(1.2f, 1.9f); p.drag = .8f; p.delay = i * .022f; p.col = i % 3 != 0 ? Col.Rgb(22, 20, 20) : Col.Rgb(52, 46, 42); });
                    Burst(18, (a, i, p) => { Vel(p, a, 80, 190); p.g = 560; p.kind = "dot"; p.r = U.Rnd(2, 4.5f); p.life = 1; p.col = Col.Parse("#15110e"); });
                    break;
                case "shock":
                    Burst(10, (a, i, p) => { Vel(p, a, 20, 90); p.kind = "fire"; p.r = U.Rnd(10, 20); p.life = .5f; p.drag = 3; });
                    Burst(26, (a, i, p) => { Vel(p, a, 180, 360); p.kind = "streak"; p.r = 2; p.life = U.Rnd(.35f, .6f); p.drag = 2.4f; p.col = Col.Parse("#fff6dc"); });
                    break;
                case "fireworks":
                    var shells = new[] { (0f, 0f, "#ff5a4a"), (-46f, -52f, "#5ab8ff"), (50f, -70f, "#ffd84a") };
                    for (int k = 0; k < 3; k++)
                    {
                        var (ox, oy, col) = shells[k]; int kk = k;
                        Burst(34, (a, i, p) => { p.x = ox; p.y = oy; float sp = i % 2 == 1 ? 150 : 95; p.vx = Mathf.Cos(i / 34f * U.TAU) * sp; p.vy = Mathf.Sin(i / 34f * U.TAU) * sp; p.kind = "streak"; p.r = 3.6f; p.life = U.Rnd(1, 1.3f); p.g = 130; p.drag = 1.6f; p.delay = kk * .24f; p.col = Col.Parse(col); });
                    }
                    break;
                case "electric":
                    Burst(40, (a, i, p) => { Vel(p, a, 80, 260); p.kind = "streak"; p.r = 1.6f; p.life = U.Rnd(.3f, .9f); p.drag = 2; p.col = Random.value < .5f ? Col.Parse("#9fe0ff") : Col.Parse("#e6f8ff"); });
                    Burst(10, (a, i, p) => { Vel(p, a, 10, 50); p.kind = "puff"; p.r = U.Rnd(12, 20); p.life = 1; p.col = Col.Rgb(90, 150, 220); });
                    break;
                case "feathers":
                    var fc = new[] { Col.Parse("#ffffff"), Col.Parse("#f3efe4"), Col.Parse("#e4ddcd") };
                    Burst(46, (a, i, p) => { Vel(p, a, 40, 220); p.kind = "feather"; p.r = U.Rnd(5, 10); p.life = U.Rnd(1.3f, 2); p.g = 60; p.drag = 2.2f; p.col = fc[Random.Range(0, 3)]; });
                    Burst(8, (a, i, p) => { Vel(p, a, 10, 50); p.kind = "puff"; p.r = U.Rnd(12, 20); p.life = .9f; p.col = Col.Rgb(240, 236, 226); });
                    break;
                case "silver":
                    Burst(8, (a, i, p) => { Vel(p, a, 10, 50); p.kind = "puff"; p.r = U.Rnd(14, 22); p.life = .8f; p.col = Col.Rgb(214, 220, 226); });
                    Burst(22, (a, i, p) => { p.vx = U.Rnd(-150, 150); p.vy = U.Rnd(-330, -120); p.kind = "coin"; p.r = U.Rnd(6, 10); p.life = U.Rnd(1.2f, 1.7f); p.g = 620; p.drag = .2f; });
                    break;
                case "phoenix":
                    Burst(26, (a, i, p) => { Vel(p, a, 30, 130); p.kind = "fire"; p.r = U.Rnd(10, 20); p.life = U.Rnd(.5f, .9f); p.drag = 2.6f; });
                    Burst(34, (a, i, p) => { p.x = U.Rnd(-34, 34); p.vx = U.Rnd(-30, 30); p.vy = U.Rnd(-190, -80); p.kind = "dot"; p.r = U.Rnd(1.4f, 3.2f); p.life = U.Rnd(.7f, 1.2f); p.delay = .2f + i * .02f; p.drag = .6f; p.col = i % 2 == 1 ? Col.Parse("#ffb13a") : Col.Parse("#ff6a2a"); });
                    break;
            }
        }

        void Burst(int n, System.Action<float, int, Part> f)
        {
            for (int i = 0; i < n; i++) { var p = new Part { rot = U.Rnd(0, U.TAU), vr = U.Rnd(-8, 8) }; f(U.Rnd(0, U.TAU), i, p); parts.Add(p); }
        }
        static void Vel(Part p, float a, float lo, float hi) { float v = U.Rnd(lo, hi); p.vx = Mathf.Cos(a) * v; p.vy = Mathf.Sin(a) * v; }

        public bool Done => t > 2.1f;

        public void Update(float dt)
        {
            t += dt;
            foreach (var p in parts)
            {
                if (t < p.delay) continue;
                p.age += dt; float k = Mathf.Exp(-p.drag * dt); p.vx *= k; p.vy = p.vy * k + p.g * dt; p.x += p.vx * dt; p.y += p.vy * dt; p.rot += p.vr * dt;
            }
            parts.RemoveAll(p => p.age >= p.life);
        }

        static readonly Color Flash = Col.Parse("#fff8dc"), FlashBlue = Col.Parse("#d6f0ff"), Ring = Col.Parse("#fffdf2"), Bolt = Col.Parse("#bfeaff"),
            F1 = Col.Parse("#fff3b0"), F2 = Col.Parse("#ffb13a"), F3 = Col.Parse("#d8481e"), F4 = Col.Parse("#fffbe0"), F5 = Col.Parse("#ff8a2a"), Quill = Col.Rgb(120, 110, 90, .5f);

        public void Draw(Ctx c)
        {
            c.Save(); c.Translate(x, y); float baseA = c.Alpha;
            if (t < .14f && id != "feathers") { c.Alpha = baseA * (1 - t / .14f); c.CI(0, 0, 46 * (.5f + t * 5), id == "electric" ? FlashBlue : Flash); c.Alpha = baseA; }
            if (id == "shock") foreach (float d in new[] { 0f, .16f }) { float k = (t - d) / .7f; if (k > 0 && k < 1) { c.Alpha = baseA * (1 - k); c.BeginPath(); c.Arc(0, 0, 14 + 120 * Mathf.Sqrt(k)); c.Stroke(Ring, 9 * (1 - k) + 1); } }
            c.Alpha = baseA;
            if (id == "comic" && t < 1.5f) DrawComic(c);
            foreach (var p in parts)
            {
                if (t < p.delay) continue;
                float k = p.age / p.life, a = 1 - k; c.Save(); c.Translate(p.x, p.y);
                switch (p.kind)
                {
                    case "fire": { c.Alpha = baseA * a; float r = p.r * (1 - k * .5f); c.CI(0, 0, r, k < .25f ? F1 : k < .55f ? F2 : F3); c.CI(0, 0, r * .5f, k < .4f ? F4 : F5); break; }
                    case "puff": c.Alpha = baseA * a * .72f; c.CI(0, 0, p.r * (.7f + k * 1.1f), p.col); break;
                    case "chip": c.Alpha = baseA * Mathf.Min(1, a * 2); c.Rotate(p.rot); c.R(-p.r / 2, -p.r / 4, p.r, p.r / 2, 1, p.col); break;
                    case "dot": c.Alpha = baseA * a; c.CI(0, 0, p.r, p.col); break;
                    case "streak": { c.Alpha = baseA * a; const float m = .06f; c.LN(p.col, p.r, 0, 0, -p.vx * m, -p.vy * m); break; }
                    case "feather":
                        c.Alpha = baseA * Mathf.Min(1, a * 1.6f); c.Rotate(Mathf.Sin(p.rot) * .9f); c.EllipseFill(0, 0, p.r, p.r * .32f, 0, p.col); c.LN(Quill, .7f, -p.r, 0, p.r, 0); break;
                    case "coin": c.Alpha = baseA * Mathf.Min(1, a * 2.5f); c.Coin(0, 0, p.r, p.rot * 1.6f); break;
                }
                c.Restore();
            }
            c.Alpha = baseA;
            if (id == "electric" && t < .75f)
            {
                c.Alpha = baseA * (1 - t / .75f);
                for (int i = 0; i < 7; i++)
                {
                    float a = i / 7f * U.TAU + t * 3; c.BeginPath(); c.MoveTo(0, 0);
                    for (int k = 1; k < 6; k++) c.LineTo(Mathf.Cos(a) * k * 14 + U.Rnd(-8, 8), Mathf.Sin(a) * k * 14 + U.Rnd(-8, 8));
                    c.Stroke(Bolt, 2);
                }
                c.Alpha = baseA;
            }
            if (id == "phoenix" && t > .25f && t < 2) DrawPhoenix(c, baseA);
            c.Restore();
        }

        static readonly Color[] ComicCols = { Col.Parse("#151515"), Col.Parse("#d8322a"), Col.Parse("#ffd23a"), Col.Parse("#fff7d0") };
        static readonly float[] ComicR = { 78, 72, 56, 40 };
        void DrawComic(Ctx c)
        {
            float s = t < .18f ? t / .18f * 1.12f : t > 1.2f ? Mathf.Max(0, (1.5f - t) / .3f) : 1 + Mathf.Sin(t * 16) * .02f;
            c.Save(); c.Scale(s); c.Rotate(-.1f);
            for (int k = 0; k < 4; k++)
            {
                float r = ComicR[k]; c.BeginPath();
                for (int i = 0; i < 24; i++) { float a = i / 24f * U.TAU, rr = i % 2 == 1 ? r * .68f : r * (i % 4 != 0 ? .9f : 1); c.LineTo(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr * .8f); }
                c.ClosePath(); c.Fill(ComicCols[k]);
            }
            c.Restore();   // the "KRAK!" lettering is a label the game view places on top
        }

        static readonly Color PhA = Col.Parse("#ff7a2a"), PhB = Col.Parse("#ffd23a"), PhC = Col.Parse("#ff9a2a"), PhD = Col.Parse("#ffe27a"), PhE = Col.Parse("#3a1a08");
        void DrawPhoenix(Ctx c, float baseA)
        {
            float k = (t - .25f) / 1.75f, flap = Mathf.Sin(t * 9) * .45f;
            c.Alpha = baseA * Mathf.Min(1, Mathf.Min(k * 5, (1 - k) * 3)); c.Save(); c.Translate(0, -k * 120); float s = .5f + Mathf.Min(1, k * 2.5f) * .7f; c.Scale(s);
            foreach (int d in new[] { -1, 1 })
            {
                c.Save(); c.Scale(d, 1); c.Rotate(-flap);
                c.PL(PhA, 2, 4, 30, -26, 66, -30, 54, -14, 58, -4, 42, -2, 40, 10, 22, 8); c.PL(PhB, 2, 2, 28, -16, 48, -18, 36, -6, 20, 4); c.Restore();
            }
            c.PL(PhC, -8, 0, 0, -24, 8, 0, 4, 26, 12, 46, 0, 36, -12, 46, -4, 26); c.PL(PhD, -4, 0, 0, -18, 4, 0, 0, 24); c.CI(0, -24, 7, PhC);
            c.PL(PhD, 5, -27, 14, -23, 5, -21); c.CI(2, -26, 1.4f, PhE); c.PL(PhD, -3, -30, 0, -42, 3, -30);
            c.Restore(); c.Alpha = baseA;
        }
    }

    /// <summary>The smoke trails (class Trail in the HTML): used in flight, on the menu and in the store.</summary>
    public sealed class Trail
    {
        sealed class P { public float x, y, vx, vy, age, life, r, g, drag, rot, vr; public int seed; public bool brk, spark; public Color col; }
        public readonly TrailDef def; readonly List<P> pts = new(); float acc; int n; readonly float lifeMul; bool hasLast;

        public Trail(string id, float lifeMul = 1) { def = Data.TrailById.TryGetValue(id ?? "", out var d) ? d : Data.Trails[0]; this.lifeMul = lifeMul; }

        public void Update(float dt, float x, float y, float drift, bool emit)
        {
            foreach (var p in pts)
            {
                p.age += dt; p.x += (p.vx - drift) * dt; p.y += p.vy * dt; if (p.g != 0) p.vy += p.g * dt;
                if (p.drag != 0) { float k = Mathf.Exp(-p.drag * dt); p.vx *= k; p.vy *= k; }
                p.rot += p.vr * dt;
            }
            pts.RemoveAll(p => p.age >= p.life);
            if (!emit || def.kind == "none") { hasLast = false; return; }
            string kind = def.kind;
            if (kind == "ribbon" || kind == "glow") Add(x, y, new P { life = kind == "glow" ? .55f : .8f, brk = !hasLast });
            hasLast = true;
            acc += dt; float every = kind switch { "puff" => .028f, "spark" => .012f, "confetti" => .03f, "glow" => .05f, _ => 1 };
            while (acc > every)
            {
                acc -= every; Color col = def.cols[n % def.cols.Length];
                if (kind == "puff") Add(x, y, new P { vx = U.Rnd(-10, 10), vy = U.Rnd(-14, 6), life = U.Rnd(.7f, 1.1f), r = U.Rnd(3, 5) * def.size, col = col });
                else if (kind == "spark") Add(x, y, new P { vx = U.Rnd(-40, 40), vy = U.Rnd(-70, 30), g = 140, life = U.Rnd(.35f, .7f), r = U.Rnd(1.2f, 2.4f), col = col });
                else if (kind == "confetti") Add(x, y, new P { vx = U.Rnd(-30, 30), vy = U.Rnd(-60, 10), g = 90, drag = 1.4f, vr = U.Rnd(-9, 9), life = U.Rnd(.8f, 1.3f), r = U.Rnd(2.4f, 3.8f), col = col });
                else if (kind == "glow") Add(x, y, new P { vx = U.Rnd(-20, 20), vy = U.Rnd(-20, 20), life = U.Rnd(.3f, .6f), r = U.Rnd(1, 2), spark = true });
            }
        }

        void Add(float x, float y, P q) { q.x = x; q.y = y; q.rot = U.Rnd(0, U.TAU); q.seed = n++; q.life *= lifeMul; pts.Add(q); }

        static readonly Color Spark = Col.Parse("#fff8d8");
        public void Draw(Ctx c)
        {
            if (pts.Count == 0) return; float baseA = c.Alpha; string kind = def.kind;
            if (kind == "puff") foreach (var p in pts) { float k = p.age / p.life; c.Alpha = baseA * (1 - k) * .55f; c.CI(p.x, p.y, p.r * (1 + k * 2.2f), p.col); }
            else if (kind == "ribbon" || kind == "glow")
            {
                int nc = def.cols.Length; float band = kind == "glow" ? 0 : nc > 3 ? 2.1f : 3;
                float Wav(P p) => Mathf.Sin(p.seed * .35f - p.age * 9) * p.age * 7;
                var line = pts.FindAll(p => !p.spark);
                if (kind == "glow")
                {
                    // canvas uses additive blending here; three soft passes read the same on a sky
                    var passes = new[] { (12f, .18f, def.cols[0]), (6f, .35f, def.cols[0]), (2.4f, .9f, def.cols[1]) };
                    foreach (var (w, a, col) in passes)
                        for (int i = 1; i < line.Count; i++)
                        {
                            var p = line[i - 1]; var q = line[i]; if (q.brk) continue;
                            float k = q.age / q.life; c.Alpha = baseA * a * (1 - k); c.LN(col, w * (1 - k * .6f), p.x, p.y + Wav(p), q.x, q.y + Wav(q));
                        }
                }
                else for (int b = 0; b < nc; b++)
                {
                    float off = (b - (nc - 1) / 2f) * band;
                    for (int step = 0; step < 5; step++)
                    {
                        c.Alpha = baseA * (1 - (step + .5f) / 5); c.BeginPath(); bool any = false;
                        for (int i = 1; i < line.Count; i++)
                        {
                            var p = line[i - 1]; var q = line[i];
                            if (q.brk || Mathf.Min(4, Mathf.FloorToInt(q.age / q.life * 5)) != step) continue;
                            c.MoveTo(p.x, p.y + off + Wav(p)); c.LineTo(q.x, q.y + off + Wav(q)); any = true;
                        }
                        if (any) c.Stroke(def.cols[b], band + .7f);
                    }
                }
                foreach (var p in pts) if (p.spark) { c.Alpha = baseA * (1 - p.age / p.life); c.CI(p.x, p.y, p.r, Color.white); }
            }
            else if (kind == "spark") foreach (var p in pts)
                {
                    float k = p.age / p.life; c.Alpha = baseA * (1 - k); c.CI(p.x, p.y, p.r * (1 - k * .4f), p.col);
                    if (p.seed % 5 == 0) c.LN(Spark, .8f, p.x - 3, p.y, p.x + 3, p.y, p.x, p.y - 3, p.x, p.y + 3);
                }
            else if (kind == "confetti") foreach (var p in pts)
                {
                    c.Alpha = baseA * Mathf.Min(1, (1 - p.age / p.life) * 2); c.Save(); c.Translate(p.x, p.y); c.Rotate(p.rot); c.Scale(1, Mathf.Abs(Mathf.Cos(p.rot * 1.3f)) + .2f);
                    c.FillRect(-p.r, -p.r * .6f, p.r * 2, p.r * 1.2f, p.col); c.Restore();
                }
            c.Alpha = baseA;
        }

        /// <summary>Tail position of a plane drawn at (x, y) with rotation a and scale s.</summary>
        public static Vector2 TailOf(float x, float y, float a, float s = 1) => new Vector2(x - Mathf.Cos(a) * 30 * s, y - Mathf.Sin(a) * 30 * s);
    }
}
