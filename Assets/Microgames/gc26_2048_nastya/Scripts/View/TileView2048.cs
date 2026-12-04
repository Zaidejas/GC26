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
        public static readonly Color RunePartColor = Theme2048.Hex(0x2E1A5C);
        public static readonly Color RuneFullColor = Theme2048.Hex(0x5A2FB8);
        public static readonly Color RuneInk = Theme2048.Hex(0x8FF7FF);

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

        /// <summary>A rune part: violet tile, its strokes in light cyan, a pulsing cyan glow; the whole rune glows stronger.</summary>
        void SetRune(int value, float tileSize)
        {
            bool full = value == Rune2048.Full;
            background.color = full ? RuneFullColor : RunePartColor;
            label.SetText("");
            Value = value;
            Glow = full ? 1f : 0.8f;
            if (glow != null)
            {
                glow.enabled = true;
                _glowColor = RuneInk;
                _glowColor.a = Glow * glowAlpha;
                glow.color = _glowColor;
            }
            if (outline != null)
            {
                outline.enabled = true;
                outline.effectColor = new Color(RuneInk.r, RuneInk.g, RuneInk.b, 0.8f);
                float w = outlineWidth * tileSize / Theme2048.ReferenceTileSize;
                outline.effectDistance = new Vector2(w, -w);
            }
            enabled = glow != null;
        }

        /// <summary>Shows the strokes of the rune parts this tile holds (none for a number).</summary>
        void ShowRune(int value, float tileSize)
        {
            int mask = Rune2048.IsRune(value) ? -value : 0;
            if (mask == 0 && _strokes == null) return;
            if (_strokes == null)
            {
                _strokes = new Image[3];
                for (int i = 0; i < 3; i++)
                {
                    var go = new GameObject("RuneStroke" + i, typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(transform, false);
                    _strokes[i] = go.GetComponent<Image>();
                    _strokes[i].raycastTarget = false;
                    _strokes[i].color = RuneInk;
                }
            }
            for (int i = 0; i < 3; i++)
            {
                bool on = (mask & (1 << i)) != 0;
                _strokes[i].gameObject.SetActive(on);
                if (on) PlaceStroke(_strokes[i].rectTransform, i, tileSize * 0.8f);
            }
        }

        /// <summary>
        /// Stroke <paramref name="i"/> of the rune inside a square of <paramref name="side"/>: a staff (part 1),
        /// an arm rising to the left (part 2) and an arm falling to the right (part 3). Shared with the big rune.
        /// </summary>
        public static void PlaceStroke(RectTransform stroke, int i, float side)
        {
            stroke.anchorMin = stroke.anchorMax = stroke.pivot = new Vector2(0.5f, 0.5f);
            float w = side * 0.09f;
            switch (i)
            {
                case 0:
                    stroke.anchoredPosition = Vector2.zero;
                    stroke.sizeDelta = new Vector2(w, side * 0.85f);
                    stroke.localRotation = Quaternion.identity;
                    break;
                case 1:
                    stroke.anchoredPosition = new Vector2(-side * 0.15f, side * 0.2f);
                    stroke.sizeDelta = new Vector2(w, side * 0.45f);
                    stroke.localRotation = Quaternion.Euler(0f, 0f, 40f);
                    break;
                default:
                    stroke.anchoredPosition = new Vector2(side * 0.15f, -side * 0.12f);
                    stroke.sizeDelta = new Vector2(w, side * 0.45f);
                    stroke.localRotation = Quaternion.Euler(0f, 0f, 40f);
                    break;
            }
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
