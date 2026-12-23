using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GC26._2048Classic
{
    /// <summary>
    /// Swipe / mouse drag through the UI EventSystem (TDD 7.2): Input2048 adds it to the game canvas at runtime.
    /// Drags that start anywhere on the canvas bubble up here, so a swipe uses the same touch path as the buttons
    /// (InputSystemUIInputModule), which works on every phone. A drag that starts on a button is not a swipe.
    /// One move per drag, as soon as it is long enough.
    /// </summary>
    public sealed class SwipeArea2048 : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Input2048 Owner { get; set; }

        bool _swiping;

        public void OnBeginDrag(PointerEventData e)
        {
            var start = e.pointerPressRaycast.gameObject;
            _swiping = start == null || start.GetComponentInParent<Selectable>() == null;
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!_swiping || Owner == null) return;
            if (Owner.TrySwipe(e.position - e.pressPosition)) _swiping = false;
        }

        public void OnEndDrag(PointerEventData e) => _swiping = false;
    }
}
