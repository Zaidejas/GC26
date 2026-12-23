using System;
using GC26.Core;
using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// Entry point of Last Bastion: the only IMicrogame in gc26_towerdefence_Main.
    /// The shell calls Begin(exit); opened on its own, the scene starts itself for testing.
    /// Other systems (LevelFlow, WaveSpawner, HUD) subscribe to Started instead of using Start().
    /// </summary>
    public class TowerdefenceGame : MonoBehaviour, IMicrogame
    {
        public const string Id = "gc26_towerdefence";

        /// <summary>Game version shown in the main menu and the pause menu. Raise it with every delivered build.</summary>
        public const string Version = "0.6.0";

        /// <summary>Raised once, when the game begins (from the shell or the standalone test start).</summary>
        public event Action Started;

        public bool IsStarted => _started;

        [Tooltip("Font for every text of the game (Fonts/Monogram). Empty = the TextMesh Pro default.")]
        [SerializeField] Font textFont;
        public Font TextFont => textFont;
        [Tooltip("Letters of the font drawn this many times larger than the size each text asks for: monogram's " +
                 "capitals are small for their size, 1.5 makes them as tall as the drawn digits.")]
        [SerializeField, Min(0.1f)] float textFontScale = 1.5f;
        public float TextFontScale => textFontScale;
        [Tooltip("Drawn digits and signs for every number of the game (Art/Own/16px/Digits, see PixelFont). " +
                 "Empty = numbers stay in the font.")]
        [SerializeField] Texture2D digitSheet;
        public Texture2D DigitSheet => digitSheet;
        [Tooltip("Backs of the cards (Art/Own/16px/Cards, see CardSkin): towers, enemies, bonuses, map, other. " +
                 "Empty = the grey button frame.")]
        [SerializeField] Texture2D cardSheet;
        public Texture2D CardSheet => cardSheet;

        Action<int> _exit;
        bool _started;

        public void Begin(Action<int> exit)
        {
            if (_started)
            {
                Debug.LogWarning($"[{Id}] Begin called twice, ignored");
                return;
            }

            _started = true;
            _exit = exit;
            Started?.Invoke();
        }

        void Start()
        {
            // Scene opened on its own (no shell): run for testing.
            if (!_started && !MicrogameRunner.IsRunning)
                Begin(score => Debug.Log($"[{Id}] exit, score = {score}"));
        }

        /// <summary>The Lobby buttons: hands the score to the shell, once. Won levels are saved as they are won.</summary>
        public void ExitToMenu(int score)
        {
            var exit = _exit;
            if (MicrogameRunner.IsRunning) _exit = null; // alone the scene stays, so the button keeps working
            exit?.Invoke(score);
        }

        void OnDisable()
        {
            // Rule 6: pause and the 1x/2x toggle change Time.timeScale; give the shell a clean value back.
            Time.timeScale = 1f;
        }
    }
}
