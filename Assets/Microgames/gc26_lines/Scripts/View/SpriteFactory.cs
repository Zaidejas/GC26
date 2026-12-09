using System.Collections.Generic;
using GC26.Lines.Core;
using UnityEngine;

namespace GC26.Lines.View
{
    /// <summary>
    /// Draws the game's sprites in code (no image files): glossy balls and rounded squares.
    /// The glossy balls are the fallback when the mushroom images are missing (see PieceSet).
    /// Sprites are cached, so each one is drawn only once.
    /// </summary>
    public static class SpriteFactory
    {
        const int BallTextureSize = 128;
        const int RoundTextureSize = 64;
        const int RoundRadiusPx = 16;

        static readonly Dictionary<BallColor, Sprite> Balls = new Dictionary<BallColor, Sprite>();
        static readonly Dictionary<float, Sprite> RoundRects = new Dictionary<float, Sprite>();
        static Texture2D roundTexture;
        static Sprite pixel;

        /// <summary>A glossy ball, 1 world unit wide, like the prototype's balls (radial gradient + highlight).</summary>
        public static Sprite Ball(BallColor color)
        {
            if (Balls.TryGetValue(color, out var cached) && cached != null) return cached;
            var (basis, light, dark) = Palette.Ball(color);
            int n = BallTextureSize;
            var pixels = new Color32[n * n];
            // Highlight centre at 34% from the left and 30% from the top, as in the prototype's CSS.
            var highlight = new Vector2(0.34f, 0.70f);
            const float farthest = 0.962f; // distance from the highlight to the farthest corner
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var p = new Vector2((x + 0.5f) / n, (y + 0.5f) / n);
                float edge = (0.5f - Vector2.Distance(p, new Vector2(0.5f, 0.5f))) * n; // pixels inside the edge
                float alpha = Mathf.Clamp01(edge);
                var c = Gradient(Vector2.Distance(p, highlight) / farthest, basis, light, dark);
                c.a = alpha;
                pixels[y * n + x] = c;
            }
            var sprite = Sprite.Create(NewTexture(n, pixels, "Ball " + color), new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            sprite.name = "Ball " + color;
            Balls[color] = sprite;
            return sprite;
        }

        // Stops: 0–7% white, 18% light, 55% base, 100% dark.
        static Color Gradient(float d, Color basis, Color light, Color dark)
        {
            if (d <= 0.07f) return Color.white;
            if (d <= 0.18f) return Color.Lerp(Color.white, light, (d - 0.07f) / 0.11f);
            if (d <= 0.55f) return Color.Lerp(light, basis, (d - 0.18f) / 0.37f);
            return Color.Lerp(basis, dark, Mathf.Clamp01((d - 0.55f) / 0.45f));
        }

        /// <summary>
        /// A white rounded rectangle for 9-slice drawing (SpriteRenderer.drawMode = Sliced),
        /// with corners <paramref name="cornerRadius"/> world units round at any size.
        /// </summary>
        public static Sprite RoundRect(float cornerRadius)
        {
            if (RoundRects.TryGetValue(cornerRadius, out var cached) && cached != null) return cached;
            if (roundTexture == null) roundTexture = MakeRoundTexture();
            float pixelsPerUnit = RoundRadiusPx / cornerRadius;
            var border = new Vector4(RoundRadiusPx, RoundRadiusPx, RoundRadiusPx, RoundRadiusPx);
            var sprite = Sprite.Create(roundTexture, new Rect(0, 0, RoundTextureSize, RoundTextureSize),
                new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect, border);
            sprite.name = "RoundRect " + cornerRadius;
            RoundRects[cornerRadius] = sprite;
            return sprite;
        }

        // ---- Rounded UI shapes drawn at their real size ----
        // One small picture stretched to every size made the buttons' edges soft on phones (a 16 px corner
        // drawn 65 px round). These are drawn for the exact radius they're shown at, so a sliced UI image
        // shows them pixel for pixel: edges as sharp as the prototype's.

        static readonly Dictionary<(int, int, int), Sprite> ExactShapes = new Dictionary<(int, int, int), Sprite>();

        /// <summary>
        /// A white rounded rectangle for a sliced UI image (pixelsPerUnitMultiplier 1) whose corners are
        /// <paramref name="radiusPx"/> screen pixels round (to half a pixel), drawn at that size.
        /// </summary>
        public static Sprite ExactRoundRect(float radiusPx, float pixelsPerUnit) => ExactShape(radiusPx, 0f, pixelsPerUnit);

        /// <summary>
        /// A white rounded outline for a sliced UI image (pixelsPerUnitMultiplier 1, fillCenter off):
        /// corners <paramref name="radiusPx"/> screen pixels round, the line <paramref name="thicknessPx"/> thick.
        /// </summary>
        public static Sprite ExactRoundRing(float radiusPx, float thicknessPx, float pixelsPerUnit) =>
            ExactShape(radiusPx, Mathf.Max(0.25f, thicknessPx), pixelsPerUnit);

        /// <summary>The corner (slice border) size, in pixels, of the exact shapes for <paramref name="radiusPx"/>.</summary>
        public static int ExactBorder(float radiusPx) => Mathf.Max(1, Mathf.CeilToInt(Quantize(radiusPx, 2f) - 0.5f));

        static float Quantize(float value, float steps) => Mathf.Max(0.5f, Mathf.Round(value * steps) / steps);

        static Sprite ExactShape(float radiusPx, float thicknessPx, float pixelsPerUnit)
        {
            float r = Quantize(radiusPx, 2f);
            float t = thicknessPx > 0f ? Quantize(thicknessPx, 4f) : 0f;
            var key = (Mathf.RoundToInt(r * 2f), Mathf.RoundToInt(t * 4f), Mathf.RoundToInt(pixelsPerUnit));
            if (ExactShapes.TryGetValue(key, out var cached) && cached != null) return cached;

            // The corner piece is b × b with the arc's centre r in from both sides; the one middle row and
            // column are straight and get stretched. A pill (r = height / 2) fits exactly: 2b ≤ height.
            int b = ExactBorder(radiusPx), n = 2 * b + 1;
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float alpha = Coverage(x, y, n, r, 0f);
                if (t > 0f) alpha -= Coverage(x, y, n, Mathf.Max(0f, r - t), t);
                pixels[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            }
            string name = (t > 0f ? "RoundRing " : "RoundRect ") + r;
            var sprite = Sprite.Create(NewTexture(n, pixels, name), new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f),
                pixelsPerUnit, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            sprite.name = name;
            ExactShapes[key] = sprite;
            return sprite;
        }

        /// <summary>
        /// A glow like CSS's <c>box-shadow: 0 0 blur colour</c> around a rounded shape with corners
        /// <paramref name="radiusPx"/> round, for a sliced UI image (pixelsPerUnitMultiplier 1). The image must
        /// reach <paramref name="extent"/> pixels past the shape on every side. <paramref name="strength"/> is the
        /// CSS colour's alpha; it's baked in so the glow looks as strong as in a browser even though Unity mixes
        /// colours in linear light (so set the image colour's alpha to 1).
        /// </summary>
        public static Sprite ExactGlow(float radiusPx, float blurPx, float strength, float pixelsPerUnit, out float extent)
        {
            float r = Quantize(radiusPx, 2f);
            float sigma = Mathf.Max(0.5f, Quantize(blurPx, 2f) / 2f); // CSS: the blur radius is two standard deviations
            // The corner piece holds the shape's corner plus the glow's 3σ reach; the glow reaches a little further
            // when that has to be rounded up to whole pixels.
            int b = Mathf.Max(1, Mathf.CeilToInt(r + 3f * sigma - 0.5f)), n = 2 * b + 1;
            extent = b + 0.5f - r;
            var key = (Mathf.RoundToInt(r * 2f), -Mathf.RoundToInt(sigma * 4f) - 1000 * Mathf.RoundToInt(strength * 100f),
                Mathf.RoundToInt(pixelsPerUnit));
            if (ExactShapes.TryGetValue(key, out var cached) && cached != null) return cached;

            var pixels = new Color32[n * n];
            float inset = extent, scale = 1f / (sigma * Mathf.Sqrt(2f));
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = SignedDistance(x, y, n, r, inset);
                float blurred = d >= 0f ? 0.5f * Erfc(d * scale) : 1f - 0.5f * Erfc(-d * scale); // a blurred straight edge
                float alpha = Mathf.Pow(Mathf.Clamp01(strength * blurred), 2.2f); // browser strength in linear light
                pixels[y * n + x] = new Color(1f, 1f, 1f, alpha);
            }
            var sprite = Sprite.Create(NewTexture(n, pixels, "Glow " + r), new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f),
                pixelsPerUnit, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            sprite.name = "Glow " + r;
            ExactShapes[key] = sprite;
            return sprite;
        }

        // The complementary error function (Abramowitz & Stegun 7.1.26), for x ≥ 0.
        static float Erfc(float x)
        {
            float t = 1f / (1f + 0.3275911f * x);
            float poly = t * (0.254829592f + t * (-0.284496736f + t * (1.421413741f + t * (-1.453152027f + t * 1.061405429f))));
            return poly * Mathf.Exp(-x * x);
        }

        // How much of pixel (x, y) is inside an n × n square inset by `inset` px with corners `radius` round
        // (a signed distance, smoothed over one pixel: the same soft-but-sharp edge a browser draws).
        static float Coverage(int x, int y, int n, float radius, float inset)
        {
            if (n / 2f - inset <= 0f) return 0f;
            return Mathf.Clamp01(0.5f - SignedDistance(x, y, n, radius, inset));
        }

        // Distance from pixel (x, y)'s centre to that rounded square's edge: negative inside.
        static float SignedDistance(int x, int y, int n, float radius, float inset)
        {
            float half = n / 2f - inset;
            half = Mathf.Max(half, 0f);
            radius = Mathf.Min(radius, half);
            float qx = Mathf.Abs(x + 0.5f - n / 2f) - (half - radius);
            float qy = Mathf.Abs(y + 0.5f - n / 2f) - (half - radius);
            float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        // ---- Soft glows (the prototype's box-shadow glows) ----

        // Rounded enough to follow pill-shaped buttons: the middle has 30 px corners, the fade is 26 px.
        const int GlowFadePx = 26, GlowCornerPx = 30, GlowEdgePx = GlowFadePx + GlowCornerPx, GlowTextureSize = 2 * GlowEdgePx + 16;
        static Texture2D glowTexture;
        static readonly Dictionary<float, Sprite> Glows = new Dictionary<float, Sprite>();
        static Sprite softDisc;

        /// <summary>
        /// A white glow for 9-slice drawing: solid in the middle, fading out towards the edges over
        /// <paramref name="edge"/> world units. Put it behind a shape, larger than the shape, for a halo.
        /// </summary>
        public static Sprite SoftGlow(float edge)
        {
            if (Glows.TryGetValue(edge, out var cached) && cached != null) return cached;
            if (glowTexture == null) glowTexture = MakeGlowTexture();
            int n = GlowTextureSize;
            var sprite = Sprite.Create(glowTexture, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), GlowEdgePx / edge,
                0, SpriteMeshType.FullRect, new Vector4(GlowEdgePx, GlowEdgePx, GlowEdgePx, GlowEdgePx));
            sprite.name = "SoftGlow " + edge;
            Glows[edge] = sprite;
            return sprite;
        }

        /// <summary>How much of the 9-slice edge in <see cref="SoftGlow"/> is the fade (the rest is the rounded corner).</summary>
        public const float SoftGlowFadeShare = (float)GlowFadePx / GlowEdgePx;

        static Texture2D MakeGlowTexture()
        {
            int n = GlowTextureSize;
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // Distance from the solid middle (a rounded square), faded with an ease-out curve.
                // The solid middle starts GlowFadePx in from the edge, so the glow is fully clear at the edge.
                float dx = Mathf.Max(GlowFadePx + GlowCornerPx - (x + 0.5f), (x + 0.5f) - (n - GlowFadePx - GlowCornerPx), 0f);
                float dy = Mathf.Max(GlowFadePx + GlowCornerPx - (y + 0.5f), (y + 0.5f) - (n - GlowFadePx - GlowCornerPx), 0f);
                float d = Mathf.Max(0f, Mathf.Sqrt(dx * dx + dy * dy) - GlowCornerPx);
                float t = 1f - Mathf.Clamp01(d / GlowFadePx);
                pixels[y * n + x] = new Color(1f, 1f, 1f, t * t);
            }
            return NewTexture(n, pixels, "SoftGlow");
        }

        /// <summary>A white disc that fades out from the middle, 1 world unit wide (the light inside each cell).</summary>
        public static Sprite SoftDisc()
        {
            if (softDisc != null) return softDisc;
            const int n = 64;
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float t = 1f - Mathf.Clamp01(d);
                pixels[y * n + x] = new Color(1f, 1f, 1f, t * t);
            }
            softDisc = Sprite.Create(NewTexture(n, pixels, "SoftDisc"), new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return softDisc;
        }

        static Sprite ring;

        /// <summary>A white rounded outline for 9-slice drawing: 16 px corners, a 3 px line, empty middle.</summary>
        public static Sprite RoundRectRing()
        {
            if (ring != null) return ring;
            int n = RoundTextureSize;
            float r = RoundRadiusPx, thickness = 3f;
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float outer = RoundedInside(x, y, n, r, 0f), inner = RoundedInside(x, y, n, r - thickness, thickness);
                pixels[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(outer - inner));
            }
            ring = Sprite.Create(NewTexture(n, pixels, "RoundRectRing"), new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f,
                0, SpriteMeshType.FullRect, new Vector4(RoundRadiusPx, RoundRadiusPx, RoundRadiusPx, RoundRadiusPx));
            return ring;
        }

        static Sprite aimRing;

        /// <summary>L16: the aim square's outline: the same rounded ring, drawn bolder (a 0.05-cell line) for 9-slicing.</summary>
        public static Sprite AimRing()
        {
            if (aimRing != null) return aimRing;
            var source = RoundRectRing();
            aimRing = Sprite.Create(source.texture, source.rect, new Vector2(0.5f, 0.5f), 60f, 0, SpriteMeshType.FullRect,
                new Vector4(RoundRadiusPx, RoundRadiusPx, RoundRadiusPx, RoundRadiusPx));
            aimRing.name = "AimRing";
            return aimRing;
        }

        static Sprite backIcon, pauseIcon;

        /// <summary>L19: the back arrow (How to play opened from the game returns there).</summary>
        public static Sprite BackIcon() => backIcon != null ? backIcon : (backIcon = StrokeIcon("Back", 2.4f,
            new[] { new Vector2(19.5f, 12f), new Vector2(5f, 12f) },
            new[] { new Vector2(11.5f, 5f), new Vector2(4.5f, 12f), new Vector2(11.5f, 19f) }));

        /// <summary>L18: the Pause button's two bars.</summary>
        public static Sprite PauseIcon() => pauseIcon != null ? pauseIcon : (pauseIcon = StrokeIcon("Pause", 3.6f,
            new[] { new Vector2(8f, 6.5f), new Vector2(8f, 17.5f) },
            new[] { new Vector2(16f, 6.5f), new Vector2(16f, 17.5f) }));

        // How much of pixel (x, y) is inside a rounded square inset by `inset` px with corner radius r (0–1).
        static float RoundedInside(int x, int y, int n, float r, float inset)
        {
            float lo = inset + r, hi = n - inset - r;
            float px = Mathf.Max(lo - (x + 0.5f), (x + 0.5f) - hi, 0f);
            float py = Mathf.Max(lo - (y + 0.5f), (y + 0.5f) - hi, 0f);
            bool inBox = x + 0.5f > inset && x + 0.5f < n - inset && y + 0.5f > inset && y + 0.5f < n - inset;
            if (!inBox) return 0f;
            return Mathf.Clamp01(r - Mathf.Sqrt(px * px + py * py) + 0.5f);
        }

        static Sprite disc;

        /// <summary>A plain white circle, 1 world unit wide (burst particles).</summary>
        public static Sprite Disc()
        {
            if (disc != null) return disc;
            const int n = 32;
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                pixels[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(n / 2f - d));
            }
            disc = Sprite.Create(NewTexture(n, pixels, "Disc"), new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return disc;
        }

        static Sprite undoIcon, resetIcon;

        /// <summary>The prototype's Undo icon: a hook arrow pointing left.</summary>
        public static Sprite UndoIcon() => undoIcon != null ? undoIcon : (undoIcon = StrokeIcon("Undo", 2.6f,
            new[] { new Vector2(9, 14), new Vector2(4, 9), new Vector2(9, 4) },
            Join(new[] { new Vector2(4, 9), new Vector2(14.5f, 9) }, Arc(new Vector2(14.5f, 14.5f), 5.5f, -90f, 90f), new[] { new Vector2(11, 20) })));

        /// <summary>The prototype's Reset icon: a circle arrow turning back.</summary>
        public static Sprite ResetIcon() => resetIcon != null ? resetIcon : (resetIcon = StrokeIcon("Reset", 2.6f,
            Join(Arc(new Vector2(12, 12), 9f, 180f, -131.8f), new[] { new Vector2(3, 8) }),
            new[] { new Vector2(3, 3), new Vector2(3, 8), new Vector2(8, 8) }));

        static Sprite homeIcon;

        /// <summary>
        /// The prototype's house icon for the game screen's "main menu" button: a roof and a house with a
        /// small door and rounded bottom corners (SVG paths on a 24-unit grid, stroke 2.4).
        /// </summary>
        public static Sprite HomeIcon() => homeIcon != null ? homeIcon : (homeIcon = StrokeIcon("Home", 2.4f,
            new[] { new Vector2(3.5f, 11f), new Vector2(12f, 3.8f), new Vector2(20.5f, 11f) },
            Join(new[] { new Vector2(5.8f, 9.6f), new Vector2(5.8f, 19f) },
                Arc(new Vector2(7f, 19f), 1.2f, 180f, 90f),
                new[] { new Vector2(10.4f, 20.2f), new Vector2(10.4f, 14.8f), new Vector2(13.6f, 14.8f), new Vector2(13.6f, 20.2f), new Vector2(17f, 20.2f) },
                Arc(new Vector2(17f, 19f), 1.2f, 90f, 0f),
                new[] { new Vector2(18.2f, 9.6f) })));

        static Sprite lobbyIcon;

        /// <summary>
        /// Lobby (team rule 9): four rounded tiles, like the shared menu's grid of games, so it isn't taken for our
        /// house (our own menu). The prototype's 7×7 squares with 1.6 corners, stroke 2.2.
        /// </summary>
        public static Sprite LobbyIcon() => lobbyIcon != null ? lobbyIcon : (lobbyIcon = StrokeIcon("Lobby", 2.2f,
            RoundedSquare(3.5f, 3.5f), RoundedSquare(13.5f, 3.5f), RoundedSquare(3.5f, 13.5f), RoundedSquare(13.5f, 13.5f)));

        static Vector2[] RoundedSquare(float x, float y, float size = 7f, float r = 1.6f) => Join(
            Arc(new Vector2(x + size - r, y + r), r, -90f, 0f),
            Arc(new Vector2(x + size - r, y + size - r), r, 0f, 90f),
            Arc(new Vector2(x + r, y + size - r), r, 90f, 180f),
            Arc(new Vector2(x + r, y + r), r, 180f, 270f),
            new[] { new Vector2(x + size - r, y) });

        static Sprite gearIcon, closeIcon, musicIcon, soundIcon, vibrationIcon, globeIcon;

        /// <summary>The Settings gear: 8 rounded teeth around a ring with a small hole (stroke 2.2).</summary>
        public static Sprite GearIcon()
        {
            if (gearIcon != null) return gearIcon;
            var c = new Vector2(12f, 12f);
            var outline = new List<Vector2>();
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f;
                outline.AddRange(Arc(c, 7.2f, a - 29f, a - 15f));            // the gap between teeth
                outline.AddRange(Arc(c, 9.6f, a - 8.5f, a + 8.5f));          // the tooth's top
            }
            outline.Add(outline[0]);
            return gearIcon = StrokeIcon("Gear", 2.2f, outline.ToArray(), Arc(c, 3f, 0f, 360f));
        }

        /// <summary>A "✕" for closing a pop-up (stroke 2.6).</summary>
        public static Sprite CloseIcon() => closeIcon != null ? closeIcon : (closeIcon = StrokeIcon("Close", 2.6f,
            new[] { new Vector2(6, 6), new Vector2(18, 18) }, new[] { new Vector2(18, 6), new Vector2(6, 18) }));

        /// <summary>Settings → Music: two notes on a beam.</summary>
        public static Sprite MusicIcon() => musicIcon != null ? musicIcon : (musicIcon = StrokeIcon("Music", 2.2f,
            new[] { new Vector2(9, 18), new Vector2(9, 5), new Vector2(21, 3), new Vector2(21, 16) },
            Arc(new Vector2(6, 18), 3f, 0f, 360f), Arc(new Vector2(18, 16), 3f, 0f, 360f)));

        /// <summary>Settings → Sounds: a speaker with two sound waves.</summary>
        public static Sprite SoundIcon() => soundIcon != null ? soundIcon : (soundIcon = StrokeIcon("Sound", 2.2f,
            new[] { new Vector2(11, 5), new Vector2(6, 9), new Vector2(2, 9), new Vector2(2, 15), new Vector2(6, 15), new Vector2(11, 19), new Vector2(11, 5) },
            Arc(new Vector2(12, 12), 4.95f, -45f, 45f), Arc(new Vector2(12, 12), 9.9f, -45f, 45f)));

        /// <summary>Settings → Vibration: a phone with a buzz line on each side.</summary>
        public static Sprite VibrationIcon() => vibrationIcon != null ? vibrationIcon : (vibrationIcon = StrokeIcon("Vibration", 2.2f,
            Join(new[] { new Vector2(9, 3), new Vector2(15, 3) }, Arc(new Vector2(15, 5), 2f, -90f, 0f),
                new[] { new Vector2(17, 19) }, Arc(new Vector2(15, 19), 2f, 0f, 90f),
                new[] { new Vector2(9, 21) }, Arc(new Vector2(9, 19), 2f, 90f, 180f),
                new[] { new Vector2(7, 5) }, Arc(new Vector2(9, 5), 2f, 180f, 270f)),
            new[] { new Vector2(3, 9), new Vector2(3, 15) }, new[] { new Vector2(21, 9), new Vector2(21, 15) }));

        /// <summary>Settings → Language: a globe (circle, equator and one meridian).</summary>
        public static Sprite GlobeIcon()
        {
            if (globeIcon != null) return globeIcon;
            var meridian = new Vector2[61];
            for (int i = 0; i <= 60; i++)
            {
                float a = i * 6f * Mathf.Deg2Rad;
                meridian[i] = new Vector2(12f + 3.9f * Mathf.Cos(a), 12f + 9.5f * Mathf.Sin(a));
            }
            return globeIcon = StrokeIcon("Globe", 2.2f, Arc(new Vector2(12, 12), 9.5f, 0f, 360f),
                new[] { new Vector2(2.5f, 12f), new Vector2(21.5f, 12f) }, meridian);
        }

        // Points along a circle (SVG coordinates: y points down, angles in degrees).
        static Vector2[] Arc(Vector2 centre, float radius, float fromDeg, float toDeg)
        {
            int steps = Mathf.CeilToInt(Mathf.Abs(toDeg - fromDeg) / 6f);
            var points = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(fromDeg, toDeg, (float)i / steps) * Mathf.Deg2Rad;
                points[i] = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            }
            return points;
        }

        static Vector2[] Join(params Vector2[][] parts)
        {
            var all = new List<Vector2>();
            foreach (var part in parts) all.AddRange(part);
            return all.ToArray();
        }

        // A white icon made of round-ended lines through the given points (a 24-unit grid, like the prototype's SVGs).
        static Sprite StrokeIcon(string name, float strokeWidth, params Vector2[][] lines)
        {
            const int n = 128; // icons show up to about 75 px on phones: drawn larger, so they're never stretched
            float scale = n / 24f, half = strokeWidth / 2f * scale;
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var p = new Vector2(x + 0.5f, n - (y + 0.5f)); // SVG y points down
                float d = float.MaxValue;
                foreach (var line in lines)
                    for (int k = 1; k < line.Length; k++)
                        d = Mathf.Min(d, DistanceToSegment(p, line[k - 1] * scale, line[k] * scale));
                pixels[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(half - d + 0.5f));
            }
            var sprite = Sprite.Create(NewTexture(n, pixels, name), new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            sprite.name = name;
            return sprite;
        }

        static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            if (ab.sqrMagnitude < 1e-6f) return Vector2.Distance(p, a); // a zero-length piece (two equal points)
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        static readonly Dictionary<int, Sprite> CircleRings = new Dictionary<int, Sprite>();

        /// <summary>
        /// A thin white circle outline, 1 unit across; the line is <paramref name="thicknessShare"/> of the radius
        /// (the mode badges: the prototype's 0.4cqw line on a 12cqw disc is about 0.067).
        /// </summary>
        public static Sprite CircleRing(float thicknessShare)
        {
            int key = Mathf.RoundToInt(thicknessShare * 1000f);
            if (CircleRings.TryGetValue(key, out var cached) && cached != null) return cached;
            const int n = 128;
            float r = n / 2f, inner = r * (1f - thicknessShare);
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                float a = Mathf.Clamp01(r - 0.5f - d + 0.5f) * Mathf.Clamp01(d - inner + 0.5f);
                pixels[y * n + x] = new Color(1f, 1f, 1f, a);
            }
            var sprite = Sprite.Create(NewTexture(n, pixels, "CircleRing"), new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            sprite.name = "CircleRing " + key;
            CircleRings[key] = sprite;
            return sprite;
        }

        static Sprite stopwatchIcon, mushroomIcon;

        /// <summary>L09: the Timed mode's stopwatch (the clock on the game screen and the mode badge).</summary>
        public static Sprite StopwatchIcon() => stopwatchIcon != null ? stopwatchIcon : (stopwatchIcon = StrokeIcon("Stopwatch", 2.2f,
            Arc(new Vector2(12f, 13.5f), 7.5f, 0f, 360f),
            new[] { new Vector2(12f, 10f), new Vector2(12f, 13.5f), new Vector2(14.2f, 15.7f) },
            new[] { new Vector2(10f, 2.8f), new Vector2(14f, 2.8f) },
            new[] { new Vector2(12f, 2.8f), new Vector2(12f, 6f) }));

        /// <summary>L09: the Classic mode badge: a mushroom outline (a dome cap with two spots, a rounded stem).</summary>
        public static Sprite MushroomIcon()
        {
            if (mushroomIcon != null) return mushroomIcon;
            var cap = new List<Vector2>();
            for (int i = 0; i <= 30; i++)
            {
                float a = Mathf.Lerp(180f, 360f, i / 30f) * Mathf.Deg2Rad; // the top half of an ellipse (SVG y points down)
                cap.Add(new Vector2(12f + 8.5f * Mathf.Cos(a), 12.5f + 7f * Mathf.Sin(a)));
            }
            cap.Add(new Vector2(3.5f, 12.5f));
            return mushroomIcon = StrokeIcon("Mushroom", 2.2f, cap.ToArray(),
                Join(new[] { new Vector2(9.5f, 12.5f), new Vector2(9.5f, 18f) }, Arc(new Vector2(12f, 18f), 2.5f, 180f, 0f), new[] { new Vector2(14.5f, 12.5f) }),
                Arc(new Vector2(9f, 8.5f), 0.4f, 0f, 360f), Arc(new Vector2(14.5f, 7.5f), 0.4f, 0f, 360f));
        }

        static Sprite crown;

        /// <summary>
        /// L04: the gold crown next to the score above the best (the prototype's SVG, 32×32): three points with
        /// pale gold pearls, a band, a turquoise jewel, a gold gradient (light at the top) and a cream outline.
        /// </summary>
        public static Sprite Crown()
        {
            if (crown != null) return crown;
            const int n = 128, ss = 3; // pixels; samples per pixel each way (smooth edges)
            const float scale = 32f / n;
            var body = new[] { new Vector2(4, 11), new Vector2(10, 16), new Vector2(16, 7), new Vector2(22, 16), new Vector2(28, 11), new Vector2(25.5f, 24), new Vector2(6.5f, 24) };
            Color top = Hex(0xFFF2C2), mid = Hex(0xFFC35A), bottom = Hex(0xFF9A3C), pearl = Hex(0xFFF2C2), jewel = Hex(0x7FF0E0), outline = Hex(0xFFF4CF);
            Color Gold(float y)
            {
                float t = Mathf.InverseLerp(7f, 28f, y);
                return t < 0.6f ? Color.Lerp(top, mid, t / 0.6f) : Color.Lerp(mid, bottom, (t - 0.6f) / 0.4f);
            }
            Color? At(Vector2 p)
            {
                if (Vector2.Distance(p, new Vector2(16, 19)) <= 1.8f) return jewel;
                if (Vector2.Distance(p, new Vector2(4, 10)) <= 2f || Vector2.Distance(p, new Vector2(28, 10)) <= 2f
                    || Vector2.Distance(p, new Vector2(16, 6)) <= 2.2f) return pearl;
                if (p.x >= 6.5f && p.x <= 25.5f && p.y >= 25f && p.y <= 28f) return Gold(p.y); // the band
                bool inside = Inside(body, p);
                float edge = EdgeDistance(body, p);
                if (inside && edge <= 0.5f || !inside && edge <= 0.5f) return outline;
                return inside ? Gold(p.y) : (Color?)null;
            }
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                Color sum = Color.clear; int hits = 0;
                for (int sy = 0; sy < ss; sy++)
                for (int sx = 0; sx < ss; sx++)
                {
                    // SVG y points down; texture y points up.
                    var p = new Vector2((x + (sx + 0.5f) / ss) * scale, (n - y - (sy + 0.5f) / ss) * scale);
                    var c = At(p);
                    if (c.HasValue) { sum += c.Value; hits++; }
                }
                if (hits == 0) continue;
                var col = sum / hits;
                col.a = (float)hits / (ss * ss);
                pixels[y * n + x] = col;
            }
            crown = Sprite.Create(NewTexture(n, pixels, "Crown"), new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            crown.name = "Crown";
            return crown;
        }

        static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        static bool Inside(Vector2[] polygon, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
                if ((polygon[i].y > p.y) != (polygon[j].y > p.y)
                    && p.x < (polygon[j].x - polygon[i].x) * (p.y - polygon[i].y) / (polygon[j].y - polygon[i].y) + polygon[i].x)
                    inside = !inside;
            return inside;
        }

        static float EdgeDistance(Vector2[] polygon, Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                Vector2 a = polygon[j], b = polygon[i], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        /// <summary>A plain white square, 1 world unit wide.</summary>
        public static Sprite Pixel()
        {
            if (pixel != null) return pixel;
            var pixels = new Color32[4 * 4];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            pixel = Sprite.Create(NewTexture(4, pixels, "Pixel"), new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
            return pixel;
        }

        static Texture2D MakeRoundTexture()
        {
            int n = RoundTextureSize;
            float r = RoundRadiusPx;
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // Distance outside the rounded corner (only near the corners).
                float px = Mathf.Max(r - (x + 0.5f), (x + 0.5f) - (n - r), 0f);
                float py = Mathf.Max(r - (y + 0.5f), (y + 0.5f) - (n - r), 0f);
                float alpha = Mathf.Clamp01(r - Mathf.Sqrt(px * px + py * py) + 0.5f);
                pixels[y * n + x] = new Color(1f, 1f, 1f, alpha);
            }
            return NewTexture(n, pixels, "RoundRect");
        }

        static Texture2D NewTexture(int size, Color32[] pixels, string name)
        {
            // linear: false → colors are stored as written (sRGB), matching the prototype's hex values.
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
