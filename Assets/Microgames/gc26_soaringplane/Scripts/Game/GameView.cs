using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace GC26.Soaringplane
{
    /// <summary>The flight picture: a port of draw() and its helpers from the HTML, painted with Ctx every frame.</summary>
    public sealed class GameView : VisualElement
    {
        readonly Ctx c = new(); Game G => Game.I;
        readonly Label score, runCoins, mult, readyName, readyPlace, readyTap, readyHint, fps, krak;
        readonly List<Label> popLabels = new();
        public int FpsNow;

        public GameView()
        {
            AddToClassList("game-view"); pickingMode = PickingMode.Position;
            generateVisualContent += Paint;
            Label Make(string cls) { var l = Fonts.Ft(new Label()); l.AddToClassList("hud-text"); l.AddToClassList(cls); l.pickingMode = PickingMode.Ignore; Add(l); return l; }
            score = Make("hud-score"); runCoins = Make("hud-run"); mult = Make("hud-mult-text");
            readyName = Make("hud-ready-name"); readyPlace = Make("hud-ready-place"); readyTap = Make("hud-ready-tap"); readyHint = Make("hud-ready-hint");
            fps = Make("hud-fps"); krak = Make("hud-krak"); krak.text = "KRAK!";
        }

        public void Tick() { MarkDirtyRepaint(); UpdateHud(); }

        // ---- HUD labels (the HTML draws these with text(); labels give the same outlined look)
        static void Place(Label l, string s, float x, float y, float size, TextAnchor align = TextAnchor.LowerCenter)
        {
            l.style.display = DisplayStyle.Flex; l.text = s; l.style.fontSize = size;
            float h = size * 1.3f; l.style.top = y - h * .82f; l.style.height = h;
            if (align == TextAnchor.LowerCenter) { l.style.left = x - 240; l.style.width = 480; }
            else if (align == TextAnchor.LowerRight) { l.style.left = x - 300; l.style.width = 300; }
            else { l.style.left = x; l.style.width = 400; }
            l.style.unityTextAlign = align;
        }
        static void Hide(VisualElement l) => l.style.display = DisplayStyle.None;

        void UpdateHud()
        {
            var g = G; bool hud = g.state != State.Menu;
            if (hud && g.state != State.Ready) Place(score, g.score.ToString(), Data.W / 2, 86, 64); else Hide(score);
            if (hud) Place(runCoins, g.runCoins.ToString(), Data.W - 24, 41, 26, TextAnchor.LowerRight); else Hide(runCoins);
            if (hud && g.mult > 1) Place(mult, "×" + g.mult, Data.W - 60, 72, 22); else Hide(mult);
            if (g.state == State.Ready)
            {
                var tr = L.Region(g.region.id);
                Place(readyName, tr.name, Data.W / 2, 168, 46); Place(readyPlace, tr.place, Data.W / 2, 198, 18);
                Place(readyTap, L.T("tap"), Data.W / 2, Data.H / 2 + 80, 22);
                Place(readyHint, g.region.value > 1 ? L.T("worth", "n", g.region.value) : L.T("gatesHint"), Data.W / 2, Data.H / 2 + 112, 17);
            }
            else { Hide(readyName); Hide(readyPlace); Hide(readyTap); Hide(readyHint); }
            if (Dbg.fps) Place(fps, $"{FpsNow} fps · Q{Dbg.quality ?? g.quality} · {Screen.width}×{Screen.height}", 14, Data.H - 43, 15, TextAnchor.LowerLeft); else Hide(fps);
            while (popLabels.Count < g.pops.Count) { var l = Fonts.Ft(new Label()); l.AddToClassList("hud-text"); l.AddToClassList("hud-pop"); l.pickingMode = PickingMode.Ignore; Add(l); popLabels.Add(l); }
            for (int i = 0; i < popLabels.Count; i++)
            {
                if (i >= g.pops.Count) { Hide(popLabels[i]); continue; }
                var s = g.pops[i]; Place(popLabels[i], s.s, s.x, s.y, s.size > 0 ? s.size : 20); popLabels[i].EnableInClassList("hud-pop-big", s.size > 0);
                popLabels[i].style.opacity = U.Clamp(s.life * 2, 0, 1);
            }
            if (g.boom == null || g.boom.id != "comic" || g.boom.t >= 1.5f) Hide(krak); else PlaceKrak(g.boom);
        }

        // ---- painting
        static Color Wmix(Color[] arr, float w) { int i = w <= 1 ? 0 : 1; float t = w <= 1 ? w : w - 1; return Color.Lerp(arr[i], arr[i + 1], t); }
        static readonly Color[] CLOUD_C = { Col.Rgb(255, 255, 255), Col.Rgb(208, 211, 215), Col.Rgb(84, 89, 99) };
        const float TILE_W = 880, TILE_H = 300;

        void Paint(MeshGenerationContext mgc) { long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); PaintGame(mgc); Probe.game += System.Diagnostics.Stopwatch.GetTimestamp() - t0; }
        void PaintGame(MeshGenerationContext mgc)
        {
            if (G == null || G.region == null) return;
            float sx = contentRect.width / Data.W, sy = contentRect.height / Data.H;
            c.Begin(mgc, Matrix2.Identity.Scale(sx, sy));
            var g = G; float e = g.EventLevel; var wx = g.region.wx;
            c.Save(); if (g.shake > 0) c.Translate(U.Rnd(-5, 5) * g.shake * 2, U.Rnd(-5, 5) * g.shake * 2);
            DrawSky(); CloudLayer(g.far, .6f, .15f); StormBackdrop(wx, e); AmbientArt.Draw(c, g); CloudLayer(g.near, .85f, 0); DrawLand(wx, e); if (wx.fog) DrawFog(e, false);
            var ob = g.region.obst;
            foreach (var o in g.obs)
            {
                if (o.x >= Data.W + 80) continue;
                Art.ObstTop(c, ob, o.x, o.gapTop, o.topLen); Art.ObstBot(c, ob, o.x, o.gapBot, o.botLen);
            }
            foreach (var cn in g.coins)
            {
                if (cn.gold) c.Radial2(cn.x, cn.y, 4, 30, Col.Rgb(255, 220, 110, .55f), Col.Rgb(255, 220, 110, 0));
                c.Coin(cn.x, cn.y + Mathf.Sin(cn.spin * .5f) * 3, cn.gold ? 14 : 12, cn.spin, cn.gold);
            }
            foreach (var s in g.sparks) { c.Alpha = U.Clamp(s.life * 2, 0, 1); c.FillRect(s.x - 1.5f, s.y - 1.5f, 3, 3, SparkCol); }
            c.Alpha = 1;
            DrawGround();
            if (g.state != State.Over)
            {
                if (e > 0 && wx.dark) c.Radial2(g.px, g.py, 6, 62, Col.Rgb(255, 240, 205, .34f * e), Col.Rgb(255, 240, 205, 0));
                g.trail?.Draw(c);
                c.Save(); c.Translate(g.px, g.py); c.Rotate(g.angle); c.Plane(Save.Now.sel, g.prop); c.Restore();
            }
            else g.trail?.Draw(c);
            DrawParticles(wx); if (wx.fog) DrawFog(e, true);
            if (e > 0) c.FillRect(0, 0, Data.W, Data.H, wx.veil.A(e));
            g.boom?.Draw(c);
            c.Restore();
            if (g.flash > 0) c.FillRect(0, 0, Data.W, Data.H, Col.Rgb(225, 232, 255, Mathf.Min(g.flash, 1) * .3f));
            if (g.hit > 0) c.FillRect(0, 0, Data.W, Data.H, Col.Rgb(255, 250, 235, g.hit * .5f));
            if (g.state != State.Menu)
            {
                c.R(Data.W - 106, 14, 92, 34, 6, Col.Rgb(20, 24, 18, .5f)); c.Coin(Data.W - 88, 31, 11, 0);
                if (g.mult > 1) c.R(Data.W - 106, 52, 92, 26, 6, Col.Rgb(142, 42, 30, .78f));
            }
            if (Dbg.boxes && g.state != State.Menu)
            {
                c.StrokeRect(g.px - 22, g.py - 9, 44, 18, Col.Parse("#ff2a6a"), 2);
                foreach (var o in g.obs)
                {
                    c.BeginPath();
                    for (int d = 0; d <= 120; d += 6) { c.MoveTo(o.x - ob.TopP(d), o.gapTop - d); c.LineTo(o.x + ob.TopP(d), o.gapTop - d); c.MoveTo(o.x - ob.BotP(d), o.gapBot + d); c.LineTo(o.x + ob.BotP(d), o.gapBot + d); }
                    c.Stroke(Col.Parse("#2affd0"), 2);
                }
            }
            if (Dbg.fps) c.FillRect(8, Data.H - 62, 210, 26, new Color(0, 0, 0, .55f));
        }

        void PlaceKrak(Boom b)
        {
            if (b.id != "comic" || b.t >= 1.5f) return;
            float t = b.t, s = t < .18f ? t / .18f * 1.12f : t > 1.2f ? Mathf.Max(0, (1.5f - t) / .3f) : 1 + Mathf.Sin(t * 16) * .02f;
            krak.style.display = DisplayStyle.Flex; krak.style.left = b.x - 120; krak.style.top = b.y - 24; krak.style.width = 240; krak.style.height = 48;
            krak.style.scale = new Scale(new Vector3(s, s, 1)); krak.style.rotate = new Rotate(new Angle(-.1f, AngleUnit.Radian));
        }

        static readonly Color SparkCol = Col.Parse("#f4f7fa"), SunCore = Col.Parse("#fff6d6");
        void DrawSky()
        {
            var g = G; float w = g.weather; var r = g.region;
            c.VGradient(0, 0, Data.W, Data.H, new[] { 0f, 1f }, new[] { Wmix(r.skyTop, w), Wmix(r.skyBot, w) });
            if (w < 1)
            {
                c.Alpha = 1 - w;
                c.Radial(390, 110, 10, 90, new[] { 0f, .35f, 1f }, new[] { Col.Rgb(255, 248, 215, 1), Col.Rgb(255, 240, 190, .55f), Col.Rgb(255, 240, 190, 0) });
                c.CI(390, 110, 26, SunCore); c.Alpha = 1;
            }
        }

        void CloudLayer(List<Cloud> list, float alpha, float darken)
        {
            var g = G; var col = Wmix(CLOUD_C, Mathf.Min(2, g.weather + darken));
            c.Alpha = alpha * (g.region.wx.dark ? 1 : 1 - g.EventLevel * .5f);
            foreach (var h in list) { c.Save(); c.Translate(h.x, h.y); c.Scale(h.sx, h.sy); c.Puff(0, h.r * .15f, h.r, new Color(0, 0, 0, .08f)); c.Puff(0, 0, h.r, col); c.Restore(); }
            c.Alpha = 1;
        }

        static readonly Color[] AuroraCols = { Col.Rgb(90, 255, 170), Col.Rgb(90, 220, 255), Col.Rgb(190, 120, 255) };
        static readonly Color BoltCol = Col.Parse("#f4f6ff"), BoltGlow = Col.Parse("#b8c8ff"), Funnel1 = Col.Parse("#3b382c"), Funnel2 = Col.Parse("#6b6450"), FunnelDust = Col.Parse("#8a8060");
        void StormBackdrop(WeatherDef wx, float e)
        {
            if (e <= 0) return; var g = G; float GROUND = Data.GROUND, W = Data.W;
            c.Save();
            if (wx.aurora) for (int k = 0; k < 3; k++)
                {
                    var pts = new List<float>();
                    for (float x = 0; x <= W; x += 16) { pts.Add(x); pts.Add(70 + k * 34 + Mathf.Sin(x * .014f + g.time * .7f + k) * 34); }
                    for (float x = W; x >= 0; x -= 16) { pts.Add(x); pts.Add(280 + k * 30 + Mathf.Sin(x * .018f + g.time * .5f + k * 2) * 30); }
                    var col = AuroraCols[k];
                    c.PolyVGradient(pts.ToArray(), 60 + k * 30, 300 + k * 30, new[] { 0f, .35f, 1f }, new[] { col.A(0), col.A(.42f * e), col.A(0) });
                }
            foreach (var b in g.bolts)
            {
                c.Alpha = b.life > .3f ? 1 : (Random.value < .5f ? .9f : .25f);
                if ((Dbg.quality ?? g.quality) == 0) { BoltPath(b.main); c.Stroke(BoltGlow.A(.35f), 9, UnityEngine.UIElements.LineCap.Round, LineJoin.Round); }
                BoltPath(b.main); c.Stroke(BoltCol, 3.2f, UnityEngine.UIElements.LineCap.Butt, LineJoin.Round);
                foreach (var br in b.branches) { BoltPath(br); c.Stroke(BoltCol, 1.4f, UnityEngine.UIElements.LineCap.Butt, LineJoin.Round); }
            }
            c.Alpha = 1;
            if (wx.guns && g.gun > 0) c.Radial2(g.gunX, GROUND - 130, 4, 130, g.gunCol.A(g.gun * .8f), g.gunCol.A(0));
            if (wx.beams) for (int k = 0; k < 2; k++)
                {
                    float bx = 110 + k * 250, a = -Mathf.PI / 2 + Mathf.Sin(g.time * .6f + k * 2.2f) * .55f;
                    c.PolyLinear(new[] { bx - 4, GROUND, bx + Mathf.Cos(a - .09f) * 680, GROUND + Mathf.Sin(a - .09f) * 680, bx + Mathf.Cos(a + .09f) * 680, GROUND + Mathf.Sin(a + .09f) * 680, bx + 4, GROUND },
                        bx, GROUND, bx + Mathf.Cos(a) * 640, GROUND + Mathf.Sin(a) * 640, Col.Rgb(255, 250, 215, .5f * e), Col.Rgb(255, 250, 215, 0));
                }
            if (wx.funnel)
            {
                float fx = 330 + Mathf.Sin(g.time * .35f) * 70;
                for (int i = 0; i < 30; i++)
                {
                    float k = i / 29f, y = GROUND - 30 - k * 420, ww = 12 + k * k * 110; c.Alpha = .62f * e;
                    c.EllipseFill(fx + Mathf.Sin(g.time * 3 - k * 6) * (6 + 16 * (1 - k)) + k * 40, y, ww, 24 + k * 16, 0, i % 2 == 1 ? Funnel1 : Funnel2);
                }
                c.Alpha = .5f * e; for (int i = 0; i < 8; i++) c.Puff(fx + Mathf.Cos(g.time * 4 + i) * 34, GROUND - 24 + Mathf.Sin(i * 2) * 10, 12, FunnelDust); c.Alpha = 1;
            }
            c.Restore();
        }
        void BoltPath(List<Vector2> pts) { c.BeginPath(); for (int i = 0; i < pts.Count; i++) { if (i == 0) c.MoveTo(pts[i].x, pts[i].y); else c.LineTo(pts[i].x, pts[i].y); } }

        static readonly Color Ember1 = Col.Parse("#ffe08a"), Ember2 = Col.Parse("#ff6a2a");
        void DrawLand(WeatherDef wx, float e)
        {
            var g = G; float y = Data.GROUND - TILE_H + 4, off = (g.scroll * .22f) % (TILE_W * 2);
            for (int k = 0; k < 4; k++)
            {
                float x = k * TILE_W - off; if (!(x > -TILE_W && x < Data.W)) continue; bool mir = k % 2 == 1;
                if (wx.volcano && e > 0)
                {
                    float vx = mir ? x + TILE_W - 472 : x + 472, vy = y + 96;
                    c.Radial2(vx, vy, 4, 190, Col.Rgb(255, 120, 40, .85f * e), Col.Rgb(255, 60, 20, 0));
                    c.Alpha = e; for (int i = 0; i < 22; i++) { float kk = (g.time * .6f + i / 22f) % 1, a = (i * 2.4f) % 1.4f - .7f; c.CI(vx + a * 110 * kk, vy - 150 * kk + 190 * kk * kk, 3.4f * (1 - kk) + 1, kk < .4f ? Ember1 : Ember2); } c.Alpha = 1;
                }
                c.Save(); if (mir) { c.Translate(x + TILE_W, y); c.Scale(-1, 1); } else c.Translate(x, y); Art.Land(c, g.region.scene, 0, 0, TILE_W + .6f, TILE_H); c.Restore();
            }
            // haze pushes the landscape back so that obstacles read clearly
            var hz = Wmix(g.region.skyBot, g.weather); float a2 = .3f + .2f * Mathf.Min(1, g.weather / 2), span = (Data.GROUND - y) / TILE_H;
            c.VGradient(0, y, Data.W, TILE_H, new[] { 0f, .45f * span, span }, new[] { hz.A(0), hz.A(a2), hz.A(a2) });
        }

        void DrawFog(float e, bool front)
        {
            foreach (var f in G.fogs) if (f.front == front)
                {
                    float a = (front ? .3f : .6f) * e; var col = Col.Rgb(222, 228, 229);
                    c.Radial2(f.x, f.y, 4, f.w, col.A(a), col.A(0), f.h / f.w * 1.4f);
                }
        }

        static readonly Color Rain = Col.Rgb(205, 215, 232, .5f), Spray = Col.Rgb(235, 245, 248, .5f), Hail = Col.Rgb(240, 247, 252, .9f), Snow = Col.Rgb(255, 255, 255, .88f), Ash = Col.Rgb(190, 180, 174, .75f),
            Ash1 = Col.Parse("#ffb13a"), Ash2 = Col.Parse("#e8582a"), Petal1 = Col.Parse("#f9c6d4"), Petal2 = Col.Parse("#f2a6bc"), LeafVein = Col.Rgb(60, 35, 10, .5f);
        static readonly Color[] LeafCols = { Col.Parse("#b8742a"), Col.Parse("#8a5a22"), Col.Parse("#c8962e"), Col.Parse("#6f7a2e") };
        void DrawParticles(WeatherDef wx)
        {
            var g = G; var D = g.drops;
            if (D.Count > 0)
            {
                float vx = wx.vx, vy = wx.vy, m = Mathf.Max(1e-3f, Mathf.Sqrt(vx * vx + vy * vy));
                if (wx.k == "rain")
                {
                    c.BeginPath(); foreach (var d in D) { float l = 15 * d.z; c.MoveTo(d.x, d.y); c.LineTo(d.x - vx / m * l, d.y - vy / m * l); } c.Stroke(Rain, 1.1f);
                    if (wx.spray) for (int i = 0; i < D.Count; i += 3) { var d = D[i]; c.FillRect(d.x, Data.GROUND - 4 - Mathf.Abs(Mathf.Sin(g.time * 2 + d.w)) * 46, 2.2f, 2.2f, Spray); }
                }
                else if (wx.k == "sand") { c.BeginPath(); foreach (var d in D) { c.MoveTo(d.x, d.y); c.LineTo(d.x + 15 * d.z, d.y - 1); } c.Stroke(wx.dust.A(.6f), 1.6f); }
                else if (wx.k == "hail") { c.BeginPath(); foreach (var d in D) c.Arc(d.x, d.y, 2.6f * d.z); c.Fill(Hail); }
                else if (wx.k == "snow") { c.BeginPath(); foreach (var d in D) c.Arc(d.x, d.y, 2.3f * d.z); c.Fill(Snow); }
                else if (wx.k == "ash") for (int i = 0; i < D.Count; i++) { var d = D[i]; if (i % 4 != 0) c.FillRect(d.x, d.y, 3 * d.z, 2 * d.z, Ash); else c.CI(d.x, d.y, 1.8f * d.z, Mathf.Sin(g.time * 6 + d.w) > 0 ? Ash1 : Ash2); }
            }
            foreach (var q in g.petals)
            {
                c.Save(); c.Translate(q.x, q.y); c.Rotate(q.w);
                if (wx.leaf)
                {
                    float s = 1.5f * q.z; var col = LeafCols[((int)(q.z * 10)) % 4];
                    c.BeginPath(); c.Ellipse(0, 0, 5 * s, 2.6f * s); c.Arc(-2.4f * s, 0, 2.2f * s); c.Arc(2.4f * s, 0, 2.2f * s); c.Fill(col);
                    c.LN(LeafVein, .7f, -6 * s, 0, 5 * s, 0);
                }
                else c.EllipseFill(0, 0, 4.4f * q.z, 2.2f * q.z, 0, q.z > 1 ? Petal1 : Petal2);
                c.Restore();
            }
        }

        void DrawGround()
        {
            var g = G; float GROUND = Data.GROUND, W = Data.W;
            c.FillRect(0, GROUND, W, Data.H - GROUND, g.region.groundA);
            float off = g.scroll % 46; c.BeginPath();
            for (float x = -off; x < W + 46; x += 46) { c.Ellipse(x, GROUND + 8, 16, 5); c.Ellipse(x + 24, GROUND + 22, 12, 4); }
            c.Fill(g.region.groundB);
            c.FillRect(0, GROUND, W, 2.5f, new Color(1, 1, 1, .2f));
        }
    }
}
