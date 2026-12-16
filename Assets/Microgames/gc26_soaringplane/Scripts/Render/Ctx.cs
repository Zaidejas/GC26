using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace GC26.Soaringplane
{
    /// <summary>
    /// A small Canvas2D-like painter on top of UI Toolkit's MeshGenerationContext, so drawing code ported from
    /// soaring-plane.html keeps its shape: save/restore, translate/scale/rotate, globalAlpha, paths with fill and
    /// stroke (Painter2D, anti-aliased), gradients (vertex colours) and images (textured quads).
    /// Coordinates are the canvas ones: 480 × 960, y down.
    /// </summary>
    public sealed class Ctx
    {
        MeshGenerationContext mgc; Painter2D p;
        public Matrix2 M = Matrix2.Identity; public float Alpha = 1;
        readonly Stack<(Matrix2, float)> stack = new();
        readonly List<Vector2> pts = new(); bool open;

        public void Begin(MeshGenerationContext m, Matrix2 view) { mgc = m; p = m.painter2D; M = view; Alpha = 1; stack.Clear(); }

        // ---- state
        public void Save() => stack.Push((M, Alpha));
        public void Restore() { if (stack.Count > 0) (M, Alpha) = stack.Pop(); }
        public void Translate(float x, float y) => M = M.Translate(x, y);
        public void Scale(float x, float y) => M = M.Scale(x, y);
        public void Scale(float s) => M = M.Scale(s, s);
        public void Rotate(float r) => M = M.Rotate(r);
        Color A(Color c) { c.a *= Alpha; return c; }
        Vector2 T(float x, float y) => M.Apply(x, y);
        int Segs(float r) => Mathf.Clamp(Mathf.CeilToInt(r * M.MeanScale * .7f), 10, 72);

        // ---- paths (canvas semantics, but every arc starts its own sub-path)
        public void BeginPath() { p.BeginPath(); open = false; }
        public void MoveTo(float x, float y) { p.MoveTo(T(x, y)); open = true; }
        public void LineTo(float x, float y) { if (!open) MoveTo(x, y); else p.LineTo(T(x, y)); }
        public void ClosePath() { if (open) p.ClosePath(); open = false; }
        public void Arc(float x, float y, float r, float a0 = 0, float a1 = Data.TAU, bool ccw = false) => EllipsePath(x, y, r, r, 0, a0, a1, ccw, false);
        public void Ellipse(float x, float y, float rx, float ry, float rot = 0, float a0 = 0, float a1 = Data.TAU) => EllipsePath(x, y, rx, ry, rot, a0, a1, false, false);
        /// <summary>Arc that continues the current sub-path, like canvas arc() after lineTo().</summary>
        public void ArcTo(float x, float y, float r, float a0, float a1, bool ccw = false) => EllipsePath(x, y, r, r, 0, a0, a1, ccw, true);

        void EllipsePath(float x, float y, float rx, float ry, float rot, float a0, float a1, bool ccw, bool join)
        {
            float span = a1 - a0; if (ccw) span = -((a0 - a1) % Data.TAU + Data.TAU) % Data.TAU; if (ccw && span == 0) span = -Data.TAU;
            if (!ccw && span > Data.TAU) span = Data.TAU;
            bool full = Mathf.Abs(Mathf.Abs(span) - Data.TAU) < 1e-4f;
            int n = Mathf.Max(3, Mathf.CeilToInt(Segs(Mathf.Max(rx, ry)) * Mathf.Abs(span) / Data.TAU));
            float cr = Mathf.Cos(rot), sr = Mathf.Sin(rot);
            for (int i = 0; i <= n; i++)
            {
                if (full && i == n) break;
                float a = a0 + span * i / n, ex = Mathf.Cos(a) * rx, ey = Mathf.Sin(a) * ry;
                float px = x + ex * cr - ey * sr, py = y + ex * sr + ey * cr;
                if (i == 0 && !(join && open)) MoveTo(px, py); else LineTo(px, py);
            }
            if (full) ClosePath();
        }

        public void QuadTo(float cx, float cy, float x, float y) { p.QuadraticCurveTo(T(cx, cy), T(x, y)); }
        public void BezierTo(float c1x, float c1y, float c2x, float c2y, float x, float y) { p.BezierCurveTo(T(c1x, c1y), T(c2x, c2y), T(x, y)); }
        public void RectPath(float x, float y, float w, float h) { MoveTo(x, y); LineTo(x + w, y); LineTo(x + w, y + h); LineTo(x, y + h); ClosePath(); }
        public void RoundRectPath(float x, float y, float w, float h, float r)
        {
            r = Mathf.Min(r, Mathf.Min(Mathf.Abs(w), Mathf.Abs(h)) / 2);
            if (r <= .01f) { RectPath(x, y, w, h); return; }
            MoveTo(x + r, y); LineTo(x + w - r, y); ArcTo(x + w - r, y + r, r, -Mathf.PI / 2, 0); LineTo(x + w, y + h - r);
            ArcTo(x + w - r, y + h - r, r, 0, Mathf.PI / 2); LineTo(x + r, y + h); ArcTo(x + r, y + h - r, r, Mathf.PI / 2, Mathf.PI);
            LineTo(x, y + r); ArcTo(x + r, y + r, r, Mathf.PI, Mathf.PI * 1.5f); ClosePath();
        }

        public void Fill(Color c) { if (c.a * Alpha <= 0.002f) return; p.fillColor = A(c); p.Fill(FillRule.NonZero); }
        public void Stroke(Color c, float width, LineCap cap = LineCap.Butt, LineJoin join = LineJoin.Miter)
        {
            if (c.a * Alpha <= 0.002f) return;
            p.strokeColor = A(c); p.lineWidth = Mathf.Max(.05f, width * M.MeanScale); p.lineCap = cap; p.lineJoin = join; p.Stroke();
        }

        // ---- the helpers of the HTML: CI, R, PL, LN
        public void CI(float x, float y, float r, Color c) { if (r <= 0) return; BeginPath(); Arc(x, y, r); Fill(c); }
        public void EllipseFill(float x, float y, float rx, float ry, float rot, Color c) { if (rx <= 0 || ry <= 0) return; BeginPath(); Ellipse(x, y, rx, ry, rot); Fill(c); }
        public void R(float x, float y, float w, float h, float r, Color c) { BeginPath(); RoundRectPath(x, y, w, h, r); Fill(c); }
        public void FillRect(float x, float y, float w, float h, Color c) { BeginPath(); RectPath(x, y, w, h); Fill(c); }
        public void StrokeRect(float x, float y, float w, float h, Color c, float width) { BeginPath(); RectPath(x, y, w, h); Stroke(c, width); }
        public void PL(Color c, params float[] xy) { BeginPath(); MoveTo(xy[0], xy[1]); for (int i = 2; i < xy.Length; i += 2) LineTo(xy[i], xy[i + 1]); ClosePath(); Fill(c); }
        /// <summary>LN: a list of segments x0,y0,x1,y1, … stroked with round caps.</summary>
        public void LN(Color c, float w, params float[] seg)
        {
            BeginPath(); for (int i = 0; i + 3 < seg.Length; i += 4) { MoveTo(seg[i], seg[i + 1]); LineTo(seg[i + 2], seg[i + 3]); }
            Stroke(c, w, LineCap.Round);
        }

        /// <summary>The cloud puff of the HTML: three overlapping circles.</summary>
        /// <summary>
        /// The cloud puff of the HTML: three overlapping circles, filled as their union. Painter2D would show
        /// anti-aliasing seams where sub-paths overlap, so the outline is built as one polygon (it is star-shaped).
        /// </summary>
        public void Puff(float x, float y, float s, Color c)
        {
            if (s <= 0 || c.a * Alpha <= .002f) return;
            var cs = PuffCircles; cs[0] = new Vector3(x, y, s); cs[1] = new Vector3(x + s * .9f, y + s * .2f, s * .75f); cs[2] = new Vector3(x - s * .9f, y + s * .25f, s * .65f);
            puffPts.Clear(); float cx = x, cy = y + s * .15f; int n = Mathf.Clamp(Segs(s), 16, 48);
            for (int k = 0; k < 3; k++)
                for (int i = 0; i < n; i++)
                {
                    float a = i * Data.TAU / n, px = cs[k].x + Mathf.Cos(a) * cs[k].z, py = cs[k].y + Mathf.Sin(a) * cs[k].z; bool inside = false;
                    for (int j = 0; j < 3 && !inside; j++) if (j != k) { float dx = px - cs[j].x, dy = py - cs[j].y; inside = dx * dx + dy * dy < cs[j].z * cs[j].z * .999f; }
                    if (!inside) puffPts.Add(new Vector3(px, py, Mathf.Atan2(py - cy, px - cx)));
                }
            puffPts.Sort((a, b) => a.z.CompareTo(b.z));
            BeginPath(); for (int i = 0; i < puffPts.Count; i++) { if (i == 0) MoveTo(puffPts[i].x, puffPts[i].y); else LineTo(puffPts[i].x, puffPts[i].y); } ClosePath(); Fill(c);
        }
        static readonly List<float> radiiBuf = new(); static readonly List<Color> colsBuf = new();
        static readonly Vector3[] PuffCircles = new Vector3[3]; static readonly List<Vector3> puffPts = new();

        // ---- gradients, built as coloured meshes
        static readonly List<Vertex> vb = new(); static readonly List<ushort> ib = new();
        Vertex V(Vector2 pos, Color c, Vector2 uv = default) => new Vertex { position = new Vector3(pos.x, pos.y, Vertex.nearZ), tint = A(c), uv = uv };

        void Flush(Texture tex = null)
        {
            if (vb.Count == 0) return;
            var md = mgc.Allocate(vb.Count, ib.Count, tex);
            for (int i = 0; i < vb.Count; i++) md.SetNextVertex(vb[i]);   // no ToArray: one garbage array per draw call added up to several GCs a second
            for (int i = 0; i < ib.Count; i++) md.SetNextIndex(ib[i]);
            vb.Clear(); ib.Clear();
        }

        /// <summary>A rectangle filled with a vertical gradient: stops at y positions (0..1 of the rect) and colours.</summary>
        public void VGradient(float x, float y, float w, float h, float[] stops, Color[] cols)
        {
            for (int i = 0; i < stops.Length; i++)
            {
                float yy = y + h * stops[i]; ushort b = (ushort)vb.Count;
                vb.Add(V(T(x, yy), cols[i])); vb.Add(V(T(x + w, yy), cols[i]));
                if (i > 0) { ib.Add((ushort)(b - 2)); ib.Add((ushort)(b - 1)); ib.Add(b); ib.Add(b); ib.Add((ushort)(b - 1)); ib.Add((ushort)(b + 1)); }
            }
            if (stops[0] > 0) { ushort b = (ushort)vb.Count; vb.Add(V(T(x, y), cols[0])); vb.Add(V(T(x + w, y), cols[0])); vb.Add(V(T(x, y + h * stops[0]), cols[0])); vb.Add(V(T(x + w, y + h * stops[0]), cols[0])); ib.Add(b); ib.Add((ushort)(b + 1)); ib.Add((ushort)(b + 2)); ib.Add((ushort)(b + 2)); ib.Add((ushort)(b + 1)); ib.Add((ushort)(b + 3)); }
            float last = stops[stops.Length - 1];
            if (last < 1) { var c = cols[cols.Length - 1]; ushort b = (ushort)vb.Count; vb.Add(V(T(x, y + h * last), c)); vb.Add(V(T(x + w, y + h * last), c)); vb.Add(V(T(x, y + h), c)); vb.Add(V(T(x + w, y + h), c)); ib.Add(b); ib.Add((ushort)(b + 1)); ib.Add((ushort)(b + 2)); ib.Add((ushort)(b + 2)); ib.Add((ushort)(b + 1)); ib.Add((ushort)(b + 3)); }
            Flush();
        }

        /// <summary>Vertical gradient between two colours over [y0, y1], applied to a polygon given as x,y pairs (each vertex coloured by its y).</summary>
        public void PolyVGradient(float[] xy, float y0, float y1, float[] stops, Color[] cols)
        {
            // fan from the centroid; fine for the soft, near-convex shapes that use it (aurora bands, beams)
            float cx = 0, cy = 0; int n = xy.Length / 2; for (int i = 0; i < n; i++) { cx += xy[i * 2]; cy += xy[i * 2 + 1]; }
            cx /= n; cy /= n; ushort b = (ushort)vb.Count; vb.Add(V(T(cx, cy), Sample(stops, cols, (cy - y0) / (y1 - y0))));
            for (int i = 0; i < n; i++) vb.Add(V(T(xy[i * 2], xy[i * 2 + 1]), Sample(stops, cols, (xy[i * 2 + 1] - y0) / (y1 - y0))));
            for (int i = 0; i < n; i++) { ib.Add(b); ib.Add((ushort)(b + 1 + i)); ib.Add((ushort)(b + 1 + (i + 1) % n)); }
            Flush();
        }

        /// <summary>A triangle or quad whose colour runs linearly from c0 at p0 to c1 at p1 (two-stop canvas linear gradient).</summary>
        public void PolyLinear(float[] xy, float x0, float y0, float x1, float y1, Color c0, Color c1)
        {
            float dx = x1 - x0, dy = y1 - y0, L2 = dx * dx + dy * dy; int n = xy.Length / 2; ushort b = (ushort)vb.Count;
            for (int i = 0; i < n; i++) { float t = Mathf.Clamp01(((xy[i * 2] - x0) * dx + (xy[i * 2 + 1] - y0) * dy) / L2); vb.Add(V(T(xy[i * 2], xy[i * 2 + 1]), Color.Lerp(c0, c1, t))); }
            for (int i = 1; i + 1 < n; i++) { ib.Add(b); ib.Add((ushort)(b + i)); ib.Add((ushort)(b + i + 1)); }
            Flush();
        }

        static Color Sample(float[] stops, Color[] cols, float t)
        {
            if (t <= stops[0]) return cols[0];
            for (int i = 1; i < stops.Length; i++) if (t <= stops[i]) return Color.Lerp(cols[i - 1], cols[i], (t - stops[i - 1]) / Mathf.Max(1e-5f, stops[i] - stops[i - 1]));
            return cols[cols.Length - 1];
        }

        /// <summary>Canvas createRadialGradient(x, y, r0, x, y, r1) painted as a disc of radius r1 (sy squashes it into an ellipse).</summary>
        public void Radial(float x, float y, float r0, float r1, float[] stops, Color[] cols, float sy = 1)
        {
            int seg = Segs(r1); var radii = radiiBuf; var cs = colsBuf; radii.Clear(); cs.Clear();
            radii.Add(0); cs.Add(cols[0]);
            for (int i = 0; i < stops.Length; i++) { radii.Add(r0 + (r1 - r0) * stops[i]); cs.Add(cols[i]); }
            ushort c0 = (ushort)vb.Count; vb.Add(V(T(x, y), cs[0]));
            int prevStart = -1;
            for (int k = 1; k < radii.Count; k++)
            {
                if (radii[k] <= 0.001f) { continue; }
                int start = vb.Count;
                for (int i = 0; i < seg; i++) { float a = i * Data.TAU / seg; vb.Add(V(T(x + Mathf.Cos(a) * radii[k], y + Mathf.Sin(a) * radii[k] * sy), cs[k])); }
                for (int i = 0; i < seg; i++)
                {
                    int i1 = (i + 1) % seg;
                    if (prevStart < 0) { ib.Add(c0); ib.Add((ushort)(start + i)); ib.Add((ushort)(start + i1)); }
                    else { ib.Add((ushort)(prevStart + i)); ib.Add((ushort)(start + i)); ib.Add((ushort)(start + i1)); ib.Add((ushort)(prevStart + i)); ib.Add((ushort)(start + i1)); ib.Add((ushort)(prevStart + i1)); }
                }
                prevStart = start;
            }
            Flush();
        }

        public void Radial2(float x, float y, float r0, float r1, Color inner, Color outer, float sy = 1) => Radial(x, y, r0, r1, new[] { 0f, 1f }, new[] { inner, outer }, sy);

        // ---- images
        /// <summary>drawImage: the texture region (sx, sy, sw, sh in texture pixels, top-left origin) into the rect (x, y, w, h).</summary>
        public void Image(Texture2D tex, float x, float y, float w, float h, float sx, float sy, float sw, float sh, Color? tint = null)
        {
            if (!tex) return;
            float u0 = sx / tex.width, u1 = (sx + sw) / tex.width, v0 = 1 - sy / tex.height, v1 = 1 - (sy + sh) / tex.height;
            var c = tint ?? Color.white; ushort b = (ushort)vb.Count;
            vb.Add(V(T(x, y), c, new Vector2(u0, v0))); vb.Add(V(T(x + w, y), c, new Vector2(u1, v0)));
            vb.Add(V(T(x, y + h), c, new Vector2(u0, v1))); vb.Add(V(T(x + w, y + h), c, new Vector2(u1, v1)));
            ib.Add(b); ib.Add((ushort)(b + 1)); ib.Add((ushort)(b + 2)); ib.Add((ushort)(b + 2)); ib.Add((ushort)(b + 1)); ib.Add((ushort)(b + 3));
            Flush(tex);
        }

        public void Image(Texture2D tex, float x, float y, float w, float h, Color? tint = null) { if (tex) Image(tex, x, y, w, h, 0, 0, tex.width, tex.height, tint); }

        // ---- the game's own art
        /// <summary>drawPlane(c, id, t): the baked plane, then its propellers spun by t, as the HTML's prop().</summary>
        public void Plane(string id, float t)
        {
            var a = Data.Art(id);
            Image(a.Tex, -a.ox, -a.oy, a.w / a.k, a.h / a.k, 0, 0, a.w, a.h);   // the png is padded to multiples of 4
            float s = Mathf.Abs(Mathf.Sin(t));
            foreach (var pr in a.props)
            {
                Save(); M = M * pr.m;
                EllipseFill(pr.x + 1.7f, pr.y, 2.4f, pr.len, 0, PropShadow);
                FillRect(pr.x + .5f, pr.y - pr.len * s, 2.5f, pr.len * 2 * s, PropBlade);
                R(pr.x - 1, pr.y - 1.6f, 3.4f, 3.2f, 1.2f, PropHub);
                Restore();
            }
        }
        static readonly Color PropShadow = Col.Rgb(90, 90, 90, .2f), PropBlade = Col.Rgb(78, 50, 24, .95f), PropHub = Col.Parse("#5a3d22");

        static Texture2D coins;
        /// <summary>drawCoin(c, x, y, r, spin, gold) from 16 baked frames.</summary>
        public void Coin(float x, float y, float r, float spin, bool gold = false)
        {
            if (!coins) coins = Data.Tex("misc/coins");
            int f = Mathf.FloorToInt(Mathf.Repeat(spin, Data.TAU) / Data.TAU * 16 + .5f) % 16, k = (gold ? 16 : 0) + f;
            float s = r / 48f * 112f;
            Image(coins, x - s / 2, y - s / 2, s, s, (k % 8) * 112, (k / 8) * 112, 112, 112);
        }
    }
}
