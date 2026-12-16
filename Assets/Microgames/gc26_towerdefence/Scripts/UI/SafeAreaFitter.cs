using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// Keeps a RectTransform inside the screen's safe area (no notch, rounded corners or gesture bar),
    /// and follows it when the screen turns. Put it on a full-screen child of a Screen Space Overlay canvas
    /// and place buttons and text under it; backgrounds can stay full screen outside it.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        RectTransform _rect;
        Rect _appliedSafe;
        Vector2Int _appliedScreen;

        /// <summary>A new child of `parent` that always covers the safe area.</summary>
        public static RectTransform Create(Transform parent, string name = "SafeArea")
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<SafeAreaFitter>().Apply(force: true);
            return (RectTransform)go.transform;
        }

        void OnEnable() => Apply(force: true);

        void Update() => Apply(force: false);

        void Apply(bool force)
        {
            if (_rect == null) _rect = (RectTransform)transform;
            var screen = GameView.Size;
            Rect safe = GameView.SafeArea;
            if (screen.x <= 0 || screen.y <= 0) return;
            if (!force && safe == _appliedSafe && screen == _appliedScreen) return;
            _appliedSafe = safe;
            _appliedScreen = screen;

            _rect.anchorMin = new Vector2(safe.xMin / screen.x, safe.yMin / screen.y);
            _rect.anchorMax = new Vector2(safe.xMax / screen.x, safe.yMax / screen.y);
            _rect.offsetMin = _rect.offsetMax = Vector2.zero;
        }

        /// <summary>The safe area as 0..1 parts of the screen (x, y, width, height).</summary>
        public static Rect Normalized
        {
            get
            {
                var size = GameView.Size;
                float w = Mathf.Max(1, size.x), h = Mathf.Max(1, size.y);
                Rect s = GameView.SafeArea;
                return new Rect(s.x / w, s.y / h, s.width / w, s.height / h);
            }
        }
    }
}
