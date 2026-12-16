using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace GC26.Soaringplane
{
    /// <summary>Settings (language, sound), the debug menu and the five-step tutorial.</summary>
    public static partial class Screens
    {
        // ---------------------------------------------------------------- settings
        static ScrollView setList;
        static void BuildSettings() { var s = Screen("settings", "dark-bg"); Head(s, "settings", ToMenu, false); setList = K.List(s); }

        static void OpenSettings() { FillSettings(); Show("settings"); }

        static void FillSettings()
        {
            var list = setList; list.Clear();
            var langs = K.El("sect", list); Tl("language", "h3", langs, true); var grid = K.El("langs", langs);
            foreach (var code in Data.Langs)
            {
                var c = code; var tx = (System.Collections.Generic.Dictionary<string, object>)Data.Texts[code]; string name = tx.Obj("ui").Str("langName") ?? code;
                var b = K.Btn("", "lang", () => { S.lang = c; S.Persist(); ApplyLang(); }, null, grid, false);
                b.EnableInClassList("on", S.lang == code); b.style.justifyContent = Justify.FlexStart;
                b.Q<Label>("txt").RemoveFromHierarchy(); var f = K.Flag(tx.Str("flag"), 30, 20, b); f.style.marginRight = 9;
                var l = K.Lbl(name, null, b); if (Fonts.Serif) l.style.unityFontDefinition = FontDefinition.FromSDFFont(Fonts.Serif);
            }
            var snd = K.El("sect", list); Tl("sound", "h3", snd, true);
            var r1 = K.El("row", snd); Tl("sound", null, r1);
            var t = K.Btn(S.sound ? L.T("on") : L.T("off"), "toggle", () => { ToggleSound(); FillSettings(); }, null, r1); t.EnableInClassList("off", !S.sound);
            Volume(snd, "music", S.music, v => { S.music = v; Snd.MusicVol = v / 100f; Snd.Apply(); }, false);
            Volume(snd, "effects", S.fx, v => { S.fx = v; Snd.FxVol = v / 100f; }, true);
            var dbg = K.Btn(L.T("debug"), "btn", OpenDebug, "bug", list); dbg.style.alignSelf = Align.Center; dbg.style.fontSize = 22; dbg.style.marginTop = 4; dbg.style.marginBottom = 14;
            K.Lbl(L.T("version").Replace("{v}", Data.Version) + " · Soaring Plane", "note", list);
        }

        static void Volume(VisualElement box, string key, int value, System.Action<int> set, bool fx)
        {
            var r = K.El("row", box); Tl(key, null, r);
            var sl = new Slider(0, 100) { value = value }; sl.focusable = false; r.Add(sl);
            var fill = K.El("slider-fill"); fill.pickingMode = PickingMode.Ignore; fill.style.width = Length.Percent(value);   // accent-color: the filled part is red
            sl.Q(className: "unity-base-slider__tracker")?.Add(fill);
            var v = K.Lbl(value + "%", "val", r);
            sl.RegisterValueChangedCallback(e => { int x = Mathf.RoundToInt(e.newValue / 5) * 5; v.text = x + "%"; fill.style.width = Length.Percent(e.newValue); set(x); });
            sl.RegisterCallback<PointerCaptureOutEvent>(_ => { S.Persist(); if (fx) Snd.Coin(); });
        }

        // ---------------------------------------------------------------- debug (v1.4): nothing here is saved
        static ScrollView dbgList; static bool armReset;
        static void BuildDebug() { var s = Screen("debug"); Head(s, "debug", OpenSettings, false); dbgList = K.List(s); }   // no dark-bg: the menu sky shows through, as in the HTML
        static void OpenDebug() { FillDebug(); Show("debug"); }

        static void FillDebug()
        {
            var list = dbgList; list.Clear();
            VisualElement Sect(string title) { var d = K.El("sect", list); K.Lbl(title, "h3", d, true); return d; }
            void Info(VisualElement box, string a, string b) { var r = K.El("row", box); K.Lbl(a, null, r); K.Lbl(b, null, r); }
            void Row(VisualElement box, string label, string btn, bool on, System.Action click)
            {
                var r = K.El("row", box); K.Lbl(label, null, r); var b = K.Btn(btn, "toggle", () => { click(); FillDebug(); }, null, r); b.EnableInClassList("off", !on);
            }
            string OnOff(bool v) => v ? L.T("on") : L.T("off");
            var info = Sect("Info");
            Info(info, "Version", Data.Version); Info(info, "Platform", Application.platform + (Application.isMobilePlatform ? " (mobile)" : ""));
            Info(info, "Language", S.lang); Info(info, "Screen", $"{UnityEngine.Screen.width} × {UnityEngine.Screen.height}, quality {Dbg.quality ?? G.quality}");
            Info(info, "Coins / best", $"{S.coins} / {S.best}");
            var view = Sect("Display");
            Row(view, "FPS counter", OnOff(Dbg.fps), Dbg.fps, () => Dbg.fps = !Dbg.fps);
            Row(view, "Show hitboxes", OnOff(Dbg.boxes), Dbg.boxes, () => Dbg.boxes = !Dbg.boxes);
            Row(view, "Quality", new[] { "Auto", "High", "Medium", "Low" }[Dbg.quality.HasValue ? Dbg.quality.Value + 1 : 0], true, () => Dbg.quality = !Dbg.quality.HasValue ? 0 : Dbg.quality < 2 ? Dbg.quality + 1 : null);
            var play = Sect("Gameplay");
            Row(play, "Invincible (no crashes)", OnOff(Dbg.god), Dbg.god, () => Dbg.god = !Dbg.god);
            Row(play, "Gold coins only", OnOff(Dbg.gold), Dbg.gold, () => Dbg.gold = !Dbg.gold);
            Row(play, "Weather", new[] { "Auto", "Clear", "Clouds", "Storm" }[Dbg.weather.HasValue ? Dbg.weather.Value + 1 : 0], true, () => Dbg.weather = !Dbg.weather.HasValue ? 0 : Dbg.weather < 2 ? Dbg.weather + 1 : null);
            Row(play, "Start the next flight at gate", Dbg.startScore.ToString(), true, () => Dbg.startScore = (Dbg.startScore + 10) % 50);
            var data = Sect("Save data");
            Row(data, "Coins", "+1000", true, () => { S.coins += 1000; S.Persist(); RefreshMoney(); Snd.Coin(); });
            Row(data, "Unlock everything", "OK", true, () =>
            {
                S.owned = Data.Planes.Select(p => p.id).ToList(); S.regions = Data.Regions.Select(r => r.id).ToList();
                S.trails = Data.Trails.Select(t => t.id).ToList(); S.booms = Data.Booms.Select(b => b.id).ToList(); S.Persist(); Snd.Coin();
            });
            Row(data, "Show the tutorial on next launch", OnOff(!S.tutSeen), !S.tutSeen, () => { S.tutSeen = !S.tutSeen; S.Persist(); });
            Row(data, "Reset all progress", armReset ? "Tap again!" : "Reset", !armReset, () =>
            {
                if (!armReset) { armReset = true; dbgList.schedule.Execute(() => { armReset = false; if (Current == "debug") FillDebug(); }).StartingIn(3000); return; }
                armReset = false; string lang = S.lang;
                S.Read(new System.Collections.Generic.Dictionary<string, object> { ["v"] = 3.0, ["lang"] = lang, ["tutSeen"] = true }); S.coins = 0; S.Persist(); RefreshMoney();
            });
        }

        // ---------------------------------------------------------------- tutorial
        const int TutSteps = 5; static int tutStep; static float tutT; static Trail tutTrail;
        static Label tutStepL, tutHead, tutText; static VisualElement tutDots; static Button tutPrev, tutNext; static Paint tutCv;

        static void BuildTutorial()
        {
            tutLabel = null; var s = Screen("tutorial"); var frame = K.El("panel-frame", s); var p = K.El("panel tut", frame);
            tutStepL = K.Lbl("", "step", p); tutHead = K.Lbl("", "h3", p, true);
            tutCv = new Paint(380, 170, DrawTut, "tut-cv"); p.Add(tutCv); live.Add(tutCv);
            tutText = K.Lbl("", "p", p); tutDots = K.El("dots", p);
            var pair = K.El("pair", p);
            tutPrev = K.Btn(L.T("prev"), "btn", () => { if (tutStep > 0) { tutStep--; tutT = 0; RenderTut(); } }, "left", pair);
            tutNext = K.Btn(L.T("next"), "btn", () => { if (tutStep < TutSteps - 1) { tutStep++; tutT = 0; tutTrail = new Trail(S.trail); RenderTut(); } else CloseTutorial(); }, "right", pair);
            var skip = K.Btn("<u>" + L.T("skip") + "</u>", "skip", CloseTutorial, null, p, false); skip.style.alignSelf = Align.Center;
        }

        static void OpenTutorial() { tutStep = 0; tutT = 0; tutTrail = new Trail(S.trail); RenderTut(); Show("tutorial"); }
        static void CloseTutorial() { S.tutSeen = true; S.Persist(); Show("menu"); }

        static void RenderTut()
        {
            tutStepL.text = $"{tutStep + 1} / {TutSteps}"; tutHead.text = L.T($"t{tutStep + 1}h"); tutText.text = L.T($"t{tutStep + 1}") + (tutStep == 2 ? " " + L.T("gold") : "");
            tutDots.Clear(); for (int i = 0; i < TutSteps; i++) K.El("dot" + (i == tutStep ? " on" : ""), tutDots);
            tutPrev.SetEnabled(tutStep > 0); K.SetText(tutNext, tutStep == TutSteps - 1 ? L.T("done") : L.T("next"));
        }

        static void TickTutorial(float dt)
        {
            tutT += dt;
            if (tutStep == 4 && tutTrail != null) { var p = Art.FlightPose(tutT, 230, 92, 1.3f, 30); tutTrail.Update(dt, p.tail.x, p.tail.y, 170, true); }
            float t = tutT, w = 380, h = 170;
            if (tutLabel == null) { tutLabel = K.Lbl("", "hud-text", tutCv, true); tutLabel.style.unityTextAlign = TextAnchor.MiddleCenter; }
            bool show = tutStep == 1 || tutStep == 2; tutLabel.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show || tutCv.contentRect.width < 1) return;
            // label('…', x, y, size) of the HTML, placed in percent of the 380 × 170 canvas
            float lx = tutStep == 1 ? w / 2 : w - 55, ly = tutStep == 1 ? 34 : 37, size = tutStep == 1 ? 30 : 26;
            tutLabel.text = tutStep == 1 ? Mathf.FloorToInt((t * 70 + 50) / 190).ToString() : "×" + (1 + Mathf.FloorToInt(t / 1.4f) % 5);
            tutLabel.style.fontSize = size * tutCv.contentRect.width / w;
            tutLabel.style.left = Length.Percent((lx - 60) / w * 100); tutLabel.style.width = Length.Percent(120 / w * 100);
            tutLabel.style.top = Length.Percent((ly - size * .85f) / h * 100); tutLabel.style.height = Length.Percent(size * 1.1f / h * 100);
        }

        static readonly Color Red = Col.Parse("#8e2a1e");
        static void DrawTut(Ctx c)
        {
            float t = tutT, w = 380, h = 170;
            void Plane(float x, float y, float a, float s = 1.3f) { c.Save(); c.Translate(x, y); c.Rotate(a); c.Scale(s); c.Plane(S.sel, t * 40); c.Restore(); }
            switch (tutStep)
            {
                case 0:
                    {
                        K.Sky(c, w, h, "#6a9ecb", "#e4eef2"); c.Puff(70, 34, 12, new Color(1, 1, 1, .9f)); c.FillRect(0, h - 12, w, 12, Col.Parse("#7f9a5a"));
                        float f = (t % 2.6f) / 2.6f; bool hold = f < .5f; float y = 84 + 34 * Mathf.Cos(f * Data.TAU); Plane(150, y, -Mathf.Sin(f * Data.TAU) * .32f);
                        float pulse = (t * 2.4f) % 1;
                        if (hold) { c.CI(300, 92, 10, Red); c.BeginPath(); c.Arc(300, 92, 12 + pulse * 20); c.Stroke(Red.A(1 - pulse), 3); }
                        else { c.BeginPath(); c.Arc(300, 92, 10); c.Stroke(Red.A(.45f), 2); }
                        float d = hold ? -1 : 1; c.LN(new Color(1, 1, 1, .9f), 3, 214, y - 12 * d, 214, y + 12 * d, 207, y + 4 * d, 214, y + 12 * d, 221, y + 4 * d, 214, y + 12 * d);
                        break;
                    }
                case 1:
                    {
                        K.Sky(c, w, h, "#6a9ecb", "#e4eef2"); var ob = Data.Obst("cliffs");
                        float sp = 70, gap = 74, gy = 52, period = 190, s = .5f;
                        for (int k = 0; k < 3; k++)
                        {
                            float x = w + 40 - ((t * sp + k * period) % (period * 3));
                            c.Save(); c.Translate(x, gy); c.Scale(s); Art.ObstTop(c, ob, 0, 0, 130); c.Restore();
                            c.Save(); c.Translate(x, gy + gap); c.Scale(s); Art.ObstBot(c, ob, 0, 0, 130); c.Restore();
                        }
                        Plane(110, gy + gap / 2 + Mathf.Sin(t * 3) * 6, Mathf.Sin(t * 3) * .06f, 1.1f);
                        break;
                    }
                case 2:
                    {
                        K.Sky(c, w, h, "#6a9ecb", "#e4eef2"); c.Puff(300, 30, 12, new Color(1, 1, 1, .9f));
                        for (int k = 0; k < 5; k++) { float x = w + 20 - ((t * 110 + k * 80) % 400); if (x > 132) c.Coin(x, 92 + Mathf.Sin(k * 1.7f) * 10, k == 3 ? 12 : 10, t * 4 + k, k == 3); }
                        Plane(110, 92 + Mathf.Sin(t * 3) * 5, 0, 1.2f); c.R(w - 96, 12, 82, 34, 6, Red.A(.85f));
                        break;
                    }
                case 3:
                    {
                        K.Sky(c, w, h, "#2a3140", "#5a6270"); for (int k = 0; k < 3; k++) c.Puff(60 + k * 130, 30 + (k % 2) * 14, 18, Col.Rgb(70, 76, 88, .95f));
                        if (t % 2.2f < .12f) { c.FillRect(0, 0, w, h, Col.Rgb(230, 236, 255, .5f)); c.LN(Col.Parse("#f4f6ff"), 2.4f, 260, 0, 248, 40, 248, 40, 266, 70, 266, 70, 252, 110); }
                        Plane(140, 96 + Mathf.Sin(t * 2.5f) * 10, Mathf.Sin(t * 2.5f) * .08f, 1.25f);
                        c.BeginPath();
                        for (int i = 0; i < 70; i++) { float x = ((i * 53 - t * 240) % (w + 60) + w + 60) % (w + 60), y = (i * 37 + t * 600) % h; c.MoveTo(x, y); c.LineTo(x - 5, y + 14); }
                        c.Stroke(Col.Rgb(205, 215, 232, .6f), 1.2f); break;
                    }
                default:
                    Art.SkyFlight(c, w, h, t, tutTrail, 230, 92, 1.3f, 30);
                    for (int k = 0; k < 3; k++) c.Coin(34 + k * 8, 140 - k * 6, 12, t * 2 + k);
                    break;
            }
        }
        static Label tutLabel;
    }
}
