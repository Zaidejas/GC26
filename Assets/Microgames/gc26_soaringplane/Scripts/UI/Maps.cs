using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace GC26.Soaringplane
{
    /// <summary>The world map and the four continent maps: baked layers, a pulsing outline, badges and the circling plane.</summary>
    public static partial class Screens
    {
        static List<object> MetaList(object o, string key) => o.Arr(key);

        /// <summary>Region id under a tap, read from a baked hit mask (R = index + 1, half resolution).</summary>
        static int HitIndex(string mask, float x, float y)
        {
            var t = Data.Tex("maps/" + mask); if (!t) return -1;
            int px = Mathf.FloorToInt(x / 2), py = Mathf.FloorToInt(y / 2);
            if (px < 0 || py < 0 || px >= t.width || py >= t.height) return -1;
            return Mathf.RoundToInt(t.GetPixel(px, t.height - 1 - py).r * 255) - 1;
        }

        static void MapLabels(VisualElement map, object meta)
        {
            foreach (var o in MetaList(meta, "labels"))
            {
                var a = (List<object>)o; string key = (string)a[0]; float x = (float)(double)a[1], y = (float)(double)a[2], size = (float)(double)a[3];
                var l = K.Lbl(L.T(key), "map-label", map, true); l.style.fontSize = size; l.style.color = Col.Parse((string)a[4]);
                l.style.left = x - 100; l.style.width = 200; l.style.top = y - size; l.style.height = size * 2; l.pickingMode = PickingMode.Ignore;
            }
        }

        static Vector2 Map2Local(VisualElement map, Vector2 p, float w, float h) => new(p.x / map.contentRect.width * w, p.y / map.contentRect.height * h);

        // ---------------------------------------------------------------- world
        static float worldT; static Paint worldMap;
        static readonly string[] WorldIds = { "eu", "af", "as", "oc", "am" };

        static void BuildWorld()
        {
            var s = Screen("world", "dark-bg"); Head(s, "world", ToMenu);
            var meta = Data.MetaOf("map_world");
            var line = meta.Arr("line").Floats(); var orbit = meta.Arr("orbit").Floats();
            worldMap = new Paint(480, 720, c =>
            {
                c.Image(Data.Tex("maps/world_base"), 0, 0, 480, 720, 0, 0, 960, 1440);
                c.Alpha = .45f + .35f * Mathf.Sin(worldT * 3); c.Image(Data.Tex("maps/world_line"), line[0] / 2, line[1] / 2, line[2] / 2, line[3] / 2, 0, 0, line[2], line[3]); c.Alpha = 1;
                float a = worldT * .8f, ox = orbit[0], oy = orbit[1];
                for (int k = 1; k <= 8; k++) c.CI(ox + Mathf.Cos(a - k * .09f) * 52, oy + Mathf.Sin(a - k * .09f) * 92, 1.6f, Col.Rgb(142, 42, 30, .55f));
                Art.TinyPlane(c, ox + Mathf.Cos(a) * 52, oy + Mathf.Sin(a) * 92, Mathf.Atan2(Mathf.Cos(a) * 92, -Mathf.Sin(a) * 52), .42f, worldT * 40);
            }, "map");
            worldMap.style.height = 720; worldMap.pickingMode = PickingMode.Position; s.Add(worldMap); live.Add(worldMap);
            MapLabels(worldMap, meta);
            worldMap.RegisterCallback<PointerUpEvent>(e =>
            {
                var p = Map2Local(worldMap, e.localPosition, 480, 720); int i = HitIndex("world_hit", p.x, p.y); if (i < 0 || i >= WorldIds.Length) return;
                string k = WorldIds[i];
                OpenMap(k == "am" ? "na" : k);
            });
            Tl("pickCont", "map-hint", s);
            var btns = K.El("cont-btns", s);
            K.Btn(L.T("europe"), "btn big", () => OpenMap("eu"), "plane", btns); K.Btn(L.T("africaC"), "btn big", () => OpenMap("af"), "plane", btns);
            K.Btn(L.T("asia"), "btn big", () => OpenMap("as"), "plane", btns); K.Btn(L.T("oceania"), "btn big", () => OpenMap("oc"), "plane", btns);
            K.Btn(L.T("namerica"), "btn big", () => OpenMap("na"), "plane", btns);
        }

        static void OpenWorld() { worldT = 0; RefreshMoney(); Show("world"); }

        static void TickWorld(float dt)
        {
            worldT += dt;
        }

        // ---------------------------------------------------------------- continents
        sealed class ContMap
        {
            public string key, scr; public string[] ids; public Vector2[] pos; public float t; public string sel;
            public float rBadge, font, orbitX, orbitY, planeS, outline, tapR; public Paint paint; public ScrollView panel;
            public readonly List<Label> nums = new();
            public object meta;

            public bool Hidden(string id) { var r = Data.RegionById[id]; return r.secret && !S.regions.Contains(id) && !System.Array.TrueForAll(ids, j => j == id || S.regions.Contains(j)); }

            public void Tick(float dt) { t += dt; UpdateBadges(); }

            public void UpdateBadges()
            {
                for (int i = 0; i < ids.Length; i++)
                {
                    string id = ids[i]; bool owned = S.regions.Contains(id), sel = id == this.sel, hid = Hidden(id); var l = nums[i];
                    l.text = hid ? "?" : owned ? (i + 1).ToString() : "";
                    l.style.fontSize = hid ? 12 : i < 9 ? font : font - 2; l.style.color = Col.Parse(sel && !hid ? "#8e2a1e" : "#3a2a18");
                }
            }

            public void Draw(Ctx c)
            {
                c.Image(Data.Tex($"maps/{key}_base"), 0, 0, 480, 420, 0, 0, 960, 840);
                var ov = meta.Obj("overlays"); var hidden = meta is Dictionary<string, object> md && md.TryGetValue("hidden", out var h) ? h as Dictionary<string, object> : null;
                foreach (var id in ids)
                {
                    if (Hidden(id) || S.regions.Contains(id) || !ov.TryGetValue(id, out var b)) continue;
                    var box = b.Floats(); c.Image(Data.Tex($"maps/{key}_lock_{id}"), box[0] / 2, box[1] / 2, box[2] / 2, box[3] / 2, 0, 0, box[2], box[3]);
                }
                if (hidden != null && Hidden(hidden.Str("id"))) { var box = hidden["box"].Floats(); c.Image(Data.Tex($"maps/{key}_fog_{hidden.Str("id")}"), box[0] / 2, box[1] / 2, box[2] / 2, box[3] / 2, 0, 0, box[2], box[3]); }
                if (!Hidden(sel) && meta.Obj("outlines").TryGetValue(sel, out var ob))
                {
                    var box = ob.Floats(); float pulse = Mathf.Sin(t * 4); c.Alpha = .8f + .2f * pulse;
                    c.Image(Data.Tex($"maps/{key}_line_{sel}"), box[0] / 2, box[1] / 2, box[2] / 2, box[3] / 2, 0, 0, box[2], box[3]); c.Alpha = 1;
                }
                var ink = Col.Parse("#3a2a18"); var red = Col.Parse("#8e2a1e");
                for (int i = 0; i < ids.Length; i++)
                {
                    string id = ids[i]; float X = pos[i].x, Y = pos[i].y, r = rBadge; bool owned = S.regions.Contains(id), sel = id == this.sel;
                    c.CI(X, Y, sel ? r + 2 : r, sel ? red : ink); c.CI(X, Y, sel ? r - .5f : r - 2, Col.Parse(owned ? "#f4ead0" : "#cdb98a"));
                    if (!owned && !Hidden(id))
                    {
                        float k = r / 13f; c.R(X - 5 * k, Y - 1 * k, 10 * k, 8 * k, 1.5f * k, ink);
                        c.BeginPath(); c.Arc(X, Y - 2 * k, 3.4f * k, Mathf.PI, Data.TAU); c.Stroke(ink, 1.8f * k);
                    }
                }
                int si = System.Array.IndexOf(ids, sel); float a = t * 2, px = pos[si].x + Mathf.Cos(a) * orbitX, py = pos[si].y + Mathf.Sin(a) * orbitY;
                Art.TinyPlane(c, px, py, Mathf.Atan2(Mathf.Cos(a) * orbitY, -Mathf.Sin(a) * orbitX), planeS, t * 40);
            }

            public string Hit(float x, float y)
            {
                for (int i = 0; i < ids.Length; i++) if (Vector2.Distance(pos[i], new Vector2(x, y)) < tapR) return ids[i];
                int k = HitIndex(key + "_hit", x, y); return k >= 0 && k < ids.Length ? ids[k] : null;
            }
        }

        static readonly Dictionary<string, ContMap> maps = new();

        static void BuildMaps()
        {
            maps.Clear();
            foreach (var (key, title, ids) in new[] { ("af", "africaC", Data.Africa), ("eu", "europe", Data.Europe), ("as", "asia", Data.Asia), ("oc", "oceania", Data.Oceania), ("na", "namerica", Data.NAmerica) })
            {
                var meta = Data.MetaOf("map_" + key); var p = meta.Arr("pos");
                var m = new ContMap { key = key, scr = key, ids = ids, meta = meta, pos = new Vector2[ids.Length], sel = ids[0] };
                for (int i = 0; i < ids.Length; i++) { var q = ((List<object>)p[i]).Floats(); m.pos[i] = new Vector2(q[0], q[1]); }
                (m.rBadge, m.font, m.orbitX, m.orbitY, m.planeS, m.tapR) = key switch
                {
                    "af" => (13f, 15f, 32f, 22f, .42f, 18f), "eu" => (11f, 13f, 28f, 19f, .36f, 14f), _ => (10f, 12f, 26f, 17f, .32f, 12f),
                };
                var s = Screen(key, "dark-bg"); Head(s, title, OpenWorld);
                m.paint = new Paint(480, 420, m.Draw, "map"); m.paint.style.height = 420; m.paint.pickingMode = PickingMode.Position; s.Add(m.paint); live.Add(m.paint);
                MapLabels(m.paint, meta);
                for (int i = 0; i < ids.Length; i++)
                {
                    var l = K.Lbl("", "badge-num", m.paint); Fonts.Fb(l); l.style.left = m.pos[i].x - 15; l.style.top = m.pos[i].y - 9; l.pickingMode = PickingMode.Ignore; m.nums.Add(l);
                }
                m.paint.RegisterCallback<PointerUpEvent>(e =>
                {
                    var q = Map2Local(m.paint, e.localPosition, 480, 420); string id = m.Hit(q.x, q.y);
                    if (id != null && id != m.sel) { m.sel = id; RegionPanel(m); }
                });
                m.panel = K.List(s); m.panel.contentContainer.style.paddingTop = 4;
                maps[key] = m;
            }
        }

        static void OpenMap(string key, string sel = null)
        {
            var m = maps[key]; sel ??= S.region;
            m.sel = System.Array.IndexOf(m.ids, sel) >= 0 ? sel : System.Array.IndexOf(m.ids, S.region) >= 0 ? S.region : System.Array.Find(m.ids, S.regions.Contains) ?? m.ids[0];   // open on a region you can fly
            m.t = 0; m.UpdateBadges(); RegionPanel(m); RefreshMoney(); Show(key);
        }

        static void OpenMapOf(string region)
        {
            OpenMap(System.Array.IndexOf(Data.Europe, region) >= 0 ? "eu" : System.Array.IndexOf(Data.Asia, region) >= 0 ? "as" : System.Array.IndexOf(Data.Oceania, region) >= 0 ? "oc" : System.Array.IndexOf(Data.NAmerica, region) >= 0 ? "na" : "af", region);
        }

        /// <summary>buildRegionPanel(): the card under a continent map.</summary>
        static void RegionPanel(ContMap m)
        {
            var list = m.panel; list.Clear(); var r = Data.RegionById[m.sel]; bool owned = S.regions.Contains(r.id); int i = System.Array.IndexOf(m.ids, r.id);
            bool secret = m.Hidden(r.id);
            var tr = secret ? ("???", "", L.T("secretHint"), "?", "?") : L.Region(r.id);
            var card = Card(true, !owned, list);
            var prev = Preview(card, 190, secret ? (System.Action<Ctx>)(c => Art.SecretPreview(c)) : c => Art.RegionPreview(c, r));
            var info = K.El("info", card);
            var h3 = K.El("h3", info); if (!string.IsNullOrEmpty(r.flag) && Data.CountryById.ContainsKey(r.flag)) K.Flag(r.flag, 30, 20, h3);
            K.Lbl($"{i + 1}. {tr.Item1}", "name", h3, true); K.Lbl(tr.Item2, "num", h3);
            K.Lbl(tr.Item3, "history", info);
            Specs(info, (L.T("obstacles"), tr.Item5), (L.T("storm"), tr.Item4), (L.T("coinValue"), "×" + r.value), (L.T("bestScore"), (S.bests.TryGetValue(r.id, out var b) ? b : 0).ToString()));
            var buy = Footer(info, r.cost, owned, false, r.cost > 0 ? L.T("owned") : L.T("free"), L.T("takeOff"), L.T("takeOff"), true,
                () => { S.regions.Add(r.id); S.region = r.id; m.UpdateBadges(); RegionPanel(m); },
                () => { S.region = r.id; S.Persist(); StartGame(); }, "plane");
            if (secret) { buy.SetEnabled(false); var need = info.Q<Label>(className: "need"); if (need != null) need.text = ""; }
            list.scrollOffset = Vector2.zero;
        }
    }
}
