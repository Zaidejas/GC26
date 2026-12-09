using UnityEngine;
using UnityEngine.UI;

namespace GC26.Bomber
{
    // Death screen effect over the world: the picture darkens and "СИГНАЛ ПОТЕРЯН" fades in while the drone explodes
    // (BomberWorld.Death); then the results panel opens.
    public sealed partial class BomberPhoneUI
    {
        Image _deathDim; Text _deathText;

        void BuildDeath()
        {
            _deathDim = Img("DeathDim", _safe, _ctx.Art.UiVignette, new Color(0.25f, 0f, 0.05f, 0f)); Stretch(_deathDim.rectTransform);
            _deathText = Txt("DeathText", _safe, 46, TextAnchor.MiddleCenter, new Color(1f, 0.35f, 0.43f, 0f), FontStyle.Bold);
            _deathText.text = "СИГНАЛ ПОТЕРЯН"; _deathText.horizontalOverflow = HorizontalWrapMode.Wrap;
            var o = _deathText.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0f, 0f, 0f, 0.85f); o.effectDistance = new Vector2(2f, -2f);
            _deathDim.enabled = _deathText.enabled = false;
            _panel.SetAsLastSibling();   // the results panel stays above the effect
        }

        void SyncDeath(BomberWorld w)
        {
            bool on = w.Dying; _deathDim.enabled = _deathText.enabled = on; if (!on) return;
            float k = w.DeathK, show = Mathf.Clamp01((k - 0.15f) / 0.45f);
            _deathDim.color = new Color(0.25f, 0f, 0.05f, 0.75f * Mathf.Clamp01(k * 1.6f));
            var c = _deathText.color; c.a = show; _deathText.color = c;
            var r = _safe.rect; float s = 1.25f - 0.25f * show;
            Place(_deathText.rectTransform, 10f, r.height * 0.36f, r.width - 20f, 80f);
            _deathText.rectTransform.localScale = new Vector3(s, s, 1f);
        }
    }
}
