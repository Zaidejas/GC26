using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace GC26.Soaringplane
{
    /// <summary>The card lists: store (planes, explosions, trails) and the player's hangar.</summary>
    public static partial class Screens
    {
        // ---------------------------------------------------------------- card parts
        static VisualElement Card(bool selected, bool locked, VisualElement parent)
        {
            var c = K.El("card", parent); c.EnableInClassList("selected", selected); c.EnableInClassList("locked", locked); return c;
        }

        static Paint Preview(VisualElement card, float h, System.Action<Ctx> draw)
        {
            var p = new Paint(440, h, draw, "preview"); if (h > 150) p.AddToClassList("tall"); card.Add(p); return p;
        }

        static void Specs(VisualElement info, params (string dt, string dd)[] rows)
        {
            var dl = K.El("specs", info);
            foreach (var (dt, dd) in rows) { var r = K.El("spec", dl); K.Lbl(dt, "dt", r); K.Lbl(dd, "dd", r); }
        }

        /// <summary>footer(): price or "owned", and the Buy / Select button.</summary>
        static Button Footer(VisualElement info, int cost, bool owned, bool selected, string ownedLabel, string active, string select, bool always,
            System.Action buy, System.Action choose, string selIcon = "check")
        {
            var f = K.El("foot", info); var costEl = K.El("cost", f);
            if (owned) K.Lbl(ownedLabel, "small", costEl); else { K.CoinIcon(costEl); K.Lbl(cost.ToString(), null, costEl); }
            var right = K.El(null, f); Button b;
            if (owned)
            {
                b = K.Btn(selected ? active : select, "buy select", choose, selIcon, right);
                b.SetEnabled(!(selected && !always));
            }
            else
            {
                b = K.Btn(L.T("buy"), "buy", () =>
                {
                    if (S.coins < cost) return; S.coins -= cost; buy(); S.Persist(); Snd.Coin(); RefreshMoney();
                }, "coin", right);
                b.SetEnabled(S.coins >= cost);
                if (S.coins < cost) K.Lbl(L.T("need", "n", cost - S.coins), "need", right); else K.Lbl("", "need", right);
            }
            return b;
        }

        static void KeepScroll(ScrollView list, System.Action build) { var o = list.scrollOffset; build(); list.schedule.Execute(() => list.scrollOffset = o); }

        static readonly Dictionary<string, string> CN = new() { ["eu"] = "europe", ["am"] = "america", ["as"] = "asia", ["oc"] = "oceania" };

        // ---------------------------------------------------------------- store
        static ScrollView storeList; static string storeTab = "planes", planeFilter = "all", planeCont = "all"; static readonly Dictionary<string, Button> tabs = new();
        sealed class LiveCard { public Paint cv; public string id; public float t, idle; public Boom boom; public bool fired; public Trail trail; }
        static readonly List<LiveCard> boomCards = new(), trailCards = new();

        static void BuildStore()
        {
            var s = Screen("store", "dark-bg"); Head(s, "store", ToMenu); tabs.Clear();
            var t = K.El("tabs", s);
            foreach (var (k, ic) in new[] { ("planes", "plane"), ("booms", "boom"), ("trails", "trail") }) tabs[k] = K.Btn(L.T(k), "tab", () => OpenStore(k), ic, t);
            storeList = K.List(s);
        }

        static void OpenStore(string tab)
        {
            storeTab = tab ?? storeTab; foreach (var kv in tabs) kv.Value.EnableInClassList("on", kv.Key == storeTab);
            FillStore(); storeList.scrollOffset = Vector2.zero; RefreshMoney(); Show("store");
        }

        static void FillStore() { if (storeTab == "planes") FillPlanes(); else if (storeTab == "booms") FillBooms(); else FillTrails(); }

        static void FillPlanes()
        {
            var list = storeList; list.Clear(); boomCards.Clear(); trailCards.Clear();
            VisualElement Row() => K.El("filter", list);
            void Chip(VisualElement bar, bool on, string label, string flag, System.Action click)
            {
                var b = K.Btn(flag == null ? label : "", "chip", () => { click(); FillPlanes(); storeList.scrollOffset = Vector2.zero; }, null, bar, false);
                b.EnableInClassList("on", on); b.tooltip = label;
                if (flag != null) { b.Q<Label>("txt").RemoveFromHierarchy(); K.Flag(flag, 27, 18, b); }
            }
            var bar1 = Row();
            Chip(bar1, planeCont == "all", L.T("all"), null, () => { planeCont = "all"; planeFilter = "all"; });
            foreach (var k in Data.ContinentOrder) { var kk = k; Chip(bar1, planeCont == k, L.T(CN[k]), null, () => { planeCont = kk; planeFilter = "all"; }); }
            if (planeCont != "all")
            {
                var bar2 = Row(); Chip(bar2, planeFilter == "all", L.T("all"), null, () => planeFilter = "all");
                foreach (var c in Data.Countries.Where(c => Data.ContOf(c.id) == planeCont)) { var id = c.id; Chip(bar2, planeFilter == id, L.Country(id), id, () => planeFilter = id); }
            }
            foreach (var pl in Data.Planes.OrderBy(p => p.cost).ThenBy(p => p.name, System.StringComparer.Ordinal)
                .Where(p => (planeCont == "all" || Data.ContOf(p.ck) == planeCont) && (planeFilter == "all" || p.ck == planeFilter)))
            {
                bool owned = S.owned.Contains(pl.id), selected = S.sel == pl.id; var card = Card(selected, !owned, list);
                Preview(card, 190, c => { Art.PlanePreview(c, pl); if (!owned) c.FillRect(0, 0, 440, 190, new Color(.1f, .08f, .05f, .38f)); });
                var info = K.El("info", card); var h3 = K.El("h3", info); K.Lbl(pl.name, "name", h3, true);
                K.Lbl(L.Story(pl.id), "history", info);
                Specs(info, (L.T("country"), L.Country(pl.ck)), (L.T("firstFlight"), pl.year.ToString()), (L.T("power"), pl.power), (L.T("speed"), pl.kmh + " km/h"), (L.T("cls"), L.Class(pl.cls)));
                var dd = info.Query<Label>(className: "dd").First(); var flag = K.Flag(pl.ck); dd.parent.Insert(dd.parent.IndexOf(dd), flag);
                Footer(info, pl.cost, owned, selected, pl.cost > 0 ? L.T("hangar") : L.T("included"), L.T("inUse"), L.T("select"), false,
                    () => { S.owned.Add(pl.id); S.sel = pl.id; KeepScroll(list, FillPlanes); }, () => { S.sel = pl.id; S.Persist(); KeepScroll(list, FillPlanes); });
            }
            K.Lbl(L.T("fictional"), "note", list);
        }

        static string ItemOwned(int cost) => cost > 0 ? L.T("owned") : L.T("included");

        static void FillBooms()
        {
            var list = storeList; list.Clear(); boomCards.Clear(); trailCards.Clear();
            for (int i = 0; i < Data.Booms.Count; i++)
            {
                var (id, cost) = Data.Booms[i]; bool owned = S.booms.Contains(id), selected = S.boom == id; var card = Card(selected, false, list);
                var lc = new LiveCard { id = id, t = -i * .25f }; lc.cv = Preview(card, 150, c => DrawBoomCard(c, lc)); boomCards.Add(lc);
                var info = K.El("info", card); var tb = L.Item("booms", id); var h3 = K.El("h3", info); K.Lbl(tb.name, "name", h3, true); K.Lbl(tb.text, "history", info);
                Footer(info, cost, owned, selected, ItemOwned(cost), L.T("inUse"), L.T("select"), false,
                    () => { S.booms.Add(id); S.boom = id; KeepScroll(list, FillBooms); }, () => { S.boom = id; S.Persist(); KeepScroll(list, FillBooms); });
            }
        }

        static void FillTrails()
        {
            var list = storeList; list.Clear(); boomCards.Clear(); trailCards.Clear();
            for (int i = 0; i < Data.Trails.Count; i++)
            {
                var tr = Data.Trails[i]; bool owned = S.trails.Contains(tr.id), selected = S.trail == tr.id; var card = Card(selected, false, list);
                var lc = new LiveCard { id = tr.id, t = i * .9f, trail = new Trail(tr.id) }; Art.Prewarm(lc.trail, lc.t, 280, 76, 1.15f);
                lc.cv = Preview(card, 150, c => Art.SkyFlight(c, 440, 150, lc.t, lc.trail, 280, 76, 1.15f)); trailCards.Add(lc);
                var info = K.El("info", card); var tt = L.Item("trails", tr.id); var h3 = K.El("h3", info); K.Lbl(tt.name, "name", h3, true); K.Lbl(tt.text, "history", info);
                Footer(info, tr.cost, owned, selected, ItemOwned(tr.cost), L.T("inUse"), L.T("select"), false,
                    () => { S.trails.Add(tr.id); S.trail = tr.id; KeepScroll(list, FillTrails); }, () => { S.trail = tr.id; S.Persist(); KeepScroll(list, FillTrails); });
            }
        }

        static void DrawBoomCard(Ctx c, LiveCard b)
        {
            float k = Mathf.Repeat(b.t, 3.1f), x = 60 + Mathf.Min(1, k / .8f) * 160;
            K.Sky(c, 440, 150, "#5b87b0", "#cfe0ea"); c.Puff(80, 44, 14, new Color(1, 1, 1, .8f)); c.Puff(360, 60, 16, new Color(1, 1, 1, .8f)); Art.RockPreview(c);
            if (k < .8f) { c.Save(); c.Translate(x, 84); c.Scale(1.1f); c.Plane(S.sel, b.t * 40); c.Restore(); }
            b.boom?.Draw(c);
        }

        static void TickStore(float dt)
        {
            foreach (var b in boomCards)
            {
                if (!b.cv.VisibleIn(storeList)) continue;
                b.t += dt; float k = Mathf.Repeat(b.t, 3.1f);
                if (b.t > 0 && k >= .8f && b.boom == null && !b.fired) { b.boom = new Boom(b.id, 220, 84); b.fired = true; }
                if (k < .8f) { b.fired = false; b.boom = null; }
                b.boom?.Update(dt); b.cv.MarkDirtyRepaint();
            }
            foreach (var b in trailCards)
            {
                if (!b.cv.VisibleIn(storeList)) { b.idle += dt; continue; }
                if (b.idle > .1f) Art.Prewarm(b.trail, b.t, 280, 76, 1.15f);
                b.idle = 0; b.t += dt; var p = Art.FlightPose(b.t, 280, 76, 1.15f, 24); b.trail.Update(dt, p.tail.x, p.tail.y, 170, true); b.cv.MarkDirtyRepaint();
            }
        }
    }
}
