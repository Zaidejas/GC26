using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GC26.Bomber
{
    // Scrolling of long panels (workshop, armory, glossary...): drag with a finger or the mouse (with inertia),
    // mouse wheel, keys (↑/↓, W/S, PageUp/PageDown, Home/End) and a scrollbar that shows there is more below.
    public sealed partial class BomberPhoneUI
    {
        Image _scrollThumb; float _pVel, _pLastY;

        void BuildScroll()
        {
            _scrollThumb = Img("ScrollThumb", _panel, _ctx.Art.UiWhite, new Color(0.5f, 0.89f, 1f, 0.6f)); _scrollThumb.enabled = false;
        }

        void ScrollPanelBy(float d)
        {
            float before = _pScroll;
            _pScroll = Mathf.Clamp(_pScroll + d, 0f, _pScrollMax);
            if (!Mathf.Approximately(before, _pScroll)) LayoutRows();
        }

        void LayoutScrollThumb()
        {
            bool on = _pScrollMax > 1f && _panelKind != null; _scrollThumb.enabled = on; if (!on) return;
            float h = _rowsRect.height, th = Mathf.Max(48f, h * h / (h + _pScrollMax));
            Place(_scrollThumb.rectTransform, _rowsRect.xMax + 5f, _rowsRect.y + (h - th) * (_pScroll / _pScrollMax), 6f, th);
        }

        /// <summary>Per frame while a panel is open: inertia after a drag, mouse wheel and keyboard scrolling.</summary>
        void UpdatePanelScroll(Mouse mouse, Keyboard kb)
        {
            if (_panelKind == null || _pScrollMax <= 0f) { _pVel = 0f; return; }
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (_pDragId == int.MinValue && Mathf.Abs(_pVel) > 5f)
            {
                ScrollPanelBy(_pVel * dt); _pVel *= Mathf.Exp(-4.5f * dt);
                if (_pScroll <= 0f || _pScroll >= _pScrollMax) _pVel = 0f;
            }
            if (mouse != null)
            {
                float wy = mouse.scroll.ReadValue().y;   // Windows: 120 per notch, other platforms: ~1
                if (Mathf.Abs(wy) > 0.01f) { _pVel = 0f; ScrollPanelBy(-Mathf.Sign(wy) * Mathf.Clamp(Mathf.Abs(wy) / 120f, 1f, 3f) * 110f); }
            }
            if (kb != null)
            {
                float dir = 0f;
                if (kb.downArrowKey.isPressed || kb.sKey.isPressed) dir += 1f;
                if (kb.upArrowKey.isPressed || kb.wKey.isPressed) dir -= 1f;
                if (dir != 0f) { _pVel = 0f; ScrollPanelBy(dir * 700f * dt); }
                float page = Mathf.Max(80f, _rowsRect.height - 60f);
                if (kb.pageDownKey.wasPressedThisFrame) ScrollPanelBy(page);
                if (kb.pageUpKey.wasPressedThisFrame) ScrollPanelBy(-page);
                if (kb.homeKey.wasPressedThisFrame) ScrollPanelBy(-_pScrollMax);
                if (kb.endKey.wasPressedThisFrame) ScrollPanelBy(_pScrollMax);
            }
        }

        /// <summary>Drag-to-scroll: starts after 8 px, follows the finger 1:1, keeps the release speed as inertia.</summary>
        void PanelDrag(Vector2 p, bool began)
        {
            float dt = Mathf.Max(Time.unscaledDeltaTime, 0.001f);
            if (began)
            {
                bool wasMoving = Mathf.Abs(_pVel) > 200f;   // a touch on a moving list only stops it
                _pVel = 0f; _pDragStart = p; _pScroll0 = _pScroll; _pLastY = p.y; _pDragged = wasMoving; return;
            }
            if (!_pDragged && Mathf.Abs(p.y - _pDragStart.y) > 8f) { _pDragged = true; _pDragStart = p; _pScroll0 = _pScroll; }
            if (_pDragged && _pScrollMax > 0f)
            {
                _pScroll = Mathf.Clamp(_pScroll0 - (p.y - _pDragStart.y), 0f, _pScrollMax); LayoutRows();
                _pVel = Mathf.Lerp(_pVel, (_pLastY - p.y) / dt, 0.5f);
            }
            _pLastY = p.y;
        }
    }
}
