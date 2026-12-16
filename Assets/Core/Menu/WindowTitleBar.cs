using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GC26.Core.Menu
{
    /// <summary>Title bar of a <see cref="GameWindow"/>: drag moves the window, double-click maximizes it.</summary>
    public class WindowTitleBar : MonoBehaviour, IBeginDragHandler, IDragHandler, IPointerClickHandler
    {
        public GameWindow window;
        public Action<Vector2> onDrag;   // delta in canvas units
        public Action onDoubleClick;

        Canvas canvas;

        public void OnBeginDrag(PointerEventData e) => canvas = GetComponentInParent<Canvas>().rootCanvas;

        public void OnDrag(PointerEventData e)
        {
            if (!canvas) canvas = GetComponentInParent<Canvas>().rootCanvas;
            onDrag?.Invoke(e.delta / canvas.scaleFactor);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && e.clickCount == 2 && !e.dragging) onDoubleClick?.Invoke();
        }
    }
}
