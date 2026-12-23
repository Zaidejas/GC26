using GC26.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GC26.Subwaysurfers
{
    // Что показать сразу после перезапуска
    public enum StartMode { Menu, Shop, Tutorial, Run }

    // Одна сессия «меню → забег → поимка»: собирает мир из кода, ведёт забег, рисует меню, магазин и HUD.
    // Перезапуск — это новая сессия: SubwaysurfersGame удаляет этот объект со всеми детьми и создаёт другой.
    public class RunSession : MonoBehaviour
    {
        enum State { Menu, Shop, Help, Settings, Running, Paused, Revive, Caught }

        const float StartSpeed = 10f;
        const float MaxSpeed = 28f;
        const float SpeedRampTime = 300f;
        const float ScooterSpeedFactor = 1.4f;
        public const float EnergySpeedFactor = 1.25f;
        const float ScooterClearDistance = 40f;   // сколько метров впереди расчищается после аварии самоката
        const float RestartDelay = 0.8f;
        const float GrazeDepth = 0.3f;
        const string BestKey = "best_distance", DebugKey = "debug_mode";
        const int DebugCredits = 1000;
        // Второй шанс: после поимки можно продолжить за кредиты. Цена удваивается: 1000, 2000, 4000…
        const int ReviveBaseCost = 1000;
        const float ReviveTime = 5f;   // столько секунд висит предложение

        SubwaysurfersGame game;
        Music music;
        bool resultSaved;
        int oldFrameRate;

        readonly InputReader input = new InputReader();
        readonly ShopScreen shop = new ShopScreen();
        State state = State.Menu;
        PlayerRunner player;
        Chaser chaser;
        TrackGenerator track;
        Camera cam;
        Tutorial tutorial;
        bool askTutorial;   // в меню открыт вопрос «Пройти обучение?»
        bool askLeave;      // поверх экрана открыт вопрос «Выйти из игры?»
        bool debugMode;
        float fps;

        float runTime, distance, scooterTimer, magnetTimer, magnetTotal, energyTimer, energyTotal, bannerTimer, caughtAt;
        int credits, scooterStock, best, locationIndex = -1;
        bool newRecord;
        int revives;
        float reviveTimer;
        string bannerText;
        Bounds prevHitbox;

        // Камера плавно переезжает между «примеркой» (Сёма лицом к нам) и видом из-за спины
        float camBack = 4.8f, camHeight = 1.8f, lookHeight = 2.4f, lookAhead;

        // Смоук-тест: EHU_Run.exe -autotest — бот проходит экраны меню, жмёт случайные кнопки в забеге,
        // пишет итог в Player.log, делает скриншоты и закрывает игру. Сохранения игрока он не трогает.
        bool autotest, shotRevive, shotOnTop, shotRun, shotHigh, shotBus, shotScooter, shotBooks;
        int autoStage;
        float autoNextInput;

        public void Init(SubwaysurfersGame owner, Music sharedMusic, StartMode mode)
        {
            game = owner;
            music = sharedMusic;
            oldFrameRate = Application.targetFrameRate;
            Application.targetFrameRate = 60;
            best = PlayerPrefs.GetInt(Progress.PrefsKey(BestKey), 0);
            debugMode = PlayerPrefs.GetInt(Progress.PrefsKey(DebugKey), 0) == 1;
            string[] args = System.Environment.GetCommandLineArgs();
            autotest = System.Array.IndexOf(args, "-autotest") >= 0;
            // -tutorialtest: бот проходит обучение и пишет шаги в Player.log
            if (System.Array.IndexOf(args, "-tutorialtest") >= 0 && mode == StartMode.Menu) { autotest = true; mode = StartMode.Tutorial; }
            SetupWorld(mode == StartMode.Tutorial);
            music.SetMood(Music.Mood.Menu);
            shop.SkinEquipped = index => player.ApplySkin(SkinCatalog.All[index]);

            // Для проверки улиц: -street начинает забег сразу на Ратушной площади
            if (System.Array.IndexOf(args, "-street") >= 0)
            {
                float street = TrackGenerator.LocationStart(1);
                player.transform.position = new Vector3(0f, 0f, street);
                chaser.transform.position = new Vector3(0f, 0f, street - 11f);
                track.Tick(street, 0f);
            }

            if (mode == StartMode.Shop) state = State.Shop;
            else if (mode != StartMode.Menu) StartRun();
        }

        void OnDestroy()
        {
            Application.targetFrameRate = oldFrameRate;
            Resources.UnloadUnusedAssets();   // меши трассы и материалы этой сессии
        }

        T Child<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        void SetupWorld(bool tutorialTrack)
        {
            cam = Child<Camera>("Main Camera");
            cam.tag = "MainCamera";
            cam.gameObject.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Sky;
            cam.fieldOfView = BaseFov(65f);
            cam.farClipPlane = 220f;
            // Сглаживание камерой: MSAA в общих настройках проекта выключен
            UniversalAdditionalCameraData camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            camData.volumeLayerMask = 0;

            // Чёрный фон по бокам, когда экран шире 9:16
            Camera back = Child<Camera>("Backdrop");
            back.clearFlags = CameraClearFlags.SolidColor;
            back.backgroundColor = Color.black;
            back.cullingMask = 0;
            back.depth = cam.depth - 1f;

            Light sun = Child<Light>("Sun");
            sun.type = LightType.Directional;
            sun.intensity = 1.05f;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.6f, 0.62f, 0.68f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Palette.Sky;
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 170f;

            track = Child<TrackGenerator>("Track");
            track.Tutorial = tutorialTrack;
            player = Child<PlayerRunner>("Player");
            player.GroundAt = track.GroundHeight;
            player.SetPreview(true);
            chaser = Child<Chaser>("Guard");
            chaser.Track = track;
            chaser.transform.position = new Vector3(0f, 0f, -11f);

            track.Tick(0f, 0f);
            FitCamera();
            UpdateCamera(1f);
        }

        void Update()
        {
            input.Poll();
            RunUi.PollPointer();
            if (input.Mute) music.ToggleMute();
            FitCamera();
            float dt = Time.deltaTime;
            if (Time.unscaledDeltaTime > 0f) fps = Mathf.Lerp(fps, 1f / Time.unscaledDeltaTime, 0.05f);
            if (autotest) AutoPlay();

            // Вопрос о выходе открывается только из меню, паузы и после поимки: забег в это время не идёт
            if (askLeave)
            {
                if (input.Back) askLeave = false;
                else if (input.KeyConfirm) Lobby();
                return;
            }

            switch (state)
            {
                case State.Menu:
                    if (askTutorial && input.Back) askTutorial = false;
                    else if (input.Back) askLeave = true;
                    else if (input.KeyConfirm || input.Jump) PressRun();
                    break;
                case State.Shop:
                case State.Help:
                case State.Settings:
                    if (input.Back) state = State.Menu;
                    break;
                case State.Running:
                    if (input.Back) Pause();
                    else Run(dt);
                    break;
                case State.Paused:
                    if (input.Back || input.KeyConfirm) Resume();
                    break;
                case State.Revive:
                    reviveTimer -= dt;
                    if (input.KeyConfirm && CanRevive) Revive();
                    else if (input.Back || reviveTimer <= 0f) Finish();
                    break;
                case State.Caught:
                    if (Time.time - caughtAt <= RestartDelay) break;
                    if (input.Back) askLeave = true;
                    else if (input.KeyConfirm || input.Restart) game.Restart(StartMode.Run);
                    break;
            }

            if (state != State.Paused) chaser.Tick(player.transform, dt, state == State.Caught || state == State.Revive);
            if (state != State.Paused) bannerTimer -= dt;
            UpdateCamera(dt);
        }

        // Перед первым забегом один раз спрашиваем, пройти ли обучение. Enter / Пробел — сразу бежать
        void PressRun()
        {
            if (askTutorial) ChooseTutorial(false);
            else if (!Tutorial.Done && !Tutorial.Asked && !autotest) askTutorial = true;
            else StartRun();
        }

        void ChooseTutorial(bool take)
        {
            askTutorial = false;
            Tutorial.MarkAsked();
            if (take) OpenTutorial();
            else StartRun();
        }

        void OpenTutorial() => game.Restart(StartMode.Tutorial);

        // На паузе не вызываются Run и Chaser.Tick, поэтому Time.timeScale трогать не нужно
        void Pause()
        {
            state = State.Paused;
            music.SetMood(Music.Mood.Caught);
        }

        void Resume()
        {
            state = State.Running;
            music.SetMood(Music.Mood.Run);
        }

        void ToMenu()
        {
            if (state == State.Paused) SaveResult();
            game.Restart(StartMode.Menu);
        }

        void ToggleDebug()
        {
            debugMode = !debugMode;
            PlayerPrefs.SetInt(Progress.PrefsKey(DebugKey), debugMode ? 1 : 0);
            PlayerPrefs.Save();
        }

        // Выход в меню GC26: кредиты и рекорд прерванного забега сохраняются, как после поимки
        void Lobby()
        {
            if (state == State.Paused) SaveResult();
            game.ExitToMenu(Mathf.FloorToInt(distance));
        }

        void StartRun()
        {
            state = State.Running;
            runTime = 0f;
            music.SetMood(Music.Mood.Run);
            player.SetPreview(false);
            prevHitbox = PlayerHitbox();
            // Автотесту даём один самокат «взаймы», не трогая запас игрока
            scooterStock = autotest ? 1 : Progress.Scooters;
            if (track.Tutorial)
            {
                tutorial = new Tutorial(track, player, chaser) { SaveProgress = !autotest };
                scooterStock = 0;   // самокат на шаге обучения даётся «взаймы»
                return;
            }
            if (FirstTime("credits")) ShowBanner(L.T("Collect blue ECTS — spend them in the shop", "Собирай синие ECTS — их можно потратить в магазине"), 3.5f);
            else if (scooterStock > 0 && FirstTime("scooter")) ShowBanner(L.T($"Scooters in stock: {scooterStock}. Shift or double-click to ride", $"Самокатов в запасе: {scooterStock}. Shift или двойной клик — поехать"), 3.5f);
        }

        // Самокат из запаса: едем быстрее, первый удар ломает самокат вместо поимки
        void StartScooter()
        {
            scooterStock--;
            if (!autotest && tutorial == null) Progress.Scooters = scooterStock;
            scooterTimer = Progress.Duration(Upgrade.Scooter);
            player.SetScooter(true);
            if (autotest) Debug.Log($"[AutoTest] scooter started at {Mathf.FloorToInt(distance)} m");
        }

        void StopScooter()
        {
            scooterTimer = 0f;
            player.SetScooter(false);
        }

        void Run(float dt)
        {
            runTime += dt;
            if (tutorial != null && tutorial.WantsScooter && scooterStock == 0 && scooterTimer <= 0f) scooterStock = 1;
            if (input.Dash && scooterTimer <= 0f && scooterStock > 0) StartScooter();
            if (scooterTimer > 0f)
            {
                scooterTimer -= dt;
                if (scooterTimer <= 0f) StopScooter();
            }
            magnetTimer -= dt;
            energyTimer -= dt;

            float speed = tutorial != null ? Tutorial.Speed : Mathf.Lerp(StartSpeed, MaxSpeed, runTime / SpeedRampTime);
            if (scooterTimer > 0f) speed *= ScooterSpeedFactor;
            if (energyTimer > 0f) speed *= EnergySpeedFactor;
            player.ForwardSpeed = speed;
            player.Tick(input, dt);
            distance = player.transform.position.z;
            track.Tick(distance, dt);

            int loc = TrackGenerator.LocationAt(distance);
            if (loc != locationIndex && tutorial == null)
            {
                locationIndex = loc;
                ShowBanner(TrackGenerator.Locations[loc].Name);
            }

            CheckPickups(dt);
            CheckObstacles();
            tutorial?.Tick(dt, scooterTimer > 0f);
        }

        // Лоб в лоб — ловят сразу. Задел боком или углом — преподаватель подбегает,
        // а если он уже рядом, то ловит.
        void CheckObstacles()
        {
            Bounds me = PlayerHitbox();
            foreach (Obstacle o in track.Obstacles)
            {
                if (o.Knocked || !o.Box.Intersects(me)) continue;

                // Приземлились сверху — это не удар. На неподвижные препятствия встаём (землю даёт трек),
                // встречного просто пропускаем
                if (prevHitbox.min.y >= o.Box.max.y - 0.15f)
                {
                    if (o.Kind == ObstacleKind.Bus) o.MarkGrazed();
                    continue;
                }

                bool solid = o.Kind == ObstacleKind.Full || o.Kind == ObstacleKind.Platform || o.Kind == ObstacleKind.Bus;
                if (scooterTimer > 0f)
                {
                    // На самокате первый удар ломает самокат вместо поимки,
                    // а препятствия на ближайших метрах исчезают — дальше трасса снова обычная
                    StopScooter();
                    o.MarkGrazed();
                    int cleared = track.ClearObstacles(distance - 2f, distance + ScooterClearDistance);
                    if (autotest)
                    {
                        Debug.Log($"[AutoTest] scooter broke on {o.Kind} at {Mathf.FloorToInt(distance)} m, cleared {cleared}");
                        Invoke(nameof(ScooterCrashShot), 0.3f);
                    }
                    break;   // список препятствий только что поменялся
                }
                if (tutorial != null)
                {
                    // В обучении не ловим: препятствие пропускает, а шаг повторится
                    if (solid) { o.MarkGrazed(); player.BounceBack(); }
                    else o.Knock();
                    tutorial.Fail();
                    continue;
                }
                if (IsHeadOn(o, me) || chaser.IsClose)
                {
                    Catch();
                    return;
                }

                if (solid)
                {
                    o.MarkGrazed();
                    player.BounceBack();   // от стены отскакиваем на прежнюю полосу
                }
                else
                {
                    o.Knock();
                }
                chaser.Alert();
            }
            prevHitbox = me;
        }

        Bounds PlayerHitbox()
        {
            Bounds box = player.Box;
            box.Expand(-0.2f);   // чуть прощаем касания краем
            return box;
        }

        // Лобовой удар: кадр назад игрок был перед препятствием и вошёл в него
        // глубоко и по ширине, и по высоте. Неглубокое перекрытие — это задел углом.
        // У автобуса передний край за кадр сдвинулся навстречу, поэтому сравниваем с его прошлым положением.
        bool IsHeadOn(Obstacle o, Bounds me)
        {
            Bounds obstacle = o.Box;
            bool cameFromFront = prevHitbox.max.z <= obstacle.min.z - o.MoveDelta;
            float overlapX = Mathf.Min(me.max.x, obstacle.max.x) - Mathf.Max(me.min.x, obstacle.min.x);
            float overlapY = Mathf.Min(me.max.y, obstacle.max.y) - Mathf.Max(me.min.y, obstacle.min.y);
            return cameFromFront && overlapX >= GrazeDepth && overlapY >= GrazeDepth;
        }

        void CheckPickups(float dt)
        {
            Vector3 me = player.transform.position + Vector3.up * 0.9f;
            foreach (Pickup p in track.Pickups)
            {
                if (p.Collected) continue;

                Vector3 pos = p.transform.position;
                bool inMagnetRange = pos.z > me.z - 1f && pos.z - me.z < 9f;
                if (magnetTimer > 0f && p.Kind == PickupKind.Credit && inMagnetRange)
                {
                    pos = Vector3.MoveTowards(pos, me, 30f * dt);
                    p.transform.position = pos;
                }
                if (!InReach(p.Kind, pos - me)) continue;

                p.Collected = true;
                p.gameObject.SetActive(false);
                if (p.Kind == PickupKind.Credit)
                {
                    credits += energyTimer > 0f ? 2 : 1;
                    music.Play(Music.Sfx.Coin);
                }
                else if (p.Kind == PickupKind.Energy)
                {
                    energyTimer = energyTotal = Progress.Duration(Upgrade.Energy);
                    music.Play(Music.Sfx.Energy);
                }
                else
                {
                    magnetTimer = magnetTotal = Progress.Duration(Upgrade.Magnet);
                    music.Play(Music.Sfx.Magnet);
                }
            }
        }

        // Кредит берём вплотную. Бонус — чуть раньше, за 2,5 м: ближе его заслоняет спина Сёмы,
        // и казалось, что он исчезает перед самым подбором
        static bool InReach(PickupKind kind, Vector3 d)
        {
            if (kind == PickupKind.Credit) return d.sqrMagnitude <= 1.1f;
            return Mathf.Abs(d.x) < 1.1f && Mathf.Abs(d.y) < 1.6f && d.z > -1f && d.z < 2.5f;
        }

        int ReviveCost => ReviveBaseCost << Mathf.Min(revives, 10);

        // Платим сначала кредитами этого забега, потом из кошелька. Автотест второй шанс получает даром, один раз
        bool CanRevive => autotest ? revives == 0 : credits + Progress.Wallet >= ReviveCost;

        void Catch()
        {
            caughtAt = Time.time;
            if (tutorial == null && CanRevive)
            {
                state = State.Revive;
                reviveTimer = ReviveTime;
                music.Play(Music.Sfx.Magnet);
                return;
            }
            Finish();
        }

        void Revive()
        {
            if (!autotest)
            {
                int cost = ReviveCost;
                int fromRun = Mathf.Min(credits, cost);
                credits -= fromRun;
                Progress.Wallet -= cost - fromRun;
            }
            revives++;

            // Как после аварии самоката: путь впереди расчищен. Шкафы-платформы не убираются —
            // если Сёма врезался в такой, ставим его наверх
            track.ClearObstacles(distance - 2f, distance + ScooterClearDistance);
            Bounds me = player.Box;
            foreach (Obstacle o in track.Obstacles)
            {
                if (o.Kind != ObstacleKind.Platform || !o.gameObject.activeSelf) continue;
                Bounds box = o.Box;
                if (box.max.y <= me.min.y + 0.1f) continue;
                if (me.max.x <= box.min.x || me.min.x >= box.max.x || me.max.z <= box.min.z - 0.5f || me.min.z >= box.max.z) continue;
                player.Respawn(box.max.y);
                break;
            }
            chaser.Calm();
            prevHitbox = PlayerHitbox();
            state = State.Running;
            music.Play(Music.Sfx.Energy);
            if (autotest) Debug.Log($"[AutoTest] revived at {Mathf.FloorToInt(distance)} m");
        }

        // Конец забега: кредиты в кошелёк, рекорд
        void Finish()
        {
            state = State.Caught;
            caughtAt = Time.time;
            music.SetMood(Music.Mood.Caught);
            SaveResult();
        }

        void SaveResult()
        {
            // Бот не трогает рекорд и кошелёк игрока, учебные кредиты в кошелёк не идут
            if (resultSaved || autotest || tutorial != null) return;
            resultSaved = true;
            Progress.Wallet += credits;
            int d = Mathf.FloorToInt(distance);
            if (d > best)
            {
                best = d;
                newRecord = true;
                PlayerPrefs.SetInt(Progress.PrefsKey(BestKey), best);
                PlayerPrefs.Save();
            }
        }

        // Подсказка показывается один раз за всё время; автотест их не расходует
        bool FirstTime(string hint) => !autotest && Progress.TakeHint(hint);

        void AutoPlay()
        {
            float t = Time.timeSinceLevelLoad;
            switch (state)
            {
                case State.Menu:
                case State.Shop:
                case State.Help:
                    // Обход экранов: магазин (скины с примеркой «Выпускника», улучшения), бонусы, меню, старт.
                    // Примерка не сохраняется: надетый скин игрока не меняется
                    if (autoStage == 0 && t > 0.8f) { autoStage++; state = State.Shop; shop.Current = ShopScreen.Tab.Skins; player.ApplySkin(SkinCatalog.All[5]); }
                    if (autoStage == 1 && t > 1.4f) { autoStage++; Screenshot("autotest_shop_skins.png"); }
                    if (autoStage == 2 && t > 1.9f) { autoStage++; shop.Current = ShopScreen.Tab.Scooters; }
                    if (autoStage == 3 && t > 2.4f) { autoStage++; Screenshot("autotest_shop_scooters.png"); }
                    if (autoStage == 4 && t > 2.9f) { autoStage++; shop.Current = ShopScreen.Tab.Upgrades; }
                    if (autoStage == 5 && t > 3.4f) { autoStage++; Screenshot("autotest_shop_upgrades.png"); }
                    if (autoStage == 6 && t > 3.9f) { autoStage++; state = State.Help; }
                    if (autoStage == 7 && t > 4.4f) { autoStage++; Screenshot("autotest_help.png"); }
                    if (autoStage == 8 && t > 4.9f) { autoStage++; state = State.Menu; player.ApplySkin(SkinCatalog.All[Progress.EquippedSkin]); }
                    if (autoStage == 9 && t > 5.4f) { autoStage++; Screenshot("autotest_menu.png"); }
                    if (autoStage == 10 && t > 5.9f) { autoStage++; StartRun(); }
                    break;
                case State.Running when tutorial != null:
                    CheckChaserClipping();
                    tutorial.AutoInput(input, scooterTimer > 0f);
                    foreach (Bus b in track.Buses)
                    {
                        float gap = b.transform.position.z - distance;
                        if (shotBus || gap < 8f || gap > 20f) continue;
                        shotBus = true;
                        Screenshot(b.IsStudent ? "autotest_student.png" : "autotest_bus.png");
                    }
                    if (tutorial.Title != autoTutorialStep)
                    {
                        autoTutorialStep = tutorial.Title;
                        Debug.Log($"[AutoTest] tutorial step {tutorial.Counter}: {tutorial.Title} at {Mathf.FloorToInt(distance)} m");
                        Invoke(nameof(TutorialShot), 0.8f);
                    }
                    if (!tutorial.FeedbackGood && tutorial.FeedbackTimer > 0f && tutorial.Feedback != autoLastFeedback)
                        Debug.Log($"[AutoTest] tutorial: {tutorial.Feedback} ({tutorial.Title})");
                    autoLastFeedback = tutorial.FeedbackTimer > 0f ? tutorial.Feedback : null;
                    if (tutorial.Finished && autoFinishAt == 0f) autoFinishAt = runTime + 1.5f;
                    if (autoFinishAt > 0f && runTime > autoFinishAt) FinishAutotest("tutorial done");
                    else if (runTime > 180f) FinishAutotest("tutorial timeout");
                    break;
                case State.Running:
                    CheckChaserClipping();
                    if (!shotRun && runTime > 6f) { shotRun = true; Screenshot("autotest_run.png"); }
                    if (!shotBus)
                    {
                        foreach (Bus bus in track.Buses)
                        {
                            float ahead = bus.transform.position.z - distance;
                            if (ahead < 12f || ahead > 30f) continue;
                            shotBus = true;
                            Screenshot("autotest_bus.png");
                            Debug.Log($"[AutoTest] bus ahead at {Mathf.FloorToInt(distance)} m");
                            break;
                        }
                    }
                    if (!shotBooks)
                    {
                        foreach (Obstacle o in track.Obstacles)
                        {
                            float ahead = o.transform.position.z - distance;
                            bool otherLane = Mathf.Abs(o.transform.position.x - player.transform.position.x) > 1f;   // не за спиной Сёмы
                            if (o.Kind != ObstacleKind.Low || o.Knocked || !otherLane || ahead < 10f || ahead > 16f) continue;
                            shotBooks = true;
                            Screenshot("autotest_books.png");
                            break;
                        }
                    }
                    if (!shotOnTop && player.Grounded && player.transform.position.y > 0.6f && player.transform.position.y < 2.1f)
                    {
                        shotOnTop = true;
                        Screenshot("autotest_on_top.png");
                        Debug.Log($"[AutoTest] landed on obstacle top y={player.transform.position.y:F2} at {Mathf.FloorToInt(distance)} m");
                    }
                    if (!shotHigh && player.Grounded && player.transform.position.y > 2.1f)
                    {
                        shotHigh = true;
                        Screenshot("autotest_high.png");
                        Debug.Log($"[AutoTest] on upper level at {Mathf.FloorToInt(distance)} m");
                    }
                    if (runTime > autoNextInput)
                    {
                        autoNextInput = runTime + 0.4f;
                        switch (Random.Range(0, 4))
                        {
                            case 0: input.Lane = Random.value < 0.5f ? -1 : 1; break;
                            case 1: input.Jump = true; break;
                            case 2: input.Slide = true; break;
                        }
                    }
                    // Через 2 с бот садится на самокат «взаймы» и снимает его
                    input.Dash = runTime > 2f && scooterStock > 0;
                    if (!shotScooter && scooterTimer > 0f && scooterTimer < Progress.Duration(Upgrade.Scooter) - 0.3f)
                    {
                        shotScooter = true;
                        Screenshot("autotest_scooter.png");
                        Debug.Log($"[AutoTest] riding scooter at {Mathf.FloorToInt(distance)} m");
                    }
                    if (runTime > 60f) FinishAutotest("timeout");
                    break;
                case State.Revive:
                    if (!shotRevive && Time.time - caughtAt > 0.6f) { shotRevive = true; Screenshot("autotest_revive.png"); }
                    if (Time.time - caughtAt > 1.2f) Revive();
                    break;
                case State.Caught:
                    if (Time.time - caughtAt > 1.5f) FinishAutotest("caught");
                    break;
            }
        }

        // Автотест: сколько кадров преследователь стоял внутри стены, шкафа или встречного (должно быть 0)
        int chaserClipFrames;

        void CheckChaserClipping()
        {
            Vector3 c = chaser.transform.position;
            var box = new Bounds(c + Vector3.up * 0.95f * chaser.transform.localScale.y, new Vector3(0.5f, 1.7f * chaser.transform.localScale.y, 0.3f));
            foreach (Obstacle o in track.Obstacles)
            {
                if (!o.gameObject.activeSelf) continue;
                if (o.Kind == ObstacleKind.Low && o.Knocked) continue;
                if (!o.Box.Intersects(box)) continue;
                chaserClipFrames++;
                if (chaserClipFrames == 1) Debug.Log($"[AutoTest] chaser inside {o.Kind} at {Mathf.FloorToInt(c.z)} m, x={c.x:F1}, y={c.y:F2}");
                return;
            }
        }

        void FinishAutotest(string reason)
        {
            Debug.Log($"[AutoTest] chaser clipping frames: {chaserClipFrames}");
            Screenshot("autotest_end.png");
            Debug.Log($"[AutoTest] {reason}: {Mathf.FloorToInt(distance)} m, {credits} ECTS, {runTime:F1} s, location {locationIndex}");
            autotest = false;
            Invoke(nameof(QuitGame), 0.5f);
        }

        void QuitGame()
        {
            if (!MicrogameRunner.IsRunning) Application.Quit();
        }

        string autoTutorialStep, autoLastFeedback;
        float autoFinishAt;
        int autoShot;

        void TutorialShot() => Screenshot($"autotest_tutorial_{++autoShot:00}.png");

        void ScooterCrashShot() => Screenshot("autotest_scooter_crash.png");

        static void Screenshot(string name)
        {
            string path = System.IO.Path.Combine(MicrogameSave.Folder(SubwaysurfersGame.Id), name);
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log($"[AutoTest] screenshot {path}");
        }

        void ShowBanner(string text, float seconds = 2f)
        {
            bannerText = text;
            bannerTimer = seconds;
        }

        void UpdateCamera(float dt)
        {
            // В меню и магазине — крупный план лицом к Сёме, в нижней части экрана; в забеге — из-за спины
            bool previewView = state == State.Menu || state == State.Shop || state == State.Help || state == State.Settings;
            Vector3 p = player.transform.position;
            float k = Mathf.Min(1f, 8f * dt);
            float slow = Mathf.Min(1f, 3f * dt);
            camBack = Mathf.Lerp(camBack, previewView ? 4.8f : 6.5f, slow);
            camHeight = Mathf.Lerp(camHeight, previewView ? 1.8f : 4.2f + p.y * 0.45f, previewView ? slow : k);
            lookHeight = Mathf.Lerp(lookHeight, previewView ? 2.4f : 1.2f + p.y * 0.6f, previewView ? slow : k);
            lookAhead = Mathf.Lerp(lookAhead, previewView ? 0f : 6f, slow);

            Vector3 c = cam.transform.position;
            c.x = Mathf.Lerp(c.x, p.x * 0.6f, k);
            c.y = camHeight;
            c.z = p.z - camBack;
            cam.transform.position = c;
            cam.transform.LookAt(new Vector3(c.x, lookHeight, p.z + lookAhead));
            float fov = 65f + (scooterTimer > 0f ? 9f : 0f) + (energyTimer > 0f ? 5f : 0f);   // на скорости кадр шире
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, BaseFov(fov), k);
        }

        // Игра вертикальная: на широком экране занимает колонку 9:16 посередине
        static Rect PlayArea()
        {
            Rect area = Screen.safeArea;
            float width = Mathf.Round(Mathf.Min(area.width, area.height * 9f / 16f));   // целые пиксели: иначе между камерой и HUD щель
            area.x = Mathf.Round(area.x + (area.width - width) / 2f);
            area.width = width;
            return area;
        }

        void FitCamera()
        {
            Rect area = PlayArea();
            bool wide = area.width < Screen.safeArea.width - 1f;
            cam.rect = wide ? new Rect(area.x / Screen.width, 0f, area.width / Screen.width, 1f) : new Rect(0f, 0f, 1f, 1f);
        }

        // Угол обзора задан для экрана 9:16. На более узких и длинных телефонах поднимаем вертикальный угол,
        // чтобы по ширине по-прежнему были видны все три полосы
        float BaseFov(float designFov)
        {
            const float designAspect = 9f / 16f;
            if (cam.aspect >= designAspect) return designFov;
            float halfWidth = Mathf.Tan(designFov * 0.5f * Mathf.Deg2Rad) * designAspect;
            return 2f * Mathf.Atan(halfWidth / cam.aspect) * Mathf.Rad2Deg;
        }

        // ---------- Интерфейс (IMGUI: работает без пакетов UI) ----------

        void OnGUI()
        {
            RunUi.Ensure();
            // Макет рассчитан на 540×960. На любом экране он целиком влезает в безопасную зону
            // (без выреза под камеру и системных полос), а лишнее место по ширине или высоте
            // отдаётся макету — так нет ни полос по краям, ни обрезанных кнопок
            Rect safe = PlayArea();
            float scale = Mathf.Min(safe.height / 960f, safe.width / 540f);
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.x, Screen.height - safe.yMax, 0f), Quaternion.identity, new Vector3(scale, scale, 1f));
            RunUi.ReadPointer();
            float w = safe.width / scale;
            float h = safe.height / scale;

            if (askLeave)
            {
                DrawLeave(w, h);
                return;
            }

            switch (state)
            {
                case State.Menu:
                    DrawMenu(w, h);
                    break;
                case State.Shop:
                    if (shop.DrawShop(w, h)) state = State.Menu;
                    break;
                case State.Help:
                    if (shop.DrawHelp(w, h)) state = State.Menu;
                    break;
                case State.Settings:
                    DrawSettings(w, h);
                    break;
                case State.Running:
                    if (chaser.IsClose) DrawDangerEdges(w, h);
                    DrawHud(w, h);
                    if (tutorial != null) DrawTutorial(w, h);
                    else if (bannerTimer > 0f) GUI.Label(new Rect(20f, 150f, w - 40f, 90f), bannerText, RunUi.Banner);
                    break;
                case State.Paused:
                    DrawHud(w, h);
                    DrawPause(w, h);
                    break;
                case State.Revive:
                    DrawHud(w, h);
                    DrawRevive(w, h);
                    break;
                case State.Caught:
                    DrawHud(w, h);
                    DrawCaught(w, h);
                    break;
            }
            if (debugMode && state == State.Running) DrawDebug(w, h);
        }

        void DrawMenu(float w, float h)
        {
            if (askTutorial)
            {
                GUI.DrawTexture(new Rect(0f, 0f, w, 560f), RunUi.Panel);
                GUI.Label(new Rect(20f, 60f, w - 40f, 120f), L.T("Play the tutorial?", "Пройти обучение?"), RunUi.Title);
                GUI.Label(new Rect(40f, 190f, w - 80f, 130f),
                    L.T("A short run that shows obstacles, bonuses and the scooter step by step. You can't get caught there. You can also play it later with the Tutorial button.", "Короткий забег: по шагам покажем препятствия, бонусы и самокат. Поймать там не могут. Пройти его можно и позже — кнопкой «Обучение» в меню."), RunUi.Text);
                if (RunUi.ButtonAt(new Rect(40f, 340f, w - 80f, 70f), L.T("Play tutorial", "Пройти обучение"))) ChooseTutorial(true);
                if (RunUi.ButtonAt(new Rect(40f, 425f, w - 80f, 60f), L.T("Just run", "Сразу бежать"))) ChooseTutorial(false);
                GUI.Label(new Rect(0f, 495f, w, 30f), L.T("Enter — just run  ·  Esc — back", "Enter — сразу бежать  ·  Esc — назад"), RunUi.Small);
                return;
            }

            // Всё меню — в верхней панели, внизу стоит Сёма в надетом скине
            GUI.DrawTexture(new Rect(0f, 0f, w, 560f), RunUi.Panel);
            // Английское название длиннее — шрифт чуть меньше, чтобы влезло в одну строку
            int titleSize = RunUi.Title.fontSize;
            RunUi.Title.fontSize = L.Ru ? titleSize : RunUi.Size(44);
            GUI.Label(new Rect(0f, 24f, w, 72f), L.T("ESCAPE FROM EHU", "ПОБЕГ ИЗ ЕГУ"), RunUi.Title);
            RunUi.Title.fontSize = titleSize;
            GUI.Label(new Rect(0f, 92f, w, 30f), "v" + SubwaysurfersGame.Version, RunUi.Small);
            GUI.Label(new Rect(0f, 124f, w, 36f), L.T($"Best: {best} m   ·   Wallet: {Progress.Wallet} ECTS", $"Рекорд: {best} м   ·   Кошелёк: {Progress.Wallet} ECTS"), RunUi.Text);
            GUI.DrawTexture(new Rect(w / 2f - 120f, 166f, 240f, 4f), RunUi.Blue);

            string controls =
                L.T("A / D or ← → — lane  ·  W / Space — jump\n", "A / D или ← → — полоса  ·  W / Пробел — прыжок\n") +
                L.T("S or ↓ — slide  ·  Shift / double-click — scooter\n", "S или ↓ — подкат  ·  Shift / двойной клик — самокат\n") +
                L.T("Yellow — jump over, blue — slide under\n", "Жёлтое — перепрыгни, синее — проскользни\n") +
                L.T("Red and oncoming — dodge, ramp — go up\n", "Красное и встречных — обойди, рампа — наверх\n") +
                L.T($"Head-on — caught at once, side hit — {Chaser.ShortName} catches up", $"Лбом — поймали сразу, боком — {Chaser.ShortName} догоняет");
            GUI.Label(new Rect(24f, 178f, w - 48f, 220f), controls, RunUi.Small);

            if (RunUi.ButtonAt(new Rect(40f, 404f, w - 80f, 70f), L.T("RUN", "БЕЖАТЬ"))) PressRun();
            float third = (w - 120f) / 3f;
            if (RunUi.ButtonAt(new Rect(40f, 486f, third, 56f), L.T("Shop", "Магазин"))) state = State.Shop;
            if (RunUi.ButtonAt(new Rect(60f + third, 486f, third, 56f), L.T("Bonuses", "Бонусы"))) state = State.Help;
            if (RunUi.ButtonAt(new Rect(80f + 2f * third, 486f, third, 56f), L.T("Tutorial", "Обучение"))) OpenTutorial();
            GUI.DrawTexture(new Rect(0f, h - 132f, w, 132f), RunUi.Panel);
            GUI.Label(new Rect(0f, h - 50f, w, 30f), L.T("Enter — run  ·  M — music", "Enter — бежать  ·  M — музыка"), RunUi.Small);
            if (RunUi.ButtonAt(new Rect(20f, h - 116f, w / 2f - 30f, 60f), L.T("Settings", "Настройки"))) state = State.Settings;
            if (RunUi.ButtonAt(new Rect(w / 2f + 10f, h - 116f, w / 2f - 30f, 60f), "Lobby")) askLeave = true;
        }

        void DrawSettings(float w, float h)
        {
            GUI.DrawTexture(new Rect(0f, 0f, w, 560f), RunUi.Panel);
            GUI.Label(new Rect(0f, 24f, w, 72f), L.T("SETTINGS", "НАСТРОЙКИ"), RunUi.Title);
            GUI.Label(new Rect(0f, 92f, w, 30f), "v" + SubwaysurfersGame.Version, RunUi.Small);

            if (RunUi.ButtonAt(new Rect(40f, 145f, w - 80f, 64f), music.Muted ? L.T("Music: off", "Музыка: выкл") : L.T("Music: on", "Музыка: вкл"), true, !music.Muted))
                music.ToggleMute();
            // Язык: на кнопке — тот, на который переключаемся
            if (RunUi.ButtonAt(new Rect(40f, 223f, w - 80f, 64f), L.T("Русский", "English"))) L.Toggle();
            if (RunUi.ButtonAt(new Rect(40f, 301f, w - 80f, 64f), debugMode ? L.T("Debug mode: on", "Режим отладки: вкл") : L.T("Debug mode: off", "Режим отладки: выкл"), true, debugMode))
                ToggleDebug();
            if (debugMode && RunUi.ButtonAt(new Rect(40f, 379f, w - 80f, 64f), $"Debug: +{DebugCredits} ECTS")) Progress.Wallet += DebugCredits;
            if (RunUi.ButtonAt(new Rect(40f, 476f, w - 80f, 64f), L.T("Back", "Назад"))) state = State.Menu;
        }

        void DrawLeave(float w, float h)
        {
            GUI.DrawTexture(new Rect(0f, 0f, w, h), RunUi.Panel);
            GUI.Label(new Rect(20f, 260f, w - 40f, 140f), L.T("LEAVE THE GAME?", "ВЫЙТИ ИЗ ИГРЫ?"), RunUi.Title);
            string saved = state == State.Paused && tutorial == null
                ? L.T("Are you sure? The run will end. Credits and the best distance are saved.", "Вы уверены? Забег закончится. Кредиты и рекорд сохранятся.")
                : L.T("Are you sure?", "Вы уверены?");
            GUI.Label(new Rect(40f, 400f, w - 80f, 80f), saved, RunUi.Text);
            if (RunUi.ButtonAt(new Rect(40f, 500f, w / 2f - 50f, 80f), L.T("Yes", "Да"))) Lobby();
            if (RunUi.ButtonAt(new Rect(w / 2f + 10f, 500f, w / 2f - 50f, 80f), L.T("No", "Нет"))) askLeave = false;
        }

        // Режим отладки: что происходит в забеге прямо сейчас
        void DrawDebug(float w, float h)
        {
            var box = new Rect(8f, h * 0.5f, 190f, 160f);
            GUI.DrawTexture(box, RunUi.Dark);
            GUI.Label(new Rect(box.x + 8f, box.y + 6f, box.width - 16f, box.height - 12f),
                $"FPS {fps:0}\n{state}\nspeed {(state == State.Running ? player.ForwardSpeed : 0f):0.0}\nz {player.transform.position.z:0} lane {player.Lane}\nobstacles {track.Obstacles.Count}", RunUi.TextLeft);
        }

        void DrawHud(float w, float h)
        {
            GUI.DrawTexture(new Rect(0f, 0f, w, 70f), RunUi.Blue);
            // Справа в полосе — кнопка паузы, остальное делят три надписи
            const float pauseSize = 70f;
            float col = (w - pauseSize - 24f) / 3f;
            RunUi.Hud.alignment = TextAnchor.MiddleLeft;
            GUI.Label(new Rect(16f, 0f, col, 70f), L.T($"{Mathf.FloorToInt(distance)} m", $"{Mathf.FloorToInt(distance)} м"), RunUi.Hud);
            RunUi.Hud.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(16f + col, 0f, col, 70f), tutorial != null ? L.T($"practice {credits}", $"учеб. {credits}") : $"ECTS {credits}", RunUi.Hud);
            RunUi.Hud.alignment = TextAnchor.MiddleRight;
            GUI.Label(new Rect(16f + 2f * col, 0f, col, 70f), L.T($"best {best}", $"рек. {best}"), RunUi.Hud);
            RunUi.Hud.alignment = TextAnchor.MiddleLeft;
            if (state == State.Running && RunUi.ButtonAt(new Rect(w - pauseSize, 0f, pauseSize, pauseSize), "II")) Pause();

            // Внизу — по полоске на каждый действующий бонус, снизу вверх.
            // Полоска убывает вместе со временем и исчезает, когда бонус кончился
            float barY = h - 64f;
            if (state == State.Running)
            {
                barY = BonusBar(w, barY, scooterTimer, Progress.Duration(Upgrade.Scooter), Palette.ScooterOrange, RunUi.ScooterIcon);
                barY = BonusBar(w, barY, magnetTimer, magnetTotal, Palette.MagnetGreen, RunUi.NotebookIcon);
                barY = BonusBar(w, barY, energyTimer, energyTotal, Palette.EnergyPurple, RunUi.EnergyIcon);
            }

            // Запас самокатов — просто подсказка, без полоски
            if (state == State.Running && scooterTimer <= 0f && scooterStock > 0)
                GUI.Label(new Rect(20f, barY - 4f, w - 40f, 30f), L.T($"Scooters: {scooterStock} — Shift / double-click", $"Самокатов: {scooterStock} — Shift / двойной клик"), RunUi.Small);
        }

        // Рисует полоску бонуса и возвращает y для следующей (выше); неактивный бонус места не занимает
        static float BonusBar(float w, float y, float left, float total, Color color, Texture2D icon)
        {
            if (left <= 0f) return y;
            const float height = 40f;
            // Слева — иконка бонуса в квадрате его цвета, справа — убывающая полоска
            RunUi.Swatch(new Rect(40f, y, height, height), color);
            GUI.DrawTexture(new Rect(43f, y + 3f, height - 6f, height - 6f), RunUi.Panel);
            GUI.DrawTexture(new Rect(46f, y + 6f, height - 12f, height - 12f), icon);
            var bar = new Rect(40f + height + 6f, y + 6f, w - 86f - height, height - 12f);
            GUI.DrawTexture(bar, RunUi.Dark);
            RunUi.Swatch(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(left / total), bar.height), color);
            RunUi.Bar.alignment = TextAnchor.MiddleRight;
            GUI.Label(new Rect(bar.x, bar.y, bar.width - 8f, bar.height), $"{Mathf.CeilToInt(left)}", RunUi.Bar);
            return y - height - 8f;
        }

        void DrawCaught(float w, float h)
        {
            GUI.DrawTexture(new Rect(0f, 0f, w, h), RunUi.Dark);
            GUI.Label(new Rect(0f, 220f, w, 70f), L.T("CAUGHT!", "ТЕБЯ ПОЙМАЛИ!"), RunUi.Title);
            GUI.Label(new Rect(0f, 300f, w, 40f), L.T($"{Chaser.FullName} takes you back to class.", $"{Chaser.FullName} ведёт обратно на пару."), RunUi.Text);
            GUI.Label(new Rect(0f, 370f, w, 40f), L.T($"Distance: {Mathf.FloorToInt(distance)} m   ·   ECTS: {credits}", $"Дистанция: {Mathf.FloorToInt(distance)} м   ·   ECTS: {credits}"), RunUi.Text);
            GUI.Label(new Rect(0f, 410f, w, 40f), newRecord ? L.T($"New best: {best} m!", $"Новый рекорд: {best} м!") : L.T($"Best: {best} m", $"Рекорд: {best} м"), RunUi.Text);
            if (!autotest)
                GUI.Label(new Rect(0f, 450f, w, 40f), L.T($"+{credits} ECTS to wallet · total {Progress.Wallet}", $"+{credits} ECTS в кошелёк · всего {Progress.Wallet}"), RunUi.Text);

            bool ready = Time.time - caughtAt > RestartDelay;
            if (RunUi.ButtonAt(new Rect(40f, 540f, w - 80f, 70f), L.T("Run again", "Сбежать снова"), ready)) game.Restart(StartMode.Run);
            if (RunUi.ButtonAt(new Rect(40f, 625f, w / 2f - 50f, 60f), L.T("Shop", "Магазин"), ready)) game.Restart(StartMode.Shop);
            if (RunUi.ButtonAt(new Rect(w / 2f + 10f, 625f, w / 2f - 50f, 60f), L.T("Main menu", "В меню"), ready)) ToMenu();
            if (RunUi.ButtonAt(new Rect(40f, 700f, w - 80f, 60f), "Lobby", ready)) askLeave = true;
            GUI.Label(new Rect(0f, 770f, w, 30f), L.T("Enter or R — run again", "Enter или R — сбежать снова"), RunUi.Small);
        }

        void DrawPause(float w, float h)
        {
            GUI.DrawTexture(new Rect(0f, 0f, w, h), RunUi.Dark);
            GUI.Label(new Rect(0f, 260f, w, 70f), L.T("PAUSED", "ПАУЗА"), RunUi.Title);
            if (RunUi.ButtonAt(new Rect(40f, 380f, w - 80f, 80f), L.T("Resume", "Продолжить"))) Resume();
            if (RunUi.ButtonAt(new Rect(40f, 480f, w - 80f, 70f), L.T("Main menu", "В меню"))) ToMenu();
            if (RunUi.ButtonAt(new Rect(40f, 570f, w - 80f, 70f), "Lobby")) askLeave = true;
            string saved = tutorial != null ? "" : L.T("Leaving ends the run. Credits and the best distance are saved.", "Выход завершает забег. Кредиты и рекорд сохранятся.");
            GUI.Label(new Rect(40f, 650f, w - 80f, 60f), saved, RunUi.Small);
            GUI.Label(new Rect(0f, 720f, w, 30f), L.T("Esc — resume", "Esc — продолжить"), RunUi.Small);
        }

        // Предложение второго шанса: кнопка с ценой и убывающая полоска времени
        void DrawRevive(float w, float h)
        {
            GUI.DrawTexture(new Rect(0f, 0f, w, h), RunUi.Dark);
            GUI.Label(new Rect(0f, 200f, w, 70f), L.T("CAUGHT?", "ПОЙМАЛИ?"), RunUi.Title);
            GUI.Label(new Rect(30f, 280f, w - 60f, 80f),
                L.T("Hand in your credits and keep running.", "Сдай кредиты — и беги дальше."), RunUi.Text);

            int cost = ReviveCost;
            int fromRun = Mathf.Min(credits, cost);
            string source = fromRun >= cost
                ? L.T($"from this run: {credits} ECTS", $"из этого забега: {credits} ECTS")
                : L.T($"{fromRun} from this run + {cost - fromRun} from wallet", $"{fromRun} из забега + {cost - fromRun} из кошелька");
            GUI.Label(new Rect(0f, 360f, w, 40f), source, RunUi.Small);

            var bar = new Rect(40f, 410f, w - 80f, 14f);
            GUI.DrawTexture(bar, RunUi.Gray);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(reviveTimer / ReviveTime), bar.height), RunUi.Blue);

            if (RunUi.ButtonAt(new Rect(40f, 450f, w - 80f, 80f), L.T($"Continue — {cost} ECTS", $"Продолжить — {cost} ECTS"), CanRevive)) Revive();
            if (RunUi.ButtonAt(new Rect(40f, 545f, w - 80f, 60f), L.T("Give up", "Сдаться"))) Finish();
            GUI.Label(new Rect(0f, 620f, w, 30f), L.T("Enter — continue  ·  Esc — give up", "Enter — продолжить  ·  Esc — сдаться"), RunUi.Small);
        }

        // Карточка шага обучения под HUD, отклик («Отлично!» / «Ой!») под ней
        void DrawTutorial(float w, float h)
        {
            if (tutorial.Finished)
            {
                GUI.DrawTexture(new Rect(0f, 0f, w, h), RunUi.Dark);
                GUI.Label(new Rect(20f, 150f, w - 40f, 150f), tutorial.Title, RunUi.Title);
                GUI.Label(new Rect(40f, 310f, w - 80f, 120f), tutorial.Text, RunUi.Text);
                if (RunUi.ButtonAt(new Rect(40f, 450f, w - 80f, 70f), L.T("Start a real run", "Бежать по-настоящему")))
                {
                    game.Restart(StartMode.Run);
                }
                if (RunUi.ButtonAt(new Rect(40f, 535f, w - 80f, 60f), L.T("Main menu", "В меню"))) game.Restart(StartMode.Menu);
                return;
            }

            var card = new Rect(16f, 82f, w - 32f, 190f);
            GUI.DrawTexture(card, RunUi.Panel);
            GUI.Label(new Rect(card.x + 14f, card.y + 6f, card.width - 110f, 40f), tutorial.Title, RunUi.Heading);
            RunUi.Small.alignment = TextAnchor.MiddleRight;
            GUI.Label(new Rect(card.xMax - 100f, card.y + 6f, 86f, 40f), tutorial.Counter, RunUi.Small);
            RunUi.Small.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(card.x + 14f, card.y + 48f, card.width - 28f, 96f), tutorial.Text, RunUi.TextLeft);
            if (RunUi.ButtonAt(new Rect(card.xMax - 170f, card.yMax - 46f, 160f, 38f), L.T("Skip", "Пропустить")))
            {
                if (!autotest) Tutorial.MarkDone();
                game.Restart(StartMode.Menu);
            }

            if (tutorial.FeedbackTimer > 0f)
                GUI.Label(new Rect(20f, card.yMax + 14f, w - 40f, 60f), tutorial.Feedback, tutorial.FeedbackGood ? RunUi.Banner : RunUi.BannerBad);
            else if (bannerTimer > 0f)
                GUI.Label(new Rect(20f, card.yMax + 14f, w - 40f, 84f), bannerText, RunUi.Banner);
        }

        void DrawDangerEdges(float w, float h)
        {
            const float t = 18f;
            GUI.DrawTexture(new Rect(0f, 0f, t, h), RunUi.Red);
            GUI.DrawTexture(new Rect(w - t, 0f, t, h), RunUi.Red);
            GUI.DrawTexture(new Rect(0f, h - t, w, t), RunUi.Red);
        }
    }
}
