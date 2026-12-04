using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GC26._2048Nastya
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

        Action _onConfirm, _onDecline;

        public bool IsConfirmOpen => confirmPanel != null && confirmPanel.activeSelf;

        void Awake()
        {
            pauseButton.onClick.AddListener(() => PauseClicked?.Invoke());
            newGameButton.onClick.AddListener(() => NewGameClicked?.Invoke());
            if (undoButton != null) undoButton.onClick.AddListener(() => UndoClicked?.Invoke());
            if (exitButton != null) exitButton.onClick.AddListener(() => ExitClicked?.Invoke());
            if (soundButton != null) soundButton.onClick.AddListener(() => SoundClicked?.Invoke());
            confirmYesButton.onClick.AddListener(Confirm);
            confirmNoButton.onClick.AddListener(Decline);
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
            if (text != null) hintText.SetText(text);
            hintText.gameObject.SetActive(visible);
        }

        public string HintText => hintText != null ? hintText.text : null;

        /// <summary>Asks before something that cannot be taken back; <paramref name="onYes"/> runs only on "yes".</summary>
        /// <param name="onNo">Runs on "No" (or Esc / Back); a dialog closed any other way calls neither.</param>
        public void ShowConfirm(string title, string message, string yes, Action onYes, Action onNo = null)
        {
            _onDecline = onNo;
            confirmTitle.SetText(title);
            confirmMessage.SetText(message);
            confirmYesLabel.SetText(yes);
            _onConfirm = onYes;
            confirmPanel.SetActive(true);
        }

        public string ConfirmTitle => confirmTitle.text;

        /// <summary>The "yes" button of the open dialog (tests and keyboard shortcuts).</summary>
        public void ConfirmYes() => Confirm();

        public void CloseConfirm()
        {
            _onConfirm = null;
            _onDecline = null;
            confirmPanel.SetActive(false);
            ShowHint(false);
        }

        /// <summary>The "no" button of the open dialog, also Esc and the phone's Back button.</summary>
        public void Decline()
        {
            var action = _onDecline;
            CloseConfirm();
            action?.Invoke();
        }

        void Confirm()
        {
            var action = _onConfirm;
            CloseConfirm();
            action?.Invoke();
        }
    }
}
