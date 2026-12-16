using UnityEngine;

namespace GC26.Soaringplane
{
    /// <summary>drawAmbient(): birds, balloons, the zeppelin or a stunt plane crossing the far sky in calm weather.</summary>
    public static class AmbientArt
    {
        static Color C(string s) => Col.Parse(s);

        /// <summary>ambBird: a bird seen from afar, two curved wings, f = wing position.</summary>
        static void Bird(Ctx c, float x, float y, float s, float f, string col, float w = 1.6f)
        {
            c.BeginPath(); c.MoveTo(x - s, y - f * s); c.QuadTo(x - s * .4f, y - s * .2f, x, y); c.QuadTo(x + s * .4f, y - s * .2f, x + s, y - f * s);
            c.Stroke(C(col), w, UnityEngine.UIElements.LineCap.Round);
        }

        static readonly int[] VX = { 0, 1, -1, 2, -2, 3, -3 };
        static readonly string[] BalloonCols = { "#d8322a", "#f2c230", "#2a55b8", "#f4f1e8" };

        public static void Draw(Ctx c, Game g)
        {
            var a = g.amb; if (a == null) return; float t = a.t;
            c.Save(); c.Alpha = Mathf.Max(0, 1 - Mathf.Max(0, g.weather - .6f) * 1.2f);
            for (int i = 0; i < a.n; i++)
            {
                float ph = t * 7 + i * 1.7f, f = Mathf.Sin(ph) * .8f;
                bool V = a.kind == "cranes" || a.kind == "geese"; int vx = V && i < VX.Length ? VX[i] : 0;
                float dx = V ? Mathf.Abs(vx) * 22 : i * 26 + (i % 2) * 8, dy = V ? vx * 14 : Mathf.Sin(i * 2.3f) * 22 + Mathf.Sin(t * 2 + i) * 4;
                float x = a.x + dx, y = a.y + dy, yy;
                switch (a.kind)
                {
                    case "gulls": Bird(c, x, y, 9, f, "#f6f6f2", 2); break;
                    case "pigeons": Bird(c, x, y + Mathf.Sin(t * 5 + i) * 2, 7, f, "#7c8698", 2); break;
                    case "swallows": yy = y + Mathf.Sin(t * 6 + i) * 8; Bird(c, x, yy, 7, f * 1.2f, "#263040", 1.8f); c.LN(C("#263040"), 1, x, yy, x + 6, yy + 3, x, yy, x + 6, yy - 1); break;
                    case "bullfinches":
                        c.Save(); c.Translate(x, y + Mathf.Abs(Mathf.Sin(t * 3 + i)) * -10); c.Scale(1.5f);
                        c.EllipseFill(1, -1, 5, 3.4f, 0, C("#6f7680")); c.CI(-1, 1, 3.6f, C("#e2473a")); c.CI(-4.5f, -1.5f, 2.4f, C("#151515"));
                        Bird(c, 1, -2, 5, Mathf.Sin(t * 14 + i) * .9f, "#4a5058", 1.4f); c.LN(C("#151515"), 1.4f, 5, 0, 9, 1); c.Restore(); break;
                    case "storks": case "whitecranes":
                        {
                            float ws = 13, gg = Mathf.Sin(t * 3 + i) * .5f; bool st = a.kind == "storks";
                            c.EllipseFill(x, y, 7, 2.6f, 0, C("#f7f5ee")); c.LN(C("#f7f5ee"), 1.8f, x - 6, y, x - 13, y - 1);
                            c.CI(x - 13.5f, y - 1, 1.6f, C(st ? "#f7f5ee" : "#151515")); if (!st) c.CI(x - 13.5f, y - 2.2f, 1, C("#d8322a"));
                            c.LN(C(st ? "#d8432f" : "#3a3a3a"), 1, x - 15, y - 1, x - 18, y, x + 6, y, x + 13, y + 1);
                            Bird(c, x, y - 1, ws, gg, "#f7f5ee", 2.4f);
                            c.LN(C("#1d1d1d"), 2.6f, x - ws, y - 1 - gg * ws, x - ws * .7f, y - 1 - gg * ws * .7f, x + ws, y - 1 - gg * ws, x + ws * .7f, y - 1 - gg * ws * .7f);
                            break;
                        }
                    case "cranes": Bird(c, x, y, 10, Mathf.Sin(t * 3 + i) * .6f, "#6a6c74", 2); c.LN(C("#6a6c74"), 1.4f, x, y, x - 9, y + 1); break;
                    case "parrots": yy = y + Mathf.Sin(t * 4 + i) * 6; Bird(c, x, yy, 8, f, i % 2 == 1 ? "#2fa84f" : "#2a7ad8", 2.4f); c.CI(x - 3, yy - 1, 2.2f, C("#e2473a")); c.LN(C("#2fa84f"), 1.6f, x, yy, x + 11, yy + 4); break;
                    case "flamingos": Bird(c, x, y, 9, f * .8f, "#f08aa0", 2.2f); c.LN(C("#f08aa0"), 1.2f, x, y, x - 10, y + 1, x, y, x + 12, y + 2); c.CI(x - 10.5f, y + 1, 1.3f, C("#f08aa0")); break;
                    case "vultures": yy = y + Mathf.Sin(t * .7f + i) * 14; Bird(c, x, yy, 19, .12f + Mathf.Sin(t * 1.2f + i) * .08f, "#2a221c", 3.6f); c.CI(x - 2, yy - 1, 2.2f, C("#d8c8b0")); break;
                    case "kites": yy = y + Mathf.Sin(t * .9f + i * 2) * 16; Bird(c, x, yy, 13, .3f + Mathf.Sin(t * 1.6f + i) * .15f, "#5a4030", 2.4f); c.LN(C("#5a4030"), 1.4f, x, yy, x + 8, yy + 2, x, yy, x + 8, yy - 2); break;
                    case "geese": Bird(c, x, y, 9, Mathf.Sin(t * 4 + i) * .6f, "#5a5048", 2); c.LN(C("#2a2420"), 1.6f, x, y, x - 9, y); break;
                    case "hornbills": yy = y + Mathf.Sin(t * 2 + i) * 6; Bird(c, x, yy, 11, f * .7f, "#1d1d1d", 2.8f); c.PL(C("#f2c230"), x - 3, yy - 2, x - 12, yy - 1, x - 3, yy + 1); c.LN(C("#f4f1e8"), 2, x, yy, x + 9, yy + 1); break;
                    case "cockatoos": yy = y + Mathf.Sin(t * 5 + i) * 5; Bird(c, x, yy, 8, f, i % 2 == 1 ? "#f4f2ec" : "#e8909a", 2.4f); c.CI(x - 3, yy - 1, 2, C(i % 2 == 1 ? "#f2d040" : "#b8b8c0")); break;
                    case "albatross": yy = y + Mathf.Sin(t * .8f) * 20; Bird(c, x, yy, 26, .08f + Mathf.Sin(t) * .05f, "#f6f6f2", 2.4f); c.LN(C("#2a2a2a"), 2.4f, x - 26, yy - 2, x - 18, yy - 1.4f, x + 26, yy - 2, x + 18, yy - 1.4f); break;
                    case "ravens": yy = y + Mathf.Sin(t * 3 + i) * 7; Bird(c, x, yy, 10, f * .8f, "#16161a", 2.6f); c.PL(C("#16161a"), x, yy, x + 8, yy - 2, x + 8, yy + 2); break;
                    case "egrets": yy = y + Mathf.Sin(t * 2 + i) * 5; Bird(c, x, yy, 11, Mathf.Sin(t * 3 + i) * .5f, "#f8f8f4", 2.4f); c.LN(C("#2a2a2a"), 1, x, yy, x + 12, yy + 2); c.CI(x - 4, yy - 2, 1.6f, C("#f8f8f4")); break;
                    case "frigates": yy = y + Mathf.Sin(t * .6f + i) * 22; Bird(c, x, yy, 20, .35f, "#1a1a22", 2.2f); c.LN(C("#1a1a22"), 1.2f, x, yy, x + 12, yy + 4, x, yy, x + 12, yy - 1); c.CI(x - 2, yy + 1, 1.8f, C("#d8322a")); break;
                    case "eagle": yy = y + Mathf.Sin(t * .8f) * 18; Bird(c, x, yy, 22, .25f + Mathf.Sin(t * 1.5f) * .15f, "#4a3624", 3.2f); c.EllipseFill(x - 3, yy - 1, 3, 2, 0, C("#f4f1e8")); break;
                    case "balloon":
                        for (int k = 0; k < 4; k++) c.EllipseFill(x, y, 22 - k * 5.5f, 26, 0, C(BalloonCols[k]));
                        c.LN(C("#5a4028"), 1, x - 15, y + 17, x - 5, y + 40, x + 15, y + 17, x + 5, y + 40); c.R(x - 6, y + 39, 12, 8, 1, C("#8a6038")); break;
                    case "zeppelin":
                        c.EllipseFill(x, y, 70, 17, 0, C("#b8bec4")); c.EllipseFill(x - 6, y - 6, 56, 6, 0, new Color(1, 1, 1, .35f));
                        for (int k = -2; k <= 2; k++) c.LN(Col.Rgb(90, 96, 104, .35f), 1, x + k * 22, y - 16, x + k * 22, y + 16);
                        c.PL(C("#9aa2aa"), x + 56, y - 4, x + 76, y - 18, x + 78, y - 2); c.PL(C("#9aa2aa"), x + 56, y + 4, x + 76, y + 18, x + 78, y + 2); c.R(x - 14, y + 16, 24, 6, 2, C("#4a4f56")); break;
                    case "stunt":
                        { float k = t * 1.4f; c.Save(); c.Translate(x + Mathf.Cos(k) * 40, y + Mathf.Sin(k) * 40); c.Rotate(k + Mathf.PI / 2); c.Scale(.5f); c.Plane("us_daisy", t * 30); c.Restore(); break; }
                }
            }
            c.Restore();
        }
    }
}
