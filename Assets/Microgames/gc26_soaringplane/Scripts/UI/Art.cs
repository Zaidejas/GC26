using System.Collections.Generic;
using UnityEngine;

namespace GC26.Soaringplane
{
    /// <summary>Pictures shared by several screens: obstacles, previews, the hangar card, the tiny map plane.</summary>
    public static class Art
    {
        /// <summary>The top obstacle with its tip at (x, y), reaching l units up (the baked sprite is cropped).</summary>
        public static void ObstTop(Ctx c, ObstDef ob, float x, float y, float l)
        {
            l = Mathf.Min(l, ob.len); if (l <= 0) return;
            c.Image(ob.TopTex, x - ob.w / 2, y - l, ob.w, l + ob.pad, 0, (ob.len - l) * ob.k, ob.w * ob.k, (l + ob.pad) * ob.k);
        }

        /// <summary>The bottom obstacle with its tip at (x, y), reaching l units down.</summary>
        public static void ObstBot(Ctx c, ObstDef ob, float x, float y, float l)
        {
            l = Mathf.Min(l, ob.len); if (l <= 0) return;
            c.Image(ob.BotTex, x - ob.w / 2, y - ob.pad, ob.w, l + ob.pad, 0, 0, ob.w * ob.k, (l + ob.pad) * ob.k);
        }

        public static void Land(Ctx c, string scene, float x, float y, float w, float h) => c.Image(Data.Tex("land/" + scene), x, y, w, h, 0, 0, 1320, 450);

        /// <summary>regionPreview(): sky, sun, a low landscape, the region's obstacles at both edges and the player's plane.</summary>
        public static void RegionPreview(Ctx c, RegionDef r, float w = 440, float h = 190)
        {
            Color top = r.skyTop[0], bot = r.skyBot[0];
            c.VGradient(0, 0, w, h, new[] { 0f, 1f }, new[] { top, bot });
            c.Radial(340, 34, 4, 60, new[] { 0f, .3f, 1f }, new[] { Col.Rgb(255, 248, 215, .95f), Col.Rgb(255, 240, 190, .45f), Col.Rgb(255, 240, 190, 0) });
            c.CI(340, 34, 11, Col.Parse("#fff6d6"));
            c.Puff(120, 30, 9, new Color(1, 1, 1, .85f)); c.Puff(392, 62, 7, new Color(1, 1, 1, .7f));
            float s = .62f, y0 = h - 150 * s, tw = w * s, ox = (w - tw) / 2;
            foreach (int k in new[] { -1, 0, 1 })
            {
                c.Save(); if (k != 0) { c.Translate(ox + k * tw + tw, y0); c.Scale(-s, s); } else { c.Translate(ox, y0); c.Scale(s, s); }
                Land(c, r.scene, 0, 0, 440, 150); c.Restore();
            }
            c.VGradient(0, y0, w, h - y0, new[] { 0f, .5f, 1f }, new[] { bot.A(.45f), bot.A(.12f), bot.A(0) });
            var o = r.obst;
            foreach (var (x, gTop, gBot) in new[] { (40f, 40f, 128f), (w - 40, 58f, 146f) })
            {
                c.Save(); c.Translate(x, gBot); c.Scale(.45f); ObstBot(c, o, 0, 0, (h - gBot) / .45f + 20); c.Restore();
                c.Save(); c.Translate(x, gTop); c.Scale(.45f); ObstTop(c, o, 0, 0, gTop / .45f + 20); c.Restore();
            }
            c.Save(); c.Translate(w / 2 + 6, 66); c.Rotate(-.06f); c.Scale(1.5f); c.Plane(Save.Now.sel, .9f); c.Restore();
        }

        /// <summary>The fogged card of a secret region that is not unlocked yet.</summary>
        public static void SecretPreview(Ctx c, float w = 440, float h = 190)
        {
            K.Sky(c, w, h, "#8a9aa8", "#e4e8e8");
            for (int k = 0; k < 14; k++) c.Puff(20 + k * 32, 90 + Mathf.Sin(k * 1.7f) * 40, 22, Col.Rgb(244, 246, 246, .9f));
        }

        /// <summary>parkPlane(): the plane big, parked on the hangar floor.</summary>
        public static void ParkPlane(Ctx c, string id, float w = 440, float h = 190)
        {
            c.EllipseFill(w * .45f, h * .79f, 92, 7, 0, new Color(0, 0, 0, .32f));
            c.Save(); c.Translate(w * .45f, h * .55f); c.Rotate(-.04f); c.Scale(2.6f); c.Plane(id, .9f); c.Restore();
        }

        /// <summary>planePreview(): the plane parked in a hangar dressed in its nation's colours.</summary>
        public static void PlanePreview(Ctx c, PlaneDef pl) { c.Image(Data.Tex("hangar/" + pl.ck), 0, 0, 440, 190); ParkPlane(c, pl.id); }

        /// <summary>tinyPlane(): the player's plane circling over a map.</summary>
        public static void TinyPlane(Ctx c, float x, float y, float hd, float s, float t)
        {
            c.Save(); c.Translate(x, y); c.Rotate(hd); if (Mathf.Cos(hd) < 0) c.Scale(1, -1); c.Scale(s); c.Plane(Save.Now.sel, t); c.Restore();
        }

        /// <summary>The grey rock wall of the explosion previews.</summary>
        public static void RockPreview(Ctx c)
        {
            c.PL(Col.Parse("#7a7f85"), 238, 150, 242, 110, 236, 76, 246, 40, 240, 0, 440, 0, 440, 150);
            c.PL(Col.Parse("#62676d"), 262, 150, 266, 100, 258, 60, 268, 0, 440, 0, 440, 150);
            c.LN(Col.Rgb(30, 32, 36, .3f), 2, 240, 30, 440, 46, 240, 70, 440, 88, 242, 112, 440, 132);
        }

        /// <summary>flightPose(): a plane hovering in mid-air while the sky slides past.</summary>
        public static (float py, float a, Vector2 tail) FlightPose(float t, float px, float py0, float s, float amp)
        {
            float py = py0 + Mathf.Sin(t * 2.1f) * amp, a = Mathf.Atan2(Mathf.Cos(t * 2.1f) * amp * 2.1f, 170) * .9f;
            return (py, a, Trail.TailOf(px, py, a, s));
        }

        public static void Prewarm(Trail trail, float t0, float px, float py0, float s, float amp = 24)
        {
            for (int k = 60; k > 0; k--) { var p = FlightPose(t0 - k / 60f, px, py0, s, amp); trail.Update(1 / 60f, p.tail.x, p.tail.y, 170, true); }
        }

        /// <summary>skyFlight(): the trail previews and the last tutorial page.</summary>
        public static void SkyFlight(Ctx c, float w, float h, float t, Trail trail, float px, float py0, float s, float amp = 24)
        {
            var p = FlightPose(t, px, py0, s, amp);
            K.Sky(c, w, h, "#6a9ecb", "#e4eef2");
            for (int k = 0; k < 3; k++) c.Puff(w + 60 - ((t * 45 + k * 230) % (w + 160)), 30 + k * 34, 12 + k * 2, new Color(1, 1, 1, .85f));
            trail?.Draw(c); c.Save(); c.Translate(px, p.py); c.Rotate(p.a); c.Scale(s); c.Plane(Save.Now.sel, t * 40); c.Restore();
        }

        public static void Hills(Ctx c, float w, float h, float bse, float amp, Color col, float seed)
        {
            var pts = new List<float> { 0, h };
            for (float x = 0; x <= w; x += 8) { pts.Add(x); pts.Add(bse - amp * (.5f + .5f * Mathf.Sin(x * .021f + seed) * Mathf.Cos(x * .008f + seed * 2.3f))); }
            pts.Add(w); pts.Add(h); c.PL(col, pts.ToArray());
        }

        public static void Parchment(Ctx c, float w, float h)
        {
            c.FillRect(0, 0, w, h, Col.Parse("#e9dcb6"));
            c.Radial(w / 2, h / 2, Mathf.Min(w, h) * .3f, Mathf.Max(w, h) * .75f, new[] { 0f, 1f }, new[] { Col.Rgb(255, 250, 230, 0), Col.Rgb(120, 85, 35, .45f) });
            for (int i = 0; i < 26; i++) c.CI((i * 97) % w, (i * 61) % h, 10 + (i * 7) % 30, Col.Rgb(140, 100, 40, .05f));
        }

        public static void Compass(Ctx c, float x, float y, float r)
        {
            for (int i = 0; i < 16; i++)
            {
                float a = i * Data.TAU / 16 - Mathf.PI / 2, rr = i % 4 == 0 ? r : i % 2 == 0 ? r * .62f : r * .4f, tx = x + Mathf.Cos(a) * rr, ty = y + Mathf.Sin(a) * rr;
                c.PL(Col.Parse(i % 2 == 1 ? "#6b5232" : "#3a2a18"), x, y, x + Mathf.Cos(a - .3f) * rr * .22f, y + Mathf.Sin(a - .3f) * rr * .22f, tx, ty);
                c.PL(Col.Parse(i % 2 == 1 ? "#b08d48" : "#8e2a1e"), x, y, x + Mathf.Cos(a + .3f) * rr * .22f, y + Mathf.Sin(a + .3f) * rr * .22f, tx, ty);
            }
            c.BeginPath(); c.Arc(x, y, r * .7f); c.Stroke(Col.Parse("#3a2a18"), 1); c.CI(x, y, 2.4f, Col.Parse("#3a2a18"));
        }
    }
}
