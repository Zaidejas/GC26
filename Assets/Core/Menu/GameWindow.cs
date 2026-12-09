using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GC26.Core.Menu
{
    /// <summary>
    /// A game window on the desktop: title bar (drag to move, double-click to maximize), minimize / maximize /
    /// close buttons, and the game area, where the game's camera draws. A window out of focus shows a still
    /// frame of the game (snapshot). Pressing anywhere on the window focuses it.
    /// </summary>
    public class GameWindow : MonoBehaviour, IPointerDownHandler
    {
        public RectTransform gameArea;
        public RawImage snapshot;
        public Text loading;
        public Text title;
        public RectTransform titleBar;
        public RectTransform maximizeButton;
        public Action onFocus;
        public string mode;          // DisplaySettings: window / landscape / fullscreen
        public Vector2 areaSize;     // game area of the normal (not maximized) window

        public bool Maximized { get; set; }
        public Vector2 NormalPosition { get; set; }
        public RectTransform Rect => (RectTransform)transform;

        public void OnPointerDown(PointerEventData e) => onFocus?.Invoke();

        /// <summary>The title fades on a window out of focus, as in Windows 11.</summary>
        public void SetFocused(bool focused)
        {
            if (title) title.color = focused ? DesktopArt.Text : DesktopArt.TextTertiary;
        }

        public void ShowSnapshot(Texture2D tex)
        {
            ClearSnapshot();
            if (!tex) return;
            snapshot.texture = tex;
            snapshot.enabled = true;
        }

        public void ClearSnapshot()
        {
            if (snapshot.texture) Destroy(snapshot.texture);
            snapshot.texture = null;
            snapshot.enabled = false;
        }

        void OnDestroy()
        {
            if (snapshot && snapshot.texture) Destroy(snapshot.texture);
        }
    }
}
