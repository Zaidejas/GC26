using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GC26.Flpdrgn
{
    // Пиксельный интерфейс (вариант C): меню, счёт, шкала рывка, пауза, экран проигрыша.
    // Всё создаётся кодом при запуске. Рамки и тени — Outline/Shadow без размытия, как в ретро-аркадах.
    public class UIManager : MonoBehaviour
    {
        static readonly Color Dark = new Color32(0x2b, 0x13, 0x20, 0xff);    // тёмно-сливовый фон плашек
        static readonly Color Cream = new Color32(0xf6, 0xe7, 0xc8, 0xff);   // светлые рамки и текст
        static readonly Color Accent = new Color32(0xff, 0x8a, 0x3d, 0xff);  // главная кнопка
        static readonly Color Gold = new Color32(0xff, 0xd3, 0x6b, 0xff);    // рекорд, подсказка рывка
        static readonly Color Red = new Color32(0xff, 0x5a, 0x5a, 0xff);     // GAME OVER
        static readonly Color Dim = new Color(0.169f, 0.075f, 0.125f, 0.72f); // затемнение под паузой и проигрышем
        static readonly Color DropShadow = new Color32(0x14, 0x08, 0x0e, 0xff); // непрозрачная: полупрозрачные копии Outline накладываются пятнами
        static readonly Color EmptyCellColor = new Color(0.36f, 0.17f, 0.22f);  // пустая ячейка заряда
        static readonly Color ChargeColorA = new Color(1f, 0.28f, 0.13f);       // первая ячейка — красно-оранжевая
        static readonly Color ChargeColorB = new Color(1f, 0.52f, 0.25f);       // последняя — светлее
        static readonly Color DashColor = new Color(1f, 0.45f, 0.1f);           // рывок идёт

        const float Border = 12f; // толщина пиксельной рамки (макет 270 px шириной, здесь 1080 — всё ×4)

        // Картинка из концепта (её подставляет PrototypeSceneBuilder).
        [SerializeField] Sprite emberIcon;  // пламя слева от шкалы

        Font font;
        GameObject menuPanel, readyHint, pauseButton, pausePanel, gameOverPanel, dashBar;
        Text scoreText, menuBestText, pauseScoreText, gameOverScoreText, gameOverBestText;
        Image dashFill, dashBulb, dashIcon; // шкала-термометр: огонь в трубке, колба с пламенем
        int dashCount = 5;
        const float TubeHeight = 820f;
        Sprite roundSprite, circleSprite; // скруглённый прямоугольник (9-slice) и круг, оба с пиксельными ступеньками
        GameObject helpPanel, settingsPanel, confirmPanel; // плашки поверх меню и игры
        Text confirmText, debugModeText, debugText, musicText, soundText;
        UnityAction confirmYes; // что сделать по YES в окне подтверждения
        GameObject debugFillButton; // режим отладки: заполнить шкалу рывка одним нажатием
        Text dashHint;   // «Свайп влево — рывок!» над шкалой, когда она полная
        Text aimHint;    // подсказка во время прицеливания
        RectTransform tapFinger; // палец «тапни сюда» перед стартом
        GameObject livesRow;     // сердца сверху слева
        Text levelText;          // «< NORMAL >» в меню
        Text difficultyTag;      // сложность под сердцами во время игры
        Text stageTitle, stageName; // «STAGE 3 / DEEP CAVE» в центре на новом этапе
        float stageShownAt = -10f;
        static readonly string[] StageNames = { "", "", "TWILIGHT CAVE", "DEEP CAVE", "DARK HOLLOW", "THE ABYSS" };
        static readonly Color StageNameColor = new Color32(0xd7, 0xb9, 0xff, 0xff);
        static readonly Color EasyColor = new Color32(0x7e, 0xe0, 0x8a, 0xff);
        Image[] hearts;
        Sprite heartFull, heartEmpty;

        // Пиксельное сердце: # — контур, . — заливка, + — блик.
        static readonly string[] HeartPixels =
        {
            " ##   ## ",
            "#+.# #..#",
            "#...#...#",
            "#.......#",
            " #.....# ",
            "  #...#  ",
            "   #.#   ",
            "    #    ",
        };
        Text tapText;            // TAP TAP! над пальцем

        // Пиксельный палец, указывающий вверх: # — контур, . — заливка. Рисуется в текстуру при запуске.
        static readonly string[] FingerPixels =
        {
            "    ##      ",
            "   #..#     ",
            "   #..#     ",
            "   #..#     ",
            "   #..####  ",
            "   #..#..## ",
            " ###..#..#.#",
            "#..#.......#",
            "#..........#",
            "#..........#",
            " #.........#",
            " #........# ",
            "  #.......# ",
            "  #.......# ",
            "  ######### ",
        };

        void Awake()
        {
            // Пиксельный шрифт лежит в Resources/gc26_flpdrgn/ (правило 4); если его нет — стандартный.
            font = Resources.Load<Font>(FlpdrgnGame.Id + "/PressStart2P");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            GameInput.uiButtons.Clear(); // кнопки прошлой постройки больше не существуют
            BuildInterface();
        }

        void Start()
        {
            FlpdrgnGame.Instance.StateChanged += Show;
            FlpdrgnGame.Instance.BackInMenu += Back;
            FlpdrgnGame.Instance.StageChanged += ShowStage;
            Show(FlpdrgnGame.Instance.State);
        }

        void OnDestroy()
        {
            if (FlpdrgnGame.Instance == null) return;
            FlpdrgnGame.Instance.StateChanged -= Show;
            FlpdrgnGame.Instance.BackInMenu -= Back;
            FlpdrgnGame.Instance.StageChanged -= ShowStage;
        }

        void ShowStage(int stage)
        {
            stageTitle.text = "STAGE " + stage;
            stageName.text = stage < StageNames.Length ? StageNames[stage] : "";
            stageShownAt = Time.unscaledTime;
        }

        // Esc / Back на стартовом экране: закрыть открытую плашку, а если её нет — спросить про выход.
        void Back()
        {
            if (confirmPanel.activeSelf) confirmPanel.SetActive(false);
            else if (helpPanel.activeSelf) helpPanel.SetActive(false);
            else if (settingsPanel.activeSelf) settingsPanel.SetActive(false);
            else AskLobby();
        }

        // Выход в меню GC26 — только после «YES» (требование: выход с подтверждением).
        void AskLobby() => Confirm("LEAVE THE GAME?", FlpdrgnGame.Instance.Lobby);

        void Confirm(string question, UnityAction onYes)
        {
            confirmText.text = question;
            confirmYes = onYes;
            confirmPanel.SetActive(true);
        }

        void ToggleDebug()
        {
            FlpdrgnGame game = FlpdrgnGame.Instance;
            game.DebugMode = !game.DebugMode;
            debugModeText.text = game.DebugMode ? "DEBUG MODE: ON" : "DEBUG MODE: OFF";
            Show(game.State);
        }

        void Update()
        {
            FlpdrgnGame game = FlpdrgnGame.Instance;
            scoreText.text = game.Score.ToString();

            // Экран проигрыша появляется не сразу, а когда дракон успел упасть.
            gameOverPanel.SetActive(game.CanRestart);

            UpdateDashBar();

            // Надпись этапа: первые 0,6 с мигает, всего держится 1,8 с.
            float shown = Time.unscaledTime - stageShownAt;
            bool stageVisible = game.State == GameState.Playing && shown < 1.8f
                && (shown > 0.6f || Mathf.Repeat(shown * 5f, 1f) < 0.6f);
            stageTitle.gameObject.SetActive(stageVisible);
            stageName.gameObject.SetActive(stageVisible);
            for (int i = 0; i < hearts.Length; i++)
                hearts[i].sprite = i < game.Lives ? heartFull : heartEmpty;

            // Режим отладки: кадры в секунду, состояние и огоньки в левом верхнем углу.
            debugText.gameObject.SetActive(game.DebugMode);
            if (game.DebugMode)
            {
                DashAbility dash = DashAbility.Instance;
                debugText.text = $"FPS {1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime):0}\n{game.State}\n"
                    + (dash != null ? $"EMBERS {dash.Embers}/{dash.EmbersNeeded}" : "");
            }

            // Палец «нажимает» на экран, надпись подпрыгивает в такт.
            if (readyHint.activeSelf)
            {
                float press = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f));
                tapFinger.anchoredPosition = new Vector2(0, -150 - press * 40);
                tapText.transform.localScale = Vector3.one * (press > 0.5f ? 1.1f : 1f);
            }
        }

        // Шкала рывка: деления загораются от огоньков, во время рывка — гаснут по мере того, как он заканчивается.
        void UpdateDashBar()
        {
            DashAbility dash = DashAbility.Instance;
            if (dash == null) return;

            // Огонь в трубке: огоньки поднимают его ступенями, во время рывка он опускается и мерцает.
            float level = dash.IsDashing ? dash.DashLeft01 : dash.Embers / (float)dashCount;
            dashFill.gameObject.SetActive(level > 0f);
            ((RectTransform)dashFill.transform).sizeDelta = new Vector2(-20f, Mathf.Max(36f, TubeHeight * level));
            dashFill.color = dash.IsDashing
                ? Color.Lerp(DashColor, Color.yellow, Mathf.PingPong(Time.time * 6f, 1f))
                : Color.Lerp(ChargeColorA, ChargeColorB, level);

            // Пламя-значок «дышит», когда шкала полная.
            float pulse = dash.IsReady ? 1f + Mathf.Sin(Time.unscaledTime * 8f) * 0.12f : 1f;
            dashBulb.transform.localScale = Vector3.one * pulse;

            bool playing = FlpdrgnGame.Instance.State == GameState.Playing;
            dashHint.gameObject.SetActive(playing && dash.IsReady);
            // Мигает рывками, а не плавно — по-аркадному.
            dashHint.color = Mathf.Repeat(Time.unscaledTime * 3f, 1f) < 0.5f ? Gold : Accent;
            aimHint.gameObject.SetActive(playing && dash.IsAiming);
        }

        // Включаем нужные плашки под текущее состояние игры.
        void Show(GameState state)
        {
            FlpdrgnGame game = FlpdrgnGame.Instance;

            menuPanel.SetActive(state == GameState.Menu);
            readyHint.SetActive(state == GameState.Ready);
            scoreText.gameObject.SetActive(state != GameState.Menu);
            pauseButton.SetActive(state == GameState.Playing);
            pausePanel.SetActive(state == GameState.Paused);
            dashBar.SetActive(state != GameState.Menu);
            livesRow.SetActive(state != GameState.Menu);
            difficultyTag.gameObject.SetActive(state != GameState.Menu);
            debugFillButton.SetActive(game.DebugMode && state == GameState.Playing);
            if (state != GameState.Menu)
            {
                helpPanel.SetActive(false);
                settingsPanel.SetActive(false);
            }
            confirmPanel.SetActive(false);

            string level = game.Difficulty.ToString().ToUpperInvariant();
            Color levelColor = game.Difficulty == Difficulty.Easy ? EasyColor : game.Difficulty == Difficulty.Hard ? Red : Gold;
            menuBestText.text = $"BEST {game.BestScore:D3}";
            levelText.text = $"<  <color=#{ColorUtility.ToHtmlStringRGB(levelColor)}>{level} x{game.ScoreMultiplier}</color>  >";
            difficultyTag.text = $"{level} x{game.ScoreMultiplier}";
            difficultyTag.color = levelColor;
            pauseScoreText.text = $"SCORE {game.Score:D3}";
            gameOverScoreText.text = game.Score.ToString();
            gameOverBestText.text = game.NewBest ? "NEW BEST!" : $"BEST {game.BestScore:D3}";
        }

        void BuildInterface()
        {
            roundSprite = RoundSprite(8);
            circleSprite = CircleSprite(16);
            // Холст: всё, что на нём, рисуется поверх игры. Размеры заданы для экрана 1080 × 1920.
            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0f; // телефоны вытянуты по-разному: держим ширину 1080, высота плавает

            // EventSystem нужен, чтобы кнопки реагировали на клики и тапы.
            // В оболочке GC26 он уже есть (общий от рабочего стола), свой нужен только при запуске сцены отдельно.
            if (FindAnyObjectByType<EventSystem>() == null)
                SceneManager.MoveGameObjectToScene(
                    new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)), gameObject.scene);

            // Полноэкранные плашки — на весь холст, а счёт, пауза и шкала — внутри безопасной зоны,
            // чтобы не уйти под вырез камеры.
            Transform canvasRoot = canvasObject.transform;
            var safe = (RectTransform)Box(canvasRoot, "SafeArea", Vector2.zero, Vector2.zero).transform;
            Rect area = Screen.safeArea;
            safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            Transform root = safe;
            FlpdrgnGame game = FlpdrgnGame.Instance;

            // Главное меню — отдельный непрозрачный экран, игру за ним не видно.
            menuPanel = FullScreen(canvasRoot, "MenuPanel", Dark);
            // Крупное название без рамки, рекорд, а кнопки узким столбиком в нижней трети.
            Text titleTop = Label(menuPanel.transform, "FLAPPY", new Vector2(0, 580), 120, Cream);
            HardShadow(titleTop, 14, DropShadow);
            Text titleBottom = Label(menuPanel.transform, "DRAGON", new Vector2(0, 430), 120, Accent);
            HardShadow(titleBottom, 14, DropShadow);
            menuBestText = Badge(menuPanel.transform, new Vector2(0, 270), new Vector2(480, 80));
            MakeButton(menuPanel.transform, "PlayButton", "START", new Vector2(0, -90), Accent, Dark, Cream, game.OpenReady, new Vector2(620, 150), 52);
            // Сложность: тап листает EASY → NORMAL → HARD по кругу, рядом множитель очков.
            Button level = MakeButton(menuPanel.transform, "LevelButton", "NORMAL", new Vector2(0, -265), Dark, Cream, Cream, null, new Vector2(620, 100), 30);
            levelText = level.GetComponentInChildren<Text>();
            HalfButton(level.transform, "Previous", 0f, game.PreviousDifficulty);
            HalfButton(level.transform, "Next", 0.5f, game.NextDifficulty);
            MakeButton(menuPanel.transform, "HelpButton", "HOW TO PLAY", new Vector2(0, -410), Cream, Dark, Cream, () => helpPanel.SetActive(true), new Vector2(620, 100), 30);
            MakeButton(menuPanel.transform, "SettingsButton", "SETTINGS", new Vector2(0, -555), Cream, Dark, Cream, () => settingsPanel.SetActive(true), new Vector2(620, 100), 30);
            LobbyButton(menuPanel.transform, new Vector2(0, -710), 620, 120, 34);
            Text version = Label(menuPanel.transform, "v" + FlpdrgnGame.Version, new Vector2(0, 70), 28, Cream);
            Pin(version.gameObject, 0);

            // Перед стартом: игра видна, внизу палец тапает по экрану и мигает TAP TAP!
            readyHint = Box(root, "ReadyHint", new Vector2(0, -450), new Vector2(600, 500));
            tapText = Label(readyHint.transform, "TAP TAP!", new Vector2(0, 120), 72, Cream);
            HardShadow(tapText, 10, Dark);
            tapFinger = (RectTransform)Box(readyHint.transform, "Finger", Vector2.zero, new Vector2(144, 180)).transform;
            var finger = tapFinger.gameObject.AddComponent<Image>();
            finger.sprite = PixelSprite(FingerPixels, Dark, Cream);
            finger.raycastTarget = false;
            HardShadow(finger, 12, DropShadow);

            // Счёт и пауза привязаны к верху экрана, шкала рывка — к низу.
            scoreText = Label(root, "0", new Vector2(0, -200), 140, Cream);
            Pin(scoreText.gameObject, 1);
            HardShadow(scoreText, 16, Dark);

            // Кнопка паузы: светлый квадрат с двумя тёмными полосками
            pauseButton = MakeButton(root, "PauseButton", "", new Vector2(420, -130), Cream, Dark, Dark, game.Pause, new Vector2(150, 150)).gameObject;
            Pin(pauseButton, 1);

            // Жизни: пиксельные сердца сверху слева, потерянные — тёмные.
            heartFull = PixelSprite(HeartPixels, Dark, Red, new Color32(0xff, 0xd0, 0xc8, 0xff));
            heartEmpty = PixelSprite(HeartPixels, Dark, EmptyCellColor, EmptyCellColor);
            livesRow = Box(root, "Lives", new Vector2(-290, -130), new Vector2(420, 100));
            Pin(livesRow, 1);
            difficultyTag = Label(root, "", new Vector2(-290, -215), 26, Gold);
            Pin(difficultyTag.gameObject, 1);
            difficultyTag.alignment = TextAnchor.MiddleLeft;
            ((RectTransform)difficultyTag.transform).sizeDelta = new Vector2(420, 50);
            HardShadow(difficultyTag, 6, Dark);
            int maxLives = game.MaxLives;
            hearts = new Image[maxLives];
            for (int i = 0; i < maxLives; i++)
            {
                hearts[i] = Box(livesRow.transform, "Heart", new Vector2(-165 + i * 110, 0), new Vector2(90, 80)).AddComponent<Image>();
                hearts[i].raycastTarget = false;
                HardShadow(hearts[i], 8, DropShadow);
            }
            Bar(pauseButton.transform, new Vector2(-22, 0));
            Bar(pauseButton.transform, new Vector2(22, 0));

            // Шкала рывка — «термометр» у левого края по центру: трубка, огонь поднимается снизу,
            // в круглой колбе пламя. Отдельной кнопки рывка нет — рывок делается свайпом влево.
            dashBar = Box(root, "DashBar", new Vector2(70, 40), new Vector2(120, 1000));
            var barRect = (RectTransform)dashBar.transform;
            barRect.anchorMin = barRect.anchorMax = new Vector2(0f, 0.5f);
            Image tube = Rounded(Box(dashBar.transform, "Tube", new Vector2(0, 150), new Vector2(56, TubeHeight)).AddComponent<Image>(), Dark, 28f);
            tube.raycastTarget = false;
            Frame(tube, Cream, Border);
            HardShadow(tube, 12, DropShadow);
            dashFill = Rounded(Box(tube.transform, "Fire", Vector2.zero, Vector2.zero).AddComponent<Image>(), ChargeColorA, 18f);
            var fillRect = (RectTransform)dashFill.transform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(1, 0);
            fillRect.pivot = new Vector2(0.5f, 0);
            fillRect.anchoredPosition = new Vector2(0, 10);
            dashFill.raycastTarget = false;
            DashAbility dash = DashAbility.Instance;
            dashCount = dash != null ? dash.EmbersNeeded : 5;
            for (int i = 1; i < dashCount; i++) // риски между зарядами
            {
                var notch = Box(tube.transform, "Notch", new Vector2(0, -TubeHeight / 2 + TubeHeight * i / dashCount), new Vector2(56, 8)).AddComponent<Image>();
                notch.color = Dark;
                notch.raycastTarget = false;
            }
            dashBulb = Box(dashBar.transform, "Bulb", new Vector2(0, -300), new Vector2(110, 110)).AddComponent<Image>();
            dashBulb.sprite = circleSprite;
            dashBulb.color = Dark;
            dashBulb.raycastTarget = false;
            Frame(dashBulb, Cream, Border);
            HardShadow(dashBulb, 12, DropShadow);
            dashIcon = Box(dashBulb.transform, "DashIcon", Vector2.zero, new Vector2(52, 74)).AddComponent<Image>();
            dashIcon.sprite = emberIcon;
            dashIcon.preserveAspect = true;
            dashIcon.raycastTarget = false;

            stageTitle = Label(root, "", new Vector2(0, 470), 64, Cream);
            HardShadow(stageTitle, 10, Dark);
            stageName = Label(root, "", new Vector2(0, 390), 36, StageNameColor);
            HardShadow(stageName, 6, Dark);
            stageTitle.gameObject.SetActive(false);
            stageName.gameObject.SetActive(false);

            dashHint = Label(root, "<< SWIPE TO DASH!", new Vector2(0, 170), 40, Gold);
            Pin(dashHint.gameObject, 0);
            HardShadow(dashHint, 8, Dark);
            dashHint.gameObject.SetActive(false);
            aimHint = Label(root, "AIM AND RELEASE", new Vector2(0, 450), 52, Cream);
            HardShadow(aimHint, 8, Dark);
            aimHint.gameObject.SetActive(false);

            // Пауза
            pausePanel = FullScreen(canvasRoot, "PausePanel", Dim);
            GameObject pauseBox = Panel(pausePanel.transform, "PauseBox", new Vector2(0, 60), new Vector2(820, 1000));
            Label(pauseBox.transform, "PAUSE", new Vector2(0, 370), 80, Cream);
            pauseScoreText = Label(pauseBox.transform, "", new Vector2(0, 250), 40, Gold);
            MakeButton(pauseBox.transform, "ResumeButton", "RESUME", new Vector2(0, 80), Accent, Dark, Cream, game.Resume, new Vector2(660, 180), 48);
            MakeButton(pauseBox.transform, "PauseMenuButton", "MENU", new Vector2(0, -130), Dark, Cream, Cream, game.ToMenu, new Vector2(660, 160), 40);
            LobbyButton(pauseBox.transform, new Vector2(0, -330), 660);

            // Проигрыш
            gameOverPanel = FullScreen(canvasRoot, "GameOverPanel", Dim);
            GameObject overBox = Panel(gameOverPanel.transform, "GameOverBox", new Vector2(0, 120), new Vector2(820, 1340));
            Text over = Label(overBox.transform, "GAME\nOVER", new Vector2(0, 520), 72, Red);
            over.lineSpacing = 1.4f;
            ((RectTransform)over.transform).sizeDelta = new Vector2(800, 260);
            gameOverScoreText = Label(overBox.transform, "", new Vector2(0, 290), 160, Cream);
            HardShadow(gameOverScoreText, 16, Color.black);
            gameOverBestText = Badge(overBox.transform, new Vector2(0, 140), new Vector2(640, 90));
            MakeButton(overBox.transform, "RetryButton", "RETRY", new Vector2(0, -40), Accent, Dark, Cream, game.Restart, new Vector2(660, 180), 48);
            MakeButton(overBox.transform, "MenuButton", "MENU", new Vector2(0, -250), Dark, Cream, Cream, game.ToMenu, new Vector2(660, 160), 40);
            LobbyButton(overBox.transform, new Vector2(0, -450), 660);
            gameOverPanel.SetActive(false);

            // Режим отладки: текст в углу и кнопка «+5» (заполнить шкалу рывка) во время игры.
            debugText = Label(root, "", new Vector2(-240, -370), 28, Gold);
            Pin(debugText.gameObject, 1);
            debugText.alignment = TextAnchor.UpperLeft;
            ((RectTransform)debugText.transform).sizeDelta = new Vector2(520, 160);
            HardShadow(debugText, 6, Dark);
            debugFillButton = MakeButton(root, "DebugFillButton", "+5", new Vector2(-260, -560), Gold, Dark, Dark,
                () => { if (DashAbility.Instance != null) DashAbility.Instance.TestFillEmbers(); }, new Vector2(150, 150), 40).gameObject;
            Pin(debugFillButton, 1);

            // Как играть
            helpPanel = FullScreen(canvasRoot, "HelpPanel", Dark);
            GameObject helpBox = Panel(helpPanel.transform, "HelpBox", new Vector2(0, 60), new Vector2(880, 1240));
            Label(helpBox.transform, "HOW TO PLAY", new Vector2(0, 520), 56, Accent);
            Text help = Label(helpBox.transform,
                "TAP: FLAP WINGS\n\nFLY BETWEEN ROCKS:\nEASY x1  NORMAL x2\nHARD x3 POINTS\n\nEMBERS FILL\nTHE DASH BAR\n\n"
                + "FULL BAR: SWIPE LEFT,\nAIM AND RELEASE.\nDASH SMASHES ROCKS\n\n3 LIVES: A HIT COSTS ONE\n\nESC / BACK: PAUSE", new Vector2(0, 40), 32, Cream);
            help.lineSpacing = 1.5f;
            ((RectTransform)help.transform).sizeDelta = new Vector2(820, 820);
            MakeButton(helpBox.transform, "HelpBackButton", "BACK", new Vector2(0, -500), Accent, Dark, Cream, () => helpPanel.SetActive(false), new Vector2(660, 160), 44);
            helpPanel.SetActive(false);

            // Настройки
            settingsPanel = FullScreen(canvasRoot, "SettingsPanel", Dark);
            GameObject settingsBox = Panel(settingsPanel.transform, "SettingsBox", new Vector2(0, 40), new Vector2(820, 1180));
            Label(settingsBox.transform, "SETTINGS", new Vector2(0, 470), 64, Cream);
            FlpdrgnAudio audio = game.Audio;
            musicText = MakeButton(settingsBox.transform, "MusicButton", "MUSIC", new Vector2(0, 310), Cream, Dark, Cream,
                () => { audio.ToggleMusic(); musicText.text = audio.MusicOn ? "MUSIC: ON" : "MUSIC: OFF"; }, new Vector2(700, 140), 36)
                .GetComponentInChildren<Text>();
            musicText.text = audio.MusicOn ? "MUSIC: ON" : "MUSIC: OFF";
            soundText = MakeButton(settingsBox.transform, "SoundButton", "SOUND", new Vector2(0, 130), Cream, Dark, Cream,
                () => { audio.ToggleSound(); soundText.text = audio.SoundOn ? "SOUND: ON" : "SOUND: OFF"; }, new Vector2(700, 140), 36)
                .GetComponentInChildren<Text>();
            soundText.text = audio.SoundOn ? "SOUND: ON" : "SOUND: OFF";
            debugModeText = MakeButton(settingsBox.transform, "DebugButton", "DEBUG MODE: OFF", new Vector2(0, -50), Cream, Dark, Cream, ToggleDebug, new Vector2(700, 140), 36)
                .GetComponentInChildren<Text>();
            MakeButton(settingsBox.transform, "ResetBestButton", "RESET BEST", new Vector2(0, -230), Cream, Dark, Cream,
                () => Confirm("RESET ALL BEST SCORES?", FlpdrgnGame.Instance.ResetBest), new Vector2(700, 140), 40);
            MakeButton(settingsBox.transform, "SettingsBackButton", "BACK", new Vector2(0, -420), Accent, Dark, Cream, () => settingsPanel.SetActive(false), new Vector2(700, 150), 44);
            settingsPanel.SetActive(false);

            // Подтверждение — поверх всего
            confirmPanel = FullScreen(canvasRoot, "ConfirmPanel", Dim);
            GameObject confirmBox = Panel(confirmPanel.transform, "ConfirmBox", new Vector2(0, 60), new Vector2(820, 620));
            confirmText = Label(confirmBox.transform, "", new Vector2(0, 170), 32, Cream);
            MakeButton(confirmBox.transform, "YesButton", "YES", new Vector2(0, -20), Accent, Dark, Cream, () => { confirmPanel.SetActive(false); confirmYes?.Invoke(); }, new Vector2(560, 160), 48);
            MakeButton(confirmBox.transform, "NoButton", "NO", new Vector2(0, -210), Dark, Cream, Cream, () => confirmPanel.SetActive(false), new Vector2(560, 150), 44);
            confirmPanel.SetActive(false);
        }

        // Невидимая половина кнопки (левая с x=0, правая с x=0.5): у строки сложности «<» и «>» работают раздельно.
        void HalfButton(Transform parent, string name, float fromX, UnityAction onClick)
        {
            var half = Box(parent, name, Vector2.zero, Vector2.zero);
            var rect = (RectTransform)half.transform;
            rect.anchorMin = new Vector2(fromX, 0f);
            rect.anchorMax = new Vector2(fromX + 0.5f, 1f);
            var image = half.AddComponent<Image>();
            image.color = Color.clear; // ловит нажатия, но не рисуется
            var button = half.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => FlpdrgnGame.Instance.Audio.Play(Sfx.Click));
            button.onClick.AddListener(onClick);
        }

        // Кнопка Lobby (правило 9): надпись ровно «Lobby», выход в меню GC26 через exit(score).
        void LobbyButton(Transform parent, Vector2 position, float width, float height = 160f, int fontSize = 44) =>
            MakeButton(parent, "LobbyButton", "Lobby", position, Dark, Cream, Cream, AskLobby, new Vector2(width, height), fontSize);

        // Пустой прямоугольник нужного размера в нужном месте (0, 0 — центр родителя).
        GameObject Box(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var box = new GameObject(name, typeof(RectTransform));
            box.transform.SetParent(parent, false);
            var rect = (RectTransform)box.transform;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return box;
        }

        // Привязать элемент к верху (1) или низу (0) экрана по центру: позиция считается от этого края.
        static void Pin(GameObject element, float anchorY)
        {
            var rect = (RectTransform)element.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, anchorY);
        }

        // Скруглённые углы радиусом radius единиц холста: 9-slice спрайт с углом в 8 «пикселей»,
        // растянутый так, что ступеньки остаются пиксельными, как у шрифта.
        Image Rounded(Image image, Color color, float radius)
        {
            image.sprite = roundSprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 8f / radius;
            image.color = color;
            return image;
        }

        static Sprite RoundSprite(int r)
        {
            int size = 2 * r + 2;
            var texture = new Texture2D(size, size) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // Ближайшая точка «внутреннего» прямоугольника: дальше r от неё — уже за углом.
                    float cx = Mathf.Clamp(x + 0.5f, r, size - r), cy = Mathf.Clamp(y + 0.5f, r, size - r);
                    bool inside = (new Vector2(x + 0.5f - cx, y + 0.5f - cy)).sqrMagnitude <= r * r;
                    texture.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        }

        static Sprite CircleSprite(int size)
        {
            var texture = new Texture2D(size, size) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            float c = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    texture.SetPixel(x, y, (new Vector2(x + 0.5f - c, y + 0.5f - c)).sqrMagnitude <= c * c ? Color.white : Color.clear);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        // Спрайт из строк-«пикселей»: # — контур, . — заливка, пробел — прозрачно. Без сглаживания.
        static Sprite PixelSprite(string[] rows, Color outline, Color fill, Color highlight = default)
        {
            int width = rows[0].Length, height = rows.Length;
            var texture = new Texture2D(width, height) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    char c = x < rows[y].Length ? rows[y][x] : ' ';
                    // Строки идут сверху вниз, а у текстуры y растёт снизу вверх.
                    texture.SetPixel(x, height - 1 - y, c == '#' ? outline : c == '.' ? fill : c == '+' ? highlight : Color.clear);
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
        }

        // Затемнение на весь экран; заодно не даёт тапам пройти в игру.
        GameObject FullScreen(Transform parent, string name, Color color)
        {
            GameObject box = Box(parent, name, Vector2.zero, Vector2.zero);
            var rect = (RectTransform)box.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            box.AddComponent<Image>().color = color;
            return box;
        }

        // Табличка: тёмная плашка, светлая рамка, снаружи ещё тёмная рамка и тень.
        GameObject Panel(Transform parent, string name, Vector2 position, Vector2 size)
        {
            GameObject panel = Box(parent, name, position, size);
            var image = Rounded(panel.AddComponent<Image>(), Dark, 48f);
            Frame(image, Cream, Border);
            Frame(image, Dark, Border * 2);
            HardShadow(image, 32, DropShadow);
            return panel;
        }

        // Золотая плашка с тёмным текстом (рекорд). Возвращает текст, чтобы его менять.
        Text Badge(Transform parent, Vector2 position, Vector2 size)
        {
            var back = Rounded(Box(parent, "Badge", position, size).AddComponent<Image>(), Gold, 24f);
            back.raycastTarget = false;
            return Label(back.transform, "", Vector2.zero, 36, Dark);
        }

        Text Label(Transform parent, string text, Vector2 position, int fontSize, Color color)
        {
            var label = Box(parent, "Label", position, new Vector2(1000, fontSize * 1.6f)).AddComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = fontSize;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.raycastTarget = false; // текст не перехватывает нажатия
            return label;
        }

        Button MakeButton(Transform parent, string name, string text, Vector2 position, Color fill, Color textColor,
            Color frameColor, UnityAction onClick, Vector2 size, int fontSize = 48)
        {
            GameObject box = Box(parent, name, position, size);
            var image = Rounded(box.AddComponent<Image>(), fill, Mathf.Min(40f, size.y / 2f));
            Frame(image, frameColor, Border);
            HardShadow(image, 16, Dark);
            var button = box.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => FlpdrgnGame.Instance.Audio.Play(Sfx.Click));
            if (onClick != null) button.onClick.AddListener(onClick);
            if (text != "") Label(box.transform, text, Vector2.zero, fontSize, textColor);

            GameInput.uiButtons.Add((RectTransform)box.transform);
            return button;
        }

        // Сплошная рамка: Outline рисует копии по четырём диагоналям, для прямоугольника это ровная обводка.
        static void Frame(Graphic graphic, Color color, float width)
        {
            var outline = graphic.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(width, width);
            outline.useGraphicAlpha = false;
        }

        // Жёсткая тень вниз-вправо, без размытия.
        static void HardShadow(Graphic graphic, float offset, Color color)
        {
            var shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = color;
            shadow.effectDistance = new Vector2(offset, -offset);
            shadow.useGraphicAlpha = false;
        }


        // Тёмная полоска для значка паузы.
        void Bar(Transform parent, Vector2 position)
        {
            var bar = Box(parent, "Bar", position, new Vector2(24, 70)).AddComponent<Image>();
            bar.color = Dark;
            bar.raycastTarget = false;
        }
    }
}
