using TMPro;
using UnityEngine;

namespace GC26.Spinv
{
    // Дебаг-меню в игре: кнопка DBG под часами (видна, только если включён режим отладки).
    // Пока открыто - игра на паузе. Действия, которые меняют ход игры, сразу закрывают меню.
    // Сверху - сведения о сборке и устройстве, чтобы проверяющий видел, что запущено
    public class SpinvDebugMenu : MonoBehaviour
    {
        public PressableButton openButton;
        public GameObject panel;
        public PressableButton closeButton;
        public WaveManager waves;
        public AbilityManager abilities;

        [Tooltip("Версия, платформа, экран, FPS, режим и волна")]
        public TMP_Text infoText;
        [Tooltip("Счётчик кадров в углу экрана (кнопка FPS)")]
        public TMP_Text fpsText;

        [Header("Волны")]
        [Tooltip("Кнопки 1..5: сразу эта волна")]
        public PressableButton[] waveButtons;
        public PressableButton skipWaveButton;
        public PressableButton nightButton;
        public PressableButton killFinalBossButton;
        public PressableButton firstBossButton;
        public PressableButton bomberButton;
        public PressableButton phantomButton;

        [Header("Игрок")]
        public PressableButton godButton;
        public PressableButton livesButton;
        public PressableButton coinsButton;
        public PressableButton cooldownsButton;

        [Header("Конец игры")]
        public PressableButton winButton;
        public PressableButton loseButton;

        [Header("Отладка")]
        public PressableButton speedButton;
        public PressableButton fpsButton;

        [Header("Сохранения")]
        public PressableButton unlockArcadeButton;
        public PressableButton achievementsButton;
        public PressableButton resetSavesButton;

        public int coinsPerPress = 50;
        static readonly float[] Speeds = { 1f, 2f, 0.5f };

        float fpsTimer, smoothedDelta = 1f / 60f;

        void Start()
        {
            openButton.gameObject.SetActive(SpinvDebug.Enabled);
            panel.SetActive(false);

            openButton.onPress.AddListener(Open);
            closeButton.onPress.AddListener(Close);

            var game = SpinvGameManager.Instance;
            for (int i = 0; i < waveButtons.Length; i++)
            {
                int number = i + 1;
                waveButtons[i].onPress.AddListener(() => Run(() => waves.DebugGoToWave(number)));
            }
            skipWaveButton.onPress.AddListener(() => Run(waves.DebugSkipWave));
            nightButton.onPress.AddListener(() => Run(waves.DebugNightCutscene));
            killFinalBossButton.onPress.AddListener(() => Run(waves.DebugKillFinalBoss));
            firstBossButton.onPress.AddListener(() => Run(waves.DebugFirstBoss));
            bomberButton.onPress.AddListener(() => Run(() => waves.DebugTestBoss(0)));
            phantomButton.onPress.AddListener(() => Run(() => waves.DebugTestBoss(1)));

            godButton.onPress.AddListener(() => { SpinvDebug.God = !SpinvDebug.God; Refresh(); });
            livesButton.onPress.AddListener(() => { game.AddLives(game.startLives); Refresh(); });
            coinsButton.onPress.AddListener(() => { game.AddCoins(coinsPerPress); Refresh(); });
            cooldownsButton.onPress.AddListener(ResetCooldowns);

            winButton.onPress.AddListener(() => Run(() => game.Victory()));
            loseButton.onPress.AddListener(() => Run(() => game.GameOver()));

            speedButton.onPress.AddListener(NextSpeed);
            fpsButton.onPress.AddListener(() => { SpinvDebug.ShowFps = !SpinvDebug.ShowFps; Refresh(); });

            unlockArcadeButton.onPress.AddListener(() => { ArcadeMode.Unlock(); Refresh(); });
            achievementsButton.onPress.AddListener(() => { Achievements.DebugUnlockAll(); Refresh(); });
            resetSavesButton.onPress.AddListener(ResetSaves);

            fpsText.gameObject.SetActive(false);
        }

        void OnDisable()
        {
            if (panel != null && panel.activeSelf) panel.SetActive(false);
        }

        void Update()
        {
            // Скорость держим сами: пауза и конец игры ставят свой timeScale, после них возвращаем выбранную
            if (SpinvDebug.Enabled && !panel.activeSelf && Time.timeScale > 0f && !Mathf.Approximately(Time.timeScale, SpinvDebug.Speed))
                Time.timeScale = SpinvDebug.Speed;

            smoothedDelta = Mathf.Lerp(smoothedDelta, Time.unscaledDeltaTime, 0.1f);
            bool showFps = SpinvDebug.Enabled && SpinvDebug.ShowFps;
            if (fpsText.gameObject.activeSelf != showFps) fpsText.gameObject.SetActive(showFps);

            fpsTimer -= Time.unscaledDeltaTime;
            if (fpsTimer > 0f) return;
            fpsTimer = 0.25f;
            if (showFps) fpsText.text = $"{Fps} FPS";
            if (panel.activeSelf) RefreshInfo();
        }

        int Fps => Mathf.RoundToInt(1f / Mathf.Max(0.0001f, smoothedDelta));

        void Open()
        {
            if (SpinvGameManager.Instance.IsGameOver) return;
            Time.timeScale = 0f;
            Refresh();
            panel.SetActive(true);
        }

        void Close()
        {
            panel.SetActive(false);
            // Пока меню было открыто, игра могла встать на паузу (окно потеряло фокус) - тогда время стоит дальше
            var pause = GetComponent<PauseMenu>();
            Time.timeScale = pause != null && pause.IsPaused ? 0f : SpinvDebug.Speed;
        }

        void Run(System.Action action)
        {
            Close();
            action();
        }

        void NextSpeed()
        {
            int index = System.Array.IndexOf(Speeds, SpinvDebug.Speed);
            SpinvDebug.Speed = Speeds[(index + 1) % Speeds.Length];
            Refresh();
        }

        void ResetCooldowns()
        {
            foreach (Ability ability in abilities.abilities)
                ability.cooldownLeft = 0f;
            Refresh();
        }

        void Refresh()
        {
            godButton.label.text = SpinvDebug.God ? "GOD MODE: ON" : "GOD MODE: OFF";
            speedButton.label.text = $"SPEED: x{SpinvDebug.Speed:0.#}";
            fpsButton.label.text = SpinvDebug.ShowFps ? "FPS: ON" : "FPS: OFF";
            unlockArcadeButton.label.text = ArcadeMode.IsUnlocked ? "ARCADE: OPEN" : "UNLOCK ARCADE";
            achievementsButton.label.text = $"TROPHIES {Achievements.UnlockedVisibleCount}/{Achievements.VisibleCount}";
            RefreshInfo();
        }

        void RefreshInfo()
        {
            var game = SpinvGameManager.Instance;
            string mode = game.IsTutorial ? "TUTORIAL" : game.IsArcade ? "ARCADE" : "CLASSIC";
            string wave = game.IsArcade ? $"{waves.CurrentWave}" : $"{waves.CurrentWave}/{waves.TotalWaves}";
            infoText.text =
                $"{SpinvVersion.Label}  {Application.platform}  {Screen.width}x{Screen.height}  {Fps} FPS\n" +
                $"{mode}  WAVE {wave}  LIVES {game.Lives}  COINS {game.Coins}  SCORE {game.Score}";
        }

        // Полный сброс сохранений (как после первой установки) и выход в меню. Режим отладки остаётся
        void ResetSaves()
        {
            Close();
            HighScoreTable.WipeAll();
            SpinvDebug.Enabled = true;
            var flow = FindAnyObjectByType<SpinvMicrogame>();
            flow.ToMenu();
            flow.ReloadMenu();
        }
    }
}
