using GC26.Lines.View;
using UnityEngine;
using UnityEngine.UI;

namespace GC26.Lines.UI
{
    /// <summary>
    /// A new game's entrance (GDD → Art → The witch; the prototype's #witch): a witch on her broom flies across the
    /// board, always left to right, on one of 6 paths, and the first mushrooms pop up as she passes over their
    /// column, as if she sows them. A dark silhouette with a thin moonlight edge and a soft glow (all in the picture,
    /// "Witch Riding Broom Silhouette" by GDJ, Openclipart 344748, public domain). She tilts with her path, bobs and
    /// rocks on the broom, and sparkles fall from its bristles. Every frame's work reuses its objects (no garbage).
    /// Sizes in units (1 % of the content width), like the prototype's cqw.
    /// </summary>
    public sealed class WitchFlight : MonoBehaviour
    {
        // Prototype values: the drawing is 50 x 45.3 units (54 % of the board's width); the picture has a 10 % margin
        // on every side for its glow. She starts 0.25 s after the board starts to appear and flies for 2.1 s.
        public const float ArtWidth = 50f, ArtHeight = 45.3f, PictureMargin = 0.1f;
        public const float StartSeconds = 0.25f, FlySeconds = 2.1f, Width = 0.54f;
        public const float In = -0.33f, Out = 1.29f; // her middle, from just off the left side to just off the right
        const float SparkEvery = 0.07f, SparkSeconds = 0.8f, SparkSize = 1.4f;
        const int SparkCount = 16;

        /// <summary>One way across: where her top starts and ends (board heights), and how much the path sags.</summary>
        public readonly struct Path
        {
            public readonly string Name; public readonly float Y0, Y1, Dip;
            public Path(string name, float y0, float y1, float dip) { Name = name; Y0 = y0; Y1 = y1; Dip = dip; }
        }

        public static readonly Path[] Paths =
        {
            new Path("climb", 0.62f, -0.33f, 0.05f),        // up from the bottom left corner to the top right one
            new Path("gentle climb", 0.4f, -0.05f, 0.04f),  // a gentler rise across the middle
            new Path("dive", -0.4f, 0.6f, 0.05f),           // down from the top left corner to the bottom right one
            new Path("gentle dive", -0.1f, 0.38f, 0.04f),   // a gentler descent across the middle
            new Path("level", 0.24f, 0.18f, 0.04f),         // straight across the middle
            new Path("swoop", -0.25f, -0.3f, 0.75f),        // swoops down through the board and up again
        };

        Image picture;
        RectTransform rect;
        readonly Image[] sparks = new Image[SparkCount];
        readonly float[] sparkBorn = new float[SparkCount];
        readonly Vector2[] sparkFrom = new Vector2[SparkCount];
        readonly float[] sparkDrift = new float[SparkCount];
        int nextSpark;
        float sparkTimer;
        Rect board;
        float unit = 10f, started = -100f;
        int path = -1, lastPath = -1;

        /// <summary>The path flying now (or last flown), -1 before the first flight.</summary>
        public int PathIndex => path;
        /// <summary>True from the start of a flight until she has gone (the Timed clock waits for her).</summary>
        public bool Flying => Time.unscaledTime < started + StartSeconds + FlySeconds;
        public bool Visible => picture.enabled && picture.color.a > 0.01f;
        public RectTransform Rect => rect;

        /// <summary>When a mushroom in <paramref name="column"/> pops up: just after her middle passes over it (seconds).</summary>
        public static float SowDelay(int column)
        {
            float x = (column + 0.5f) / Core.GameConfig.BoardSize;
            return StartSeconds + (x - In) / (Out - In) * FlySeconds + 0.06f;
        }

        /// <summary>When the "next" ghosts appear: as she leaves (seconds).</summary>
        public const float DotsDelay = StartSeconds + FlySeconds * 0.85f + 0.12f;

        public static WitchFlight Create(RectTransform parent)
        {
            var go = new GameObject("Witch", typeof(RectTransform));
            var w = go.AddComponent<WitchFlight>();
            w.Build(parent);
            return w;
        }

        void Build(RectTransform parent)
        {
            var root = (RectTransform)transform;
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = root.pivot = Vector2.zero;
            for (int i = 0; i < SparkCount; i++)
            {
                sparks[i] = NewImage("Spark " + i, root);
                sparks[i].sprite = SpriteFactory.SoftDisc();
                sparks[i].enabled = false;
                sparkBorn[i] = -100f;
            }
            picture = NewImage("Witch picture", root);
            picture.sprite = SpecialArt.Witch();
            picture.preserveAspect = true;
            rect = picture.rectTransform;
            rect.pivot = new Vector2(0.5f, 0.5f);
            picture.enabled = false;
        }

        /// <summary>Where the board is (HUD pixels, origin bottom-left) and how big a unit is.</summary>
        public void ApplyLayout(Rect boardPixels, float unitPixels)
        {
            board = boardPixels;
            unit = unitPixels;
            float w = ArtWidth / (1f - 2f * PictureMargin) * unit;
            rect.sizeDelta = new Vector2(w, w * 947f / 1024f); // the picture's own shape
            float s = SparkSize * unit;
            foreach (var spark in sparks) spark.rectTransform.sizeDelta = new Vector2(s, s);
        }

        /// <summary>Starts a flight on a random path (never the same as the last one). Returns the path's number.</summary>
        public int Fly()
        {
            int k;
            do { k = Random.Range(0, Paths.Length); } while (k == lastPath && Paths.Length > 1);
            return Fly(k);
        }

        public int Fly(int pathIndex)
        {
            path = lastPath = Mathf.Clamp(pathIndex, 0, Paths.Length - 1);
            started = Time.unscaledTime;
            sparkTimer = 0f;
            picture.enabled = true;
            Pose(0f);
            return path;
        }

        /// <summary>Ends a flight at once (tests; leaving the game screen).</summary>
        public void Stop()
        {
            started = -100f;
            picture.enabled = false;
            foreach (var spark in sparks) spark.enabled = false;
        }

        /// <summary>Shows her at progress <paramref name="t"/> (0..1) of <paramref name="pathIndex"/>, still (layout screenshots).</summary>
        public void ShowStill(int pathIndex, float t)
        {
            path = Mathf.Clamp(pathIndex, 0, Paths.Length - 1);
            started = -100f;
            picture.enabled = true;
            Pose(t);
        }

        void Update()
        {
            if (started < -50f || path < 0) { UpdateSparks(); return; }
            float t = (Time.unscaledTime - started - StartSeconds) / FlySeconds;
            if (t > 1f) { picture.enabled = false; started = -100f; UpdateSparks(); return; }
            Pose(Mathf.Max(0f, t));
            if (t > 0f)
            {
                sparkTimer += Time.unscaledDeltaTime;
                while (sparkTimer >= SparkEvery) { sparkTimer -= SparkEvery; DropSpark(); }
            }
            UpdateSparks();
        }

        // Her top at progress t, in board heights (positive is down), like the prototype's yAt.
        static float TopAt(Path p, float t) => p.Y0 + (p.Y1 - p.Y0) * t + p.Dip * Mathf.Sin(t * Mathf.PI);

        void Pose(float t)
        {
            var p = Paths[path];
            float bw = board.width, bh = board.height;
            float middle = In + (Out - In) * t; // board widths
            float left = (middle - Width / 2f) * bw;
            float top = TopAt(p, t) * bh + Mathf.Sin(t * Mathf.PI) * 2f * unit;
            // Tilt with the path: nose up when climbing, down when diving (the drawing itself climbs about 24°).
            const float dt = 0.02f;
            float a = Mathf.Min(1f, t + dt), b = Mathf.Max(0f, t - dt);
            float slope = Mathf.Atan2((TopAt(p, a) - TopAt(p, b)) * bh, (Out - In) * bw * (a - b)) * Mathf.Rad2Deg; // + is down
            float tilt = Mathf.Clamp((slope + 24f) * 0.8f, -12f, 30f);
            float now = Time.unscaledTime;
            float bob = Mathf.Lerp(-0.6f, 0.6f, Wave(now, 0.5f)) * unit;  // bobs on the broom
            float lean = Mathf.Lerp(-2f, 2f, Wave(now, 0.7f));            // and rocks a little
            float artW = ArtWidth * unit, artH = ArtHeight * unit;
            rect.anchoredPosition = new Vector2(board.x + left + artW / 2f, board.yMax - top - artH / 2f + bob);
            rect.localRotation = Quaternion.Euler(0f, 0f, -(tilt + lean)); // CSS turns clockwise, Unity anticlockwise
            float fade = t < 0.1f ? t / 0.1f : t > 0.9f ? (1f - t) / 0.1f : 1f;
            picture.color = new Color(1f, 1f, 1f, fade);
        }

        // An ease-in-out wave between 0 and 1 that goes there and back every 2 x halfSeconds.
        static float Wave(float time, float halfSeconds)
        {
            float p = Mathf.PingPong(time / halfSeconds, 1f);
            return p * p * (3f - 2f * p);
        }

        // A sparkle falls from the broom's bristles (the drawing's bottom left), drifting a little.
        void DropSpark()
        {
            int i = nextSpark; nextSpark = (nextSpark + 1) % SparkCount;
            float fx = 0.02f + Random.value * 0.22f, fy = 0.8f + Random.value * 0.16f;
            var local = new Vector2((fx - 0.5f) * ArtWidth * unit, (0.5f - fy) * ArtHeight * unit);
            sparkFrom[i] = rect.anchoredPosition + (Vector2)(rect.localRotation * local);
            sparkDrift[i] = (Random.value - 0.5f) * 3f * unit;
            sparkBorn[i] = Time.unscaledTime;
            sparks[i].enabled = true;
        }

        void UpdateSparks()
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < SparkCount; i++)
            {
                if (!sparks[i].enabled) continue;
                float p = (now - sparkBorn[i]) / SparkSeconds;
                if (p >= 1f) { sparks[i].enabled = false; continue; }
                var rt = sparks[i].rectTransform;
                rt.anchoredPosition = sparkFrom[i] + new Vector2(sparkDrift[i] * p, -4f * unit * p);
                rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.3f, p);
                sparks[i].color = new Color(1f, 0.914f, 0.659f, 1f - p); // #ffe9a8
            }
        }

        static Image NewImage(string name, RectTransform parent)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            var image = rt.gameObject.AddComponent<Image>();
            image.raycastTarget = false; // she never blocks a tap
            return image;
        }
    }
}
