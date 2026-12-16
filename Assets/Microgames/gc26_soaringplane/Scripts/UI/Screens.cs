using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace GC26.Soaringplane
{
    /// <summary>
    /// The screen flow of the HTML (show, toMenu, startGame, showOver, goBack) and the screens without lists:
    /// splash, menu, crash panel, quit box and the sound button. Lists, maps and settings live in their own files.
    /// </summary>
    public static partial class Screens
    {
        static SoaringBoot boot; static VisualElement stage, ui; static Game G => Game.I; static Save S => Save.Now;
        static readonly Dictionary<string, VisualElement> screens = new();
        public static string Current { get; private set; } = "menu";
        static bool quitOpen; static VisualElement quitBox;
        /// <summary>The flight stands still while the quit box (the pause) is open.</summary>
        public static bool Paused => quitOpen; static Button soundBtn;
        static readonly HashSet<string> NoSoundBtn = new() { "store", "settings", "tutorial", "debug", "world", "af", "eu", "as", "oc", "na", "hangar" };
        static readonly List<(Label l, string key)> i18n = new();

        public static void Start(SoaringBoot b, bool preview = false)
        {
            boot = b; stage = b.Stage; splash = null; splashDone = false;
            G.OnOver = ShowOver;
            Build();
            Show("menu"); if (preview) return;   // the Editor's Game view: just the menu
            Snd.Play("menu");
            Splash();
            if (!S.tutSeen) OpenTutorial();
        }

        /// <summary>Builds every screen for the current language (applyLang rebuilds them all).</summary>
        static void Build()
        {
            ui?.RemoveFromHierarchy(); screens.Clear(); i18n.Clear(); live.Clear();
            ui = K.El(null, stage); ui.style.position = Position.Absolute; ui.style.left = 0; ui.style.top = 0; ui.style.width = Data.W; ui.style.height = Data.H;
            ui.pickingMode = PickingMode.Ignore; Fonts.Fb(ui);
            BuildMenu(); BuildOver(); BuildWorld(); BuildMaps(); BuildHangar(); BuildStore(); BuildSettings(); BuildDebug(); BuildTutorial();
            soundBtn = K.Btn("♪", "sound-btn", () => { ToggleSound(); }, null, ui, false); soundBtn.Q<Label>("txt").style.fontSize = 22;
            BuildQuit();
            RefreshMoney();
        }

        static VisualElement Screen(string id, string cls = null)
        {
            var s = K.El("screen" + (cls != null ? " " + cls : ""), ui); s.name = id; screens[id] = s; return s;
        }

        /// <summary>A label whose text comes from the language (data-i18n in the HTML).</summary>
        static Label Tl(string key, string cls, VisualElement parent, bool title = false)
        {
            // .panel h2 { line-height: 1.05 }: USS has no line-height, the rich-text tag sets it for wrapped titles
            string text = cls == "h2" ? "<line-height=1.05em>" + L.T(key) : L.T(key);
            var l = K.Lbl(text, cls, parent, title); i18n.Add((l, key)); return l;
        }

        /// <summary>True while the page on screen is opaque (store, hangar, maps, settings, the crash chart), so the game behind it need not be drawn.</summary>
        public static bool CoversGame { get; private set; }

        static void Show(string id)
        {
            Current = id; CoversGame = id != null && screens.TryGetValue(id, out var cur) && (cur.ClassListContains("dark-bg") || id == "over");
            foreach (var kv in screens) kv.Value.EnableInClassList("on", kv.Key == id);
            soundBtn.style.display = id != null && NoSoundBtn.Contains(id) || splash != null ? DisplayStyle.None : DisplayStyle.Flex;
            soundBtn.EnableInClassList("menu-pos", id == "menu");
        }

        public static void Tick(float dt)
        {
            TickSplash(dt);
            if (Current == "world") TickWorld(dt);
            else if (Current != null && maps.TryGetValue(Current, out var m)) m.Tick(dt);
            else if (Current == "store") TickStore(dt);
            else if (Current == "tutorial") TickTutorial(dt);
            else if (Current == "hangar") TickHangar(dt);
            foreach (var p in live) if (p.panel != null) p.MarkDirtyRepaint();
        }
        static readonly List<Paint> live = new();   // paints redrawn every frame while their screen is on (maps)

        // ---------------------------------------------------------------- flow
        public static void TestLang(string lang) { S.lang = lang; ApplyLang(); }

        public static void TestUnlock()
        {
            S.owned = Data.Planes.Select(p => p.id).ToList(); S.regions = Data.Regions.Select(r => r.id).ToList();
            S.trails = Data.Trails.Select(t => t.id).ToList(); S.booms = Data.Booms.Select(b => b.id).ToList(); S.coins = 12345; S.tutSeen = true;
        }

        /// <summary>Opens a screen by name for a test run: menu, over, world, af…na[:region], hangar, store[:booms|:trails], settings, debug, tutorial[:n], quit, splash, flight[:region].</summary>
        public static void TestOpen(string id)
        {
            if (id == "splash") { testHoldSplash = true; return; }
            HideSplash();
            var parts = id.Split(':'); string a = parts[0], b = parts.Length > 1 ? parts[1] : null;
            switch (a)
            {
                case "hangar": OpenHangar(); break;
                case "store": OpenStore(b ?? "planes"); break;
                case "settings": OpenSettings(); break;
                case "debug": OpenDebug(); break;
                case "tutorial": OpenTutorial(); if (b != null) { tutStep = int.Parse(b); RenderTut(); } break;
                case "world": OpenWorld(); break;
                case "af": case "eu": case "as": case "oc": case "na": OpenMap(a, b); break;
                case "quit": OpenQuit(); break;
                case "flight": if (b != null && Data.RegionById.ContainsKey(b)) { if (!S.regions.Contains(b)) S.regions.Add(b); S.region = b; } StartGame(); G.Flap(); break;
                case "over": StartGame(); G.Crash(); break;
                default: ToMenu(); break;
            }
        }

        static void ToMenu()
        {
            if (!Data.Playable(S.region)) S.region = Data.FirstRegion;
            G.Reset(); G.state = State.Menu; RefreshMoney(); Show("menu"); Snd.Play("menu");
        }

        static void StartGame() { G.Reset(); G.state = State.Ready; Show(null); Snd.Play(G.region.id); }

        static void RefreshMoney()
        {
            foreach (var l in ui.Query<Label>(className: "money").ToList()) l.text = S.coins.ToString();
            if (menuBest != null) menuBest.text = S.best.ToString();
            K.SetText(soundBtn, S.sound ? "♪" : "♪̸"); soundBtn.EnableInClassList("off", !S.sound);
        }

        static void ToggleSound() { S.sound = !S.sound; Snd.On = S.sound; Snd.Apply(); S.Persist(); RefreshMoney(); }

        /// <summary>goBack(): sub-screens go back, the menu and the flight ask before quitting.</summary>
        public static void Back()
        {
            if (splash != null) return;
            if (quitOpen) { CloseQuit(); return; }
            switch (Current)
            {
                case "debug": OpenSettings(); return;
                case "store": case "settings": case "world": case "hangar": ToMenu(); return;
                case "af": case "eu": case "as": case "oc": case "na": OpenWorld(); return;
                case "tutorial": CloseTutorial(); return;
#if GC26_MICROGAME
                case "menu": SoaringBoot.Leave(); return;   // GC26: Esc / Back on the start screen works as Lobby
#endif
            }
            OpenQuit();
        }

        // ---------------------------------------------------------------- header of the list screens
        static VisualElement Head(VisualElement scr, string titleKey, System.Action back, bool wallet = true)
        {
            var h = K.El("store-head", scr);
            K.Btn(L.T("back"), "back", back, null, h, false);
            Tl(titleKey, "h2", h, true);
            var w = K.El("wallet", h);
            if (wallet) { K.CoinIcon(w); K.Lbl("0", "money", w); }
            return h;
        }

        // ---------------------------------------------------------------- menu
        static Label menuBest;
        static void BuildMenu()
        {
            var m = Screen("menu"); m.pickingMode = PickingMode.Ignore;
            var frame = K.El("poster-frame", m); var poster = K.El("poster", frame); poster.style.rotate = new Rotate(0);
            Tl("exhib", "top", poster);
            K.Lbl("Soaring", "h1a", poster, true); K.Lbl("Plane", "h1b", poster, true);
            var rule = K.El("rule", poster); K.El("line", rule); K.Lbl("✦ ANNO MCMXIX ✦", null, rule); K.El("line", rule);
            Tl("sub", "sub", poster);
            var btns = K.El("menu-buttons", m); btns.pickingMode = PickingMode.Ignore;
            K.Btn(L.T("start"), "btn big", OpenWorld, "globe", btns);
            K.Btn(L.T("hangarT"), "btn", OpenHangar, "hangar", btns);
            K.Btn(L.T("store"), "btn", () => OpenStore("planes"), "shop", btns);
            K.Btn(L.T("howto"), "btn", OpenTutorial, "help", btns);
            K.Btn(L.T("settings"), "btn", OpenSettings, "gear", btns);
#if GC26_MICROGAME
            K.Btn("Lobby", "btn", SoaringBoot.Leave, "home", btns);
#endif
            var stats = K.El("menu-stats", m);
            var st1 = K.El("stat", stats); K.Lbl(L.T("best") + ":", null, st1).style.marginRight = 5; menuBest = K.Lbl("0", null, st1);
            var st2 = K.El("stat", stats); K.CoinIcon(st2); K.Lbl("0", "money", st2);
            K.Lbl("v" + Data.Version, "ver", m);
        }

        // ---------------------------------------------------------------- crash
        static Label ovRegion, ovScore, ovBest, ovCoins, ovNew; static Paint chart; static VisualElement chartText;
        static void BuildOver()
        {
            var o = Screen("over");
            chart = new Paint(480, 960, c => Chart.Draw(c, null)); chart.style.position = Position.Absolute; chart.style.left = 0; chart.style.top = 0; chart.style.width = 480; chart.style.height = 960; o.Add(chart);
            chartText = K.El(null, o); chartText.style.position = Position.Absolute; chartText.style.left = 0; chartText.style.top = 0; chartText.style.width = 480; chartText.style.height = 960; chartText.pickingMode = PickingMode.Ignore;
            var frame = K.El("panel-frame", o); var p = K.El("panel", frame);
            Tl("over", "h2", p, true); ovRegion = K.Lbl("", "region", p);
            Label Line(string key, bool coin) { var r = K.El("line", p); Tl(key, null, r); var b = K.El("stat", r); b.style.marginRight = 0; if (coin) K.CoinIcon(b); var v = K.Lbl("0", "val", b); return v; }
            ovScore = Line("gates", false); ovBest = Line("bestHere", false); ovCoins = Line("collected", true);
            var purse = Line("purse", true); purse.AddToClassList("money");
            ovNew = K.Lbl("", "newbest", p);
            K.Btn(L.T("again"), "btn big", StartGame, "orbit", p);
            var pair = K.El("pair", p);
            K.Btn(L.T("regions"), "btn", () => { ToMenu(); OpenMapOf(S.region); }, "map", pair);
            K.Btn(L.T("menu"), "btn", ToMenu, "home", pair);
#if GC26_MICROGAME
            K.Btn("Lobby", "btn", SoaringBoot.Leave, "home", p);
#endif
        }

        static void ShowOver()
        {
            ovRegion.text = L.Region(G.region.id).name; ovScore.text = G.score.ToString();
            ovBest.text = (S.bests.TryGetValue(G.region.id, out var b) ? b : 0).ToString(); ovCoins.text = G.runCoins.ToString();
            ovNew.text = G.newBest && G.score > 0 ? L.T("newRecord") : "";
            Chart.New(G); chartText.Clear(); Chart.Draw(null, chartText); chart.MarkDirtyRepaint();
            RefreshMoney(); Show("over");
        }

        // ---------------------------------------------------------------- quit box and back
        static void BuildQuit()
        {
            quitBox = K.El("overlay", ui); var frame = K.El("panel-frame", quitBox); var p = K.El("panel", frame);
            Tl("quitQ", "h2", p, true);
            var pair = K.El("pair", p);
#if GC26_MICROGAME
            K.Btn("Lobby", "btn yes", DoQuit, "home", pair);   // the quit box is the pause in GC26
#else
            K.Btn(L.T("yes"), "btn yes", DoQuit, "check", pair);
#endif
            K.Btn(L.T("no"), "btn no", CloseQuit, "cross", pair);
        }
        static void OpenQuit() { quitOpen = true; quitBox.AddToClassList("on"); }
        static void CloseQuit() { quitOpen = false; quitBox.RemoveFromClassList("on"); }
        static void DoQuit()
        {
            CloseQuit(); SoaringBoot.Leave();
        }

        // ---------------------------------------------------------------- language
        public static void ApplyLang()
        {
            L.Use(S.lang); string cur = Current; Build(); Show(cur);
            if (cur == "settings") OpenSettings();
        }

        // ---------------------------------------------------------------- splash (loading screen)
        static VisualElement splash, splashFill, splashRays; static bool testHoldSplash; static float splashT; static Trail splashTrail; static bool splashDone;
        static void Splash()
        {
            splash = K.El("splash", stage); splashT = 0; splashDone = false; splashTrail = new Trail("white", 3);
            splashRays = K.El("rays", splash); splashRays.pickingMode = PickingMode.Ignore;
            var card = K.El("card2", splash); card.style.rotate = new Rotate(-1.2f);
            K.Lbl(L.T("exhib"), "top", card); K.Lbl("Soaring", "h1a", card, true); K.Lbl("Plane", "h1b", card, true);
            var cv = new Paint(380, 190, DrawSplash, "cv"); card.Add(cv); live.Add(cv);
            var bar = K.El("bar", card); splashFill = K.El("fill", bar);
            K.Lbl(L.T("loading"), "msg", card);
            K.Lbl("✦ ANNO MCMXIX ✦", "foot", splash);
            Fonts.Fb(splash);
            splash.RegisterCallback<PointerDownEvent>(_ => { if (splashT > 1.2f) HideSplash(); });
            Show(Current);
        }

        static (float x, float y, float a) SplashPose(float k)
        {
            if (k < .32f) { float u = k / .32f; return (-40 + u * 230, 128 - u * 6, -.05f); }
            if (k < .78f) { float u = (k - .32f) / .46f, a = u * Data.TAU; return (190 + Mathf.Sin(a) * 70, 122 - (1 - Mathf.Cos(a)) * 62, -a); }
            float v = (k - .78f) / .22f; return (190 + v * 230, 122 - v * 40, -.18f);
        }

        static void DrawSplash(Ctx c)
        {
            float k = (splashT % 3.2f) / 3.2f; var (x, y, a) = SplashPose(k);
            K.Sky(c, 380, 190, "#6a9ecb", "#f3e2bf");
            c.CI(300, 52, 22, Col.Rgb(255, 246, 214, .9f)); c.Puff(70, 40, 13, new Color(1, 1, 1, .9f)); c.Puff(330, 150, 16, new Color(1, 1, 1, .85f));
            Art.Hills(c, 380, 190, 170, 14, Col.Parse("#7f9a5a"), 2); splashTrail.Draw(c);
            c.Save(); c.Translate(x, y); c.Rotate(a); c.Scale(1.6f); c.Plane("_show", splashT * 1000 / 18); c.Restore();
        }

        static void TickSplash(float dt)
        {
            if (splash == null) return;
            splashT += dt; splashRays.style.rotate = new Rotate(splashT * 6);   // sp-spin: one turn a minute
 float k = (splashT % 3.2f) / 3.2f; var (x, y, a) = SplashPose(k); var tail = Trail.TailOf(x, y, a, 1.6f);
            splashTrail.Update(dt, tail.x, tail.y, 0, k > .02f && k < .99f);
            splashFill.style.width = Length.Percent(Mathf.Min(100, splashT / 2.8f * 100 * (1.4f - .4f * Mathf.Min(1, splashT / 2.8f))));
            if (!splashDone && splashT > 2.9f && !testHoldSplash) HideSplash();
            if (splashDone && splashT > 99) { live.RemoveAll(p => p.parent?.parent == splash); splash.RemoveFromHierarchy(); splash = null; Show(Current); }
        }

        static void HideSplash()
        {
            if (splashDone || splash == null) return; splashDone = true; splash.style.opacity = 0; splash.pickingMode = PickingMode.Ignore;
            splash.schedule.Execute(() => splashT = 100).StartingIn(650);
        }
    }
}
