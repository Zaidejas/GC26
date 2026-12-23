using UnityEngine;
using UnityEngine.UI;

namespace GC26._2048Classic
{
    /// <summary>Which colour of the theme a UI element takes (see <see cref="Theme2048.ColorFor"/>).</summary>
    public enum ThemeColor2048
    {
        Background,
        Board,
        Button,
        Text,
        MutedText,
        MenuNewGame,
        MenuNewGameText,
        MenuContinue,
        MenuContinueText,
        MenuTutorial,
        MenuTutorialText,
    }

    /// <summary>
    /// Marks a Graphic with its theme colour, so a theme chosen in the Themes screen can recolour the whole
    /// interface at once (<see cref="Recolor"/>). Set by ColoursBuilder2048; tiles and cells are drawn by
    /// BoardView2048 instead.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class ThemeColorTag2048 : MonoBehaviour
    {
        public ThemeColor2048 role;

        /// <summary>Takes the theme's colour, keeping the current alpha (a dimmed Undo icon stays dimmed).</summary>
        public void Recolor(Theme2048 theme)
        {
            var graphic = GetComponent<Graphic>();
            var c = theme.ColorFor(role);
            c.a = graphic.color.a;
            graphic.color = c;
        }
    }
}
