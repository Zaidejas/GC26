using UnityEngine;

namespace GC26._2048
{
    /// <summary>
    /// Keeps the game in a fixed 9:16 frame (1080×1920 units) inside the safe area:
    /// bars above and below on taller phones, centred frame on tablets and desktops.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class CheeseFrame : MonoBehaviour
    {
        public const float Width = 1080f;
        public const float Height = 1920f;

        RectTransform safe;
        Rect lastSafe;
        Vector2Int lastScreen;
        Vector2 lastSize;

        public void Init(RectTransform safeArea)
        {
            safe = safeArea;
            var rt = (RectTransform)transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(Width, Height);
            rt.anchoredPosition = Vector2.zero;
            Refresh();
        }

        void LateUpdate() => Refresh();

        void Refresh()
        {
            if (safe == null) return;
            // Both can change on their own (Device Simulator, rotation, a resized window): the safe area is in screen
            // pixels, so the anchors are stale when either one changed. Clamped, so a safe area that does not match
            // the screen for a frame cannot push the game off the screen.
            var area = Screen.safeArea;
            var screen = new Vector2Int(Screen.width, Screen.height);
            if ((area != lastSafe || screen != lastScreen) && screen.x > 0 && screen.y > 0)
            {
                lastSafe = area;
                lastScreen = screen;
                var min = new Vector2(area.xMin / screen.x, area.yMin / screen.y);
                var max = new Vector2(area.xMax / screen.x, area.yMax / screen.y);
                safe.anchorMin = new Vector2(Mathf.Clamp01(min.x), Mathf.Clamp01(min.y));
                safe.anchorMax = new Vector2(Mathf.Clamp01(max.x), Mathf.Clamp01(max.y));
                safe.offsetMin = safe.offsetMax = Vector2.zero;
            }

            var size = safe.rect.size;
            if (size == lastSize || size.x <= 0 || size.y <= 0) return;
            lastSize = size;
            float scale = Mathf.Min(size.x / Width, size.y / Height);
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
