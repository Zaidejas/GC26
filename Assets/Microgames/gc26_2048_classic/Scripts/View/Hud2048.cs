using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GC26._2048Classic
{
    /// <summary>
    /// One row at the top: score, best and the Undo, New game and Pause icon buttons; the Exit icon button in the
    /// bottom-left corner; the sound on/off icon button in the bottom-right corner; and the "Are you sure?" dialog.
    /// </summary>
    public sealed class Hud2048 : MonoBehaviour
    {
        [SerializeField] TMP_Text scoreText;
        [SerializeField] TMP_Text bestText;
        [SerializeField] Button pauseButton;
        [SerializeField] Button newGameButton;
        [SerializeField] Button undoButton;
        [Tooltip("The back arrow on the Undo button; dimmed when there is nothing to undo")]
        [SerializeField] Graphic undoIcon;
        [Tooltip("The door in the bottom-left corner: back to the menu (asks first)")]
        [SerializeField] Button exitButton;
        [Tooltip("The headphones in the bottom-right corner: sound effects on/off")]
        [SerializeField] Button soundButton;
        [SerializeField] Image soundIcon;
        [SerializeField] Sprite soundOnSprite;
        [SerializeField] Sprite soundOffSprite;

        [Tooltip("The line under the board: tutorial instructions (GDD 4.0.1)")]
        [SerializeField] TMP_Text hintText;

        [Header("\"Are you sure?\" dialog: new game, quit, leave, reset")]
        [SerializeField] GameObject confirmPanel;
        [SerializeField] TMP_Text confirmTitle;
        [SerializeField] TMP_Text confirmMessage;
        [SerializeField] TMP_Text confirmYesLabel;
        [SerializeField] Button confirmYesButton;
        [SerializeField] Button confirmNoButton;

        public event Action PauseClicked;
        public event Action NewGameClicked;
        public event Action UndoClicked;
        public event Action ExitClicked;
        public event Action SoundClicked;

        Action _onConfirm;

        public bool IsConfirmOpen => confirmPanel != null && confirmPanel.activeSelf;

        void Awake()
        {
            pauseButton.onClick.AddListener(() => PauseClicked?.Invoke());
            newGameButton.onClick.AddListener(() => NewGameClicked?.Invoke());
            if (undoButton != null) undoButton.onClick.AddListener(() => UndoClicked?.Invoke());
            if (exitButton != null) exitButton.onClick.AddListener(() => ExitClicked?.Invoke());
            if (soundButton != null) soundButton.onClick.AddListener(() => SoundClicked?.Invoke());
            confirmYesButton.onClick.AddListener(Confirm);
            confirmNoButton.onClick.AddListener(CloseConfirm);
            confirmPanel.SetActive(false);
            ShowHint(false);
        }

        public void SetScore(int score, int best)
        {
            scoreText.SetText("{0}", score);
            bestText.SetText("{0}", best);
        }

        /// <summary>T54: the Undo button is greyed out when there is nothing to undo.</summary>
        public void SetUndoAvailable(bool available)
        {
            if (undoButton != null) undoButton.interactable = available;
            if (undoIcon != null)
            {
                var c = undoIcon.color;
                c.a = available ? 1f : 0.35f; // the button tint does not reach the icon
                undoIcon.color = c;
            }
        }

        /// <summary>Headphones when the sound effects are on, crossed-out headphones when they are off.</summary>
        public void SetSound(bool on)
        {
            if (soundIcon != null) soundIcon.sprite = on ? soundOnSprite : soundOffSprite;
        }

        public bool ShowsSoundOn => soundIcon != null && soundIcon.sprite == soundOnSprite;

        /// <summary>A click on the headphones (tests).</summary>
        public void ClickSound() => soundButton.onClick.Invoke();

        public bool IsUndoAvailable => undoButton != null && undoButton.interactable;

        public bool IsHintVisible => hintText != null && hintText.gameObject.activeSelf;

        /// <summary>The line under the board: the tutorial instruction (GDD 4.0.1).</summary>
        public void ShowHint(bool visible, string text = null)
        {
            if (hintText == null) return;
            if (text != null) hintText.SetText(Lang2048.T(text));
            hintText.gameObject.SetActive(visible);
        }

        public string HintText => hintText != null ? hintText.text : null;

        /// <summary>Asks before something that cannot be taken back; <paramref name="onYes"/> runs only on "yes".</summary>
        public void ShowConfirm(string title, string message, string yes, Action onYes)
        {
            confirmTitle.SetText(Lang2048.T(title));
            confirmMessage.SetText(Lang2048.T(message));
            confirmYesLabel.SetText(Lang2048.T(yes));
            _onConfirm = onYes;
            confirmPanel.SetActive(true);
        }

        public string ConfirmTitle => confirmTitle.text;

        /// <summary>The "yes" button of the open dialog (tests and keyboard shortcuts).</summary>
        public void ConfirmYes() => Confirm();

        public void CloseConfirm()
        {
            _onConfirm = null;
            confirmPanel.SetActive(false);
            ShowHint(false);
        }

        void Confirm()
        {
            var action = _onConfirm;
            CloseConfirm();
            action?.Invoke();
        }
    }
}
