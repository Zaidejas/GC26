using System;
using GC26.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GC26.Flpdrgn
{
    // Состояния игры: меню, ждём первый тап, играем, пауза, проиграли.
    public enum GameState { Menu, Ready, Playing, Paused, GameOver }

    // «Судья» игры и точка связи с оболочкой GC26 (IMicrogame): состояние, счёт, рекорд,
    // проигрыш, новый забег без перезагрузки сцены и выход в меню GC26 (кнопка Lobby).
    [DefaultExecutionOrder(-100)] // просыпается раньше интерфейса, который берёт FlpdrgnGame.Instance
    public class FlpdrgnGame : MonoBehaviour, IMicrogame
    {
        public const string Id = "gc26_flpdrgn";
        public const string Version = "0.4.0"; // показывается в меню игры

        // Режим отладки (Settings → DEBUG MODE): FPS и состояние на экране, кнопка «заполнить шкалу».
        public bool DebugMode { get; set; }

        // Ссылка на судью этой сцены. Живёт, пока жива сцена: при выгрузке обнуляется.
        public static FlpdrgnGame Instance { get; private set; }

        // Событие «состояние поменялось»: на него подписан интерфейс.
        public event Action<GameState> StateChanged;
        // Новый забег («Ещё раз» / «В меню»): дракон, рывок и препятствия возвращаются в начало.
        public event Action RunReset;
        // Esc / Back на стартовом экране: интерфейс спрашивает «выйти?» или закрывает открытую плашку.
        public event Action BackInMenu;

        public GameState State { get; private set; }
        public int StateFrame { get; private set; } // в каком кадре поменялось состояние
        public int Score { get; private set; }
        public int BestScore { get; private set; }
        public bool NewBest { get; private set; }
        public int Lives { get; private set; }
        public int MaxLives => maxLives;

        // Пауза после проигрыша: даём увидеть падение, прежде чем показать кнопки.
        [SerializeField] float restartDelay = 0.8f;
        [SerializeField] int maxLives = 3; // сердец в начале забега
        float gameOverTime;
        Action<int> exit;
        bool started;

        static string BestKey => MicrogameSave.Key(Id, "best");

        public bool CanRestart => State == GameState.GameOver && Time.time - gameOverTime >= restartDelay;

        void Awake()
        {
            Instance = this;
            BestScore = PlayerPrefs.GetInt(BestKey, 0);
            State = GameState.Menu;
            Lives = maxLives;
        }

        void OnEnable()
        {
            // Камера этой сцены: по ней ввод понимает, попал ли тап в окно игры.
            Camera sceneCamera = null;
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
                if ((sceneCamera = root.GetComponentInChildren<Camera>()) != null) break;
            GameInput.Enable(sceneCamera);
        }

        // Окно свернули или игру выгрузили: ввод выключаем, глобальное время возвращаем (правило 6).
        void OnDisable()
        {
            GameInput.Disable();
            Time.timeScale = 1f;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            // Сцену открыли отдельно, без оболочки: запускаемся сами, для отладки.
            if (!started && !MicrogameRunner.IsRunning)
            {
                Application.targetFrameRate = 60; // на телефонах Unity по умолчанию ограничивает 30 кадрами
                Begin(score => Debug.Log($"[{Id}] exit, score = {score}"));
            }
        }

        public void Begin(Action<int> exit)
        {
            started = true;
            this.exit = exit;
        }

        void Update()
        {
            // Esc на ПК и Back на Android: в игре — пауза, на стартовом экране — выход в меню GC26.
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
            switch (State)
            {
                case GameState.Menu: BackInMenu?.Invoke(); break;
                case GameState.Ready: ToMenu(); break;
                case GameState.Playing: Pause(); break;
                case GameState.Paused: Resume(); break;
            }
        }

        void SetState(GameState newState)
        {
            State = newState;
            StateFrame = Time.frameCount;
            StateChanged?.Invoke(newState);
        }

        // Кнопка «Старт» в меню.
        public void OpenReady() => SetState(GameState.Ready);

        // Первый тап.
        public void StartGame() => SetState(GameState.Playing);

        public void AddPoint() => Score++;

        public void Pause()
        {
            if (State != GameState.Playing) return;
            Time.timeScale = 0f; // время стоит: физика и препятствия замирают
            SetState(GameState.Paused);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        public void GameOver(string reason)
        {
            if (State == GameState.GameOver) return; // уже проиграли, второй раз не считаем

            gameOverTime = Time.time;
            if (Score > BestScore)
            {
                BestScore = Score;
                NewBest = true;
                PlayerPrefs.SetInt(BestKey, BestScore);
                PlayerPrefs.Save();
            }
            Debug.Log($"[{Id}] Проигрыш: {reason}. Очки: {Score}");
            SetState(GameState.GameOver);
        }

        // Удар о камень или шипы: минус жизнь. Последняя — проигрыш. Возвращает true, если дракон ещё жив.
        public bool LoseLife(string reason)
        {
            if (State != GameState.Playing) return false;
            Lives = Mathf.Max(0, Lives - 1);
            Debug.Log($"[{Id}] Минус жизнь: {reason}. Осталось: {Lives}");
            if (Lives > 0) return true;
            GameOver(reason);
            return false;
        }

        // Кнопка «Ещё раз»: новый забег сразу с экрана «тапни».
        public void Restart() => NewRun(GameState.Ready);

        // Кнопка «В меню»: стартовый экран игры.
        public void ToMenu() => NewRun(GameState.Menu);

        // Сцену не перезагружаем: в оболочке GC26 она загружена аддитивно, и перезагрузка выкинула бы меню.
        void NewRun(GameState state)
        {
            Time.timeScale = 1f;
            Score = 0;
            NewBest = false;
            Lives = maxLives;
            RunReset?.Invoke();
            SetState(state);
        }

        // Кнопка Lobby: сохраниться, вернуть время и выйти в меню GC26. exit вызывается один раз.
        public void Lobby()
        {
            PlayerPrefs.Save(); // рекорд записывается сразу при проигрыше, здесь только сбрасываем на диск
            Time.timeScale = 1f;
            Action<int> callback = exit;
            exit = null;
            callback?.Invoke(Score);
        }

        // Settings → RESET BEST.
        public void ResetBest()
        {
            BestScore = 0;
            PlayerPrefs.DeleteKey(BestKey);
            PlayerPrefs.Save();
            SetState(State); // обновить надписи
        }

        // Свернули приложение на телефоне — ставим на паузу.
        void OnApplicationPause(bool paused)
        {
            if (paused) Pause();
        }
    }
}
