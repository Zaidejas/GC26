using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using static GC26.Findepair.FindepairUIKit;

namespace GC26.Findepair
{
    /// <summary>
    /// One card on the board: tap, flip, match pulse, miss shake and vanish. Its look is Prefabs/FindepairCard.prefab
    /// (edited in Unity); the fields below point at the parts of that prefab. The face-down frame and glow colors
    /// are taken from the prefab, the face-up ones from the card's CardData.
    /// </summary>
    public class Card : MonoBehaviour
    {
        public CardData Data { get; private set; }
        public bool IsUp { get; private set; }
        public bool IsMatched { get; private set; }
        public bool IsGone { get; private set; }
        public RectTransform Rect => (RectTransform)transform;

        [Tooltip("Flips, pulses and shakes; holds the back, the front and the frame.")]
        [SerializeField] RectTransform body;
        [Tooltip("Shown while the card is face down.")]
        [SerializeField] GameObject back;
        [Tooltip("Shown while the card is face up.")]
        [SerializeField] GameObject front;
        [Tooltip("Gets the card's picture (CardData.front).")]
        [SerializeField] Image picture;
        [SerializeField] Image frame;
        [SerializeField] Image glow;
        [Tooltip("The light band that sweeps across a face-down card while the board is idle.")]
        [SerializeField] Image shine;
        [SerializeField] CanvasGroup group;
        [SerializeField] Button button;

        Func<float> _delta;
        float _glowAlpha;
        Color _downColor;

        /// <summary>A face-down copy of <paramref name="prefab"/> under <paramref name="parent"/>, showing <paramref name="data"/>.</summary>
        public static Card Spawn(Card prefab, Transform parent, CardData data, Func<float> delta, Action<Card> onClick)
        {
            var card = Instantiate(prefab, parent, false);
            card.name = "Card " + data.id;
            card.Data = data;
            card._delta = delta;
            card._downColor = card.frame.color;
            card._glowAlpha = card.glow.color.a;
            card.picture.sprite = data.front;
            card.back.SetActive(true);
            card.front.SetActive(false);
            card.shine.enabled = false;
            card.button.onClick.AddListener(() => onClick(card));
            return card;
        }

        /// <summary>Flips the card over in FlipSeconds (scale X to 0, swap sides, back to 1).</summary>
        public IEnumerator Flip(bool up)
        {
            IsUp = up;
            Refresh();
            float half = FindepairBoard.FlipSeconds / 2f;
            yield return Animate(half, _delta, t => body.localScale = new Vector3(1f - t, 1f, 1f));
            back.SetActive(!up);
            front.SetActive(up);
            var color = up ? Data.glow : _downColor;
            frame.color = color;
            glow.color = Alpha(color, _glowAlpha);
            yield return Animate(half, _delta, t => body.localScale = new Vector3(t, 1f, 1f));
        }

        /// <summary>Pair found: "pulse" and a bright neon flash.</summary>
        public void PlayMatch()
        {
            IsMatched = true;
            Refresh();
            StartCoroutine(Animate(0.3f, _delta, t => body.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(t * Mathf.PI))));
            StartCoroutine(Animate(0.7f, _delta, t =>
            {
                float k = t < 0.3f ? t / 0.3f : 1f - (t - 0.3f) / 0.7f;
                glow.color = Alpha(Color.Lerp(Data.glow, _downColor, k), Mathf.Lerp(_glowAlpha, 1f, k));
                glow.rectTransform.localScale = Vector3.one * (1f + 0.08f * k);
            }));
        }

        /// <summary>No match: a short shake.</summary>
        public void PlayMiss()
        {
            StartCoroutine(Animate(0.3f, _delta, t =>
                body.localRotation = Quaternion.Euler(0, 0, 6f * Mathf.Sin(t * Mathf.PI * 3f) * (1f - t))));
        }

        /// <summary>Vanish: grow to 1.2 and fade out; the grid slot stays empty.</summary>
        public IEnumerator PlayVanish()
        {
            group.interactable = false;
            group.blocksRaycasts = false;
            yield return Animate(FindepairBoard.VanishSeconds, _delta, t =>
            {
                float e = t * t; // ease-in
                transform.localScale = Vector3.one * (1f + 0.2f * e);
                group.alpha = 1f - e;
            });
            group.alpha = 0f;
            IsGone = true;
        }

        /// <summary>Idle hint: after <paramref name="delay"/> a glint sweeps across the face-down card.</summary>
        public IEnumerator PlayShimmer(float delay)
        {
            for (float t = 0; t < delay; t += _delta()) yield return null;
            if (IsUp || IsMatched || IsGone) yield break;
            var rt = shine.rectTransform;
            float w = Rect.rect.width;
            rt.sizeDelta = new Vector2(w * 0.28f, Rect.rect.height * 1.8f);
            shine.enabled = true;
            yield return Animate(ShimmerSeconds, _delta, t =>
            {
                float e = t * t * (3f - 2f * t); // smoothstep
                rt.anchorMin = rt.anchorMax = new Vector2(Mathf.Lerp(-0.4f, 1.4f, e), 0.5f);
                rt.anchoredPosition = Vector2.zero;
                var c = shine.color;
                c.a = 0.38f * Mathf.Sin(t * Mathf.PI); // fade in and out at the edges
                shine.color = c;
                shine.enabled = !IsUp; // hide at once if the card gets turned over mid-sweep
            });
            shine.enabled = false;
        }

        public const float ShimmerSeconds = 0.7f;

        void Refresh() => button.interactable = !IsUp && !IsMatched;
    }
}
