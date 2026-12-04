using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace GC26._2048Nastya
{
    /// <summary>
    /// The assembled rune over the whole screen: the screen dims, the three strokes fly in one by one and join,
    /// the big rune glows and pulses, then everything fades. Made in code at start, so the scene needs no rebuild.
    /// Blocks clicks while it plays. Only displays; Game2048Nastya decides what happens after.
    /// </summary>
    public sealed class RuneFx2048 : MonoBehaviour
    {
        const float DimTime = 0.3f, StrokeTime = 0.4f, GlowTime = 1.4f, FadeTime = 0.4f;

        CanvasGroup _group;
        RectTransform _rune;
        Image[] _strokes, _halos;
        Coroutine _play;
        Action _onDone;
        int _which;
        Color _ink;

        public bool IsPlaying => _play != null;

        public static RuneFx2048 Create(Transform parent)
        {
            var go = new GameObject("gc26_2048_nastya_RuneFx", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = new Color(0.04f, 0.02f, 0.1f, 0.85f); // also blocks clicks to the board
            var fx = go.AddComponent<RuneFx2048>();
            fx._group = go.GetComponent<CanvasGroup>();

            fx._rune = new GameObject("Rune", typeof(RectTransform)).GetComponent<RectTransform>();
            fx._rune.SetParent(rect, false);
            fx._halos = new Image[3];
            fx._strokes = new Image[3];
            for (int i = 0; i < 3; i++) fx._halos[i] = fx.Stroke("Halo" + i, Color.clear);
            for (int i = 0; i < 3; i++) fx._strokes[i] = fx.Stroke("Stroke" + i, Color.white);
            go.SetActive(false);
            return fx;
        }

        Image Stroke(string name, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(_rune, false);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>
        /// Plays once for rune <paramref name="rune"/> (0 = completion, 1 = transformation, 2 = movement);
        /// <paramref name="onDone"/> runs at the end (not if the game closes meanwhile).
        /// </summary>
        public void Play(int rune, Action onDone)
        {
            Stop();
            _onDone = onDone;
            _which = rune;
            _ink = TileView2048.RuneInk[rune];
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            _play = StartCoroutine(PlayRoutine());
        }

        IEnumerator PlayRoutine()
        {
            var area = ((RectTransform)transform).rect;
            float side = Mathf.Min(area.width, area.height) * 0.6f;
            for (int i = 0; i < 3; i++)
            {
                TileView2048.PlaceStroke(_strokes[i].rectTransform, _which, i, side);
                TileView2048.PlaceStroke(_halos[i].rectTransform, _which, i, side);
                _halos[i].color = new Color(_ink.r, _ink.g, _ink.b, 0.35f);
                _halos[i].rectTransform.sizeDelta = Vector2.Scale(_halos[i].rectTransform.sizeDelta, new Vector2(3f, 1.15f));
                _strokes[i].color = Color.white;
                _strokes[i].enabled = _halos[i].enabled = false;
            }
            _rune.localScale = Vector3.one;
            _group.alpha = 0f;

            for (float t = 0f; t < DimTime; t += Time.unscaledDeltaTime)
            {
                _group.alpha = t / DimTime;
                yield return null;
            }
            _group.alpha = 1f;

            // The parts arrive in the order they appeared in the game, each from its own side.
            var from = new[] { new Vector2(0f, -1.2f), new Vector2(-1.2f, 1f), new Vector2(1.2f, -1f) };
            for (int i = 0; i < 3; i++)
            {
                var stroke = _strokes[i].rectTransform;
                var halo = _halos[i].rectTransform;
                var home = stroke.anchoredPosition;
                _strokes[i].enabled = _halos[i].enabled = true;
                for (float t = 0f; ; t += Time.unscaledDeltaTime)
                {
                    float k = Tween2048.EaseOut(Tween2048.Progress(t, StrokeTime));
                    stroke.anchoredPosition = halo.anchoredPosition = Vector2.LerpUnclamped(home + from[i] * side, home, k);
                    SetAlpha(i, k);
                    if (k >= 1f) break;
                    yield return null;
                }
            }

            // The whole rune glows and breathes.
            for (float t = 0f; t < GlowTime; t += Time.unscaledDeltaTime)
            {
                float pulse = 0.5f - 0.5f * Mathf.Cos(t / GlowTime * 4f * Mathf.PI);
                _rune.localScale = Vector3.one * (1f + 0.08f * pulse);
                for (int i = 0; i < 3; i++)
                {
                    _halos[i].color = new Color(_ink.r, _ink.g, _ink.b, 0.3f + 0.5f * pulse);
                    _strokes[i].color = Color.Lerp(Color.white, _ink, pulse);
                }
                yield return null;
            }

            for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime)
            {
                _group.alpha = 1f - t / FadeTime;
                _rune.localScale = Vector3.one * (1f + 0.3f * t / FadeTime);
                yield return null;
            }

            var done = _onDone;
            Stop();
            done?.Invoke();
        }

        void SetAlpha(int i, float a)
        {
            var c = _strokes[i].color; c.a = a; _strokes[i].color = c;
            var h = _halos[i].color; h.a = 0.35f * a; _halos[i].color = h;
        }

        void Stop()
        {
            if (_play != null) StopCoroutine(_play);
            _play = null;
            _onDone = null;
            gameObject.SetActive(false);
        }

        void OnDisable()
        {
            _play = null; // coroutines die with the object
            _onDone = null;
        }
    }
}
