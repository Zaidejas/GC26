using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GC26._2048Classic
{
    /// <summary>
    /// The panel under the board: the fact of the biggest tile reached in this game (<see cref="Facts2048"/>).
    /// It stays until a bigger tile appears; each change fades the text in and flashes a soft glow
    /// in the colour of that tile.
    /// </summary>
    public sealed class FactPanel2048 : MonoBehaviour
    {
        [SerializeField] TMP_Text text;
        [Tooltip("A tile like the ones on the board, showing the value of the fact")]
        [SerializeField] TileView2048 tile;
        [Tooltip("The soft light around the panel, flashed when the fact changes")]
        [SerializeField] Image glow;
        [SerializeField] float glowTime = 0.9f;
        [SerializeField, Range(0f, 1f)] float glowAlpha = 0.8f;
        [SerializeField] float fadeTime = 0.3f;

        /// <summary>The tile value whose fact is on screen, 0 when none.</summary>
        public int Value { get; private set; }

        public string Text => text != null ? text.text : null;

        Theme2048 _theme;
        Coroutine _flash;

        public void SetTheme(Theme2048 theme)
        {
            _theme = theme;
            ShowTile();
        }

        void ShowTile()
        {
            if (tile == null) return;
            tile.gameObject.SetActive(Value > 0);
            if (Value > 0 && _theme != null) tile.Set(Value, _theme, tile.Rect.rect.width);
        }

        /// <summary>A new or loaded game: the fact of its biggest tile, at once and without the glow.</summary>
        public void ResetTo(int maxTile)
        {
            Value = 0;
            Apply(Facts2048.ValueFor(maxTile), false);
        }

        /// <summary>The same fact again, in the language just chosen.</summary>
        public void Refresh()
        {
            if (text != null) text.SetText(Value > 0 ? Facts2048.TextFor(Value) : "");
        }

        /// <summary>After a move: switches (with the glow) only when the biggest tile has a bigger fact.</summary>
        public void Raise(int maxTile)
        {
            int value = Facts2048.ValueFor(maxTile);
            if (value > Value) Apply(value, true);
        }

        void Apply(int value, bool animate)
        {
            Value = value;
            if (text != null) text.SetText(value > 0 ? Facts2048.TextFor(value) : "");
            ShowTile();
            if (_flash != null) StopCoroutine(_flash);
            _flash = null;
            if (animate && isActiveAndEnabled) _flash = StartCoroutine(Flash(value));
            else SetLook(1f, 0f);
        }

        IEnumerator Flash(int value)
        {
            if (glow != null)
            {
                var c = _theme != null ? _theme.StyleFor(value).tile : Color.white;
                c.a = 0f;
                glow.color = c;
            }
            float elapsed = 0f, total = Mathf.Max(glowTime, fadeTime);
            while (elapsed < total)
            {
                elapsed += Time.unscaledDeltaTime;
                SetLook(Tween2048.EaseOut(Tween2048.Progress(elapsed, fadeTime)),
                    glowAlpha * Tween2048.Hump(Tween2048.Progress(elapsed, glowTime)));
                yield return null;
            }
            SetLook(1f, 0f);
            _flash = null;
        }

        void SetLook(float textAlpha, float glowA)
        {
            if (text != null) text.alpha = textAlpha;
            if (glow == null) return;
            var c = glow.color;
            c.a = glowA;
            glow.color = c;
            glow.enabled = glowA > 0f;
        }
    }
}
