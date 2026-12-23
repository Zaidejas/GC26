using UnityEngine;

namespace GC26.Subwaysurfers
{
    // Обучающий забег: трасса пустая, под каждый шаг ставится одно препятствие или бонус.
    // Шаг засчитан, когда игрок пробежал его без ошибки; ошибка не ловит, а повторяет шаг.
    public class Tutorial
    {
        public const float Speed = 9f;
        const string DoneKey = "tutorial_done";
        const string AskedKey = "tutorial_asked";
        const float LeadDistance = 26f;   // как далеко впереди появляется препятствие
        const float PraiseTime = 1.3f;

        public static bool Done => PlayerPrefs.GetInt(Progress.PrefsKey(DoneKey), 0) == 1;
        public bool SaveProgress = true;   // автотест не отмечает обучение пройденным

        // Обучение предлагается один раз; дальше — только кнопкой в меню
        public static bool Asked => PlayerPrefs.GetInt(Progress.PrefsKey(AskedKey), 0) == 1;

        public static void MarkAsked()
        {
            PlayerPrefs.SetInt(Progress.PrefsKey(AskedKey), 1);
            PlayerPrefs.Save();
        }

        public static void MarkDone()
        {
            PlayerPrefs.SetInt(Progress.PrefsKey(DoneKey), 1);
            PlayerPrefs.Save();
        }

        enum Kind { Intro, Lanes, Jump, Slide, Credits, Magnet, Energy, Ramp, Bus, Graze, Scooter, Finish }

        struct Step
        {
            public Kind Kind;
            public Txt Title, Text;
        }

        static readonly Step[] Steps =
        {
            new Step { Kind = Kind.Intro, Title = new Txt("Skipping class", "Побег с пары"),
                Text = new Txt($"Syoma runs forward on his own while {Chaser.ShortNameEn} chases him. Your job is not to get caught.", $"Сёма бежит вперёд сам, а {Chaser.ShortNameRu} гонится следом. Твоя задача — не дать себя поймать.") },
            new Step { Kind = Kind.Lanes, Title = new Txt("Red wall — go around", "Красная стена — обойди"),
                Text = new Txt("You can't jump over it. Change lanes: A / D, ← → or swipe sideways.", "Её не перепрыгнуть. Смени полосу: A / D, ← → или свайп в сторону.") },
            new Step { Kind = Kind.Jump, Title = new Txt("Yellow — jump over", "Жёлтое — перепрыгни"),
                Text = new Txt("Jump over book stacks: W, ↑, Space or swipe up.", "Стопки книг перепрыгивай: W, ↑, Пробел или свайп вверх.") },
            new Step { Kind = Kind.Slide, Title = new Txt("Blue — slide under", "Синее — проскользни"),
                Text = new Txt("Slide under barriers: S, ↓ or swipe down. In the air, S drops you down fast.", "Под шлагбаумом проезжай подкатом: S, ↓ или свайп вниз. В прыжке S — быстрое приземление.") },
            new Step { Kind = Kind.Credits, Title = new Txt("ECTS credits", "Кредиты ECTS"),
                Text = new Txt("Blue coins. They go to your wallet and buy skins, scooters and upgrades in the shop.", "Синие монетки. Копятся в кошельке, на них в магазине покупают скины, самокаты и улучшения.") },
            new Step { Kind = Kind.Magnet, Title = new Txt("Lecture notes — magnet", "Конспект — магнит"),
                Text = new Txt("Green notebook. While active, credits ahead fly to you — even from other lanes.", "Зелёная тетрадь. Пока действует, кредиты впереди сами летят к тебе — даже с соседних полос.") },
            new Step { Kind = Kind.Energy, Title = new Txt("Energy drink — credits ×2", "Энергетик — кредиты ×2"),
                Text = new Txt("Purple can. While active, every credit counts double, but you run faster. Bonus timers are the bars at the bottom.", "Фиолетовая банка. Пока действует, каждый кредит считается за два, но бежишь быстрее. Время бонусов — на полосках внизу.") },
            new Step { Kind = Kind.Ramp, Title = new Txt("Ramp — onto the roof", "Рампа — на крышу"),
                Text = new Txt("Yellow stairs lead onto a cabinet with credits on top. A cabinet without stairs is a wall.", "Жёлтая лестница ведёт на шкаф. Наверху дорожка кредитов. Шкаф без лестницы — это стена.") },
            new Step { Kind = Kind.Bus, Title = new Txt("Oncoming — change lanes", "Встречные — уйди с полосы"),
                Text = new Txt("Other students run at you in the building, buses drive at you in the streets. You can't jump them — change lanes early.", "В корпусе навстречу бегут другие студенты, на улицах едут автобусы. Перепрыгнуть нельзя — смени полосу заранее.") },
            new Step { Kind = Kind.Graze, Title = new Txt("Head-on or sideways", "Лбом или боком"),
                Text = new Txt($"Hit something head-on — caught at once. Clip it with your side — {Chaser.ShortNameEn} catches up and stays close for 10 s (red edges). Clip again — caught.", $"Врезался лбом — поймали сразу. Задел боком или углом — {Chaser.ShortNameRu} догоняет и 10 с держится рядом (красные края). Задел ещё раз — поймал.") },
            new Step { Kind = Kind.Scooter, Title = new Txt("Scooter", "Самокат"),
                Text = new Txt("Press Shift or double-click. The scooter is faster, and the first hit breaks it instead of you getting caught. Try crashing into the wall!", "Жми Shift или двойной клик. Самокат быстрее, а первый удар ломает его вместо поимки. Попробуй врезаться в стену!") },
            new Step { Kind = Kind.Finish, Title = new Txt("Tutorial complete!", "Обучение пройдено!"),
                Text = new Txt("Practice credits don't go to your wallet — real ones wait in the run. The farther you go, the faster it gets. Good luck!", "Учебные кредиты в кошелёк не идут — настоящие ждут в забеге. Чем дальше, тем быстрее бег и больше препятствий. Удачи!") },
        };

        public string Title => Steps[index].Title;
        public string Text => Steps[index].Text;
        public string Counter => $"{Mathf.Min(index + 1, Steps.Length - 1)} / {Steps.Length - 1}";
        public bool Finished => Steps[index].Kind == Kind.Finish;
        public bool WantsScooter => Steps[index].Kind == Kind.Scooter;
        public string Feedback { get; private set; }
        public bool FeedbackGood { get; private set; }
        public float FeedbackTimer { get; private set; }

        readonly TrackGenerator track;
        readonly PlayerRunner player;
        readonly Chaser chaser;
        int index;
        bool spawned, failed;
        float goalZ, timer, obstacleZ;
        int obstacleLane;
        Bus bus;

        public Tutorial(TrackGenerator track, PlayerRunner player, Chaser chaser)
        {
            this.track = track;
            this.player = player;
            this.chaser = chaser;
            timer = 4f;
        }

        int PlayerLane => player.Lane + 1;
        float Z => player.transform.position.z;

        // scooterRiding — едем ли сейчас на самокате (им управляет RunSession)
        public void Tick(float dt, bool scooterRiding)
        {
            FeedbackTimer -= dt;
            if (Finished) return;
            Kind kind = Steps[index].Kind;

            // Шаги-пояснения идут по таймеру, ставим паузу после похвалы
            if (kind == Kind.Intro || kind == Kind.Graze)
            {
                if (kind == Kind.Graze && !spawned)
                {
                    spawned = true;
                    chaser.Alert();   // показываем, как выглядит «догоняет»
                }
                timer -= dt;
                if (timer <= 0f) Next(null);
                return;
            }

            if (!spawned)
            {
                timer -= dt;
                if (timer > 0f) return;
                if (kind == Kind.Scooter && !scooterRiding) return;   // ждём, пока игрок сядет на самокат
                Spawn(kind);
                spawned = true;
                return;
            }

            bool passed = kind == Kind.Bus ? bus.transform.position.z < Z - 6f : Z > goalZ;
            if (!passed) return;
            if (failed)
            {
                SetFeedback(L.T("Let's try again", "Попробуем ещё раз"), false);
                spawned = failed = false;
                timer = 0.6f;
            }
            else
            {
                Next(Praise(kind));
            }
        }

        // Столкновение в обучении: не ловим, а повторяем шаг
        public void Fail()
        {
            if (failed) return;
            failed = true;
            SetFeedback(L.T("Oops! Missed it", "Ой! Не получилось"), false);
        }

        void Next(string praise)
        {
            if (praise != null) SetFeedback(praise, true);
            if (Steps[index].Kind == Kind.Graze) chaser.Calm();
            index++;
            spawned = failed = false;
            timer = Steps[index].Kind == Kind.Graze ? 8f : PraiseTime;
            if (Finished && SaveProgress) MarkDone();
        }

        static string Praise(Kind kind) => kind switch
        {
            Kind.Credits => L.T("Great! Credits collected", "Отлично! Кредиты собраны"),
            Kind.Magnet => L.T("See? They fly to you!", "Видишь — сами летят!"),
            Kind.Energy => L.T("Double credits!", "Двойные кредиты!"),
            Kind.Ramp => L.T("Nice view from up here!", "Вид с крыши что надо!"),
            Kind.Bus => L.T("Dodged!", "Разминулись!"),
            Kind.Scooter => L.T("The scooter saved you!", "Самокат спас от поимки!"),
            _ => L.T("Great!", "Отлично!"),
        };

        void SetFeedback(string text, bool good)
        {
            Feedback = text;
            FeedbackGood = good;
            FeedbackTimer = 1.6f;
        }

        void Spawn(Kind kind)
        {
            float z = track.FreeChunkStart(Z + LeadDistance) + 4f;
            obstacleZ = z;
            obstacleLane = PlayerLane;
            goalZ = z + 2f;
            switch (kind)
            {
                case Kind.Lanes:
                    track.PlaceObstacle(ObstacleKind.Full, PlayerLane, z);
                    break;
                case Kind.Jump:
                    for (int lane = 0; lane < 3; lane++) track.PlaceObstacle(ObstacleKind.Low, lane, z);
                    break;
                case Kind.Slide:
                    for (int lane = 0; lane < 3; lane++) track.PlaceObstacle(ObstacleKind.High, lane, z);
                    break;
                case Kind.Credits:
                    for (int i = 0; i < 7; i++) track.PlacePickup(PickupKind.Credit, PlayerLane, 0.9f, z + i * 2f);
                    goalZ = z + 14f;
                    break;
                case Kind.Magnet:
                    track.PlacePickup(PickupKind.Magnet, PlayerLane, 1f, z);
                    for (int i = 0; i < 9; i++) track.PlacePickup(PickupKind.Credit, i % 3, 0.9f, z + 6f + i * 2f);
                    goalZ = z + 24f;
                    break;
                case Kind.Energy:
                    track.PlacePickup(PickupKind.Energy, PlayerLane, 1f, z);
                    for (int i = 0; i < 6; i++) track.PlacePickup(PickupKind.Credit, PlayerLane, 0.9f, z + 5f + i * 2f);
                    goalZ = z + 17f;
                    break;
                case Kind.Ramp:
                    goalZ = track.PlacePlatform(PlayerLane, z) + 1f;
                    break;
                case Kind.Bus:
                    // Автобус подальше: он едет навстречу, сближение вдвое быстрее
                    z = track.FreeChunkStart(Z + 45f) + 20f;
                    obstacleZ = z;
                    track.PlaceObstacle(ObstacleKind.Bus, PlayerLane, z);
                    bus = track.Buses[track.Buses.Count - 1];
                    break;
                case Kind.Scooter:
                    track.PlaceObstacle(ObstacleKind.Full, PlayerLane, z);
                    break;
            }
        }

        // ---------- Бот для автотеста: делает то, чего просит шаг ----------

        bool autoDone;

        public void AutoInput(InputReader input, bool scooterRiding)
        {
            Kind kind = Steps[index].Kind;
            if (kind == Kind.Scooter && !scooterRiding) { input.Dash = true; return; }
            if (!spawned) { autoDone = false; return; }
            if (autoDone) return;

            float ahead = obstacleZ - Z;
            if (kind == Kind.Bus) ahead = bus.transform.position.z - bus.HalfLength - Z;
            switch (kind)
            {
                case Kind.Lanes:
                case Kind.Bus:
                    if (ahead < 14f) { input.Lane = obstacleLane == 2 ? -1 : 1; autoDone = true; }
                    break;
                case Kind.Jump:
                    if (ahead < 2.6f) { input.Jump = true; autoDone = true; }
                    break;
                case Kind.Slide:
                    if (ahead < 3.5f) { input.Slide = true; autoDone = true; }
                    break;
            }
        }
    }
}
