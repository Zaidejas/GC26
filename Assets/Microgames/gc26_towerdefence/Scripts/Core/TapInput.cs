using UnityEngine;
using UnityEngine.InputSystem;
using EnhancedTouch = UnityEngine.InputSystem.EnhancedTouch;

namespace GC26.Towerdefence
{
    /// <summary>
    /// A new tap this frame, by finger or mouse. Each finger is looked at on its own: Pointer.current.press follows
    /// only the first finger, and when its release is lost (quick taps in the Device Simulator, a palm on a phone)
    /// it stays "pressed" and no tap ever counts again until a restart.
    /// </summary>
    public static class TapInput
    {
        static int _frame = -1;
        static bool _tapped;
        static Vector2 _at;

        /// <summary>True on the frame a finger touches down or the left mouse button is pressed; `screen` is where.</summary>
        public static bool Began(out Vector2 screen)
        {
            if (_frame != Time.frameCount)
            {
                _frame = Time.frameCount;
                _tapped = Find(out _at);
            }
            screen = _at;
            return _tapped;
        }

        static bool Find(out Vector2 at)
        {
            if (!EnhancedTouch.EnhancedTouchSupport.enabled) EnhancedTouch.EnhancedTouchSupport.Enable();
            // A finger that touched down and lifted within one frame is still listed, with began set.
            foreach (var touch in EnhancedTouch.Touch.activeTouches)
                if (touch.began)
                {
                    at = touch.screenPosition;
                    return true;
                }
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                at = mouse.position.ReadValue();
                return true;
            }
            at = default;
            return false;
        }
    }
}
