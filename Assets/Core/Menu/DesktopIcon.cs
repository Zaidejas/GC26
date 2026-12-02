using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GC26.Core.Menu
{
    /// <summary>
    /// A game icon on the desktop. Tap selects, a second tap within <see cref="DoubleTapTime"/> opens the game,
    /// holding the icon (or a right click) opens the "About" window.
    /// </summary>
    public class DesktopIcon : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        const float DoubleTapTime = 0.45f;
        const float HoldTime = 0.6f;

        public Image highlight;
        public Action<DesktopIcon> onSelect, onOpen, onAbout;

        bool selected, hover, pressed, held;
        float pressTime, lastTap = -10f;

        public void SetSelected(bool value)
        {
            selected = value;
            if (!value) lastTap = -10f;
            Refresh();
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            pressed = true;
            held = false;
            pressTime = Time.unscaledTime;
            onSelect?.Invoke(this);
        }

        public void OnPointerUp(PointerEventData e) => pressed = false;

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Right)
            {
                onSelect?.Invoke(this);
                onAbout?.Invoke(this);
                return;
            }
            if (e.button != PointerEventData.InputButton.Left || held) return;

            var now = Time.unscaledTime;
            if (e.clickCount >= 2 || now - lastTap <= DoubleTapTime)
            {
                lastTap = -10f;
                onOpen?.Invoke(this);
            }
            else lastTap = now;
        }

        public void OnPointerEnter(PointerEventData e) { hover = true; Refresh(); }

        public void OnPointerExit(PointerEventData e) { hover = false; pressed = false; Refresh(); }

        void Update()
        {
            if (!pressed || held || Time.unscaledTime - pressTime < HoldTime) return;
            held = true;
            pressed = false;
            onAbout?.Invoke(this);
        }

        void OnDisable()
        {
            pressed = hover = false;
            Refresh();
        }

        void Refresh()
        {
            if (!highlight) return;
            // Windows 11 desktop: a light blue veil when selected, a faint white one under the pointer
            highlight.color = selected ? new Color(0.6f, 0.8f, 1f, 0.28f) : new Color(1, 1, 1, hover ? 0.1f : 0f);
        }
    }
}
