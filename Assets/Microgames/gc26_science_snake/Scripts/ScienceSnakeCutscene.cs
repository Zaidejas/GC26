using System;
using System.Collections.Generic;
using UnityEngine;

namespace GC26.ScienceSnake
{
    /// <summary>
    /// Short cutscenes played on the board before the ending windows (approved draft: Mockups/endings_cutscenes_v1.html).
    ///   thanks — the snake crawls off the board, comes back, faces the player and waves its tail;
    ///   chairs — it leaves and comes back with its clone; they glance at each other, then both look at the player;
    ///   care   — the hungry snake slows down, stops, faces the player, turns grey and its eyes become X.
    /// Path coordinates are in cells with y pointing down (0..20), like the draft. A tap or a key skips to the window.
    /// </summary>
    public partial class ScienceSnakeGame
    {
        sealed class CutTrack
        {
            readonly Vector2[] p; readonly float[] start; public readonly float Len;
            public CutTrack(params Vector2[] pts)
            {
                p = pts; start = new float[pts.Length];
                for (int i = 1; i < pts.Length; i++) start[i] = start[i - 1] + Vector2.Distance(pts[i - 1], pts[i]);
                Len = start[pts.Length - 1];
            }
            /// <summary>Point at distance d along the path (extends past both ends), and the direction there.</summary>
            public Vector2 At(float d, out Vector2 dir)
            {
                int i = 1;
                while (i < p.Length - 1 && d > start[i]) i++;
                dir = (p[i] - p[i - 1]).normalized;
                return p[i - 1] + dir * (d - start[i - 1]);
            }
        }

        sealed class CutSnake
        {
            public CutTrack track; public float s, L;
            public Pal pal; public float sway, phase, turn, wave, waveT, blink, look, droop, xEyes;
            public bool tongue, smile, deadTongue;
        }

        sealed class Cutscene { public string kind; public float t, dur; public Action done; public bool finished, xSound; }

        sealed class FaceView
        {
            public Transform root; public SpriteRenderer skullOut, snoutOut, skull, snout, shine, mark, mouth, tongue, forkA, forkB, deadTongue;
            public Transform[] eye = new Transform[2];
            public SpriteRenderer[] ring = new SpriteRenderer[2], iris = new SpriteRenderer[2], pupil = new SpriteRenderer[2], glint = new SpriteRenderer[2],
                                    xa = new SpriteRenderer[2], xb = new SpriteRenderer[2], nostril = new SpriteRenderer[2];
        }

        Cutscene cut;
        float cutZoom = 1f; Vector2 cutCenter = new Vector2(N / 2f, N / 2f);   // board camera, world units
        readonly FaceView[] faces = new FaceView[2];
        readonly List<CutSnake> cutSnakes = new List<CutSnake>();

        static readonly Pal DeadPal = new Pal
        {
            head = UiKit.Hex("#8e9a90"), a = UiKit.Hex("#8e9a90"), b = UiKit.Hex("#cdd5ce"), eye = UiKit.Hex("#c9c9b8"),
            outline = UiKit.Hex("#5e6a60"), pattern = new Color(.31f, .35f, .32f, .4f)
        };
        static Pal MixPal(Pal p, Pal q, float k) => new Pal
        {
            head = Color.Lerp(p.head, q.head, k), a = Color.Lerp(p.a, q.a, k), b = Color.Lerp(p.b, q.b, k),
            eye = Color.Lerp(p.eye, q.eye, k), outline = Color.Lerp(p.outline, q.outline, k), pattern = Color.Lerp(p.pattern, q.pattern, k)
        };
        static float Smooth(float k) { k = Mathf.Clamp01(k); return k * k * (3 - 2 * k); }
        static float BackOut(float k) { k = Mathf.Clamp01(k); const float s = 1.7f; return 1 + (s + 1) * Mathf.Pow(k - 1, 3) + s * Mathf.Pow(k - 1, 2); }
        static float Spike(float t, float at, float w = .09f) => Mathf.Max(0, 1 - Mathf.Abs(t - at) / w);

        /// <summary>Starts a cutscene; done runs once when it ends (or is skipped). The last frame stays under the window.</summary>
        void PlayCutscene(string kind, Action done)
        {
            G.items.Clear(); floaters.Clear(); bulges.Clear();
            cut = new Cutscene { kind = kind, done = done };
            cut.dur = kind == "thanks" ? ThanksTimes().card : kind == "chairs" ? ChairsTimes().card : CareTimes().card;
            Log("cutscene " + kind);
        }
        void StopCutscene() { cut = null; cutZoom = 1f; cutCenter = new Vector2(N / 2f, N / 2f); HideFaces(); }

        void CutsceneUpdate(float dt)
        {
            if (cut == null || cut.finished) return;
            var ptr = UnityEngine.InputSystem.Pointer.current; var kb = UnityEngine.InputSystem.Keyboard.current;
            bool skip = cut.t > .3f && ((ptr != null && ptr.press.wasPressedThisFrame) || (kb != null && kb.anyKey.wasPressedThisFrame));
            cut.t = skip ? cut.dur : cut.t + dt;
            if (cut.t >= cut.dur)
            {
                cut.t = cut.dur; cut.finished = true;
                var d = cut.done; cut.done = null; d?.Invoke();
            }
        }

        // ---------- timelines (seconds), same as the approved draft ----------
        static readonly CutTrack ThA = new CutTrack(new Vector2(-1, 10.5f), new Vector2(32, 10.5f));
        static readonly CutTrack ThB = new CutTrack(new Vector2(14.5f, 30), new Vector2(14.5f, 13.5f), new Vector2(9.5f, 13.5f), new Vector2(9.5f, 10.5f));
        (float tA, float tB0, float tC, float card) ThanksTimes() { float tA = (7 + 21.6f - 8.5f) / 7.5f, tB0 = tA + .5f, tC = tB0 + 3.1f; return (tA, tB0, tC, tC + 4.4f); }

        static readonly CutTrack ChA = new CutTrack(new Vector2(10.5f, 17), new Vector2(10.5f, -11));
        static readonly CutTrack ChB1 = new CutTrack(new Vector2(5.5f, 30), new Vector2(5.5f, 16.5f), new Vector2(7.5f, 16.5f), new Vector2(7.5f, 9.5f));
        static readonly CutTrack ChB2 = new CutTrack(new Vector2(14.5f, 30), new Vector2(14.5f, 16.5f), new Vector2(12.5f, 16.5f), new Vector2(12.5f, 9.5f));
        (float tA, float tB0, float tC, float card) ChairsTimes() { float tA = (17.6f + 7 - 7.5f) / 8, tB0 = tA + .5f, tC = tB0 + 3 + .3f; return (tA, tB0, tC, tC + 4.1f); }

        static readonly CutTrack CaT = new CutTrack(new Vector2(1.5f, 14.5f), new Vector2(14.5f, 14.5f), new Vector2(14.5f, 8.5f), new Vector2(8.5f, 8.5f), new Vector2(8.5f, 12.5f));
        (float tStop, float tTurn, float tX, float card) CareTimes() { float tStop = 1.4f + 3.2f, tTurn = tStop + .9f, tX = tTurn + 1.6f; return (tStop, tTurn, tX, tX + 1.5f); }

        void CutFrame(float t)
        {
            cutSnakes.Clear(); cutZoom = 1f; cutCenter = new Vector2(N / 2f, N / 2f);
            var basePal = Palettes["base"];
            if (cut.kind == "thanks")
            {
                const float L = 7; var (tA, tB0, tC, _) = ThanksTimes();
                if (t < tA) { float s = 8.5f + 7.5f * t; cutSnakes.Add(new CutSnake { track = ThA, s = s, L = L, pal = basePal, sway = 1, phase = s, tongue = t % 1.6f < .22f }); }
                else if (t >= tB0)
                {
                    float u = Mathf.Clamp01((t - tB0) / 3.1f), s = ThB.Len * (1 - Mathf.Pow(1 - u, 2.2f)), wT = t - (tC + .7f);
                    cutSnakes.Add(new CutSnake
                    {
                        track = ThB, s = s, L = L, pal = basePal, sway = u < 1 ? 1 : .25f, phase = s, turn = Mathf.Clamp01((t - tC) / .55f),
                        wave = wT > 0 ? Smooth(wT / .45f) * (1 - Smooth((wT - 3.1f) / .5f)) : 0, waveT = wT,
                        blink = Mathf.Min(1, Spike(t, tC + 1.6f) + Spike(t, tC + 3.4f)), smile = true,
                        tongue = (t > tC + 1 && t < tC + 1.25f) || (t > tC + 2.9f && t < tC + 3.15f) || (u < 1 && t % 1.6f < .22f)
                    });
                }
            }
            else if (cut.kind == "chairs")
            {
                const float L = 7; var (tA, tB0, tC, _) = ChairsTimes();
                if (t < tA) { float s = 7.5f + 8 * t; cutSnakes.Add(new CutSnake { track = ChA, s = s, L = L, pal = basePal, sway = 1, phase = s }); }
                else if (t >= tB0)
                    foreach (var (tr, d, side) in new[] { (ChB1, 0f, 1f), (ChB2, .3f, -1f) })
                    {
                        float u = Mathf.Clamp01((t - tB0 - d) / 3f), s = tr.Len * (1 - Mathf.Pow(1 - u, 2.2f));
                        float lk = Smooth((t - (tC + .9f)) / .25f) * (1 - Smooth((t - (tC + 2.2f)) / .25f));   // glance at each other, then at the player
                        cutSnakes.Add(new CutSnake
                        {
                            track = tr, s = s, L = L, pal = basePal, sway = u < 1 ? 1 : .25f, phase = s + d * 3, turn = Mathf.Clamp01((t - tC - d * .5f) / .55f),
                            look = lk * side, blink = Mathf.Min(1, Spike(t, tC + 2.7f + d * .4f)), smile = true, tongue = t > tC + 3.3f + d && t < tC + 3.55f + d
                        });
                    }
            }
            else
            {
                const float L = 3, v0 = 3.5f, t1 = 1.4f, dSlow = 3.2f; var (tStop, tTurn, tX, _) = CareTimes();
                float s = 4 + v0 * Mathf.Min(t, t1);
                if (t > t1) { float k = Mathf.Min(t - t1, dSlow) / dSlow; s += v0 * dSlow / 3 * (1 - Mathf.Pow(1 - k, 3)); }
                bool moving = t < tStop;
                var sn = new CutSnake
                {
                    track = CaT, s = s, L = L, pal = MixPal(Palettes["hungry"], DeadPal, Smooth((t - tTurn) / 2.6f)),
                    sway = moving ? 1 - Smooth((t - t1) / dSlow) : 0, phase = s, turn = Mathf.Clamp01((t - tTurn) / .75f),
                    droop = 16 * Smooth((t - tTurn) / 1.2f),
                    blink = t > tTurn + .8f && t < tX ? Smooth((t - (tTurn + .8f)) / .5f) * .6f : 0,
                    xEyes = t >= tX ? Mathf.Clamp01((t - tX) / .35f) : 0, deadTongue = t >= tX + .2f
                };
                if (!moving && t < tTurn) sn.sway = .15f * Mathf.Sin((t - tStop) * 6);   // a last breath
                cutSnakes.Add(sn);
                if (t >= tX && !cut.xSound) { cut.xSound = true; Sfx("die", .7f, .75f); }
                // the camera slowly comes closer to the small snake
                float z = Smooth((t - (tStop - .3f)) / 1.8f);
                var h = CaT.At(s, out _);
                cutZoom = 1 + .9f * z;
                cutCenter = Vector2.Lerp(new Vector2(N / 2f, N / 2f), new Vector2(h.x - .6f, N - h.y), z);
            }
        }

        static float CutWidth(float f, float L)
        {
            float w = .74f; if (f < .6f) w = Mathf.Lerp(.62f, .74f, f / .6f);
            float tail = Mathf.Min(3, L * .55f), ft = L - f;
            if (ft < tail) w = Mathf.Min(w, Mathf.Lerp(L < 6 ? .26f : .16f, .74f, Smooth(ft / tail)));
            return w;
        }
        static Vector3 CW(Vector2 p) => new Vector3(p.x, N - p.y);   // path coordinates (y down) -> board world

        /// <summary>Draws the current cutscene frame instead of the game snake (called from Render).</summary>
        void CutsceneDraw()
        {
            CutFrame(cut.t);
            segUsed = 0; patUsed = 0;
            for (int h = 0; h < heads.Length; h++) heads[h].root.gameObject.SetActive(false);
            HideFaces();
            for (int i = 0; i < cutSnakes.Count; i++) DrawCutSnake(cutSnakes[i], i);
            for (int i = segUsed; i < segPool.Count; i++) segPool[i].enabled = false;
            for (int i = patUsed; i < patPool.Count; i++) patPool[i].enabled = false;
        }

        readonly List<Vector2> cutPts = new List<Vector2>(); readonly List<float> cutF = new List<float>(), cutW = new List<float>();
        void DrawCutSnake(CutSnake sn, int idx)
        {
            cutPts.Clear(); cutF.Clear(); cutW.Clear();
            for (float f = 0; f <= sn.L + 1e-4f; f += .1f)
            {
                var p = sn.track.At(sn.s - f, out var dir); var n = new Vector2(-dir.y, dir.x);
                float off = sn.sway * .075f * Mathf.Clamp01(f / 1.6f) * Mathf.Sin(f * 2.2f - sn.phase * 7);
                float ft = sn.L - f;
                if (sn.wave > 0 && ft < 3.4f) off += sn.wave * 1.35f * Mathf.Pow((3.4f - ft) / 3.4f, 1.7f) * Mathf.Sin(sn.waveT * 7.5f - ft * 1.1f);
                cutPts.Add(p + n * off); cutF.Add(f); cutW.Add(CutWidth(f, sn.L));
            }
            int cnt = cutPts.Count;
            for (int pass = 0; pass < 2; pass++)
                for (int i = cnt - 1; i >= 0; i--)
                {
                    var r = Seg(); r.sortingOrder = pass == 0 ? 3 : 4;
                    r.color = pass == 0 ? sn.pal.outline : Color.Lerp(sn.pal.a, sn.pal.b, cutF[i] / Mathf.Max(1, sn.L));
                    r.transform.localPosition = CW(cutPts[i]); r.transform.localRotation = Quaternion.identity;
                    r.transform.localScale = Vector3.one * (pass == 0 ? cutW[i] + .1f : cutW[i]);
                }
            for (int i = 10; i < cnt - 14; i += 5)
            {
                Vector2 a = cutPts[i - 1], b = cutPts[i + 1];
                var r = Pat(); r.color = sn.pal.pattern;
                r.transform.localPosition = CW(cutPts[i]);
                r.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-(b.y - a.y), b.x - a.x) * Mathf.Rad2Deg + 45);
                float w = cutW[i] * .36f; r.transform.localScale = new Vector3(w, w, 1);
            }
            var hp = sn.track.At(sn.s, out var hd);
            if (sn.turn < .5f) TopHeadCut(heads[idx], hp, hd, 1 - sn.turn * 2, sn);
            else FaceDraw(Face(idx), hp, BackOut((sn.turn - .5f) * 2), sn);
        }

        /// <summary>The usual head seen from above (the game's own head sprites), squashed while it turns.</summary>
        void TopHeadCut(HeadView v, Vector2 p, Vector2 dir, float sy, CutSnake sn)
        {
            v.root.gameObject.SetActive(true);
            v.root.localPosition = CW(p);
            v.root.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg);
            v.root.localScale = new Vector3(1, Mathf.Max(.05f, sy), 1);
            v.head.color = sn.pal.head; v.head.transform.localPosition = Vector3.zero; v.head.transform.localScale = new Vector3(.98f, .9f, 1);
            v.tongue.enabled = v.forkA.enabled = v.forkB.enabled = sn.tongue;
            if (sn.tongue)
            {
                Vector2 a = new Vector2(.62f, 0), e = new Vector2(.92f, 0);
                Line(v.tongue, a, e, .055f); Line(v.forkA, e, e + new Vector2(.1f, .08f), .05f); Line(v.forkB, e, e + new Vector2(.1f, -.08f), .05f);
            }
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1 : 1; var eye = new Vector3(.14f, .27f * side);
                v.nostrils[s].transform.localPosition = new Vector3(.53f, .09f * side); v.nostrils[s].transform.localScale = Vector3.one * .055f;
                v.irises[s].enabled = v.pupils[s].enabled = true; v.smiles[s].enabled = false; v.brows[s].enabled = false;
                v.irises[s].color = sn.pal.eye; v.irises[s].transform.localPosition = eye; v.irises[s].transform.localScale = Vector3.one * .22f;
                v.pupils[s].transform.localPosition = eye + new Vector3(.015f, 0); v.pupils[s].transform.localScale = new Vector3(.17f, .05f, 1);
            }
        }

        // ---------- the head facing the player ----------
        FaceView Face(int i)
        {
            if (faces[i] != null) return faces[i];
            var f = new FaceView { root = new GameObject("Face " + i).transform };
            f.root.SetParent(world, false);
            SpriteRenderer S(string n, Sprite sp, int order) => SR(n, sp, order, Color.white, f.root);
            f.skullOut = S("Skull outline", Procedural.Circle, 6); f.snoutOut = S("Snout outline", Procedural.Circle, 6);
            f.skull = S("Skull", Procedural.Circle, 7); f.snout = S("Snout", Procedural.Circle, 7);
            f.shine = S("Shine", Procedural.Circle, 8); f.mark = S("Mark", Procedural.Square, 8);
            f.mouth = S("Mouth", Procedural.EyeSmile, 9);
            f.tongue = S("Tongue", Procedural.Square, 9); f.forkA = S("Fork", Procedural.Square, 9); f.forkB = S("Fork", Procedural.Square, 9);
            f.deadTongue = S("Tongue out", Procedural.Square, 9);
            for (int s = 0; s < 2; s++)
            {
                var e = new GameObject("Eye").transform; e.SetParent(f.root, false); f.eye[s] = e;
                f.ring[s] = SR("Eye ring", Procedural.Circle, 9, Color.white, e); f.iris[s] = SR("Iris", Procedural.Circle, 10, Color.white, e);
                f.pupil[s] = SR("Pupil", Procedural.Circle, 11, Color.black, e); f.glint[s] = SR("Glint", Procedural.Circle, 12, Color.white, e);
                f.xa[s] = S("X", Procedural.Square, 10); f.xb[s] = S("X", Procedural.Square, 10);
                f.nostril[s] = S("Nostril", Procedural.Circle, 8);
            }
            return faces[i] = f;
        }
        void HideFaces() { foreach (var f in faces) if (f != null) f.root.gameObject.SetActive(false); }

        static void Ellipse(SpriteRenderer r, float x, float y, float rx, float ry, Color c)
        {
            r.enabled = true; r.color = c; r.transform.localPosition = new Vector3(x, y); r.transform.localRotation = Quaternion.identity;
            r.transform.localScale = new Vector3(rx * 2, ry * 2, 1);
        }

        /// <summary>Front view: draft coordinates have y down, so every y is flipped here.</summary>
        void FaceDraw(FaceView f, Vector2 p, float sc, CutSnake sn)
        {
            f.root.gameObject.SetActive(true);
            f.root.localPosition = CW(p + new Vector2(0, -.15f));
            f.root.localRotation = Quaternion.Euler(0, 0, -sn.droop);
            f.root.localScale = Vector3.one * Mathf.Max(.01f, sc * 1.05f);
            var pal = sn.pal;
            Ellipse(f.skullOut, 0, .06f, .87f, .71f, pal.outline); Ellipse(f.snoutOut, 0, -.3f, .61f, .49f, pal.outline);
            Ellipse(f.skull, 0, .06f, .8f, .64f, pal.head); Ellipse(f.snout, 0, -.3f, .54f, .42f, pal.head);
            Ellipse(f.shine, 0, .36f, .5f, .2f, new Color(1, 1, 1, .14f));
            f.mark.color = pal.pattern; f.mark.transform.localPosition = new Vector3(0, .47f); f.mark.transform.localRotation = Quaternion.Euler(0, 0, 45); f.mark.transform.localScale = new Vector3(.18f, .18f, 1);
            for (int s = 0; s < 2; s++)
            {
                float ex = s == 0 ? -.36f : .36f, ey = .1f;
                bool x = sn.xEyes > 0;
                f.eye[s].gameObject.SetActive(!x);
                f.xa[s].enabled = f.xb[s].enabled = x;
                if (x)
                {
                    float k = BackOut(sn.xEyes) * .15f; var dark = UiKit.Hex("#263238");
                    f.xa[s].color = f.xb[s].color = dark;
                    Line(f.xa[s], new Vector2(ex - k, ey + k), new Vector2(ex + k, ey - k), .075f);
                    Line(f.xb[s], new Vector2(ex + k, ey + k), new Vector2(ex - k, ey - k), .075f);
                }
                else
                {
                    f.eye[s].localPosition = new Vector3(ex, ey); f.eye[s].localScale = new Vector3(1, Mathf.Max(.08f, 1 - sn.blink * .92f), 1);
                    Ellipse(f.ring[s], 0, 0, .225f, .225f, pal.outline);
                    Ellipse(f.iris[s], 0, 0, .19f, .19f, pal.eye);
                    Ellipse(f.pupil[s], sn.look * .07f, 0, .055f, .15f, UiKit.Hex("#141414"));
                    Ellipse(f.glint[s], sn.look * .07f + .07f, .07f, .045f, .045f, new Color(1, 1, 1, .9f));
                }
                Ellipse(f.nostril[s], s == 0 ? -.11f : .11f, -.31f, .035f, .035f, new Color(0, 0, 0, .5f));
            }
            // smile (the game's arc sprite turned upside down) or, when dead, a flat line
            f.mouth.enabled = true; f.mouth.color = pal.outline;
            if (sn.smile) { f.mouth.sprite = Procedural.EyeSmile; f.mouth.transform.localPosition = new Vector3(0, -.5f); f.mouth.transform.localRotation = Quaternion.Euler(0, 0, 180); f.mouth.transform.localScale = new Vector3(.42f, .3f, 1); }
            else { f.mouth.sprite = Procedural.Square; Line(f.mouth, new Vector2(-.18f, -.5f), new Vector2(.18f, -.5f), .045f); }
            var red = UiKit.Hex("#e53935");
            f.tongue.enabled = f.forkA.enabled = f.forkB.enabled = sn.tongue;
            if (sn.tongue)
            {
                f.tongue.color = f.forkA.color = f.forkB.color = red;
                Line(f.tongue, new Vector2(0, -.56f), new Vector2(0, -.86f), .06f);
                Line(f.forkA, new Vector2(0, -.86f), new Vector2(-.08f, -.97f), .055f);
                Line(f.forkB, new Vector2(0, -.86f), new Vector2(.08f, -.97f), .055f);
            }
            f.deadTongue.enabled = sn.deadTongue;
            if (sn.deadTongue) { f.deadTongue.color = UiKit.Hex("#d96a6a"); Line(f.deadTongue, new Vector2(.07f, -.52f), new Vector2(.06f, -.84f), .1f); }
        }
    }
}
