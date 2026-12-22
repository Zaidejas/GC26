using UnityEngine;

namespace GC26.Flpdrgn
{
    // Дракон: тап — взлёт, гравитация тянет вниз, касание камня или шипов отнимает жизнь.
    // После удара он hurtDuration секунд мигает и пролетает сквозь всё (подбрасывает вверх, чтобы не застрять в шипах).
    // Рывок (см. DashAbility): летит по прямой без гравитации, тапы не действуют, камни разбивает.
    // После рывка — бестелесность: пролетает сквозь всё и не может проиграть.
    [RequireComponent(typeof(Rigidbody2D))]
    public class DragonController : MonoBehaviour
    {
        [SerializeField] float jumpSpeed = 7f;      // с какой скоростью дракон взлетает после тапа
        [SerializeField] float maxFallSpeed = 10f;  // быстрее этого падать нельзя
        [SerializeField] float hoverHeight = 0.25f; // насколько дракон покачивается до старта
        [SerializeField] float hoverSpeed = 3f;     // как быстро он покачивается
        [SerializeField] float minY = -3.15f;       // в рывке и бестелесным ниже не опускается (над нижними шипами)
        [SerializeField] float maxY = 4f;           // и выше не поднимается (под верхними шипами)
        [SerializeField] float hurtDuration = 1.5f; // сколько секунд дракон неуязвим после удара
        [SerializeField] float tiltUp = 12f;        // наклон носом вверх после взмаха (градусы)
        [SerializeField] float tiltDown = -30f;     // и носом вниз, когда падает на полной скорости
        float tilt;                                  // текущий наклон

        // Сообщает аниматору: был взмах — играем удар крыльями вниз.
        public event System.Action Flapped;

        // Бестелесный: полупрозрачный, сквозь всё пролетает (держится, пока не выйдет из камня).
        public bool IsIntangible { get; private set; }
        // Только что ударился: мигает и неуязвим.
        public bool IsHurt => hurtTimeLeft > 0f;
        float hurtTimeLeft;

        Rigidbody2D rb;
        Collider2D hitbox;
        float normalGravity;
        float startY;
        readonly Collider2D[] overlaps = new Collider2D[8];

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            hitbox = GetComponent<Collider2D>();
            rb.simulated = false; // до первого тапа физика выключена, дракон висит в воздухе
            // Дракон двигается только вверх-вниз: удары о башни не должны сдвигать его вбок.
            rb.constraints = RigidbodyConstraints2D.FreezeRotation | RigidbodyConstraints2D.FreezePositionX;
            normalGravity = rb.gravityScale;
            startY = transform.position.y;
        }

        void Start() => FlpdrgnGame.Instance.RunReset += ResetRun;

        void OnDestroy()
        {
            if (FlpdrgnGame.Instance != null) FlpdrgnGame.Instance.RunReset -= ResetRun;
        }

        // Новый забег: обратно на старт, висим в воздухе до первого тапа.
        void ResetRun()
        {
            rb.simulated = false;
            rb.linearVelocity = Vector2.zero;
            rb.gravityScale = normalGravity;
            transform.position = new Vector3(transform.position.x, startY, transform.position.z);
            tilt = 0f;
            transform.rotation = Quaternion.identity;
            IsIntangible = false;
            hitbox.isTrigger = false;
            hurtTimeLeft = 0f;
        }

        void Update()
        {
            FlpdrgnGame game = FlpdrgnGame.Instance;
            DashAbility dash = DashAbility.Instance;

            // В меню и до первого тапа дракон парит и мягко покачивается, как птица в Flappy Bird.
            if (game.State == GameState.Menu || game.State == GameState.Ready)
            {
                Vector3 position = transform.position;
                position.y = startY + Mathf.Sin(Time.time * hoverSpeed) * hoverHeight;
                transform.position = position;
            }

            UpdateIntangible(dash);
            UpdateTilt(game, dash);

            bool tap = GameInput.TapThisFrame();
            // Пока целимся и летим в рывке, тапы не действуют — полёт строго по прямой.
            if (dash != null && (dash.IsAiming || dash.IsDashing)) return;
            if (!tap) return;

            // Тот же тап, что нажал кнопку («Играть», «Продолжить»), не должен ещё и взмахнуть крыльями.
            if (Time.frameCount == game.StateFrame) return;

            if (game.State == GameState.Ready)
            {
                game.StartGame();
                rb.simulated = true; // включаем гравитацию
                Flap();
            }
            else if (game.State == GameState.Playing)
            {
                Flap();
            }
        }

        // «Ныряние» как во Flappy Bird: взмах — нос быстро вверх, при падении нос плавно уходит вниз.
        // В меню, перед стартом и в рывке дракон летит ровно.
        void UpdateTilt(FlpdrgnGame game, DashAbility dash)
        {
            float target = 0f;
            bool flying = game.State == GameState.Playing || game.State == GameState.GameOver;
            if (flying && (dash == null || !dash.IsDashing))
            {
                float vy = rb.linearVelocity.y;
                target = vy > 0f ? tiltUp : Mathf.Lerp(tiltUp, tiltDown, Mathf.Clamp01(-vy / maxFallSpeed));
            }
            float speed = target > tilt ? 240f : 60f; // вверх — быстрее, вниз — плавно
            tilt = Mathf.MoveTowards(tilt, target, speed * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0f, 0f, tilt);
        }

        // Бестелесность: включается после рывка и держится, пока идёт таймер и пока дракон внутри камня
        // (иначе, «проявившись» внутри камня, он бы сразу проиграл).
        void UpdateIntangible(DashAbility dash)
        {
            if (hurtTimeLeft > 0f) hurtTimeLeft = Mathf.Max(0f, hurtTimeLeft - Time.deltaTime);
            bool wanted = (dash != null && dash.IsGhost) || IsHurt;
            if (wanted && !IsIntangible)
            {
                IsIntangible = true;
                hitbox.isTrigger = true; // сквозь всё
            }
            else if (!wanted && IsIntangible && !InsideSomething())
            {
                IsIntangible = false;
                hitbox.isTrigger = false;
            }
        }

        bool InsideSomething()
        {
            var filter = new ContactFilter2D { useTriggers = false };
            int count = hitbox.Overlap(filter, overlaps);
            for (int i = 0; i < count; i++)
                if (overlaps[i] != null && overlaps[i].attachedRigidbody != rb) return true;
            return false;
        }

        void FixedUpdate()
        {
            DashAbility dash = DashAbility.Instance;
            bool dashing = dash != null && dash.IsDashing;

            if (dashing)
            {
                // Рывок: по прямой, без гравитации. У потолка и пола — скользим вдоль них.
                rb.gravityScale = 0f;
                float vy = dash.DashVerticalSpeed;
                if ((rb.position.y >= maxY && vy > 0f) || (rb.position.y <= minY && vy < 0f)) vy = 0f;
                rb.linearVelocity = new Vector2(0f, vy);
            }
            else
            {
                rb.gravityScale = normalGravity;
                // Ограничиваем скорость падения, чтобы дракон не «камнем вниз».
                if (rb.linearVelocity.y < -maxFallSpeed)
                    rb.linearVelocity = new Vector2(0f, -maxFallSpeed);
            }

            // В рывке и бестелесным дракон не уходит в шипы: держим его между ними.
            if ((dashing || IsIntangible) && rb.simulated)
            {
                Vector2 position = rb.position;
                if (position.y < minY || position.y > maxY)
                {
                    // Гасим только движение в шипы: толчок вверх после удара о нижние шипы должен сработать.
                    float vy = rb.linearVelocity.y;
                    vy = position.y < minY ? Mathf.Max(0f, vy) : Mathf.Min(0f, vy);
                    position.y = Mathf.Clamp(position.y, minY, maxY);
                    rb.position = position;
                    rb.linearVelocity = new Vector2(0f, vy);
                }
            }
        }

        void Flap()
        {
            // Не «толкаем», а сразу задаём скорость вверх: каждый тап ощущается одинаково.
            rb.linearVelocity = new Vector2(0f, jumpSpeed);
            FlpdrgnGame.Instance.Audio.Play(Sfx.Flap);
            Flapped?.Invoke();
        }

        // Unity вызывает это сам, когда хитбокс дракона во что-то врезался.
        void OnCollisionEnter2D(Collision2D other)
        {
            // Во время рывка дракон неуязвим: камни разбивает, о шипы не бьётся.
            if (DashAbility.Instance != null && DashAbility.Instance.IsDashing)
            {
                Obstacle obstacle = other.gameObject.GetComponentInParent<Obstacle>();
                if (obstacle != null) obstacle.Smash();
                return;
            }
            if (IsIntangible) return;

            // Жизни кончились — проигрыш (его объявляет судья), дракон дальше просто падает.
            if (!FlpdrgnGame.Instance.LoseLife($"врезался в {other.gameObject.name}")) return;

            // Жизнь потеряна, но летим дальше: неуязвимость и толчок вверх, чтобы выбраться из шипов.
            hurtTimeLeft = hurtDuration;
            IsIntangible = true;
            hitbox.isTrigger = true;
            rb.linearVelocity = new Vector2(0f, jumpSpeed * 0.8f);
        }
    }
}
