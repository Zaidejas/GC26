using UnityEngine;
using UnityEngine.InputSystem;

namespace GC26.Subwaysurfers
{
    // Клавиатура + свайпы мышью или пальцем (Input System).
    public class InputReader
    {
        const float SwipeMin = 50f;
        const float DoubleTapTime = 0.3f;

        public int Lane;   // -1 влево, +1 вправо, 0 — нет
        public bool Jump, Slide, Dash, Confirm;
        public bool KeyConfirm;   // только Enter: клик по кнопке меню не должен запускать забег
        public bool Back;         // Esc, на Android — «Назад»
        public bool Restart, Mute;   // R и M

        Vector2 pressPos;
        bool pressed;
        float lastTapTime = -1f;

        public void Poll()
        {
            Lane = 0;
            Jump = Slide = Dash = Confirm = KeyConfirm = Back = Restart = Mute = false;

            Keyboard kb = Keyboard.current;   // на телефоне клавиатуры может не быть; Back на Android приходит как Escape
            if (kb != null)
            {
                Back = kb.escapeKey.wasPressedThisFrame;
                if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) Lane = -1;
                if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) Lane = 1;
                Jump = kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
                Slide = kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame;
                Dash = kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame;
                Confirm = KeyConfirm = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
                Restart = kb.rKey.wasPressedThisFrame;
                Mute = kb.mKey.wasPressedThisFrame;
            }

            Pointer pointer = Pointer.current;
            if (pointer == null) return;
            Vector2 position = pointer.position.ReadValue();
            if (pointer.press.wasPressedThisFrame)
            {
                pressed = true;
                pressPos = position;
            }
            if (!pressed) return;

            // Свайп срабатывает сразу, как палец прошёл порог, — не дожидаясь отпускания
            Vector2 delta = position - pressPos;
            if (delta.magnitude >= SwipeMin)
            {
                pressed = false;
                if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y)) Lane = delta.x > 0 ? 1 : -1;
                else if (delta.y > 0) Jump = true;
                else Slide = true;
            }
            else if (pointer.press.wasReleasedThisFrame)
            {
                pressed = false;
                Confirm = true;
                if (Time.unscaledTime - lastTapTime < DoubleTapTime) Dash = true;
                lastTapTime = Time.unscaledTime;
            }
        }
    }
}
