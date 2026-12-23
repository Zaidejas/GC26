using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GC26.Towerdefence
{
    /// <summary>
    /// The look of the main menu: the game's name in the drawn letters (Art/Own/32px/Title_Letters), and specks of
    /// dust slowly falling over the black background behind everything.
    /// </summary>
    public class TitleBanner : MonoBehaviour
    {
        const string Name = "LAST BASTION";
        const string Letters = "LASTBION"; // the order of the frames in the sheet
        const int Dust = 90;

        readonly List<(RectTransform rect, float fall, float sway, float phase)> _dust = new();
        RectTransform _area;
        bool _placed;

        /// <summary>Height of the name for letters of this size, in screen units.</summary>
        public static float Height(Texture2D letters, int scale) => letters.height * scale;

        /// <summary>
        /// Builds the name in `parent` (a row of the menu column) and returns it.
        /// `scale` = screen units per pixel of the letters.
        /// </summary>
        public static RectTransform Title(RectTransform parent, Texture2D letters, int scale)
        {
            int size = letters.height;
            var row = New("Title", parent);
            // Each letter cut to the columns it is drawn in (the sheet is readable for this), so they stand
            // 2 pixels apart whatever their width; the space is a third of a letter.
            const int Apart = 2;
            var frames = new Sprite[Letters.Length];
            var widths = new int[Letters.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                int left = size, right = -1;
                for (int x0 = 0; x0 < size; x0++)
                for (int y0 = 0; y0 < size; y0++)
                    if (letters.GetPixel(i * size + x0, y0).a > 0.1f) { left = Mathf.Min(left, x0); right = Mathf.Max(right, x0); }
                if (right < left) { left = 0; right = size - 1; }
                widths[i] = right - left + 1;
                frames[i] = Sprite.Create(letters, new Rect(i * size + left, 0, widths[i], size), new Vector2(0.5f, 0.5f), size);
            }
            float space = size / 3f, width = -Apart;
            foreach (char c in Name) width += c == ' ' ? space : widths[Letters.IndexOf(c)] + Apart;
            float x = -width / 2f;
            foreach (char c in Name)
            {
                if (c == ' ') { x += space; continue; }
                int i = Letters.IndexOf(c);
                var letter = New(c.ToString(), row);
                letter.anchorMin = letter.anchorMax = new Vector2(0.5f, 0.5f);
                letter.sizeDelta = new Vector2(widths[i], size) * scale;
                letter.anchoredPosition = new Vector2((x + widths[i] / 2f) * scale, 0f);
                var image = letter.gameObject.AddComponent<Image>();
                image.sprite = frames[i];
                image.raycastTarget = false;
                x += widths[i] + Apart;
            }
            return row;
        }

        /// <summary>
        /// Dust falling slowly down over `area` (the menu's background, first child so it stays behind the rest).
        /// `scale` = screen units per pixel of a speck.
        /// </summary>
        public static void AddDust(RectTransform area, int scale)
        {
            var layer = New("Dust", area);
            layer.SetAsFirstSibling();
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.offsetMin = layer.offsetMax = Vector2.zero;
            var dust = layer.gameObject.AddComponent<TitleBanner>();
            dust._area = layer;
            var rnd = new System.Random(7);
            for (int i = 0; i < Dust; i++)
            {
                var speck = New("Speck", layer);
                speck.anchorMin = speck.anchorMax = new Vector2(0.5f, 0.5f);
                int pixels = rnd.Next(4) == 0 ? 2 : 1;
                speck.sizeDelta = Vector2.one * (pixels * scale);
                var image = speck.gameObject.AddComponent<Image>();
                float grey = 0.2f + 0.3f * (float)rnd.NextDouble();
                image.color = new Color(grey, grey * 0.95f, grey * 0.9f);
                image.raycastTarget = false;
                // Kept as a share of the screen until the first frame, when the size is known.
                speck.anchoredPosition = new Vector2((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f);
                // Nearer specks (bigger) fall faster; all sway a little from side to side.
                float fall = (14f + 26f * (float)rnd.NextDouble()) * pixels * scale / 3f;
                dust._dust.Add((speck, fall, 4f + 8f * (float)rnd.NextDouble(), (float)rnd.NextDouble() * 10f));
            }
        }

        void Update()
        {
            var size = _area.rect.size;
            if (size.x <= 0f || size.y <= 0f) return;
            float halfX = size.x / 2f, halfY = size.y / 2f + 10f;
            if (!_placed)
            {
                _placed = true;
                foreach (var d in _dust) d.rect.anchoredPosition = Vector2.Scale(d.rect.anchoredPosition, size);
            }
            float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            foreach (var (rect, fall, sway, phase) in _dust)
            {
                var p = rect.anchoredPosition;
                p.y -= fall * dt;
                p.x += Mathf.Sin(t * 0.6f + phase) * sway * dt;
                if (p.y < -halfY) { p.y += 2f * halfY; p.x = Random.Range(-halfX, halfX); }
                if (p.x < -halfX) p.x += 2f * halfX;
                else if (p.x > halfX) p.x -= 2f * halfX;
                rect.anchoredPosition = p;
            }
        }

        static RectTransform New(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }
    }
}
