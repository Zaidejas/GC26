using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GC26._2048Nastya
{
    /// <summary>
    /// One tile on screen (prefab gc26_2048_nastya_Tile). Only displays; never changes game state.
    /// High tiles get a soft glow behind them and a light outline (GDD 5.2, also for color-blind players);
    /// 2048 and above pulse their glow.
    /// </summary>
    public sealed class TileView2048 : MonoBehaviour
    {
        [SerializeField] Image background;
        [SerializeField] TMP_Text label;

        [Header("Glow and outline (T51), optional")]
        [SerializeField] Image glow;
        [SerializeField] Outline outline;
        [SerializeField] float glowAlpha = 0.75f;
        [SerializeField] float outlineAlpha = 0.6f;
        [SerializeField] float outlineWidth = 5f;
        [SerializeField] float pulsePeriod = 1.2f;
        [SerializeField, Range(0f, 1f)] float pulseDepth = 0.45f;

        public RectTransform Rect => (RectTransform)transform;
        public int Value { get; private set; }

        /// <summary>Glow strength from the theme, 0..1 (0 = no glow).</summary>
        public float Glow { get; private set; }
        public bool IsPulsing => enabled && Glow > 0f && (Value >= GameState2048.WinValue || Rune2048.IsRune(Value));

        // Rune tiles have their own colours in every theme, so they stand out from the numbers.
        // Index 0: rune I, completion (violet, cyan strokes); 1: rune II, transformation (deep teal, gold strokes);
        // 2: rune III, movement (dark brown, orange strokes).
        public static readonly Color[] RunePartColor = { Theme2048.Hex(0x2E1A5C), Theme2048.Hex(0x0E3B37), Theme2048.Hex(0x3A1E0A) };
        public static readonly Color[] RuneFullColor = { Theme2048.Hex(0x5A2FB8), Theme2048.Hex(0x1C7A6C), Theme2048.Hex(0x8A4A16) };
        public static readonly Color[] RuneInk = { Theme2048.Hex(0x8FF7FF), Theme2048.Hex(0xFFD36B), Theme2048.Hex(0xFF9A4D) };
        static readonly Color ClashColor = Theme2048.Hex(0x8E1B2B);

        Color _glowColor;
        Image[] _strokes; // the rune drawn in strokes, made on the first rune tile

        void Awake() => enabled = false; // Update runs only for pulsing tiles

        public void Set(int value, Theme2048 theme, float tileSize)
        {
            ShowRune(value, tileSize);
            if (Rune2048.IsRune(value))
            {
                SetRune(value, tileSize);
                return;
            }
            var style = theme.StyleFor(value);
            background.color = style.tile;
            label.color = style.text;
            label.fontSize = theme.FontSizeFor(value, tileSize);
            if (Value != value) label.SetText(theme.TextFor(value));
            Value = value;

            Glow = style.glow;
            if (glow != null)
            {
                glow.enabled = Glow > 0f;
                _glowColor = style.tile;
                _glowColor.a = Glow * glowAlpha;
                glow.color = _glowColor;
            }
            if (outline != null)
            {
                outline.enabled = Glow > 0f;
                outline.effectColor = new Color(1f, 1f, 1f, Glow * outlineAlpha);
                float w = outlineWidth * Glow * tileSize / Theme2048.ReferenceTileSize;
                outline.effectDistance = new Vector2(w, -w);
            }
            enabled = glow != null && Glow > 0f && value >= GameState2048.WinValue;
        }

        /// <summary>
        /// A rune part: its rune's dark tile, its strokes, a pulsing glow in the stroke colour; the whole rune glows
        /// stronger. A clash of two runes is a red tile with an X.
        /// </summary>
        void SetRune(int value, float tileSize)
        {
            bool clash = value == Rune2048.Clash;
            int rune = clash ? 0 : Rune2048.Which(value);
            bool full = !clash && Rune2048.Parts(value) == 7;
            var ink = clash ? Color.white : RuneInk[rune];
            background.color = clash ? ClashColor : full ? RuneFullColor[rune] : RunePartColor[rune];
            label.color = Color.white;
            label.fontSize = ClashFontSize * tileSize / Theme2048.ReferenceTileSize;
            label.SetText(clash ? "X" : "");
            Value = value;
            Glow = full || clash ? 1f : 0.8f;
            if (glow != null)
            {
                glow.enabled = true;
                _glowColor = clash ? ClashColor : ink;
                _glowColor.a = Glow * glowAlpha;
                glow.color = _glowColor;
            }
            if (outline != null)
            {
                outline.enabled = true;
                outline.effectColor = new Color(ink.r, ink.g, ink.b, 0.8f);
                float w = outlineWidth * tileSize / Theme2048.ReferenceTileSize;
                outline.effectDistance = new Vector2(w, -w);
            }
            enabled = glow != null;
        }

        const float ClashFontSize = 110f; // the clash X, as big as a one-digit number

        /// <summary>Shows the strokes of the rune parts this tile holds (none for a number or a clash).</summary>
        void ShowRune(int value, float tileSize)
        {
            int parts = Rune2048.IsRune(value) ? Rune2048.Parts(value) : 0;
            if (parts == 0 && _strokes == null) return;
            if (_strokes == null)
            {
                _strokes = new Image[3];
                for (int i = 0; i < 3; i++)
                {
                    var go = new GameObject("RuneStroke" + i, typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(transform, false);
                    _strokes[i] = go.GetComponent<Image>();
                    _strokes[i].raycastTarget = false;
                }
            }
            int rune = parts == 0 ? 0 : Rune2048.Which(value);
            for (int i = 0; i < 3; i++)
            {
                bool on = (parts & (1 << i)) != 0;
                _strokes[i].gameObject.SetActive(on);
                if (!on) continue;
                _strokes[i].color = RuneInk[rune];
                PlaceStroke(_strokes[i].rectTransform, rune, i, tileSize * 0.8f);
            }
        }

        /// <summary>
        /// Stroke <paramref name="i"/> (part i + 1) of rune <paramref name="rune"/> inside a square of <paramref name="side"/>.
        /// The rune of completion: a staff, an arm rising to the left, an arm falling to the right.
        /// Rune II: a staff on the left and a triangle pointing right, made of two arms.
        /// Rune III: an arrow pointing up, a staff and two arms from its tip. Shared with the big rune.
        /// </summary>
        public static void PlaceStroke(RectTransform stroke, int rune, int i, float side)
        {
            stroke.anchorMin = stroke.anchorMax = stroke.pivot = new Vector2(0.5f, 0.5f);
            float w = side * 0.09f;
            Vector2 at;
            float length, angle;
            if (rune == 0)
            {
                switch (i)
                {
                    case 0: at = Vector2.zero; length = 0.85f; angle = 0f; break;
                    case 1: at = new Vector2(-0.15f, 0.2f); length = 0.45f; angle = 40f; break;
                    default: at = new Vector2(0.15f, -0.12f); length = 0.45f; angle = 40f; break;
                }
            }
            else if (rune == 2)
            {
                switch (i)
                {
                    case 0: at = new Vector2(0f, -0.05f); length = 0.85f; angle = 0f; break;
                    case 1: at = new Vector2(-0.125f, 0.25f); length = 0.36f; angle = -44f; break;
                    default: at = new Vector2(0.125f, 0.25f); length = 0.36f; angle = 44f; break;
                }
            }
            else
            {
                switch (i)
                {
                    case 0: at = new Vector2(-0.15f, 0f); length = 0.85f; angle = 0f; break;
                    case 1: at = new Vector2(0.025f, 0.125f); length = 0.45f; angle = 54.5f; break;
                    default: at = new Vector2(0.025f, -0.125f); length = 0.45f; angle = -54.5f; break;
                }
            }
            stroke.anchoredPosition = at * side;
            stroke.sizeDelta = new Vector2(w, side * length);
            stroke.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        public void Place(Vector2 position, float size)
        {
            var rect = Rect;
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(size, size);
            rect.localScale = Vector3.one;
        }

        void Update()
        {
            if (glow == null) { enabled = false; return; } // an older prefab without the glow layer
            // 2048+: the glow breathes. Unscaled time, like every animation in this game.
            float k = 1f - pulseDepth * (0.5f + 0.5f * Mathf.Cos(Time.unscaledTime * 2f * Mathf.PI / pulsePeriod));
            var c = _glowColor;
            c.a *= k;
            glow.color = c;
        }

        void OnDisable()
        {
            if (glow != null) glow.color = _glowColor;
        }
    }
}
