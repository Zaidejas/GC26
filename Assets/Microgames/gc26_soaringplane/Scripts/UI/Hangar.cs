using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace GC26.Soaringplane
{
    /// <summary>
    /// The hangar (v2.0): one big hangar view with the chosen plane, its papers below, and a strip of the player's
    /// planes along the bottom with nation tabs above it. Clouds drift past the open door and a windsock flutters.
    /// </summary>
    public static partial class Screens
    {
        static Paint hangarView; static ScrollView hangarInfo, hangarStrip; static VisualElement hangarTabs;
        static string hangarShown, hangarNation = "all"; static float hangarT, hangarEnter;
        static readonly List<(VisualElement card, string id)> hangarCards = new();

        sealed class HCloud { public string kind; public float x, y, s, v; }
        static readonly List<HCloud> doorClouds = new();
        const float DoorX = 322, DoorY = 36, DoorW = 100, DoorH = 108;   // the open door of the baked hangar (440 × 190 units)
        // the view is taller than the baked picture: it is zoomed by Zk and pinned to the right, so the door stays whole
        const float VH = 300, Zk = VH / 190f, Ox = 440 - 440 * Zk;

        static void BuildHangar()
        {
            var s = Screen("hangar", "dark-bg"); Head(s, "hangarT", ToMenu);
            hangarView = new Paint(440, VH, DrawHangar, "hangar-view"); hangarView.pickingMode = PickingMode.Position; s.Add(hangarView); live.Add(hangarView);
            var door = new Paint(DoorW - 5, DoorH - 5, DrawDoor, "hangar-door"); hangarView.Add(door); live.Add(door);
            door.style.left = Length.Percent((Ox + (DoorX + 2.5f) * Zk) / 4.4f); door.style.top = Length.Percent((DoorY + 2.5f) * Zk / VH * 100);
            door.style.width = Length.Percent((DoorW - 5) * Zk / 4.4f); door.style.height = Length.Percent((DoorH - 5) * Zk / VH * 100);
            hangarInfo = new ScrollView(ScrollViewMode.Vertical); hangarInfo.AddToClassList("hangar-info"); hangarInfo.horizontalScrollerVisibility = ScrollerVisibility.Hidden; s.Add(hangarInfo);
            var tabsScroll = new ScrollView(ScrollViewMode.Horizontal); tabsScroll.AddToClassList("hangar-tabs"); tabsScroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            tabsScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden; s.Add(tabsScroll); hangarTabs = tabsScroll.contentContainer;
            hangarStrip = new ScrollView(ScrollViewMode.Horizontal); hangarStrip.AddToClassList("hangar-strip"); hangarStrip.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            hangarStrip.horizontalScrollerVisibility = ScrollerVisibility.Hidden; hangarStrip.mouseWheelScrollSize = 120; s.Add(hangarStrip);
            hangarStrip.RegisterCallback<WheelEvent>(e => { hangarStrip.scrollOffset += new Vector2(e.delta.y * 40, 0); e.StopPropagation(); });
            doorClouds.Clear();
            string[] kinds = { "puff", "flat", "wisp", "tower", "puff", "wisp", "flat" };
            for (int i = 0; i < kinds.Length; i++) doorClouds.Add(NewCloud(kinds[i], Random.Range(-20f, DoorW)));
        }

        static HCloud NewCloud(string kind, float x)
        {
            float s = kind switch { "tower" => Random.Range(9f, 12f), "puff" => Random.Range(5f, 8f), "flat" => Random.Range(6f, 10f), _ => Random.Range(3f, 6f) };
            return new HCloud { kind = kind, x = x, s = s, y = kind == "tower" ? Random.Range(40f, 56f) : Random.Range(10f, 62f), v = 3 + 10 / s + Random.Range(0f, 2f) };
        }

        static List<PlaneDef> MyPlanes()
        {
            var order = Data.ContinentOrder.ToList(); var nk = Data.Countries.Select(c => c.id).ToList();
            return Data.Planes.Where(p => S.owned.Contains(p.id)).OrderBy(p => order.IndexOf(Data.ContOf(p.ck))).ThenBy(p => nk.IndexOf(p.ck)).ThenBy(p => p.cost).ThenBy(p => p.name, System.StringComparer.Ordinal).ToList();
        }

        static void OpenHangar()
        {
            hangarNation = "all"; hangarShown = S.sel; hangarEnter = 0; FillHangar(); RefreshMoney(); Show("hangar");
            hangarStrip.schedule.Execute(() => ScrollToCard(S.sel)).StartingIn(30);
        }

        static void FillHangar()
        {
            var mine = MyPlanes();
            // nation tabs: all, then every nation the player has planes of
            hangarTabs.Clear();
            void Tab(string key, string label, string flag)
            {
                var b = K.Btn(label, "htab", () => { hangarNation = key; FillHangar(); hangarStrip.scrollOffset = Vector2.zero; }, null, hangarTabs, false);
                b.EnableInClassList("on", hangarNation == key);
                if (flag != null) { var f = K.Flag(flag, 24, 16); f.style.marginRight = 5; b.Insert(0, f); }
            }
            Tab("all", $"{L.T("all")} {mine.Count}/{Data.Planes.Count}", null);
            foreach (var ck in mine.Select(p => p.ck).Distinct()) Tab(ck, L.Country(ck), ck);
            // the strip of plane cards
            hangarStrip.Clear(); hangarCards.Clear();
            foreach (var pl in mine.Where(p => hangarNation == "all" || p.ck == hangarNation))
            {
                var id = pl.id; var card = K.El("hcard", hangarStrip);
                card.EnableInClassList("shown", id == hangarShown); card.EnableInClassList("inuse", id == S.sel);
                var thumb = new Paint(150, 96, c =>
                {
                    c.VGradient(0, 0, 150, 96, new[] { 0f, 1f }, new[] { Col.Parse("#4a5560"), Col.Parse("#1f2428") });
                    c.EllipseFill(75, 84, 56, 5, 0, new Color(0, 0, 0, .35f));
                    c.Save(); c.Translate(72, 50); c.Scale(1.6f); c.Plane(id, .9f); c.Restore();
                }, "hthumb"); card.Add(thumb);
                var row = K.El("hrow", card); K.Flag(pl.ck, 18, 12, row); K.Lbl(pl.name, "hname", row, true);
                if (id == S.sel) { var tick = K.El("htick", card); tick.style.backgroundImage = Data.Tex("icons/check"); }
                card.RegisterCallback<ClickEvent>(_ => ShowInHangar(id));
                hangarCards.Add((card, id));
            }
            FillHangarInfo();
        }

        static void ShowInHangar(string id)
        {
            if (id == hangarShown) return;
            hangarShown = id; hangarEnter = 0; Snd.Flap();
            foreach (var (card, cid) in hangarCards) card.EnableInClassList("shown", cid == id);
            FillHangarInfo();
        }

        static void ScrollToCard(string id)
        {
            foreach (var (card, cid) in hangarCards) if (cid == id) { hangarStrip.ScrollTo(card); break; }
        }

        static void FillHangarInfo()
        {
            hangarInfo.Clear(); if (!Data.PlaneById.TryGetValue(hangarShown ?? "", out var pl)) return;
            var card = K.El("card", hangarInfo); card.EnableInClassList("selected", pl.id == S.sel);
            var info = K.El("info", card); var h3 = K.El("h3", info); K.Flag(pl.ck, 30, 20, h3); K.Lbl(pl.name, "name", h3, true); K.Lbl(L.Class(pl.cls), "num", h3);
            K.Lbl(L.Story(pl.id), "history", info);
            Specs(info, (L.T("country"), L.Country(pl.ck)), (L.T("firstFlight"), pl.year.ToString()), (L.T("power"), pl.power), (L.T("speed"), pl.kmh + " km/h"));
            var f = K.El("foot", info); K.El(null, f);
            bool inUse = pl.id == S.sel;
            var b = K.Btn(inUse ? L.T("inUse") : L.T("select"), "buy select", () =>
            {
                S.sel = pl.id; S.Persist(); FillHangar(); hangarEnter = Mathf.Min(hangarEnter, .55f);
            }, "check", f);
            b.SetEnabled(!inUse);
        }

        // ---------------------------------------------------------------- the big view
        static void DrawHangar(Ctx c)
        {
            float t = hangarT, w = 440, h = 190;
            c.Translate(Ox, 0); c.Scale(Zk);
            c.Image(Data.Tex("hangar/_bay"), 0, 0, w, h);
            // the two lamps breathe a little
            foreach (float lx in new[] { w * .3f, w * .58f })
            {
                float a = .22f + .06f * Mathf.Sin(t * 1.7f + lx);
                c.Radial2(lx, 52, 2, 38, Col.Rgb(255, 236, 170, a), Col.Rgb(255, 236, 170, 0));
            }
            if (hangarShown == null) return;
            // the plane rolls in from the left, settles on its wheels, then idles with the engine running
            float u = Mathf.Min(1, hangarEnter / .9f), ease = 1 - Mathf.Pow(1 - u, 3);
            float x = 243 - (1 - ease) * 300, settle = u < 1 ? 0 : Mathf.Exp(-(hangarEnter - .9f) * 5) * Mathf.Sin((hangarEnter - .9f) * 18);
            float shake = Mathf.Sin(t * 30) * .08f + Mathf.Sin(t * 1.6f) * .6f,   // a faint engine hum and a slow breath, not a rattle
                  y = h * .55f + shake - Mathf.Abs(settle) * 4;
            float tilt = -.04f + settle * .05f + (1 - ease) * -.05f;
            c.EllipseFill(x, h * .79f, 66 * (1 + Mathf.Abs(settle) * .05f), 7, 0, new Color(0, 0, 0, .32f));
            // a soft light pool on the floor under the plane
            c.Radial2(x, h * .8f, 10, 120, Col.Rgb(255, 236, 170, .12f), Col.Rgb(255, 236, 170, 0), .18f);
            // exhaust puffs drifting back from the engine while it idles
            if (u >= 1)
                for (int i = 0; i < 4; i++)
                {
                    float k = Mathf.Repeat(t * .7f + i / 4f, 1);
                    c.Alpha = (1 - k) * .35f; c.CI(x + 40 - k * 50, y + 4 - k * 14, 3 + k * 7, Col.Rgb(200, 200, 205)); c.Alpha = 1;
                }
            c.Save(); c.Translate(x, y); c.Rotate(tilt); c.Scale(1.8f); c.Plane(hangarShown, t * (u < 1 ? 10 : 26)); c.Restore();
            // a gleam that sweeps over the scene every few seconds
            float g = Mathf.Repeat(t / 4.5f, 1) * 2 - .5f;
            if (g > -.2f && g < 1.2f)
            {
                float gx = g * w; c.Alpha = .10f;
                c.PolyLinear(new[] { gx - 30, 0, gx, 0, gx - 60, h, gx - 90, h }, gx - 60, h / 2, gx - 30, h / 2, new Color(1, 1, 1, 0), Color.white); c.Alpha = 1;
            }
        }

        /// <summary>The sky through the open door: clouds of different kinds drifting on the wind, and the windsock.</summary>
        static void DrawDoor(Ctx c)
        {
            float t = hangarT; c.Translate(-2.5f, -2.5f);
            K.Sky(c, DoorW, DoorH, "#7fb3d8", "#e6eef0");
            foreach (var cl in doorClouds)
            {
                float x = cl.x, y = cl.y, s = cl.s; var white = new Color(1, 1, 1, .95f);
                switch (cl.kind)
                {
                    case "puff": c.Puff(x, y + s * .15f, s, new Color(.55f, .6f, .7f, .18f)); c.Puff(x, y, s, white); break;
                    case "tower": c.Puff(x, y, s, white); c.Puff(x + s * .3f, y - s * .9f, s * .75f, white); c.Puff(x - s * .2f, y - s * 1.6f, s * .5f, white); break;
                    case "flat": c.EllipseFill(x, y, s * 2.4f, s * .45f, 0, new Color(1, 1, 1, .8f)); c.EllipseFill(x + s * .8f, y - s * .25f, s * 1.4f, s * .4f, 0, new Color(1, 1, 1, .85f)); break;
                    default: c.EllipseFill(x, y, s * 2, s * .22f, -.05f, new Color(1, 1, 1, .6f)); c.EllipseFill(x + s * 1.2f, y + s * .4f, s * 1.3f, s * .18f, -.05f, new Color(1, 1, 1, .5f)); break;
                }
            }
            c.FillRect(0, DoorH - 16, DoorW, 16, Col.Parse("#7f9a5a"));
            // the windsock: it fills and swings with the gusts
            float px = 72, top = DoorH - 48, gust = .7f + .3f * Mathf.Sin(t * .9f) * Mathf.Sin(t * .37f + 1);
            c.LN(Col.Parse("#555555"), 1.4f, px, DoorH - 16, px, top);
            float droop = (1 - gust) * .9f, ang = droop; var cols = new[] { Col.Parse("#e8762c"), Col.Parse("#f4f1e8"), Col.Parse("#e8762c"), Col.Parse("#f4f1e8") };
            float sx = px, sy = top + 1, half = 3.5f, seg = 5.5f * (.75f + .25f * gust);
            for (int i = 0; i < 4; i++)
            {
                float a2 = ang + Mathf.Sin(t * 7 + i * 1.3f) * .08f * (i + 1) * gust, nx = sx + Mathf.Cos(a2) * seg, ny = sy + Mathf.Sin(a2) * seg, nh = half * (1 - (i + 1) * .12f);
                float ox = -Mathf.Sin(a2), oy = Mathf.Cos(a2);
                c.PL(cols[i], sx + ox * half, sy + oy * half, nx + ox * nh, ny + oy * nh, nx - ox * nh, ny - oy * nh, sx - ox * half, sy - oy * half);
                sx = nx; sy = ny; half = nh; ang = a2 + droop * .25f;
            }
        }

        static void TickHangar(float dt)
        {
            hangarT += dt; hangarEnter += dt;
            foreach (var cl in doorClouds)
            {
                cl.x += cl.v * dt;
                if (cl.x - cl.s * 3 > DoorW) { var n = NewCloud(cl.kind, -cl.s * 3); cl.x = n.x; cl.y = n.y; cl.s = n.s; cl.v = n.v; }
            }
        }
    }
}
