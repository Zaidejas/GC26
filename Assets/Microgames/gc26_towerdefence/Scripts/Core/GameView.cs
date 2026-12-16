using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// The part of the screen the game really draws into. Alone (or full screen) that is the whole screen; on the
    /// EhuOS desktop it is the game's window, which the shell sets as our camera's viewport. All layout asks this
    /// class instead of Screen: in a window Screen.width / height are still those of the whole screen.
    /// </summary>
    public static class GameView
    {
        static Camera _camera;

        /// <summary>The game camera tells about itself (FieldCameraFit).</summary>
        public static void Use(Camera camera) => _camera = camera;

        /// <summary>True in a desktop window: the shell decides the shape, the game must not turn the screen.</summary>
        public static bool InWindow => _camera != null && (_camera.rect.width < 0.999f || _camera.rect.height < 0.999f);

        /// <summary>The game's rectangle in screen pixels.</summary>
        public static Rect Area => InWindow ? _camera.pixelRect : new Rect(0f, 0f, Screen.width, Screen.height);

        public static Vector2Int Size
        {
            get
            {
                Rect area = Area;
                return new Vector2Int(Mathf.RoundToInt(area.width), Mathf.RoundToInt(area.height));
            }
        }

        public static bool IsPortrait
        {
            get
            {
                var size = Size;
                return size.y > size.x;
            }
        }

        /// <summary>The safe area (no notch, no rounded corners) in pixels from the game's own bottom-left corner.</summary>
        public static Rect SafeArea
        {
            get
            {
                Rect safe = Screen.safeArea;
                if (!InWindow) return safe;
                Rect area = Area;
                float xMin = Mathf.Max(safe.xMin, area.xMin), xMax = Mathf.Min(safe.xMax, area.xMax);
                float yMin = Mathf.Max(safe.yMin, area.yMin), yMax = Mathf.Min(safe.yMax, area.yMax);
                if (xMax <= xMin || yMax <= yMin) return new Rect(0f, 0f, area.width, area.height);
                return Rect.MinMaxRect(xMin - area.xMin, yMin - area.yMin, xMax - area.xMin, yMax - area.yMin);
            }
        }

        /// <summary>
        /// The camera for RectTransformUtility with this element: null on an overlay canvas, the canvas's camera
        /// when the shell has moved the canvas onto it.
        /// </summary>
        public static Camera UiCamera(Component element)
        {
            var canvas = element != null ? element.GetComponentInParent<Canvas>(true) : null;
            if (canvas == null) return null;
            canvas = canvas.rootCanvas;
            return canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        }
    }
}
