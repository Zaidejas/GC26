using GC26.Lines.View;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GC26.Lines.UI
{
    /// <summary>
    /// "Time's up!" (GDD → Timed mode; the prototype's #time-up): large gold letters alone on the dimmed, blurred
    /// screen. The game-over pop-up follows on the same background (<see cref="PopupBackdrop"/>). It covers the whole
    /// screen, so a tap at the last second can't press anything or skip it.
    /// </summary>
    public sealed class TimeUpOverlay : MonoBehaviour
    {
        // Prototype sizes (cqw): the Russian text is longer, so a little smaller.
        const float TextSize = 13f, TextSizeRussian = 11f, PopSeconds = 0.45f, PopFrom = 0.5f;

        TextMeshProUGUI label;
        Image glow;
        PopupMotion motion;
        float unit = 10f;

        public bool IsOpen => motion.IsOpen;
        public string Text => label.text;
        /// <summary>How wide the words are, in pixels (tests: they fit on the screen).</summary>
        public float TextWidth => label.GetPreferredValues(label.text).x;

        public static TimeUpOverlay Create(RectTransform canvas)
        {
            var go = new GameObject("Time up", typeof(RectTransform));
            var overlay = go.AddComponent<TimeUpOverlay>();
            overlay.Build(canvas);
            go.SetActive(false);
            return overlay;
        }

        void Build(RectTransform canvas)
        {
            var root = (RectTransform)transform;
            root.SetParent(canvas, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var catcher = gameObject.AddComponent<Image>();
            catcher.color = Color.clear;
            catcher.raycastTarget = true; // nothing behind can be tapped

            var card = NewRect("Card", root);
            glow = NewRect("Glow", card).gameObject.AddComponent<Image>();
            glow.sprite = SpriteFactory.SoftDisc();
            glow.color = Palette.TitleGlow;
            glow.raycastTarget = false;
            label = NewRect("Text", card).gameObject.AddComponent<TextMeshProUGUI>();
            UiFonts.UseDisplay(label);
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            label.color = Color.white;
            label.enableVertexGradient = true; // the gold of the game's title
            label.colorGradient = new VertexGradient(Palette.TitleTop, Palette.TitleTop, Palette.TitleBottom, Palette.TitleBottom);
            motion = new PopupMotion(gameObject, card);
            RefreshTexts();
        }

        public void RefreshTexts()
        {
            label.text = Texts.Get("timeUp");
            ApplyLayout(unit);
        }

        public void ApplyLayout(float unitPixels)
        {
            unit = unitPixels;
            float size = (Texts.Current == Language.Russian ? TextSizeRussian : TextSize) * unit;
            label.fontSize = size;
            label.rectTransform.sizeDelta = new Vector2(96f * unit, size * 1.4f);
            glow.rectTransform.sizeDelta = new Vector2(90f * unit, size * 2.4f);
        }

        public void Show()
        {
            transform.SetAsLastSibling();
            motion.Open();
            var t = label.transform;
            Tween.Kill(t);
            t.localScale = Vector3.one * PopFrom;
            Tween.To(t, PopSeconds, p => t.localScale = Vector3.one * Mathf.LerpUnclamped(PopFrom, 1f, p), Ease.OutBack);
        }

        public void Close() => motion.Close();

        static RectTransform NewRect(string name, RectTransform parent)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            return rt;
        }
    }
}
