using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GC26.Towerdefence
{
    /// <summary>
    /// The drawn digits (TowerdefenceGame.DigitSheet, Art/Own/16px/Digits): 0..9 and + - / . x in 8x12 cells,
    /// the glyph at (1, 1) of its cell; the top row plain, the bottom row with a black outline.
    /// Numbers in the font were hard to read (5 like C, 6 8 9 alike), so every number is drawn with these.
    /// </summary>
    public static class PixelFont
    {
        public const string Glyphs = "0123456789+-/.x";
        /// <summary>Drawn width of each glyph in sheet pixels; one pixel of space follows each.</summary>
        static readonly int[] Widths = { 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 4, 6, 2, 6 };
        public const int Cell = 8, Rows = 12, Height = 10;

        static Sprite[] _plain, _outlined;
        static bool _looked;

        public static bool Ready => Load();

        static bool Load()
        {
            if (_looked) return _plain != null;
            var game = Object.FindAnyObjectByType<TowerdefenceGame>();
            if (game == null) return false; // not loaded yet: look again next time
            _looked = true;
            var sheet = game.DigitSheet;
            if (sheet == null || sheet.width < Glyphs.Length * Cell || sheet.height < 2 * Rows) return false;
            _plain = Cut(sheet, 0);
            _outlined = Cut(sheet, 1);
            return true;
        }

        static Sprite[] Cut(Texture2D sheet, int row)
        {
            var frames = new Sprite[Glyphs.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                var rect = new Rect(i * Cell, sheet.height - (row + 1) * Rows, Cell, Rows);
                frames[i] = UnityEngine.Sprite.Create(sheet, rect, Vector2.zero, 1f, 0, SpriteMeshType.FullRect);
                frames[i].name = $"{sheet.name}_{row}_{i}";
            }
            return frames;
        }

        public static Sprite Glyph(char c, bool outlined)
        {
            int i = Glyphs.IndexOf(c);
            if (i < 0 || !Load()) return null;
            return (outlined ? _outlined : _plain)[i];
        }

        /// <summary>Space a glyph takes in sheet pixels (its width and the gap after it).</summary>
        public static int Advance(char c)
        {
            int i = Glyphs.IndexOf(c);
            return i < 0 ? 0 : Widths[i] + 1;
        }

        /// <summary>
        /// Whether text[i] is drawn as a glyph: digits, a sign right before a digit ("+25", "-1"),
        /// and . / x right after one ("0.5", "3/10", "2x").
        /// </summary>
        public static bool IsGlyph(string text, int i)
        {
            char c = text[i];
            if (c >= '0' && c <= '9') return true;
            bool digitAfter = i + 1 < text.Length && char.IsDigit(text[i + 1]);
            bool digitBefore = i > 0 && char.IsDigit(text[i - 1]);
            return c switch
            {
                '+' or '-' => digitAfter,
                '.' or '/' => digitBefore && digitAfter,
                'x' => digitBefore && (i + 1 >= text.Length || !char.IsLetter(text[i + 1])),
                _ => false,
            };
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _plain = _outlined = null;
            _looked = false;
        }
    }

    /// <summary>
    /// Put on a text: whatever the text is set to, its numbers are drawn with the PixelFont glyphs, the words stay
    /// in the font. Each glyph is left in the text as an invisible character of the glyph's width, so the text
    /// keeps its layout (alignment, wrapping, rich text), and the drawn glyph is put where that character is.
    /// Color and alpha follow the text; a font outline picks the outlined glyphs. Works on screen and world texts.
    /// </summary>
    [DisallowMultipleComponent]
    public class PixelLabel : MonoBehaviour
    {
        /// <summary>One glyph pixel compared with the font size (10 pixels tall = about a capital letter).</summary>
        const float PixelEm = 0.07f;

        TMP_Text _label;
        string _raw, _converted;
        readonly List<char> _chars = new();
        readonly List<Color?> _colors = new(); // of each glyph inside a <color=#...> tag; null = the text's own
        readonly List<Graphic> _images = new();
        readonly List<SpriteRenderer> _sprites = new();
        Vector2 _size;
        float _fontSize;
        bool _outlined;

        /// <summary>Adds the drawn digits to a text (does nothing without the digit sheet).</summary>
        public static void Attach(TMP_Text label)
        {
            if (label == null || !PixelFont.Ready) return;
            var pixel = label.GetComponent<PixelLabel>();
            if (pixel == null) pixel = label.gameObject.AddComponent<PixelLabel>();
            pixel._label = label;
        }

        void LateUpdate()
        {
            if (_label == null) return;
            string text = _label.text;
            var size = _label.rectTransform.rect.size;
            bool outlined = _label.outlineWidth > 0f;
            bool layout = size != _size || !Mathf.Approximately(_label.fontSize, _fontSize) || outlined != _outlined;
            if (text != _converted || layout)
            {
                if (text != _converted && text != _raw)
                {
                    _raw = text;
                    _converted = Convert(text);
                }
                _size = size;
                _fontSize = _label.fontSize;
                _outlined = outlined;
                _label.text = _converted;
                Place();
            }
            Tint();
        }

        /// <summary>Each glyph becomes a transparent "0" as wide as the glyph; tags and words stay.</summary>
        string Convert(string text)
        {
            _chars.Clear();
            _colors.Clear();
            Color? tagColor = null;
            var sb = new StringBuilder(text.Length * 2);
            bool tag = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '<' && _label.richText)
                {
                    tag = true;
                    int end = text.IndexOf('>', i);
                    string name = end > i ? text.Substring(i + 1, end - i - 1) : "";
                    if (name == "/color") tagColor = null;
                    else if (name.StartsWith("color=#") && ColorUtility.TryParseHtmlString(name.Substring(6), out var parsed)) tagColor = parsed;
                }
                if (!tag && PixelFont.IsGlyph(text, i))
                {
                    float em = PixelFont.Advance(c) * PixelEm;
                    sb.Append("<color=#00000000><mspace=").Append(em.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture))
                      .Append("em>0</mspace></color>");
                    _chars.Add(c);
                    _colors.Add(tagColor);
                }
                else sb.Append(c);
                if (c == '>') tag = false;
            }
            return _chars.Count == 0 ? text : sb.ToString();
        }

        void Place()
        {
            bool screen = _label is TextMeshProUGUI;
            int used = 0;
            if (_chars.Count > 0)
            {
                _label.ForceMeshUpdate();
                var info = _label.textInfo;
                int glyph = 0;
                for (int i = 0; i < info.characterCount && glyph < _chars.Count; i++)
                {
                    var ch = info.characterInfo[i];
                    if (ch.character != '0') continue; // every digit was replaced, so each '0' is a glyph's place
                    char c = _chars[glyph++];
                    int advance = PixelFont.Advance(c);
                    // The place ends at xAdvance and is <mspace> wide: PixelEm of the font size per glyph pixel
                    // (TMP counts an em as a tenth of the font size in world texts). Screen glyphs keep whole units.
                    float exact = PixelEm * ch.pointSize * (screen ? 1f : 0.1f);
                    float px = screen ? Mathf.Max(1f, Mathf.Round(exact)) : exact;
                    float left = ch.xAdvance - advance * exact + advance * (exact - px) / 2f;
                    var at = new Vector3(left - px, ch.baseLine - px, 0f); // the glyph starts one pixel into its cell
                    var sprite = PixelFont.Glyph(c, _outlined);
                    if (screen) PlaceImage(used, sprite, at, px);
                    else PlaceSprite(used, sprite, at, px);
                    used++;
                }
            }
            for (int i = used; i < _images.Count; i++) _images[i].gameObject.SetActive(false);
            for (int i = used; i < _sprites.Count; i++) _sprites[i].gameObject.SetActive(false);
        }

        void PlaceImage(int index, Sprite sprite, Vector3 at, float px)
        {
            while (_images.Count <= index)
            {
                var go = new GameObject("Glyph", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                var image = go.AddComponent<Image>();
                image.raycastTarget = false;
                var rect = image.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
                _images.Add(image);
            }
            var img = (Image)_images[index];
            img.gameObject.SetActive(true);
            img.sprite = sprite;
            img.rectTransform.localPosition = at;
            img.rectTransform.sizeDelta = new Vector2(PixelFont.Cell, PixelFont.Rows) * px;
        }

        void PlaceSprite(int index, Sprite sprite, Vector3 at, float px)
        {
            while (_sprites.Count <= index)
            {
                var go = new GameObject("Glyph");
                go.transform.SetParent(transform, false);
                _sprites.Add(go.AddComponent<SpriteRenderer>());
            }
            var sr = _sprites[index];
            sr.gameObject.SetActive(true);
            sr.sprite = sprite;
            sr.transform.localPosition = at;
            sr.transform.localScale = Vector3.one * px;
            var host = _label.GetComponent<Renderer>();
            if (host != null)
            {
                sr.sortingLayerID = host.sortingLayerID;
                sr.sortingOrder = host.sortingOrder + 1;
            }
        }

        void Tint()
        {
            var color = _label.color;
            for (int i = 0; i < _images.Count; i++) if (_images[i].gameObject.activeSelf) _images[i].color = Own(i, color);
            for (int i = 0; i < _sprites.Count; i++) if (_sprites[i].gameObject.activeSelf) _sprites[i].color = Own(i, color);
        }

        /// <summary>The glyph's color from a tag, fading with the text; without one the text's color.</summary>
        Color Own(int glyph, Color text)
        {
            if (glyph >= _colors.Count || !(_colors[glyph] is Color own)) return text;
            own.a *= text.a;
            return own;
        }
    }
}
