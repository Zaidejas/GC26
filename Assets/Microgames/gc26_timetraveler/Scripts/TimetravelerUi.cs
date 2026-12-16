using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GC26.Timetraveler
{
    /// <summary>
    /// Buttons for the greybox IMGUI screens that react through the Input System (Pointer.current),
    /// not through IMGUI's own mouse events. IMGUI clicks do not arrive reliably in the Device Simulator
    /// and on touch screens with "Input System only", which made the buttons dead.
    /// A button fires when a press starts and ends inside it. Call Update() from the screen's Update().
    /// </summary>
    public class TimetravelerUi
    {
        Vector2? _downAt;     // GUI coordinates (origin top-left)
        Vector2? _upAt;

        /// <summary>Read the pointer once per frame (before OnGUI).</summary>
        public void Update()
        {
            _upAt = null;
            var pointer = Pointer.current;
            if (pointer == null) return;
            var pos = ToGui(pointer.position.ReadValue());
            if (pointer.press.wasPressedThisFrame) _downAt = pos;
            if (pointer.press.wasReleasedThisFrame) _upAt = pos;
        }

        public static Vector2 ToGui(Vector2 inputSystemPosition) =>
            new Vector2(inputSystemPosition.x, Screen.height - inputSystemPosition.y);

        /// <summary>True if a pointer press that started this frame or earlier is inside the rect (GUI coordinates).</summary>
        public bool PressStartedIn(Rect rect) => _downAt.HasValue && rect.Contains(_downAt.Value);

        static Font GameFont => Resources.Load<Font>(TimetravelerGame.Id + "/" + TimetravelerGame.Id + "_font");

        /// <summary>The start of every text style: the game's own typeface (Unity's one if the file is missing).</summary>
        public static GUIStyle Label => new GUIStyle(GUI.skin.label) { font = GameFont };

        /// <summary>The game's button look (slot ui_button), or Unity's plain one without the art.</summary>
        public static GUIStyle ButtonStyle(int fontSize = 0)
        {
            var style = new GUIStyle(GUI.skin.button) { font = GameFont, fontSize = fontSize };
            var up = TimetravelerArt.Texture(TimetravelerArt.UiButton);
            if (up == null) return style;
            foreach (var state in new[] { style.normal, style.hover, style.active, style.focused })
            {
                state.background = up;
                state.scaledBackgrounds = Array.Empty<Texture2D>();
                state.textColor = Color.white;
            }
            style.active.background = TimetravelerArt.Texture(TimetravelerArt.UiButton + "_down") ?? up;
            style.border = new RectOffset(15, 15, 15, 15);
            return style;
        }

        /// <summary>A slot's picture on the screen, or a plain square in <paramref name="fallback"/> colour.</summary>
        public static void Icon(Rect r, string slot, Color fallback, bool lit = true)
        {
            var art = TimetravelerArt.Texture(slot);
            var old = GUI.color;
            GUI.color = !lit ? new Color(0.25f, 0.25f, 0.28f, 0.75f) : art != null ? Color.white : fallback;
            GUI.DrawTexture(r, art != null ? art : Texture2D.whiteTexture, ScaleMode.ScaleToFit);
            GUI.color = old;
        }

        /// <summary>Draws a button and returns true once when it is tapped/clicked.</summary>
        public bool Button(Rect rect, string text, GUIStyle style, bool enabled = true)
        {
            var wasEnabled = GUI.enabled;
            enabled = enabled && wasEnabled;
            GUI.enabled = enabled;
            GUI.Box(rect, text, style);
            GUI.enabled = wasEnabled;

            // Decide once per frame, on the repaint pass.
            if (!enabled || Event.current.type != EventType.Repaint || !_upAt.HasValue || !_downAt.HasValue) return false;
            if (!rect.Contains(_upAt.Value) || !rect.Contains(_downAt.Value)) return false;
            _upAt = null;   // one button per tap
            _downAt = null;
            return true;
        }
    }
}
