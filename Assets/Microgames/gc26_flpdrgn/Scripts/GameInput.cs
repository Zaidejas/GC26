using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace GC26.Flpdrgn
{
    // Одно место, где игра узнаёт: «был ли тап в этом кадре?»
    // Работает с мышью (в редакторе и на ПК), с пальцами (на телефоне), пером и пробелом.
    //
    // Тапы ловятся событиями, а не опросом «нажато ли сейчас»: так не теряются
    // быстрые клики (нажал и отпустил внутри одного кадра), второй палец, пока первый
    // ещё на экране, и нажатия на устройстве, которое не было «текущим».
    // Включает и выключает ввод FlpdrgnGame: свёрнутое окно EhuOS и выгруженная сцена тапов не копят.
    public static class GameInput
    {
        // Кнопки интерфейса: тап по ним — это нажатие кнопки, а не взмах дракона.
        public static readonly List<RectTransform> uiButtons = new List<RectTransform>();

        static InputAction tapAction;
        static Camera gameCamera; // в оболочке GC26 игра рисуется в окно: тапы мимо окна не считаются
        static int pendingTaps;   // сколько тапов пришло с прошлого кадра

        // Высота картинки игры в пикселях (в окне EhuOS это высота окна, а не экрана).
        public static float ViewHeight => gameCamera != null ? gameCamera.pixelHeight : Screen.height;

        public static void Enable(Camera camera)
        {
            gameCamera = camera;
            pendingTaps = 0;
            if (tapAction == null)
            {
                // PassThrough: срабатывает на каждое нажатие каждого пальца, а не один раз на «зажатую» кнопку.
                tapAction = new InputAction("gc26_flpdrgn_Tap", InputActionType.PassThrough);
                tapAction.AddBinding("<Mouse>/leftButton");
                tapAction.AddBinding("<Pen>/tip");
                tapAction.AddBinding("<Touchscreen>/touch*/press");
                tapAction.AddBinding("<Keyboard>/space");
                tapAction.performed += OnTap;
            }
            tapAction.Enable();
        }

        public static void Disable()
        {
            tapAction?.Disable();
            pendingTaps = 0;
            gameCamera = null;
            // uiButtons не чистим: после разморозки окна интерфейс тот же. Список обновляет UIManager при постройке.
        }

        static void OnTap(InputAction.CallbackContext context)
        {
            if (!context.ReadValueAsButton()) return; // это отпускание, а не нажатие

            if (context.control.device is Pointer pointer)
            {
                Vector2 position = context.control.parent is TouchControl touch
                    ? touch.position.ReadValue()
                    : pointer.position.ReadValue();
                if (!InsideGame(position) || IsOverButton(position)) return;
            }
            pendingTaps++;
        }

        static bool InsideGame(Vector2 position) =>
            gameCamera != null ? gameCamera.pixelRect.Contains(position)
                : position.x >= 0 && position.y >= 0 && position.x <= Screen.width && position.y <= Screen.height;

        // Несколько тапов в одном кадре дают один взмах; тапы в разных кадрах не теряются.
        public static bool TapThisFrame()
        {
            bool tapped = pendingTaps > 0;
            pendingTaps = 0;
            return tapped;
        }

        public static bool IsOverButton(Vector2 screenPosition)
        {
            foreach (RectTransform button in uiButtons)
            {
                if (button == null || !button.gameObject.activeInHierarchy) continue;
                // В окне EhuOS холст рисуется камерой игры, а не поверх экрана: попадание считаем через неё.
                Canvas canvas = button.GetComponentInParent<Canvas>().rootCanvas;
                Camera eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                if (RectTransformUtility.RectangleContainsScreenPoint(button, screenPosition, eventCamera))
                    return true;
            }
            return false;
        }
    }
}
