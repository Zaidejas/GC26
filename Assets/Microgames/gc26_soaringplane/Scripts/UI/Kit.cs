using System;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace GC26.Soaringplane
{
    /// <summary>A small canvas inside the UI: draws with Ctx in its own w × h units, scaled to the element's size.</summary>
    public sealed class Paint : VisualElement
    {
        static readonly Ctx ctx = new();
        readonly float w, h; public Action<Ctx> Draw;
        public Paint(float w, float h, Action<Ctx> draw, string cls = null)
        {
            this.w = w; this.h = h; Draw = draw; pickingMode = PickingMode.Ignore;
            if (cls != null) AddToClassList(cls);
            generateVisualContent += mgc =>
            {
                var r = contentRect; if (r.width < 1 || r.height < 1 || Draw == null) return;
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); ctx.Begin(mgc, Matrix2.Identity.Scale(r.width / this.w, r.height / this.h)); Draw(ctx); Probe.paint += System.Diagnostics.Stopwatch.GetTimestamp() - t0;
            };
        }

        /// <summary>True when some part of the element is inside the given viewport (for live previews in lists).</summary>
        public bool VisibleIn(VisualElement viewport)
        {
            if (panel == null || resolvedStyle.display == DisplayStyle.None) return false;
            var a = worldBound; var b = viewport.worldBound; return a.yMax > b.yMin && a.yMin < b.yMax && a.width > 0;
        }
    }

    /// <summary>The fonts of the HTML: a title face (IM Fell English SC) and a typewriter face (Special Elite);
    /// languages that need more glyphs use Old Standard TT and PT Mono, and CJK falls back to system fonts.</summary>
    public static class Fonts
    {
        static FontAsset fell, elite, oldStd, ptMono, cjk; static bool loaded;

        static FontAsset FromResources(string name)
        {
            var f = Resources.Load<Font>("gc26_soaringplane/Fonts/" + name); if (!f) return null;
            var fa = FontAsset.CreateFontAsset(f); if (fa) fa.atlasPopulationMode = AtlasPopulationMode.Dynamic; return fa;
        }

        static FontAsset FromOS(params string[] families)
        {
            foreach (var fam in families) { try { var fa = FontAsset.CreateFontAsset(fam, "Regular"); if (fa) return fa; } catch { } }
            return null;
        }

        static void Load()
        {
            if (loaded) return; loaded = true;
            fell = FromResources("IMFellEnglishSC-Regular"); elite = FromResources("SpecialElite-Regular");
            oldStd = FromResources("OldStandardTT-Regular"); ptMono = FromResources("PTMono-Regular");
            var serif = FromOS("Georgia", "Times New Roman", "Noto Serif", "DroidSerif"); var mono = FromOS("Courier New", "Noto Sans Mono", "DroidSansMono");
            fell ??= oldStd ?? serif; elite ??= ptMono ?? mono; oldStd ??= serif ?? fell; ptMono ??= mono ?? elite;
            cjk = FromOS("Yu Gothic", "Microsoft YaHei", "Malgun Gothic", "Noto Sans CJK JP", "Noto Sans CJK SC", "NotoSansCJK-Regular", "Noto Sans CJK");
            foreach (var fa in new[] { fell, elite, oldStd, ptMono })
            {
                if (!fa) continue; fa.fallbackFontAssetTable ??= new();
                foreach (var fb in new[] { oldStd, ptMono, cjk }) if (fb && fb != fa && !fa.fallbackFontAssetTable.Contains(fb)) fa.fallbackFontAssetTable.Add(fb);
            }
        }

        public static FontAsset Title { get { Load(); return L.Alt ? oldStd : fell; } }
        public static FontAsset Body { get { Load(); return L.Alt ? ptMono : elite; } }
        public static FontAsset Serif { get { Load(); return oldStd; } }

        public static T Ft<T>(T e) where T : VisualElement { if (Title) e.style.unityFontDefinition = FontDefinition.FromSDFFont(Title); return e; }
        public static T Fb<T>(T e) where T : VisualElement { if (Body) e.style.unityFontDefinition = FontDefinition.FromSDFFont(Body); return e; }
    }

    /// <summary>Little builders for the screens, in the spirit of the HTML's markup.</summary>
    public static class K
    {
        public static VisualElement El(string cls = null, VisualElement parent = null)
        {
            var e = new VisualElement(); if (cls != null) foreach (var c in cls.Split(' ')) e.AddToClassList(c);
            if (cls != null) Frame(e);
            parent?.Add(e); return e;
        }

        /// <summary>
        /// The CSS draws paper frames with box-shadow rings and "border: 3px double", which USS has neither of.
        /// A ring child sits behind the content and reaches past the edges; a dbl child draws the inner line of the double border.
        /// </summary>
        static void Frame(VisualElement e)
        {
            bool ring = e.ClassListContains("card") || e.ClassListContains("sect"), dbl = e.ClassListContains("panel") || e.ClassListContains("poster") || e.ClassListContains("card2");
            if (ring || dbl) Deco(e, "ring");
            if (dbl) Deco(e, "dbl");
        }

        static void Deco(VisualElement e, string cls) { var d = new VisualElement(); d.AddToClassList(cls); d.pickingMode = PickingMode.Ignore; e.Add(d); }

        public static Label Lbl(string text, string cls = null, VisualElement parent = null, bool title = false)
        {
            var l = new Label(text); if (cls != null) foreach (var c in cls.Split(' ')) l.AddToClassList(c);
            if (title) Fonts.Ft(l); parent?.Add(l); return l;
        }

        /// <summary>A button with an optional baked icon and a label that shrinks until it fits (fitButtons in the HTML).</summary>
        public static Button Btn(string text, string cls, Action click, string icon = null, VisualElement parent = null, bool title = true)
        {
            var b = new Button(() => { click?.Invoke(); }); b.focusable = false;
            foreach (var c in cls.Split(' ')) b.AddToClassList(c);
            b.style.flexDirection = FlexDirection.Row; b.style.justifyContent = Justify.Center; b.style.alignItems = Align.Center;
            if (title) Fonts.Ft(b); else Fonts.Fb(b);
            if (icon != null)
            {
                var ic = new VisualElement { name = "ic" }; ic.pickingMode = PickingMode.Ignore;
                ic.style.backgroundImage = Data.Tex("icons/" + icon); ic.style.flexShrink = 0; ic.style.marginRight = 6;
                b.Add(ic);
            }
            var l = new Label(text) { name = "txt" }; l.pickingMode = PickingMode.Ignore; l.style.whiteSpace = WhiteSpace.NoWrap; l.style.flexShrink = 1; b.Add(l);
            b.RegisterCallback<GeometryChangedEvent>(_ => Fit(b));
            parent?.Add(b); return b;
        }

        public static void SetText(Button b, string text) { var l = b.Q<Label>("txt"); if (l != null) { l.text = text; l.style.fontSize = StyleKeyword.Null; } Fit(b); }

        static void Fit(Button b)
        {
            var l = b.Q<Label>("txt"); if (l == null || b.contentRect.width < 2) return;
            float fs = l.resolvedStyle.fontSize; var ic = b.Q("ic");
            if (ic != null) { float s = Mathf.Round(fs * .9f); ic.style.width = s; ic.style.height = s; ic.style.unityBackgroundImageTintColor = l.resolvedStyle.color; }
            float avail = b.contentRect.width - (ic != null ? fs * .9f + 6 : 0) - 4;
            for (int guard = 0; guard < 40 && fs > 11; guard++)
            {
                if (l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x <= avail) break;
                fs -= 1; l.style.fontSize = fs;
            }
        }

        public static Paint CoinIcon(VisualElement parent = null, float size = 22)
        {
            var p = new Paint(44, 44, c => c.Coin(22, 22, 20, 0), "coin-ic"); p.style.width = size; p.style.height = size; parent?.Add(p); return p;
        }

        public static VisualElement Flag(string key, float w = 30, float h = 20, VisualElement parent = null)
        {
            var f = El("flag", parent); f.style.width = w; f.style.height = h; f.style.backgroundImage = Data.Tex("flags/" + key); f.pickingMode = PickingMode.Ignore; return f;
        }

        public static ScrollView List(VisualElement parent)
        {
            var s = new ScrollView(ScrollViewMode.Vertical); s.AddToClassList("store-list"); s.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            s.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped; s.mouseWheelScrollSize = 60; parent.Add(s); return s;
        }

        public static void Sky(Ctx c, float w, float h, string a, string b) => c.VGradient(0, 0, w, h, new[] { 0f, 1f }, new[] { Col.Parse(a), Col.Parse(b) });
    }
}
