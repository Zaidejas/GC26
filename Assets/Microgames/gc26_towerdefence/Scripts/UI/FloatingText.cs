using TMPro;
using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// A short world-space text ("+5", "-1") that rises and fades, then goes back to the pool.
    /// Created and reused by GameFeel.
    /// </summary>
    public class FloatingText : MonoBehaviour
    {
        const float Rise = 0.7f; // tiles over the whole life

        TextMeshPro _text;
        PoolManager _pool;
        string _key;
        Vector3 _start;
        float _age;
        float _life;
        Color _color;

        public static FloatingText Create()
        {
            var go = new GameObject("FloatingText");
            var text = go.AddComponent<TextMeshPro>();
            TowerdefenceFont.Apply(text);
            text.alignment = TextAlignmentOptions.Center;
            text.fontStyle = FontStyles.Bold;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.fontSize = 4f;
            text.rectTransform.sizeDelta = new Vector2(3f, 1f);
            text.outlineWidth = 0.2f;
            text.outlineColor = new Color32(0, 0, 0, 200);
            text.GetComponent<MeshRenderer>().sortingOrder = 50;
            var ft = go.AddComponent<FloatingText>();
            ft._text = text;
            PixelLabel.Attach(text); // "+5" and "-1" in the drawn digits
            return ft;
        }

        public void Show(string text, Color color, Vector3 position, float seconds, PoolManager pool, string key)
        {
            _text.text = text;
            _color = color;
            _text.color = color;
            _start = position;
            transform.position = position;
            _age = 0f;
            _life = Mathf.Max(0.1f, seconds);
            _pool = pool;
            _key = key;
        }

        /// <summary>A long text near the edge moves sideways until all of it is seen.</summary>
        public void KeepOnScreen(Camera camera)
        {
            if (camera == null || !camera.orthographic) return;
            const float margin = 0.15f;
            float room = camera.orthographicSize * camera.aspect - _text.GetPreferredValues(_text.text).x / 2f - margin;
            float middle = camera.transform.position.x;
            _start.x = room > 0f ? Mathf.Clamp(_start.x, middle - room, middle + room) : middle;
            transform.position = _start;
        }

        void Update()
        {
            _age += Time.deltaTime;
            float k = _age / _life;
            if (k >= 1f)
            {
                if (_pool != null) _pool.Release(_key, gameObject);
                else Destroy(gameObject);
                return;
            }
            // Rise quickly at first, then slow down; fade during the second half.
            transform.position = _start + Vector3.up * Rise * (1f - (1f - k) * (1f - k));
            var c = _color;
            c.a = k < 0.5f ? 1f : 1f - (k - 0.5f) * 2f;
            _text.color = c;
        }
    }
}
