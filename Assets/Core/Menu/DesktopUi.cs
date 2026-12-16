using System;
using UnityEngine;
using UnityEngine.UI;

namespace GC26.Core.Menu
{
    /// <summary>Small UI builders for the EhuOS desktop (Windows 11 dark style): panels, texts, buttons.</summary>
    public static class DesktopUi
    {
        public const int Radius = 8;

        static Font font;

        /// <summary>Segoe UI on Windows, Roboto on Android, the built-in font otherwise.</summary>
        public static Font Font
        {
            get
            {
                if (font) return font;
                try { font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI Variable Text", "Segoe UI", "Roboto", "Noto Sans", "Arial" }, 16); }
                catch (Exception) { font = null; }
                if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static RectTransform NewRect(string name, Transform parent)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = Vector2.zero;
            return rt;
        }

        public static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false);
            img.sprite = sprite;
            img.color = color;
            return img;
        }

        /// <summary>Rounded panel: fill colour with a thin border (borderWidth 0 = none).</summary>
        public static Image NewPanel(string name, Transform parent, Color fill, Color border, int radius = Radius, int borderWidth = 1)
        {
            var img = NewImage(name, parent, DesktopArt.Rounded(fill, border, radius, borderWidth), Color.white);
            img.type = Image.Type.Sliced;
            return img;
        }

/// <summary>
        /// A floating surface (window, menu, dialog): an empty root holding a soft shadow and, above it, the
        /// rounded panel. Content goes into the root after this call, so it draws over both.
        /// </summary>
        public static Image Surface(RectTransform root, Color fill, Color border, int blur = 28, float shadowAlpha = 0.6f, float drop = 10f)
        {
            var shadow = NewImage("Shadow", root, DesktopArt.SoftShadow(Radius, blur), new Color(0, 0, 0, shadowAlpha));
            shadow.type = Image.Type.Sliced;
            shadow.raycastTarget = false;
            Stretch(shadow.rectTransform, -blur, -blur - drop, -blur, -blur + drop);
            var surface = NewPanel("Surface", root, fill, border, Radius, 1);
            Stretch(surface.rectTransform);
            return surface;
        }

        public static Text NewText(string name, Transform parent, string text, int size, TextAnchor align, Color color, bool bold = false)
        {
            var t = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            t.transform.SetParent(parent, false);
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.raycastTarget = false;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        /// <summary>
        /// Flat button: invisible until hovered (a light veil), like taskbar and title-bar buttons in Windows 11.
        /// hover is the colour shown under the pointer (white veil by default, red for a close button).
        /// </summary>
        public static Button NewFlatButton(string name, Transform parent, Action onClick, Color? hover = null, int radius = 4)
        {
            var img = NewImage(name, parent, DesktopArt.Rounded(Color.white, Color.white, radius, 0), hover ?? new Color(1, 1, 1, 0.09f));
            img.type = Image.Type.Sliced;
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.normalColor = new Color(1, 1, 1, 0);
            colors.highlightedColor = Color.white;
            colors.selectedColor = new Color(1, 1, 1, 0);
            colors.pressedColor = new Color(1, 1, 1, 0.7f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(() => onClick());
            return button;
        }

        /// <summary>Dialog button: accent (primary) or grey (secondary), rounded, with a label.</summary>
        public static Button NewButton(string name, Transform parent, string text, Action onClick, bool primary = false, int size = 24)
        {
            var fill = primary ? DesktopArt.Accent : DesktopArt.Control;
            var img = NewPanel(name, parent, fill, primary ? fill : DesktopArt.Stroke, 6, 1);
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(() => onClick());

            var label = NewText("Label", img.rectTransform, text, size, TextAnchor.MiddleCenter, primary ? DesktopArt.OnAccent : DesktopArt.Text);
            Stretch(label.rectTransform);
            return button;
        }

        /// <summary>A Windows-like glyph drawn from rectangles: "min", "max", "restore", "close" or "power".</summary>
        public static RectTransform Glyph(Transform parent, string kind, Color color, float size = 14f)
        {
            var root = NewRect("Glyph", parent);
            root.sizeDelta = new Vector2(size, size);
            var line = Mathf.Max(1.5f, size / 10f);
            Image Bar(Vector2 pos, Vector2 sz, float angle = 0)
            {
                var b = NewImage("Bar", root, null, color);
                b.raycastTarget = false;
                b.rectTransform.sizeDelta = sz;
                b.rectTransform.anchoredPosition = pos;
                b.rectTransform.localEulerAngles = new Vector3(0, 0, angle);
                return b;
            }
            Image Box(Vector2 pos, float s)
            {
                var b = NewImage("Box", root, DesktopArt.Rounded(new Color(1, 1, 1, 0), Color.white, 2, Mathf.RoundToInt(line)), color);
                b.type = Image.Type.Sliced;
                b.raycastTarget = false;
                b.rectTransform.sizeDelta = new Vector2(s, s);
                b.rectTransform.anchoredPosition = pos;
                return b;
            }
            switch (kind)
            {
                case "min": Bar(Vector2.zero, new Vector2(size, line)); break;
                case "max": Box(Vector2.zero, size); break;
                case "restore":
                    Box(new Vector2(size * 0.12f, size * 0.12f), size * 0.76f);
                    Box(new Vector2(-size * 0.12f, -size * 0.12f), size * 0.76f);
                    break;
                case "close":
                    Bar(Vector2.zero, new Vector2(size * 1.3f, line), 45);
                    Bar(Vector2.zero, new Vector2(size * 1.3f, line), -45);
                    break;
                case "power":
                    var ring = NewImage("Ring", root, DesktopArt.Rounded(new Color(1, 1, 1, 0), Color.white, Mathf.RoundToInt(size / 2), Mathf.RoundToInt(line)), color);
                    ring.raycastTarget = false;
                    ring.rectTransform.sizeDelta = new Vector2(size, size);
                    var gap = NewImage("Gap", root, null, DesktopArt.Flyout);
                    gap.raycastTarget = false;
                    gap.rectTransform.sizeDelta = new Vector2(line * 3, size * 0.5f);
                    gap.rectTransform.anchoredPosition = new Vector2(0, size * 0.35f);
                    Bar(new Vector2(0, size * 0.25f), new Vector2(line, size * 0.55f));
                    break;
            }
            return root;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
        {
            Stretch(rt);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static void Pin(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        /// <summary>Top strip of a parent: full width, fixed height, at a distance from the top.</summary>
        public static void Top(RectTransform rt, float height, float fromTop = 0, float left = 0, float right = 0)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(left, -fromTop - height);
            rt.offsetMax = new Vector2(-right, -fromTop);
        }

        /// <summary>The game's icon (Resources/&lt;id&gt;/&lt;id&gt;_icon) or null.</summary>
        public static Sprite LoadIcon(string id)
        {
            var path = $"{id}/{id}_icon";
            var sprite = Resources.Load<Sprite>(path);
            if (sprite) return sprite;
            var tex = Resources.Load<Texture2D>(path);
            return tex ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f)) : null;
        }

        public static string TitleOf(MicrogameManifest game) => string.IsNullOrEmpty(game.title) ? game.id : game.title;

        public static string Initials(MicrogameManifest game)
        {
            var name = string.IsNullOrEmpty(game.title) ? game.id.Replace("gc26_", "") : game.title;
            var result = "";
            foreach (var word in name.Split(' ', '_', '-'))
                if (word.Length > 0 && result.Length < 2) result += char.ToUpperInvariant(word[0]);
            return result;
        }

        /// <summary>The game's app icon: its own picture with rounded corners, or a coloured tile with initials.</summary>
        public static RectTransform Card(Transform parent, MicrogameManifest game, float size)
        {
            var sprite = LoadIcon(game.id);
            var radius = Mathf.Clamp(Mathf.RoundToInt(size * 0.18f), 3, 16);
            var fill = sprite ? new Color32(0x10, 0x10, 0x10, 0xFF) : (Color32)Color.HSVToRGB((Mathf.Abs(game.id.GetHashCode()) % 360) / 360f, 0.55f, 0.75f);
            var tile = NewPanel("Card", parent, fill, new Color(1, 1, 1, 0.12f), radius, 1);
            tile.raycastTarget = false;
            var rt = tile.rectTransform;
            rt.sizeDelta = new Vector2(size, size);
            var mask = tile.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;

            if (sprite)
            {
                var img = NewImage("Icon", rt, sprite, Color.white);
                img.preserveAspect = true;
                img.raycastTarget = false;
                Stretch(img.rectTransform);
            }
            else
            {
                var initials = NewText("Initials", rt, Initials(game), Mathf.RoundToInt(size * 0.4f), TextAnchor.MiddleCenter, Color.white, true);
                Stretch(initials.rectTransform);
            }
            return rt;
        }
    }
}
