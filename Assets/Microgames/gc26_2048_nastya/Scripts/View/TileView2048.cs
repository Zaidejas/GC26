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

        [Header("Zodiac level: the sign icons, in the order of Levels2048.Signs (Aries first)")]
        [SerializeField] Image sign;
        [SerializeField] Sprite[] signSprites;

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
        public bool IsPulsing => enabled && Glow > 0f && Value >= GameState2048.WinValue;

        Color _glowColor;
        bool _zodiac;

        void Awake() => enabled = false; // Update runs only for pulsing tiles

        /// <param name="zodiac">The Zodiac level: the tile shows its sign icon instead of the number.</param>
        public void Set(int value, Theme2048 theme, float tileSize, bool zodiac = false)
        {
            var style = theme.StyleFor(value);
            background.color = style.tile;
            label.color = style.text;
            bool icon = zodiac && sign != null && signSprites != null && signSprites.Length == Levels2048.Signs.Length;
            if (sign != null)
            {
                sign.enabled = icon;
                if (icon)
                {
                    sign.sprite = signSprites[Levels2048.SignIndex(value)];
                    sign.color = style.text;
                }
            }
            if (Value != value || _zodiac != zodiac)
            {
                // With the icon the label only counts the years after Pisces: a small "2" in the corner.
                int year = Levels2048.SignYear(value);
                label.SetText(icon ? (year > 1 ? theme.TextFor(year) : string.Empty)
                    : zodiac ? Levels2048.SignCaption(value) : theme.TextFor(value));
                label.alignment = icon ? TextAlignmentOptions.TopRight : TextAlignmentOptions.Center;
            }
            // Without icons (an older prefab) a sign is 3 letters ("ARI"), 4 after Pisces: sized like 3 or 4 digits.
            label.fontSize = icon ? theme.FontSizeFor(2, tileSize) * 0.4f
                : theme.FontSizeFor(zodiac ? (value > 4096 ? 1000 : 100) : value, tileSize);
            label.margin = icon ? new Vector4(0f, tileSize * 0.06f, tileSize * 0.1f, 0f) : Vector4.zero;
            Value = value;
            _zodiac = zodiac;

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
