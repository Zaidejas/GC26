using UnityEngine;

namespace GC26.Flpdrgn
{
    // Анимация крыльев дракона.
    //
    // Один взмах = 12 кадров: 7 кадров художника, растянутые на 12, и 5 сгенерированных промежуточных
    // между ними (см. Backups/generate_dragon_inbetweens.py). Кадр 1 — крылья вверху, кадр 12 — внизу.
    // Картинка меняется 24 раза в секунду. Полный цикл «вниз + вверх» = 24 кадра = 1 секунда:
    // 14 кадров художника и 10 промежуточных. Наложения кадров друг на друга нет.
    //
    // Связь с полётом:
    //   • тап (взлёт вверх)  → удар крыльями вниз: кадры 1 → 12, по одному за тик;
    //   • падение вниз       → крылья поднимаются: кадры 12 → 1, по одному за тик, и держатся вверху;
    //   • пока дракон ещё летит вверх после взмаха — крылья поднимаются в 3 раза медленнее;
    //   • в меню и до старта — непрерывный цикл 1→12, 12→1.
    [RequireComponent(typeof(SpriteRenderer))]
    public class DragonAnimator : MonoBehaviour
    {
        [SerializeField] Sprite[] frames;
        [SerializeField] float ticksPerSecond = 24f;  // частота смены картинки
        [SerializeField] int risingSlowdown = 3;      // пока летим вверх, крылья поднимаются раз в N тиков

        SpriteRenderer spriteRenderer;
        Rigidbody2D body;
        DragonController controller;

        int frame;        // текущий кадр: 0 … frames.Length-1
        bool downstroke;  // идёт удар вниз после тапа
        int idleStep;     // шаг цикла в меню: 0 … 2·кадров-1
        int risingTicks;
        float tickTimer;

        int LastFrame => frames.Length - 1;

        void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            body = GetComponent<Rigidbody2D>();
            controller = GetComponent<DragonController>();
        }

        void OnEnable()
        {
            if (controller != null) controller.Flapped += OnFlap;
        }

        void OnDisable()
        {
            if (controller != null) controller.Flapped -= OnFlap;
        }

        void OnFlap() => downstroke = true;

        void Update()
        {
            if (frames == null || frames.Length == 0) return;

            // Шаги анимации идут строго 24 раза в секунду, независимо от частоты кадров игры.
            tickTimer += Time.deltaTime;
            float tick = 1f / ticksPerSecond;
            while (tickTimer >= tick)
            {
                tickTimer -= tick;
                Step();
            }

            spriteRenderer.sprite = frames[frame];

            // Во время рывка дракон мигает (чёрный силуэт цветом не подкрасить),
            // бестелесный — полупрозрачный и медленно «дышит».
            float alpha = 1f;
            if (controller != null && controller.IsHurt)
                alpha = Mathf.Repeat(Time.time * 10f, 1f) < 0.5f ? 0.2f : 1f; // после удара — резкое мигание
            else if (DashAbility.Instance != null && DashAbility.Instance.IsDashing)
                alpha = Mathf.Lerp(0.35f, 1f, Mathf.PingPong(Time.time * 8f, 1f));
            else if (controller != null && controller.IsIntangible)
                alpha = Mathf.Lerp(0.25f, 0.5f, Mathf.PingPong(Time.time * 3f, 1f));
            spriteRenderer.color = new Color(1f, 1f, 1f, alpha);
        }

        void Step()
        {
            FlpdrgnGame game = FlpdrgnGame.Instance;
            GameState state = game != null ? game.State : GameState.Menu;
            int count = frames.Length;

            switch (state)
            {
                case GameState.Menu:
                case GameState.Ready:
                    // 1…12, затем 12…1: 24 шага на полный взмах.
                    idleStep = (idleStep + 1) % (2 * count);
                    frame = idleStep < count ? idleStep : 2 * count - 1 - idleStep;
                    break;

                case GameState.Playing:
                    if (downstroke)
                    {
                        if (frame < LastFrame) frame++;
                        if (frame >= LastFrame) downstroke = false;
                    }
                    else if (frame > 0)
                    {
                        bool rising = body != null && body.linearVelocity.y > 0f;
                        if (!rising || ++risingTicks >= risingSlowdown)
                        {
                            risingTicks = 0;
                            frame--;
                        }
                    }
                    break;

                // Пауза и проигрыш: крылья замирают.
            }
        }
    }
}
