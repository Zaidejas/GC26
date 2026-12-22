using System;
using GC26.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GC26.Flpdrgn
{
    // Состояния игры: меню, ждём первый тап, играем, пауза, проиграли.
    public enum GameState { Menu, Ready, Playing, Paused, GameOver }

    public enum Difficulty { Easy, Normal, Hard }

    // Числа одной сложности — множители к настройкам препятствий и мира (Normal = как задумано).
    [Serializable]
    public class DifficultyTuning
    {
        public float speed = 1f;    // скорость мира
        public float gap = 1f;      // высота прохода
        public float interval = 1f; // время между препятствиями
    }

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
        // Начался новый этап (номер с 2): интерфейс показывает надпись, пещера меняет цвет.
        public event Action<int> StageChanged;

        public int Stage => Mathf.Min(maxStage, 1 + passed / pointsPerStage);
        public float StageSpeed => 1f + stageSpeedStep * (Stage - 1);
        // Esc / Back на стартовом экране: интерфейс спрашивает «выйти?» или закрывает открытую плашку.
        public event Action BackInMenu;

        public GameState State { get; private set; }
        public int StateFrame { get; private set; } // в каком кадре поменялось состояние
        public int Score { get; private set; }
        public int BestScore { get; private set; }
        public bool NewBest { get; private set; }
        public int Lives { get; private set; }
        public FlpdrgnAudio Audio { get; private set; }
        public int MaxLives => maxLives;

        // Пауза после проигрыша: даём увидеть падение, прежде чем показать кнопки.
        [SerializeField] float restartDelay = 0.8f;
        [SerializeField] int maxLives = 3; // сердец в начале забега
        [SerializeField] int pointsPerStage = 5;        // каждые столько пройденных препятствий — новый этап
        [SerializeField] int maxStage = 5;
        [SerializeField] float stageSpeedStep = 0.08f;  // на сколько ускоряется мир с каждым этапом
        [SerializeField] DifficultyTuning easy = new DifficultyTuning { speed = 0.8f, gap = 1.2f, interval = 1.15f };
        [SerializeField] DifficultyTuning normal = new DifficultyTuning();
        [SerializeField] DifficultyTuning hard = new DifficultyTuning { speed = 1.25f, gap = 0.85f, interval = 0.85f };
        float gameOverTime;
        Action<int> exit;
        bool started;

        public Difficulty Difficulty { get; private set; }
        public DifficultyTuning Tuning => Difficulty == Difficulty.Easy ? easy : Difficulty == Difficulty.Hard ? hard : normal;

        // Рекорд один на все сложности: сложнее — больше очков за проход (Easy ×1, Normal ×2, Hard ×3).
        static string BestKey => MicrogameSave.Key(Id, "best");
        public int ScoreMultiplier => (int)Difficulty + 1;
        int passed; // сколько препятствий пройдено — по ним считаются этапы, чтобы на Hard они не шли втрое быстрее
        static string DifficultyKey => MicrogameSave.Key(Id, "difficulty");

        public bool CanRestart => State == GameState.GameOver && Time.time - gameOverTime >= restartDelay;

        void Awake()
        {
            Instance = this;
            Difficulty = (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt(DifficultyKey, (int)Difficulty.Normal), 0, 2);
            BestScore = PlayerPrefs.GetInt(BestKey, 0);
            State = GameState.Menu;
            Lives = maxLives;
            Audio = gameObject.AddComponent<FlpdrgnAudio>();
            gameObject.AddComponent<FlpdrgnHitboxes>(); // хитбоксы видны в режиме отладки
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
            Audio.OnState(State);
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
            Audio.OnState(newState);
            StateChanged?.Invoke(newState);
        }

        // Кнопка «Старт» в меню.
        public void OpenReady() => SetState(GameState.Ready);

        // Первый тап.
        public void StartGame() => SetState(GameState.Playing);

        public void AddPoint()
        {
            int before = Stage;
            passed++;
            Score += ScoreMultiplier;
            Audio.Play(Sfx.Point);
            if (Stage == before) return;
            Audio.Play(Sfx.Stage);
            StageChanged?.Invoke(Stage);
        }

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
            if (Lives > 0)
            {
                Audio.Play(Sfx.Hit);
                return true;
            }
            Audio.Play(Sfx.GameOver);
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
            passed = 0;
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
        // Строка «< NORMAL >» в меню: «<» — предыдущая сложность, «>» — следующая (по кругу), выбор запоминается.
        public void NextDifficulty() => ChangeDifficulty(1);
        public void PreviousDifficulty() => ChangeDifficulty(-1);

        void ChangeDifficulty(int step)
        {
            if (State != GameState.Menu) return;
            Difficulty = (Difficulty)(((int)Difficulty + step + 3) % 3);
            PlayerPrefs.SetInt(DifficultyKey, (int)Difficulty);
            PlayerPrefs.Save();
            SetState(State); // обновить надписи
        }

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
