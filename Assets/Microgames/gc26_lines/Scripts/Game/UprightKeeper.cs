using System;
using UnityEngine;

namespace GC26.Lines.Game
{
    /// <summary>
    /// Watches that a phone's screen really is upright while the game is open. Asking once isn't always enough: the EhuOS
    /// desktop has just turned the screen sideways, and a lost request would leave the game sideways until it is closed.
    /// If the screen stays wider than tall for a moment, it asks again, a few times at most
    /// (in a split screen the window can be wide for good, and asking changes nothing).
    /// </summary>
    public class UprightKeeper
    {
        /// <summary>A normal turn takes well under a second; only a longer wait counts as a lost request.</summary>
        public const float Patience = 1.5f;
        public const int MaxTries = 6;

        readonly Action<ScreenOrientation> ask;
        float sidewaysFor;
        int tries;
        bool finishFlip;

        public UprightKeeper(Action<ScreenOrientation> ask) => this.ask = ask;

        /// <summary>Call every frame with the screen's size.</summary>
        public void Tick(float deltaTime, int width, int height)
        {
            if (finishFlip)
            {
                finishFlip = false;
                ask(ScreenOrientation.Portrait);
                return;
            }
            if (width <= height) { sidewaysFor = 0; tries = 0; return; }
            if (tries >= MaxTries) return;
            sidewaysFor += deltaTime;
            if (sidewaysFor < Patience) return;
            sidewaysFor = 0;
            tries++;
            // Every second try goes through sideways for one frame: a phone that believes it is already upright
            // may ignore the same request again, but not a changed one.
            finishFlip = tries % 2 == 0;
            ask(finishFlip ? ScreenOrientation.LandscapeLeft : ScreenOrientation.Portrait);
        }
    }
}
