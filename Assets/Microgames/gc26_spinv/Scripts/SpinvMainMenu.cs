using System.Collections;
using TMPro;
using UnityEngine;

namespace GC26.Spinv
{
    // Главное меню: рекорды и кнопки. Пока аркада закрыта - HI-SCORE по центру, PLAY и QUIT.
    // После прохождения игры: слева HI-SCORE, справа рекорд аркады; кнопки CLASSIC, ARCADE MODE и QUIT.
    // Меню и игра в одной сцене: при каждом возвращении в меню всё пересчитывается (OnEnable)
    public class SpinvMainMenu : MonoBehaviour
    {
        public SpinvMicrogame flow;

        public TMP_Text highScoreLabel;
        public TMP_Text highScoreText;
        public TMP_Text arcadeScoreLabel;
        public TMP_Text arcadeScoreText;
        [Tooltip("На сколько вбок разъезжаются рекорды, когда их два")]
        public float scoreColumnOffset = 260f;

        public PressableButton playButton;
        public PressableButton arcadeButton;
        [Tooltip("«?» справа от ARCADE MODE: обучение аркады")]
        public PressableButton arcadeHelpButton;
        public PressableButton tutorialButton;
        public PressableButton quitButton;
        public string playLabel = "PLAY";
        public string classicLabel = "CLASSIC";
        [Tooltip("Где стоят TUTORIAL и QUIT, когда аркада открыта и кнопка ARCADE MODE встаёт под CLASSIC")]
        public float tutorialYWithArcade = -530f;
        public float quitYWithArcade = -710f;

        [Tooltip("Выключение автомата перед выходом. Без него игра закрывается сразу")]
        public QuitEffect quitEffect;

        [Header("Достижения")]
        public PressableButton trophyButton;
        public TMP_Text trophyCount;
        public StarMapScreen starMap;

        [Tooltip("Номер версии в правом нижнем углу. Пять нажатий - режим отладки (SpinvDebugToggle)")]
        public TMP_Text versionText;

        [Header("Подтверждение выхода")]
        public GameObject quitConfirm;
        public PressableButton quitYesButton;
        public PressableButton quitNoButton;

        float quitYAlone, tutorialYAlone;

        void Awake()
        {
            quitYAlone = ((RectTransform)quitButton.transform).anchoredPosition.y;
            tutorialYAlone = ((RectTransform)tutorialButton.transform).anchoredPosition.y;
            tutorialButton.onPress.AddListener(() => flow.StartGame(true));
            trophyButton.onPress.AddListener(starMap.Open);
            playButton.onPress.AddListener(() => Play(false));
            arcadeButton.onPress.AddListener(() => Play(true));
            arcadeHelpButton.onPress.AddListener(() => flow.StartGame(false, true));
            quitButton.onPress.AddListener(AskQuit);
            if (quitYesButton != null) quitYesButton.onPress.AddListener(Quit);
            if (quitNoButton != null) quitNoButton.onPress.AddListener(() => quitConfirm.SetActive(false));
            if (quitConfirm != null) quitConfirm.SetActive(false);
        }

        // QUIT сначала спрашивает ARE YOU SURE?, выключение - только по YES
        void AskQuit()
        {
            if (quitConfirm != null) quitConfirm.SetActive(true);
            else Quit();
        }

        void OnEnable()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;

            // Сначала возможный сброс сохранений: счётчик кубка и рекорды должны видеть его результат
            HighScoreTable.Load();
            RefreshTrophy();
            StartCoroutine(ShowPendingToasts());

            // Личный рекорд игрока
            highScoreText.text = PlayerPrefs.GetInt(SpinvGameManager.HighScoreKey, 0).ToString("00000");

            bool arcade = ArcadeMode.IsUnlocked;
            arcadeScoreLabel.gameObject.SetActive(arcade);
            arcadeScoreText.gameObject.SetActive(arcade);
            arcadeButton.gameObject.SetActive(arcade);
            arcadeHelpButton.gameObject.SetActive(arcade);
            float column = arcade ? scoreColumnOffset : 0f;
            SetX(highScoreLabel, -column);
            SetX(highScoreText, -column);
            SetX(arcadeScoreLabel, column);
            SetX(arcadeScoreText, column);
            if (arcade) arcadeScoreText.text = ArcadeMode.HighScore.ToString("00000");

            SetY(tutorialButton, arcade ? tutorialYWithArcade : tutorialYAlone);
            SetY(quitButton, arcade ? quitYWithArcade : quitYAlone);
            if (playButton.label != null) playButton.label.text = arcade ? classicLabel : playLabel;
        }

        void RefreshTrophy()
        {
            trophyCount.text = $"{Achievements.UnlockedVisibleCount} / {Achievements.VisibleCount}";
        }

        // Отложенные плашки (IMPOSTOR): после заставки включения, иначе их закроет TAP TO START
        IEnumerator ShowPendingToasts()
        {
            var intro = FindAnyObjectByType<IntroBoot>();
            while (intro != null && intro.isActiveAndEnabled)
                yield return null;

            var toast = FindAnyObjectByType<AchievementToast>();
            if (toast != null) Achievements.ShowPendingToasts(toast);
        }

        void Update()
        {
            if (GameInput.BackPressed()) Back();
    #if UNITY_EDITOR
            ResetSavesByKey();
    #endif
        }

        // Esc / Back: закрывает открытое окно меню, а если окон нет - работает как Lobby.
        // В отдельном приложении общего меню нет: спрашиваем про выход, как QUIT
        void Back()
        {
            var settings = GetComponent<SpinvSettingsScreen>();
            if (quitConfirm != null && quitConfirm.activeSelf) quitConfirm.SetActive(false);
            else if (starMap.root.activeSelf) starMap.root.SetActive(false);
            else if (settings != null && settings.root.activeSelf) settings.root.SetActive(false);
            else if (SpinvMicrogame.HasLobby) flow.ExitToMenu(0);
            else AskQuit();
        }

    #if UNITY_EDITOR
        // Только в редакторе: F6 - полный сброс сохранений и меню заново, как после первой установки
        void ResetSavesByKey()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null || !keyboard.f6Key.wasPressedThisFrame) return;
            HighScoreTable.WipeAll();
            flow.ReloadMenu();
        }
    #endif

        static void SetY(PressableButton button, float y)
        {
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
        }

        static void SetX(TMP_Text text, float x)
        {
            var rect = text.rectTransform;
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
        }

        void Play(bool arcade)
        {
            ArcadeMode.Select(arcade);
            flow.StartGame();
        }

        void Quit()
        {
            if (quitConfirm != null) quitConfirm.SetActive(false);
            if (quitEffect != null)
                quitEffect.Play(QuitNow);
            else
                QuitNow();
        }

        // В оболочке GC26 закрывается только окно игры, отдельно - приложение (SpinvMicrogame.PowerOff)
        void QuitNow() => flow.PowerOff(0);
    }
}
