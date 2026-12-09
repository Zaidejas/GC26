using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GC26.Core.Menu
{
    /// <summary>
    /// Raycaster of the desktop canvas. Inside the focused game's area it reports nothing, so the desktop and the
    /// windows under the game never catch its taps, and the game's own "is the pointer over UI?" checks stay false.
    /// </summary>
    public class DesktopRaycaster : GraphicRaycaster
    {
        /// <summary>Screen-pixel rectangle of the focused game, or empty.</summary>
        public Rect blocked;

        public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList)
        {
            if (blocked.width > 0 && blocked.Contains(eventData.position)) return;
            base.Raycast(eventData, resultAppendList);
        }
    }
}
