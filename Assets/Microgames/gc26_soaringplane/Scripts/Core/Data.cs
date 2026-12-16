using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace GC26.Soaringplane
{
    public sealed class RegionDef
    {
        public string id, flag, name, scene, weather, ambient; public int cost, value; public bool secret;
        public Color[] skyTop = new Color[3], skyBot = new Color[3]; public Color groundA, groundB;
        public WeatherDef wx => Data.Weather[weather];
        public ObstDef obst => Data.Obst(id);
    }

    public sealed class PlaneDef
    {
        public string id, ck, name, power, cls; public int year, kmh, hp, cost;
    }

    public struct PropDef { public Matrix2 m; public float x, y, len; }

    public sealed class PlaneArt
    {
        public string id; public float k, ox, oy; public int w, h; public PropDef[] props;
        Texture2D tex; public Texture2D Tex => tex ? tex : tex = Data.Tex("planes/" + id);
    }

    public sealed class WeatherDef
    {
        public int n; public float vx, vy, wind, petals, petalBase; public string k; public Color veil, dust;
        public bool bolts, guns, fog, beams, spray, aurora, volcano, funnel, leaf, dark;
    }

    public sealed class TrailDef { public string id, kind; public int cost; public float size = 1; public Color[] cols; }

    public sealed class ObstDef
    {
        public string id; public float k, w, pad, len; public float[] top, bot;
        Texture2D topTex, botTex;
        public Texture2D TopTex => topTex ? topTex : topTex = Data.Tex("obst/" + id + "_top");
        public Texture2D BotTex => botTex ? botTex : botTex = Data.Tex("obst/" + id + "_bot");
        public float TopP(float d) => top[Mathf.Clamp(Mathf.FloorToInt(d), 0, top.Length - 1)];
        public float BotP(float d) => bot[Mathf.Clamp(Mathf.FloorToInt(d), 0, bot.Length - 1)];
    }

    public sealed class CountryDef { public string id, cont; public Color[] pal; }

    /// <summary>Everything the bake (soaring-plane.html?bake=1) produced: game data, texts, art metadata.</summary>
    public static class Data
    {
        public const float W = 480, H = 960, TAU = Mathf.PI * 2;
        public static float GROUND, GRAVITY, LIFT, MAX_RISE, MAX_FALL, FLAP_V, CLIFF_W, SPACING, MAX_SHIFT, GOLD_VALUE, GOLD_CHANCE;
        public static string Version, Starter, FirstRegion;
        public static List<RegionDef> Regions = new();
        public static Dictionary<string, RegionDef> RegionById = new();
        public static List<PlaneDef> Planes = new();
        public static Dictionary<string, PlaneDef> PlaneById = new();
        public static List<(string id, int cost)> Booms = new();
        public static List<TrailDef> Trails = new();
        public static Dictionary<string, TrailDef> TrailById = new();
        public static Dictionary<string, WeatherDef> Weather = new();
        public static Dictionary<string, int> Flock = new();
        public static List<CountryDef> Countries = new();
        public static Dictionary<string, CountryDef> CountryById = new();
        public static string[] Africa, Europe, Asia, Oceania, NAmerica, ContinentOrder, Langs, Tracks, Classes;
        public static Dictionary<string, string> OldIds = new();
        public static Dictionary<string, object> Meta, Texts;
        static readonly Dictionary<string, PlaneArt> planeArt = new();
        static readonly Dictionary<string, ObstDef> obst = new();
        static readonly Dictionary<string, Texture2D> textures = new();

        public static bool Loaded { get; private set; }

        public static void Load()
        {
            if (Loaded) return;
            var g = (Dictionary<string, object>)Json.Parse(Resources.Load<TextAsset>("gc26_soaringplane/Baked/data/game").text);
            Texts = (Dictionary<string, object>)Json.Parse(Resources.Load<TextAsset>("gc26_soaringplane/Baked/data/texts").text);
            Meta = (Dictionary<string, object>)Json.Parse(Resources.Load<TextAsset>("gc26_soaringplane/Baked/meta").text);
            Version = g.Str("version"); Starter = g.Str("starter"); FirstRegion = g.Str("firstRegion");
            GROUND = g.Num("GROUND"); GRAVITY = g.Num("GRAVITY"); LIFT = g.Num("LIFT"); MAX_RISE = g.Num("MAX_RISE"); MAX_FALL = g.Num("MAX_FALL");
            FLAP_V = g.Num("FLAP_V"); CLIFF_W = g.Num("CLIFF_W"); SPACING = g.Num("SPACING"); MAX_SHIFT = g.Num("MAX_SHIFT"); GOLD_VALUE = g.Num("GOLD_VALUE"); GOLD_CHANCE = g.Num("GOLD_CHANCE");
            var c = g.Obj("continents"); Africa = c["africa"].Strings(); Europe = c["europe"].Strings(); Asia = c["asia"].Strings(); Oceania = c["oceania"].Strings(); NAmerica = c["namerica"].Strings();
            ContinentOrder = g["continentOrder"].Strings(); Langs = g["langs"].Strings(); Tracks = g["tracks"].Strings(); Classes = g["classes"].Strings();
            foreach (var kv in g.Obj("oldIds")) OldIds[kv.Key] = (string)kv.Value;
            foreach (var o in g.Arr("regions"))
            {
                var r = new RegionDef { id = o.Str("id"), flag = o.Str("flag"), name = o.Str("name"), scene = o.Str("scene"), weather = o.Str("weather"), ambient = o.Str("ambient"), cost = (int)o.Num("cost"), value = (int)o.Num("value"), secret = o.Flag("secret") };
                var sky = o.Arr("sky"); for (int i = 0; i < 3; i++) { var pair = (List<object>)sky[i]; r.skyTop[i] = Col.Parse((string)pair[0]); r.skyBot[i] = Col.Parse((string)pair[1]); }
                var gr = o.Arr("ground"); r.groundA = Col.Parse((string)gr[0]); r.groundB = Col.Parse((string)gr[1]);
                Regions.Add(r); RegionById[r.id] = r;
            }
            foreach (var o in g.Arr("planes"))
            {
                var p = new PlaneDef { id = o.Str("id"), ck = o.Str("ck"), name = o.Str("name"), power = o.Str("power"), cls = o.Str("cls"), year = (int)o.Num("year"), kmh = (int)o.Num("kmh"), hp = (int)o.Num("hp"), cost = (int)o.Num("cost") };
                Planes.Add(p); PlaneById[p.id] = p;
            }
            foreach (var o in g.Arr("booms")) Booms.Add((o.Str("id"), (int)o.Num("cost")));
            foreach (var o in g.Arr("trails"))
            {
                var t = new TrailDef { id = o.Str("id"), kind = o.Str("kind"), cost = (int)o.Num("cost"), size = o.Num("size", 1) };
                var cols = o.Arr("cols"); t.cols = new Color[cols.Count]; for (int i = 0; i < cols.Count; i++) t.cols[i] = Col.Parse((string)cols[i]);
                Trails.Add(t); TrailById[t.id] = t;
            }
            foreach (var kv in g.Obj("weather"))
            {
                var o = kv.Value;
                var w = new WeatherDef { n = (int)o.Num("n"), k = o.Str("k"), wind = o.Num("wind"), petals = o.Num("petals"), petalBase = o.Num("petalBase"),
                    bolts = o.Flag("bolts"), guns = o.Flag("guns"), fog = o.Flag("fog"), beams = o.Flag("beams"), spray = o.Flag("spray"), aurora = o.Flag("aurora"),
                    volcano = o.Flag("volcano"), funnel = o.Flag("funnel"), leaf = o.Flag("leaf"), dark = o.Flag("dark") };
                var vv = o.Arr("v").Floats(); w.vx = vv[0]; w.vy = vv[1];
                var ve = o.Arr("veil").Floats(); w.veil = new Color(ve[0] / 255f, ve[1] / 255f, ve[2] / 255f, ve[3]);
                if (o.Str("dust") != null) w.dust = Col.Parse(o.Str("dust"));
                Weather[kv.Key] = w;
            }
            foreach (var kv in g.Obj("flock")) Flock[kv.Key] = (int)(double)kv.Value;
            foreach (var o in g.Arr("countries"))
            {
                var pal = o.Arr("pal"); var cd = new CountryDef { id = o.Str("id"), cont = o.Str("cont"), pal = new[] { Col.Parse((string)pal[0]), Col.Parse((string)pal[1]) } };
                Countries.Add(cd); CountryById[cd.id] = cd;
            }
            Loaded = true;
        }

        public static object MetaOf(string key) => Meta.TryGetValue(key, out var v) ? v : null;

        public static PlaneArt Art(string id)
        {
            if (planeArt.TryGetValue(id, out var a)) return a;
            var m = MetaOf("plane_" + id) ?? MetaOf("plane_" + Starter); var props = m.Arr("props");
            a = new PlaneArt { id = MetaOf("plane_" + id) != null ? id : Starter, k = m.Num("k"), ox = m.Num("ox"), oy = m.Num("oy"), w = (int)m.Num("w"), h = (int)m.Num("h"), props = new PropDef[props.Count] };
            for (int i = 0; i < props.Count; i++) { var mm = props[i].Arr("m").Floats(); a.props[i] = new PropDef { m = new Matrix2(mm[0], mm[1], mm[2], mm[3], mm[4], mm[5]), x = props[i].Num("x"), y = props[i].Num("y"), len = props[i].Num("len") }; }
            return planeArt[id] = a;
        }

        public static ObstDef Obst(string id)
        {
            if (obst.TryGetValue(id, out var o)) return o;
            var m = MetaOf("obst_" + id) ?? MetaOf("obst_cliffs");
            o = new ObstDef { id = MetaOf("obst_" + id) != null ? id : "cliffs", k = m.Num("k"), w = m.Num("w"), pad = m.Num("pad"), len = m.Num("len"), top = m.Arr("top").Floats(), bot = m.Arr("bot").Floats() };
            return obst[id] = o;
        }

        public static Texture2D Tex(string path)
        {
            if (textures.TryGetValue(path, out var t) && t) return t;
            t = Resources.Load<Texture2D>("gc26_soaringplane/Baked/" + path);
            if (!t) Debug.LogWarning("Soaring Plane: missing baked texture " + path);
            return textures[path] = t;
        }

        public static void Unload(string prefix)
        {
            var drop = new List<string>();
            foreach (var kv in textures) if (kv.Key.StartsWith(prefix)) { if (kv.Value) Resources.UnloadAsset(kv.Value); drop.Add(kv.Key); }
            foreach (var k in drop) textures.Remove(k);
        }

        public static bool Playable(string id) => System.Array.IndexOf(Africa, id) >= 0 || System.Array.IndexOf(Europe, id) >= 0 || System.Array.IndexOf(Asia, id) >= 0 || System.Array.IndexOf(Oceania, id) >= 0 || System.Array.IndexOf(NAmerica, id) >= 0;
        public static string ContOf(string ck) => CountryById.TryGetValue(ck, out var c) ? c.cont : "eu";
        public static int CoinMult(int score) => Mathf.Min(4, 1 + score / 12);
    }

    /// <summary>Colour strings as the HTML writes them: #rgb, #rrggbb, rgb(...), rgba(...) and bare "r,g,b".</summary>
    public static class Col
    {
        static readonly Dictionary<string, Color> cache = new();

        public static Color Parse(string s)
        {
            if (s == null) return Color.clear;
            if (cache.TryGetValue(s, out var c)) return c;
            string t = s.Trim();
            if (t.StartsWith("#"))
            {
                if (t.Length == 4) t = "#" + t[1] + t[1] + t[2] + t[2] + t[3] + t[3];
                ColorUtility.TryParseHtmlString(t, out c);
            }
            else
            {
                int a = t.IndexOf('('), b = t.LastIndexOf(')');
                string inner = a >= 0 ? t.Substring(a + 1, b - a - 1) : t;
                var p = inner.Split(',');
                float F(int i) => float.Parse(p[i].Trim(), CultureInfo.InvariantCulture);
                c = new Color(F(0) / 255f, F(1) / 255f, F(2) / 255f, p.Length > 3 ? F(3) : 1);
            }
            return cache[s] = c;
        }

        public static Color A(this Color c, float a) { c.a *= a; return c; }
        public static Color Rgb(float r, float g, float b, float a = 1) => new Color(r / 255f, g / 255f, b / 255f, a);
    }

    /// <summary>A 2D affine transform in the canvas sense: x' = a x + c y + e, y' = b x + d y + f.</summary>
    public struct Matrix2
    {
        public float a, b, c, d, e, f;
        public Matrix2(float a, float b, float c, float d, float e, float f) { this.a = a; this.b = b; this.c = c; this.d = d; this.e = e; this.f = f; }
        public static readonly Matrix2 Identity = new Matrix2(1, 0, 0, 1, 0, 0);
        public Vector2 Apply(float x, float y) => new Vector2(a * x + c * y + e, b * x + d * y + f);
        public static Matrix2 operator *(Matrix2 m, Matrix2 n) => new Matrix2(m.a * n.a + m.c * n.b, m.b * n.a + m.d * n.b, m.a * n.c + m.c * n.d, m.b * n.c + m.d * n.d, m.a * n.e + m.c * n.f + m.e, m.b * n.e + m.d * n.f + m.f);
        public Matrix2 Translate(float x, float y) => this * new Matrix2(1, 0, 0, 1, x, y);
        public Matrix2 Scale(float x, float y) => this * new Matrix2(x, 0, 0, y, 0, 0);
        public Matrix2 Rotate(float r) { float cs = Mathf.Cos(r), sn = Mathf.Sin(r); return this * new Matrix2(cs, sn, -sn, cs, 0, 0); }
        public float ScaleX => Mathf.Sqrt(a * a + b * b);
        public float ScaleY => Mathf.Sqrt(c * c + d * d);
        public float MeanScale => Mathf.Sqrt(Mathf.Abs(a * d - b * c));
    }
}
