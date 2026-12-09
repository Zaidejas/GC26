using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GC26._2048Nastya
{
    /// <summary>
    /// Full-screen windows over the board (GDD 4): start menu, tutorial, settings, themes, win, game over and pause.
    /// At most one is open. Each panel blocks clicks to the board and the HUD behind it.
    /// Only displays and reports button clicks; Game2048Nastya decides what they do. Moving between the
    /// start menu, the tutorial and the settings is pure navigation, so it stays here.
    /// </summary>
    public sealed class Overlays2048 : MonoBehaviour
    {
        public enum Kind { None, Win, GameOver, Pause, Menu, Settings, Themes, Debug, Goal, Levels }

        [Header("Start menu")]
        [SerializeField] CanvasGroup menuPanel;
        [SerializeField] Button menuNewGameButton;
        [SerializeField] Button continueButton;
        [SerializeField] Button tutorialButton;
        [SerializeField] Button levelsButton;
        [Tooltip("The gear icon in the top-right corner")]
        [SerializeField] Button settingsButton;
        [Tooltip("The door icon in the bottom-left corner")]
        [SerializeField] Button quitButton;
        [SerializeField] TMP_Text versionText;
        [Tooltip("The gem counter in the top-left corner")]
        [SerializeField] TMP_Text gemsText;

        [Header("\"+N gems\" that floats up over the win / game over window")]
        [SerializeField] CanvasGroup gemToast;
        [SerializeField] TMP_Text gemToastText;
        [SerializeField] float gemToastTime = 2f;

        [Header("Settings")]
        [SerializeField] CanvasGroup settingsPanel;
        [SerializeField] Button settingsSoundButton;
        [SerializeField] TMP_Text settingsSoundLabel;
        [SerializeField] Button themesButton;
        [SerializeField] Button settingsDebugButton;
        [Tooltip("The door icon in the bottom-left corner")]
        [SerializeField] Button settingsBackButton;

        [Header("Themes: one button per theme, in the order of Game2048Nastya's themes")]
        [SerializeField] CanvasGroup themesPanel;
        [SerializeField] Button[] themeButtons;
        [Tooltip("One button per rune theme, in the order of RuneThemes2048.Names")]
        [SerializeField] Button[] runeThemeButtons;
        [Tooltip("The door icon in the bottom-left corner")]
        [SerializeField] Button themesBackButton;

        [Header("Levels: one button per board size, in the order of Levels2048.Sizes")]
        [SerializeField] CanvasGroup levelsPanel;
        [SerializeField] Button[] levelButtons;
        [Tooltip("The door icon in the bottom-left corner")]
        [SerializeField] Button levelsBackButton;

        [Header("Debug menu (exam requirement: a debug mode in the build)")]
        [SerializeField] CanvasGroup debugPanel;
        [SerializeField] Button debugAlmostWinButton;
        [SerializeField] Button debugAlmostOverButton;
        [SerializeField] Button debugResetButton;
        [SerializeField] Button debugBackButton;

        [Header("End of the tutorial: \"Make 2048!\"")]
        [SerializeField] CanvasGroup goalPanel;
        [SerializeField] Button goalButton;

        [Header("Win: \"You made 2048!\"")]
        [SerializeField] CanvasGroup winPanel;
        [SerializeField] TMP_Text winTitleText;
        [SerializeField] Button keepGoingButton;
        [SerializeField] Button winNewGameButton;

        [Header("Game over: \"No more moves\"")]
        [SerializeField] CanvasGroup gameOverPanel;
        [SerializeField] TMP_Text gameOverScoreText;
        [SerializeField] Button tryAgainButton;
        [SerializeField] Button gameOverMenuButton;

        [Header("Pause")]
        [SerializeField] CanvasGroup pausePanel;
        [SerializeField] Button resumeButton;
        [SerializeField] Button pauseNewGameButton;
        [SerializeField] Button pauseMenuButton;

        [SerializeField] float fadeIn = 0.4f;

        public event Action KeepGoingClicked;
        public event Action TryAgainClicked;
        public event Action ResumeClicked;
        /// <summary>"New game" on the win overlay or in the pause menu.</summary>
        public event Action NewGameClicked;
        /// <summary>"To menu" on the game over overlay or in the pause menu.</summary>
        public event Action ToMenuClicked;
        /// <summary>"Sound Effects: On/Off" in the settings.</summary>
        public event Action SoundClicked;
        /// <summary>"New Game" in the start menu.</summary>
        public event Action MenuNewGameClicked;
        /// <summary>"Continue" in the start menu.</summary>
        public event Action ContinueClicked;
        /// <summary>"Tutorial" in the start menu: a new game with comments.</summary>
        public event Action TutorialClicked;
        /// <summary>The door icon in the start menu (the game asks "Are you sure?").</summary>
        public event Action QuitClicked;
        public event Action DebugAlmostWinClicked;
        public event Action DebugAlmostOverClicked;
        public event Action DebugResetClicked;
        /// <summary>A theme button in the Themes screen, by its index.</summary>
        public event Action<int> ThemeClicked;
        /// <summary>A rune theme button in the Themes screen, by its index in <see cref="RuneThemes2048.Names"/>.</summary>
        public event Action<int> RuneThemeClicked;
        /// <summary>A board size button in the Levels screen, by its index in <see cref="Levels2048.Sizes"/>.</summary>
        public event Action<int> LevelClicked;
        /// <summary>"Let's Go" on the "Make 2048!" window at the end of the tutorial.</summary>
        public event Action GoalClosed;

        public Kind Open { get; private set; }
        public bool IsOpen => Open != Kind.None;
        public bool CanContinue => continueButton != null && continueButton.interactable;
        public string VersionLabel => versionText != null ? versionText.text : null;

        Coroutine _fade;
        Coroutine _toast;
        Vector2 _toastHome;

        void Awake()
        {
            keepGoingButton.onClick.AddListener(() => KeepGoingClicked?.Invoke());
            winNewGameButton.onClick.AddListener(() => NewGameClicked?.Invoke());
            tryAgainButton.onClick.AddListener(() => TryAgainClicked?.Invoke());
            gameOverMenuButton.onClick.AddListener(() => ToMenuClicked?.Invoke());
            resumeButton.onClick.AddListener(() => ResumeClicked?.Invoke());
            pauseNewGameButton.onClick.AddListener(() => NewGameClicked?.Invoke());
            pauseMenuButton.onClick.AddListener(() => ToMenuClicked?.Invoke());

            menuNewGameButton.onClick.AddListener(() => MenuNewGameClicked?.Invoke());
            continueButton.onClick.AddListener(() => ContinueClicked?.Invoke());
            tutorialButton.onClick.AddListener(() => TutorialClicked?.Invoke());
            settingsButton.onClick.AddListener(ShowSettings);
            settingsSoundButton.onClick.AddListener(() => SoundClicked?.Invoke());
            settingsBackButton.onClick.AddListener(BackToMenu);
            quitButton.onClick.AddListener(() => QuitClicked?.Invoke());
            settingsDebugButton.onClick.AddListener(ShowDebug);
            themesButton.onClick.AddListener(ShowThemes);
            themesBackButton.onClick.AddListener(ShowSettings);
            for (int i = 0; i < themeButtons.Length; i++)
            {
                int index = i;
                themeButtons[i].onClick.AddListener(() => ThemeClicked?.Invoke(index));
            }
            for (int i = 0; i < runeThemeButtons.Length; i++)
            {
                int index = i;
                runeThemeButtons[i].onClick.AddListener(() => RuneThemeClicked?.Invoke(index));
            }
            levelsButton.onClick.AddListener(ShowLevels);
            levelsBackButton.onClick.AddListener(BackToMenu);
            for (int i = 0; i < levelButtons.Length; i++)
            {
                int index = i;
                levelButtons[i].onClick.AddListener(() => LevelClicked?.Invoke(index));
            }
            debugAlmostWinButton.onClick.AddListener(() => DebugAlmostWinClicked?.Invoke());
            debugAlmostOverButton.onClick.AddListener(() => DebugAlmostOverClicked?.Invoke());
            debugResetButton.onClick.AddListener(() => DebugResetClicked?.Invoke());
            debugBackButton.onClick.AddListener(ShowSettings);
            goalButton.onClick.AddListener(() => GoalClosed?.Invoke());
            if (gemToast != null)
            {
                _toastHome = ((RectTransform)gemToast.transform).anchoredPosition;
                gemToast.gameObject.SetActive(false);
            }
            HideAll();
        }

        /// <summary>The start menu after the splash. "Continue" works only when a saved game was loaded.</summary>
        public void ShowMenu(bool canContinue, string version)
        {
            continueButton.interactable = canContinue;
            versionText.SetText(version);
            Show(Kind.Menu, menuPanel, 0f);
        }

        public void ShowSettings() => Show(Kind.Settings, settingsPanel, 0f);
        public void BackToMenu() => Show(Kind.Menu, menuPanel, 0f);
        public void ShowDebug() => Show(Kind.Debug, debugPanel, 0f);
        public void ShowThemes() => Show(Kind.Themes, themesPanel, 0f);
        public void ShowLevels() => Show(Kind.Levels, levelsPanel, 0f);

        /// <summary>"You made 2048!" (or 4096, 8192 on the bigger levels).</summary>
        public void ShowWin(int goal)
        {
            if (winTitleText != null) winTitleText.SetText("You made {0}!", goal);
            Show(Kind.Win, winPanel, fadeIn);
        }
        public void ShowGoal() => Show(Kind.Goal, goalPanel, fadeIn);

        /// <param name="runesClashed">Lost because parts of different runes joined: says so above the score.</param>
        public void ShowGameOver(int score, int best, bool runesClashed = false)
        {
            if (runesClashed) gameOverScoreText.SetText("The runes clashed!\nScore  {0}\nBest  {1}", score, best);
            else gameOverScoreText.SetText("Score  {0}\nBest  {1}", score, best);
            Show(Kind.GameOver, gameOverPanel, fadeIn);
        }

        /// <summary>The pause menu opens at once: it answers a button press, so it must not lag.</summary>
        public void ShowPause() => Show(Kind.Pause, pausePanel, 0f);

        public void SetGems(int gems)
        {
            if (gemsText != null) gemsText.SetText("{0}", gems);
        }

        public string GemsLabel => gemsText != null ? gemsText.text : null;

        /// <summary>A paid theme shows its price until it is bought.</summary>
        public void SetThemePrice(int index, string name, int price) => SetPrice(themeButtons, index, name, price);
        public void SetRuneThemePrice(int index, string name, int price) => SetPrice(runeThemeButtons, index, name, price);

        static void SetPrice(Button[] buttons, int index, string name, int price)
        {
            if (index < 0 || index >= buttons.Length) return;
            var label = buttons[index].GetComponentInChildren<TMP_Text>();
            if (label != null) label.SetText(price > 0 ? $"{name}  ·  {price} gems" : name);
        }

        /// <summary>"+N gems" floats up and fades out (the end of a game).</summary>
        public void ShowGemsGained(int amount)
        {
            if (gemToast == null || !isActiveAndEnabled) return;
            gemToastText.SetText("+{0} gems", amount);
            if (_toast != null) StopCoroutine(_toast);
            _toast = StartCoroutine(FloatToast());
        }

        IEnumerator FloatToast()
        {
            var rect = (RectTransform)gemToast.transform;
            var start = _toastHome;
            gemToast.gameObject.SetActive(true);
            for (float t = 0f; t < gemToastTime; t += Time.unscaledDeltaTime)
            {
                float p = t / gemToastTime;
                rect.anchoredPosition = start + new Vector2(0f, 120f * Tween2048.EaseOut(p));
                gemToast.alpha = p < 0.7f ? 1f : 1f - (p - 0.7f) / 0.3f;
                yield return null;
            }
            rect.anchoredPosition = start;
            gemToast.gameObject.SetActive(false);
            _toast = null;
        }

        public void SetSound(bool on)
        {
            settingsSoundLabel.SetText(on ? "Sound Effects: On" : "Sound Effects: Off");
        }

        /// <summary>Marks the chosen theme's button with a light frame.</summary>
        public void SetSelectedTheme(int index) => Select(themeButtons, index);
        public void SetSelectedRuneTheme(int index) => Select(runeThemeButtons, index);

        static void Select(Button[] buttons, int index)
        {
            for (int i = 0; i < buttons.Length; i++)
                if (buttons[i].TryGetComponent<Outline>(out var frame)) frame.enabled = i == index;
        }

        /// <summary>Marks the current level's button with a light frame, like the chosen theme.</summary>
        public void SetSelectedLevel(int index)
        {
            for (int i = 0; i < levelButtons.Length; i++)
                if (levelButtons[i].TryGetComponent<Outline>(out var frame)) frame.enabled = i == index;
        }

        /// <summary>Only the open levels are on the Levels screen; a newly passed level shows the next one at once.</summary>
        public void SetUnlockedLevels(int count)
        {
            for (int i = 0; i < levelButtons.Length; i++)
                levelButtons[i].gameObject.SetActive(i < count);
        }

        public int SelectedTheme
        {
            get
            {
                for (int i = 0; i < themeButtons.Length; i++)
                    if (themeButtons[i].TryGetComponent<Outline>(out var frame) && frame.enabled) return i;
                return -1;
            }
        }

        public void HideAll()
        {
            StopFade();
            foreach (var panel in Panels()) SetVisible(panel, false);
            Open = Kind.None;
        }

        CanvasGroup[] Panels() => new[] { menuPanel, settingsPanel, themesPanel, levelsPanel, debugPanel, goalPanel, winPanel, gameOverPanel, pausePanel };

        void Show(Kind kind, CanvasGroup panel, float duration)
        {
            HideAll();
            Open = kind;
            SetVisible(panel, true);
            if (duration > 0f && isActiveAndEnabled)
            {
                panel.alpha = 0f;
                _fade = StartCoroutine(Fade(panel, duration));
            }
        }

        IEnumerator Fade(CanvasGroup panel, float duration)
        {
            for (float t = 0f; ; t += Time.unscaledDeltaTime)
            {
                float p = Tween2048.Progress(t, duration);
                panel.alpha = Tween2048.EaseOut(p);
                if (p >= 1f) break;
                yield return null;
            }
            _fade = null;
        }

        void StopFade()
        {
            if (_fade != null) StopCoroutine(_fade);
            _fade = null;
        }

        static void SetVisible(CanvasGroup panel, bool visible)
        {
            if (panel == null) return;
            panel.alpha = 1f;
            // Clicks are blocked from the first frame, even while the panel is still fading in.
            panel.blocksRaycasts = visible;
            panel.interactable = visible;
            panel.gameObject.SetActive(visible);
        }

        void OnDisable()
        {
            StopFade();
            if (_toast != null && gemToast != null) gemToast.gameObject.SetActive(false);
            _toast = null;
            foreach (var panel in Panels())
                if (panel != null) panel.alpha = 1f;
        }
    }
}
