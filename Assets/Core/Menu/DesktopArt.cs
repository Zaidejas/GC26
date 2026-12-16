using System.Collections.Generic;
using UnityEngine;

namespace GC26.Core.Menu
{
    /// <summary>
    /// Look of EhuOS in the style of a Windows 11 dark theme, drawn in code so the menu needs no image files:
    /// palette, rounded panels with a thin border (9-sliced), soft shadows and the dark wallpaper.
    /// </summary>
    public static class DesktopArt
    {
        // Palette (Windows 11 dark).
        public static readonly Color Mica = new Color32(0x20, 0x20, 0x20, 0xFF);        // window / title bar
        public static readonly Color Layer = new Color32(0x2B, 0x2B, 0x2B, 0xFF);       // dialog body
        public static readonly Color Flyout = new Color32(0x24, 0x24, 0x24, 0xFF);      // Start menu (opaque: no blur, so see-through text would show)
        public static readonly Color Footer = new Color32(0x1C, 0x1C, 0x1C, 0xFF);      // dialog / Start footer
        public static readonly Color Stroke = new Color32(0x40, 0x40, 0x40, 0xFF);      // thin borders
        public static readonly Color Control = new Color32(0x37, 0x37, 0x37, 0xFF);     // secondary button
        public static readonly Color Accent = new Color32(0x4C, 0xC2, 0xFF, 0xFF);      // accent (light blue)
        public static readonly Color OnAccent = new Color32(0x00, 0x00, 0x00, 0xFF);
        public static readonly Color Text = Color.white;
        public static readonly Color TextSecondary = new Color32(0xC5, 0xC5, 0xC5, 0xFF);
        public static readonly Color TextTertiary = new Color32(0x9D, 0x9D, 0x9D, 0xFF);
        public static readonly Color CloseRed = new Color32(0xC4, 0x2B, 0x1C, 0xFF);
        public static readonly Color Taskbar = new Color32(0x1C, 0x1C, 0x1C, 0x80);     // 50% transparent
        public static readonly Color Success = new Color32(0x6C, 0xCB, 0x5F, 0xFF);

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        /// <summary>Rounded rectangle with an optional border, 9-sliced so it stretches to any size.</summary>
        public static Sprite Rounded(Color fill, Color border, int radius, int borderWidth)
        {
            var key = $"r|{(Color32)fill}|{(Color32)border}|{radius}|{borderWidth}";
            if (cache.TryGetValue(key, out var cached) && cached) return cached;

            var size = radius * 2 + 4;
            var tex = NewTexture(size, size);
            var px = new Color[size * size];
            var half = size / 2f;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var d = BoxDistance(x + 0.5f - half, y + 0.5f - half, half, half, radius);
                var c = borderWidth > 0 ? Color.Lerp(border, fill, Mathf.Clamp01(-d - borderWidth + 0.5f)) : fill;
                c.a *= Mathf.Clamp01(0.5f - d);
                px[y * size + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            var b = radius + 2;
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            cache[key] = sprite;
            return sprite;
        }

        public static Sprite Circle(Color fill, int radius) => Rounded(fill, fill, radius, 0);

        /// <summary>
        /// Soft shadow: a blurred rounded rectangle, 9-sliced. Place it behind a panel, larger by
        /// <paramref name="blur"/> on every side.
        /// </summary>
        public static Sprite SoftShadow(int radius, int blur)
        {
            var key = $"s|{radius}|{blur}";
            if (cache.TryGetValue(key, out var cached) && cached) return cached;

            var size = (radius + blur) * 2 + 4;
            var tex = NewTexture(size, size);
            var px = new Color[size * size];
            var half = size / 2f;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var d = BoxDistance(x + 0.5f - half, y + 0.5f - half, half - blur, half - blur, radius);
                var a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d + blur * 0.3f) / blur));
                px[y * size + x] = new Color(0, 0, 0, a * a);
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            var b = radius + blur + 2;
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            cache[key] = sprite;
            return sprite;
        }

        /// <summary>
        /// Dark wallpaper, 1024x576 (landscape, textures stay within 1024): near-black with a faint blue glow
        /// in the middle, where the "EHU GAME CREATION" title sits (the title itself is UI text).
        /// </summary>
        public static Sprite Wallpaper()
        {
            if (cache.TryGetValue("wallpaper", out var cached) && cached) return cached;

            const int w = 1024, h = 576;
            var tex = NewTexture(w, h);
            var px = new Color[w * h];
            Color edge = new Color32(0x05, 0x06, 0x0A, 0xFF), middle = new Color32(0x10, 0x16, 0x26, 0xFF);
            var center = new Vector2(w * 0.5f, h * 0.55f);
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var d = new Vector2((x - center.x) / (w * 0.6f), (y - center.y) / (h * 0.6f)).magnitude;
                var k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - d));
                var c = Color.Lerp(edge, middle, k);
                // tiny noise against banding
                var n = (Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f) % 1f;
                c += new Color(n, n, n, 0) * (1f / 255f);
                c.a = 1f;
                px[y * w + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100);
            cache["wallpaper"] = sprite;
            return sprite;
        }

        // Signed distance to a rounded box centred at 0 with half-size (hx, hy); negative inside.
        static float BoxDistance(float x, float y, float hx, float hy, float r)
        {
            var qx = Mathf.Abs(x) - (hx - r);
            var qy = Mathf.Abs(y) - (hy - r);
            return new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
        }

        static Texture2D NewTexture(int w, int h) => new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave,
        };
    }
}
