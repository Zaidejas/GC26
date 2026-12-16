using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace GC26.Soaringplane
{
    /// <summary>
    /// drawChart(): after a crash, an old aeronautical chart of an invented area with the route from the aerodrome
    /// and a red cross at the last known position. The same seeded draw runs twice: once with a Ctx for the
    /// picture, once with a text layer for the lettering.
    /// </summary>
    public static class Chart
    {
        static int seed0; static string regionId; static Color ground; static float sd;
        public static void New(Game g)
        {
            regionId = g.region.id; ground = g.region.groundA;
            seed0 = (int)(((long)g.score * 7919 + regionId.Length * 104729L + Mathf.FloorToInt(g.scroll * 13)) % 2147483646 + 1);
        }

        static float Rr() { sd = (float)((double)sd * 16807 % 2147483647); return sd / 2147483647f; }

        static readonly Color Ink = Col.Parse("#3a2a18"), Red = Col.Parse("#8e2a1e"), Brown = Col.Parse("#5a4020"), Paper = Col.Parse("#e9dcb6");

        /// <summary>Draws the chart (c != null) or its lettering (text != null).</summary>
        public static void Draw(Ctx c, VisualElement text)
        {
            if (regionId == null) return;
            sd = seed0; const float w = 480, h = 960;
            void T(string s, float x, float y, float size, Color col, bool title, TextAnchor align = TextAnchor.MiddleCenter, bool halo = false)
            {
                if (text == null) return;
                var l = K.Lbl(s, null, text, title); l.style.position = Position.Absolute; l.style.fontSize = size; l.style.color = col; l.style.whiteSpace = WhiteSpace.NoWrap;
                l.style.unityTextAlign = align; l.style.top = y - size; l.style.height = size * 2; l.pickingMode = PickingMode.Ignore;
                if (align == TextAnchor.MiddleLeft) { l.style.left = x; l.style.width = 300; }
                else if (align == TextAnchor.MiddleRight) { l.style.left = x - 300; l.style.width = 300; }
                else { l.style.left = x - 200; l.style.width = 400; }
                   // the canvas halo is left out: a UI Toolkit outline eats into the letters
            }
            if (c != null) { Art.Parchment(c, w, h); c.FillRect(0, 0, w, h, ground.A(.1f)); }
            bool left = Rr() < .5f; float cx0 = left ? 60 + Rr() * 50 : w - 60 - Rr() * 50, ph = Rr() * Data.TAU;
            float Coast(float y) => cx0 + Mathf.Sin(y * .018f + ph) * 26 + Mathf.Sin(y * .07f + ph) * 6;
            if (c != null)
            {
                var sea = new List<float> { left ? 0 : w, 0 }; for (float y = 0; y <= h; y += 20) { sea.Add(Coast(y)); sea.Add(y); } sea.Add(left ? 0 : w); sea.Add(h);
                c.PL(Col.Rgb(120, 160, 170, .32f), sea.ToArray());
                c.BeginPath(); for (float y = 0; y <= h; y += 20) { if (y == 0) c.MoveTo(Coast(y), y); else c.LineTo(Coast(y), y); } c.Stroke(Brown, 1.4f);
                c.BeginPath();   // seaHatch, kept to the sea side of the coast
                for (int i = 0; i < 110; i++)
                {
                    float x = (i * 53) % w, y = (i * 37) % h, coast = Coast(y); if (left ? x + 16 > coast : x < coast) continue;
                    c.MoveTo(x, y); c.QuadTo(x + 4, y - 3, x + 8, y); c.QuadTo(x + 12, y + 3, x + 16, y);
                }
                c.Stroke(Col.Rgb(80, 100, 110, .25f), 1);
                c.BeginPath(); for (float x = 80; x < w; x += 80) { c.MoveTo(x, 90); c.LineTo(x, h - 20); } for (float y = 170; y < h - 20; y += 80) { c.MoveTo(14, y); c.LineTo(w - 14, y); } c.Stroke(Col.Rgb(110, 80, 40, .28f), 1);
            }
            for (int i = 0; i < 6; i++) T("ABCDEF"[i].ToString(), 40 + i * 80, 100, 11, Ink.A(.7f), false);
            for (int i = 0; i < 10; i++) T((i + 1).ToString(), 22, 130 + i * 80, 11, Ink.A(.7f), false);
            for (int k = 0; k < 6; k++)
            {
                float hx = 50 + Rr() * 380, hy = 150 + Rr() * 740; int n = 3 + (int)(Rr() * 4); float p2 = Rr() * Data.TAU;
                if (c == null) continue;
                for (int j = 1; j <= n; j++)
                {
                    c.BeginPath();
                    for (int i = 0; i <= 48; i++) { float a = i / 48f * Data.TAU, r = j * 14 * (1 + .2f * Mathf.Sin(a * 3 + p2) + .1f * Mathf.Sin(a * 5 + p2 * 2)); float X = hx + Mathf.Cos(a) * r * 1.3f, Y = hy + Mathf.Sin(a) * r; if (i == 0) c.MoveTo(X, Y); else c.LineTo(X, Y); }
                    c.Stroke(Col.Rgb(150, 100, 50, .55f - j * .05f), j == n ? 1.4f : .9f);
                }
            }
            float r1 = Rr() * w, r2 = Rr() * w, r3 = Rr() * w, r4 = Rr() * w;
            if (c != null) { c.BeginPath(); c.MoveTo(r1, 90); c.BezierTo(r2, 300, r3, 600, r4, h); c.Stroke(Col.Rgb(70, 120, 150, .7f), 2.6f); }
            float ry = 320 + Rr() * 380, rc = ry + (Rr() - .5f) * 220, re = ry + (Rr() - .5f) * 140;
            if (c != null)
            {   // the railway: a line with sleepers across it
                c.BeginPath(); c.MoveTo(0, ry); c.QuadTo(w / 2, rc, w, re); c.Stroke(Ink, 1.5f);
                c.BeginPath();
                for (float s = 0; s <= 1; s += 1 / 56f)
                {
                    float x = (1 - s) * (1 - s) * 0 + 2 * (1 - s) * s * (w / 2) + s * s * w, y = (1 - s) * (1 - s) * ry + 2 * (1 - s) * s * rc + s * s * re;
                    float dx = 2 * (1 - s) * (w / 2) + 2 * s * (w - w / 2), dy = 2 * (1 - s) * (rc - ry) + 2 * s * (re - rc), m = Mathf.Sqrt(dx * dx + dy * dy); float nx = -dy / m * 3.5f, ny = dx / m * 3.5f;
                    c.MoveTo(x - nx, y - ny); c.LineTo(x + nx, y + ny);
                }
                c.Stroke(Ink, 1.5f);
            }
            string sym = regionId switch { "af_jungle" or "africa" or "af_cape" => "tree", "af_dunes" or "af_sahel" => "dune", "af_river" => "palm", "af_coast" => "house", _ => "tree" };
            for (int i = 0; i < 46; i++) { float x = 20 + Rr() * (w - 40), y = 110 + Rr() * (h - 140); if (c != null) Glyph(c, sym, x, y); }
            for (int i = 0; i < 4; i++) { float x = 40 + Rr() * 400, y = 130 + Rr() * 760; if (c != null) { c.CI(x, y, 5, Ink); c.CI(x, y, 2.4f, Paper); } }
            float fx = 300 + Rr() * 120, fy = 830 + Rr() * 70, cx = 110 + Rr() * 260, cy = 160 + Rr() * 50;
            if (c != null)
            {
                c.BeginPath(); c.Arc(fx, fy, 16); c.Stroke(Ink, 2); c.LN(Ink, 3, fx - 13, fy - 5, fx + 13, fy + 5, fx - 5, fy + 13, fx + 5, fy - 13);
                Dashed(c, fx, fy, fx - 220, fy - 300, cx + 220, cy + 320, cx, cy);
                c.BeginPath(); c.MoveTo(cx - 13, cy - 13); c.LineTo(cx + 13, cy + 13); c.MoveTo(cx + 13, cy - 13); c.LineTo(cx - 13, cy + 13); c.Stroke(Red, 5, LineCap.Round);
                c.BeginPath(); c.Arc(cx, cy, 23); c.Stroke(Red, 2);
            }
            T("AERODROME", fx, fy + 28, 11, Ink, false, TextAnchor.MiddleCenter, true);
            float side = cx > 240 ? -1 : 1;
            if (c != null) { c.Save(); c.Translate(cx + side * 44, cy - 34); c.Rotate(side > 0 ? .9f : Mathf.PI - .9f); if (side < 0) c.Scale(1, -1); c.Scale(.55f); c.Plane(Save.Now.sel, 0); c.Restore(); }
            string Deg(float v) => $"{(int)v}°{((int)((v % 1) * 60)).ToString("00")}′";
            var al = side > 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            T(L.T("crash"), cx + side * 32, cy + 3, 14, Red, false, al);
            string coords = $"{Deg(Rr() * 40)} · {Deg(Rr() * 40)}"; T(coords, cx + side * 32, cy + 22, 12, Red, false, al);
            if (c != null) { c.R(50, 22, 380, 60, 4, Col.Rgb(233, 220, 182, .95f)); c.StrokeRect(54, 26, 372, 52, Ink, 2); c.StrokeRect(58, 30, 364, 44, Ink, .8f); }
            T(L.Region(regionId).name, 240, 46, 22, Ink, true, TextAnchor.MiddleCenter, true);
            string sheet = $"№ {(int)(Rr() * 90) + 10}-{"ABCDEFGH"[(int)(Rr() * 8)]} · 1 : 250 000"; T(sheet, 240, 66, 12, Col.Parse("#6b5232"), false, TextAnchor.MiddleCenter, true);
            if (c != null)
            {
                Art.Compass(c, 62, 900, 30);
                for (int i = 0; i < 4; i++) c.FillRect(330 + i * 28, 912, 28, 6, i % 2 == 1 ? Paper : Ink); c.StrokeRect(330, 912, 112, 6, Ink, 1);
            }
            T("N", 62, 900 - 30 - 9, 14, Ink, true, TextAnchor.MiddleCenter, true);
            T("0", 330, 927, 10, Ink, false); T("5", 386, 927, 10, Ink, false); T("10 km", 442, 927, 10, Ink, false);
            float sx = 390 - Rr() * 260, sy = 300 + Rr() * 400;
            if (c != null)
            {
                c.BeginPath(); c.ArcTo(sx, sy, 38, .3f, 5.6f); c.Stroke(Col.Rgb(120, 80, 30, .16f), 6);
                c.LN(new Color(1, 1, 1, .22f), 2, w / 2, 0, w / 2, h); c.LN(Col.Rgb(90, 60, 20, .12f), 1.5f, w / 2 + 2, 0, w / 2 + 2, h);
                c.LN(Col.Rgb(90, 60, 20, .1f), 1.5f, 0, h / 3, w, h / 3, 0, h * 2 / 3, w, h * 2 / 3);
                c.StrokeRect(6, 6, w - 12, h - 12, Ink, 3); c.StrokeRect(11, 11, w - 22, h - 22, Ink, 1);
            }
        }

        static void Glyph(Ctx c, string k, float x, float y)
        {
            if (k == "tree") { c.LN(Col.Rgb(70, 60, 30, .6f), 1, x, y, x, y + 5); c.CI(x, y - 1, 3.6f, Col.Rgb(80, 110, 60, .55f)); }
            else if (k == "dune") { c.BeginPath(); c.ArcTo(x, y + 5, 8, Mathf.PI * 1.15f, Mathf.PI * 1.85f); c.Stroke(Col.Rgb(150, 100, 40, .55f), 1.2f); }
            else if (k == "palm") c.LN(Col.Rgb(70, 90, 40, .6f), 1.2f, x, y + 6, x + 1, y - 4, x + 1, y - 4, x - 5, y - 2, x + 1, y - 4, x + 7, y - 2, x + 1, y - 4, x + 1, y - 9);
            else c.FillRect(x - 3, y - 3, 6, 6, Col.Rgb(58, 42, 24, .5f));
        }

        /// <summary>The red dashed route ([8, 6] dashes) along a cubic Bézier.</summary>
        static void Dashed(Ctx c, float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i <= 160; i++)
            {
                float t = i / 160f, u = 1 - t;
                pts.Add(new Vector2(u * u * u * x0 + 3 * u * u * t * x1 + 3 * u * t * t * x2 + t * t * t * x3, u * u * u * y0 + 3 * u * u * t * y1 + 3 * u * t * t * y2 + t * t * t * y3));
            }
            c.BeginPath(); float acc = 0; bool on = true; float left = 8;
            for (int i = 1; i < pts.Count; i++)
            {
                var a = pts[i - 1]; var b = pts[i]; float d = Vector2.Distance(a, b), pos = 0;
                while (pos < d)
                {
                    float step = Mathf.Min(left, d - pos); var p0 = Vector2.Lerp(a, b, pos / d); var p1 = Vector2.Lerp(a, b, (pos + step) / d);
                    if (on) { c.MoveTo(p0.x, p0.y); c.LineTo(p1.x, p1.y); }
                    pos += step; left -= step; if (left <= 0) { on = !on; left = on ? 8 : 6; }
                }
                acc += d;
            }
            c.Stroke(Red, 2.6f);
        }
    }
}
