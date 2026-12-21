using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace GC26.Flpdrgn
{
    // Огненный рывок: огоньки заполняют шкалу, при полной шкале можно сделать рывок.
    //
    // Как сделать рывок: свайп ВЛЕВО (как оттянуть рогатку).
    //   1. Палец пошёл влево — игра замирает, от дракона появляется стрелка-траектория (прицеливание).
    //      Направление — противоположно свайпу: тянешь влево-вниз — полетишь вправо-вверх.
    //   2. Отпустил — рывок: дракон летит строго по прямой в выбранном направлении, мир ускоряется,
    //      дракон неуязвим и разбивает камни. Тапы во время рывка не действуют.
    //      Вернул палец к точке начала и отпустил — прицеливание отменяется, заряды не тратятся.
    //   3. После рывка 1,5 секунды бестелесности: дракон полупрозрачный и пролетает сквозь всё,
    //      чтобы игрок успел сориентироваться. Управление тапами в это время уже работает.
    // На ПК: Shift или D — рывок прямо вперёд без прицеливания.
    [DefaultExecutionOrder(-100)] // интерфейсу при постройке нужно знать число ячеек
    public class DashAbility : MonoBehaviour
    {
        public static DashAbility Instance { get; private set; }

        [SerializeField] int embersNeeded = 5;           // сколько огоньков нужно для полной шкалы
        [SerializeField] float dashDuration = 2f;        // сколько секунд длится рывок
        [SerializeField] float dashSpeedMultiplier = 2f; // во сколько раз быстрее летит мир во время рывка
        [SerializeField] float worldSpeed = 2.5f;        // обычная скорость мира (как у препятствий)
        [SerializeField] float maxAimAngle = 50f;        // насколько круто вверх/вниз можно прицелиться
        [SerializeField] float ghostDuration = 1.5f;     // бестелесность после рывка
        [SerializeField, Range(0.01f, 0.2f)] float swipeStart = 0.04f; // какой свайп считать свайпом (доля высоты экрана)

        [Header("Стрелка прицеливания")]
        [SerializeField] Sprite dotSprite;               // белый квадратик — из него строим пунктир и наконечник
        [SerializeField] Color arrowColor = new Color(1f, 0.85f, 0.3f);
        [SerializeField] int arrowDots = 9;
        [SerializeField] float arrowStep = 0.38f;        // расстояние между точками пунктира

        float dashTimeLeft;
        float ghostTimeLeft;
        bool aiming;
        bool tracking;            // палец нажат, следим, не свайп ли это
        Vector2 swipeStartPos;
        Vector2 aimDirection = Vector2.right;
        Vector2 dashDirection = Vector2.right;

        Transform dragon;
        Transform arrowRoot;
        Transform[] arrowDotsT;
        Transform arrowHeadA, arrowHeadB;

        public int Embers { get; private set; }
        public int EmbersNeeded => embersNeeded;
        public bool IsAiming => aiming;
        public bool IsDashing => dashTimeLeft > 0f;
        public bool IsGhost => ghostTimeLeft > 0f;
        public bool IsReady => Embers >= embersNeeded && !IsDashing && !aiming;
        public float DashLeft01 => IsDashing ? dashTimeLeft / dashDuration : 0f; // сколько рывка осталось, от 0 до 1

        // Вертикальная скорость дракона в рывке: вместе с ускоренным миром даёт полёт по прямой под углом.
        public float DashVerticalSpeed => worldSpeed * DifficultySpeed * dashSpeedMultiplier * dashDirection.y / Mathf.Max(0.01f, dashDirection.x);

        // Во сколько раз сейчас ускорен мир. Препятствия и огоньки умножают на это свою скорость.
        // Сложность тоже ускоряет или замедляет мир.
        public static float SpeedMultiplier => DifficultySpeed * (Instance != null && Instance.IsDashing ? Instance.dashSpeedMultiplier : 1f);
        static float DifficultySpeed => FlpdrgnGame.Instance != null ? FlpdrgnGame.Instance.Tuning.speed * FlpdrgnGame.Instance.StageSpeed : 1f;

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            var controller = FindAnyObjectByType<DragonController>();
            if (controller != null) dragon = controller.transform;
            BuildArrow();
            FlpdrgnGame.Instance.RunReset += ResetRun;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (FlpdrgnGame.Instance != null) FlpdrgnGame.Instance.RunReset -= ResetRun;
        }

        // Новый забег: шкала пустая, рывка и бестелесности нет.
        void ResetRun()
        {
            Embers = 0;
            dashTimeLeft = 0f;
            ghostTimeLeft = 0f;
            aiming = false;
            tracking = false;
            if (arrowRoot != null) arrowRoot.gameObject.SetActive(false);
        }

        public void AddEmber()
        {
            if (Embers >= embersNeeded) return;
            Embers++;
            FlpdrgnGame.Instance.Audio.Play(Sfx.Ember);
            if (Embers == embersNeeded) Debug.Log("Шкала рывка заполнена — свайп влево для рывка!");
        }

        // Рывок в заданном направлении (после прицеливания, клавишей или из автотеста).
        public void StartDash(Vector2 direction)
        {
            if (FlpdrgnGame.Instance.State != GameState.Playing || Embers < embersNeeded || IsDashing) return;
            Embers = 0;
            dashDirection = ClampDirection(direction);
            dashTimeLeft = dashDuration;
            ghostTimeLeft = 0f;
            FlpdrgnGame.Instance.Audio.Play(Sfx.Dash);
            Debug.Log($"Рывок! Угол {Vector2.SignedAngle(Vector2.right, dashDirection):0}°");
        }

        // Для автотеста: то же, что свайп пальцем (начать прицеливание и отпустить).
        public void TestFillEmbers() => Embers = embersNeeded;
        public void TestAim(Vector2 direction)
        {
            if (!IsReady || FlpdrgnGame.Instance.State != GameState.Playing) return;
            aiming = true;
            Time.timeScale = 0f;
            aimDirection = ClampDirection(direction);
        }
        public void TestRelease()
        {
            if (!aiming) return;
            StopAiming();
            StartDash(aimDirection);
        }

        // Старое имя для клавиш Shift / D — рывок прямо вперёд.
        public void TryDash() => StartDash(Vector2.right);

        void Update()
        {
            GameState state = FlpdrgnGame.Instance.State;
            if (state == GameState.GameOver)
            {
                dashTimeLeft = 0f;
                ghostTimeLeft = 0f;
            }
            if (state != GameState.Playing)
            {
                if (aiming) StopAiming(); // игру поставили на паузу посреди прицеливания
                tracking = false;
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.leftShiftKey.wasPressedThisFrame
                || keyboard.rightShiftKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame))
                TryDash();

            HandleSwipe();

            // Таймеры идут по игровому времени: пока целимся (время стоит), они тоже стоят.
            if (IsDashing)
            {
                dashTimeLeft = Mathf.Max(0f, dashTimeLeft - Time.deltaTime);
                if (dashTimeLeft <= 0f)
                {
                    ghostTimeLeft = ghostDuration;
                    Debug.Log("Рывок закончился — бестелесность " + ghostDuration + " с");
                }
            }
            else if (IsGhost)
            {
                ghostTimeLeft = Mathf.Max(0f, ghostTimeLeft - Time.deltaTime);
            }

            UpdateArrow();
        }

        void HandleSwipe()
        {
            // Касания берём из GameInput (по событиям): так свайп работает и пальцем, и мышью, и в Device Simulator.
            if (GameInput.TakeSwipeStart(out Vector2 start))
            {
                tracking = true;
                swipeStartPos = start;
            }
            bool released = GameInput.TakeSwipeEnd();
            if (!tracking) return;
            Vector2 pos = GameInput.SwipePosition;

            Vector2 delta = pos - swipeStartPos;
            float threshold = swipeStart * GameInput.ViewHeight;

            // Свайп влево начался — замираем и целимся (только если шкала полная).
            if (!aiming && IsReady && !IsGhost && delta.x < -threshold && Mathf.Abs(delta.x) > Mathf.Abs(delta.y) * 0.6f)
            {
                aiming = true;
                Time.timeScale = 0f;
                Debug.Log("Прицеливание");
            }

            if (aiming && delta.magnitude > threshold * 0.5f)
                aimDirection = ClampDirection(-delta); // как рогатка: тянем назад — летим вперёд

            if (released)
            {
                tracking = false;
                if (!aiming) return;
                bool cancelled = delta.magnitude < threshold * 0.5f;
                StopAiming();
                if (cancelled) Debug.Log("Прицеливание отменено");
                else StartDash(aimDirection);
            }
        }

        void StopAiming()
        {
            aiming = false;
            if (FlpdrgnGame.Instance.State == GameState.Playing) Time.timeScale = 1f;
        }

        Vector2 ClampDirection(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f) return Vector2.right;
            if (direction.x < 0.01f) direction.x = 0.01f; // назад лететь нельзя — только вперёд под углом
            float angle = Mathf.Clamp(Vector2.SignedAngle(Vector2.right, direction), -maxAimAngle, maxAimAngle);
            float rad = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        }

        // ---------- стрелка-траектория ----------

        void BuildArrow()
        {
            arrowRoot = new GameObject("AimArrow").transform;
            SceneManager.MoveGameObjectToScene(arrowRoot.gameObject, gameObject.scene); // стрелка живёт и выгружается вместе с игрой
            arrowDotsT = new Transform[arrowDots];
            for (int i = 0; i < arrowDots; i++)
                arrowDotsT[i] = MakeArrowPart("Dot", new Vector3(0.13f, 0.13f, 1f));
            arrowHeadA = MakeArrowPart("Head", new Vector3(0.5f, 0.12f, 1f));
            arrowHeadB = MakeArrowPart("Head", new Vector3(0.5f, 0.12f, 1f));
            arrowRoot.gameObject.SetActive(false);
        }

        Transform MakeArrowPart(string name, Vector3 scale)
        {
            var part = new GameObject(name);
            part.transform.SetParent(arrowRoot, false);
            part.transform.localScale = scale;
            var renderer = part.AddComponent<SpriteRenderer>();
            renderer.sprite = dotSprite;
            renderer.color = arrowColor;
            renderer.sortingOrder = 20; // поверх всего в мире
            return part.transform;
        }

        void UpdateArrow()
        {
            if (arrowRoot == null) return;
            arrowRoot.gameObject.SetActive(aiming && dragon != null);
            if (!aiming || dragon == null) return;

            // Пунктир от морды дракона по направлению рывка; точки чуть «бегут», чтобы было видно направление.
            Vector2 dir = aimDirection;
            Vector2 start = (Vector2)dragon.position + new Vector2(0.55f, 0f);
            float run = Mathf.Repeat(Time.unscaledTime * 1.5f, 1f) * arrowStep;
            for (int i = 0; i < arrowDotsT.Length; i++)
            {
                arrowDotsT[i].position = start + dir * (i * arrowStep + run);
                arrowDotsT[i].rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.right, dir) + 45f);
            }
            // Наконечник — две палочки «галочкой» в конце пунктира.
            Vector2 tip = start + dir * (arrowDotsT.Length * arrowStep + 0.15f);
            float angle = Vector2.SignedAngle(Vector2.right, dir);
            SetHeadBar(arrowHeadA, tip, angle + 150f);
            SetHeadBar(arrowHeadB, tip, angle - 150f);
        }

        static void SetHeadBar(Transform bar, Vector2 tip, float angle)
        {
            float rad = angle * Mathf.Deg2Rad;
            Vector2 along = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            bar.position = tip + along * (bar.localScale.x * 0.5f); // палочка растёт от кончика назад
            bar.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
