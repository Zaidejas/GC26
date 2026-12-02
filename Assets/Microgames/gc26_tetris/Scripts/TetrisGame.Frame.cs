using GC26.Tetris.Logic;
using UnityEngine;

namespace GC26.Tetris
{
    /// <summary>
    /// Block Drop is a phone game, so it always looks like one. On a window wider than a phone (a PC monitor, the
    /// editor's Full HD Game view) the camera draws only a 9:16 strip in the middle, like a phone screen, and the
    /// sides are painted dark. The keyboard and mouse still work there; a real phone simply fills its screen.
    /// -wideLayout brings back the old wide layout with side panels.
    /// </summary>
    public sealed partial class TetrisGame
    {
        const float PhoneAspect = 9f / 16f;
        // A screen at most this wide for its height is narrow enough to use whole.
        const float NarrowEnough = 0.62f;

        static readonly Color FrameSide = new Color(0.035f, 0.03f, 0.05f, 1f);

        float viewFraction = 1f;

        static bool WideLayoutWanted
        {
            get { return System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-wideLayout") >= 0; }
        }

        /// <summary>Width in pixels of the part of the screen the game uses.</summary>
        int ViewWidth
        {
            get { return Mathf.Max(1, Mathf.RoundToInt(Screen.width * viewFraction)); }
        }

        /// <summary>Pixels from the screen's left edge to the game's strip.</summary>
        float ViewLeft
        {
            get { return (Screen.width - ViewWidth) / 2f; }
        }

        /// <summary>Works out the phone-shaped strip for this window and points the camera at it.</summary>
        void UpdatePhoneFrame()
        {
            float width = Mathf.Max(1, Screen.width), height = Mathf.Max(1, Screen.height);
            viewFraction = !WideLayoutWanted && width > height * NarrowEnough ? height * PhoneAspect / width : 1f;
            if (mainCamera != null)
                mainCamera.rect = new Rect((1f - viewFraction) / 2f, 0f, viewFraction, 1f);
        }

        void OnGUI()
        {
            DrawGui();
            DrawPhoneFrameSides();
        }

        /// <summary>Paints the space beside the phone strip, last, so nothing spills onto it.</summary>
        void DrawPhoneFrameSides()
        {
            if (viewFraction >= 0.999f || Event.current.type != EventType.Repaint)
                return;
            float left = ViewLeft, right = left + ViewWidth;
            GUI.color = FrameSide;
            GUI.DrawTexture(new Rect(0f, 0f, Mathf.Ceil(left), Screen.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(Mathf.Floor(right), 0f, Screen.width - Mathf.Floor(right), Screen.height), Texture2D.whiteTexture);
            // A thin edge in the theme's accent marks where the phone screen ends.
            Color accent = view != null ? view.AccentColor : Color.gray;
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.35f);
            GUI.DrawTexture(new Rect(Mathf.Ceil(left) - 2f, 0f, 2f, Screen.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(Mathf.Floor(right), 0f, 2f, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
