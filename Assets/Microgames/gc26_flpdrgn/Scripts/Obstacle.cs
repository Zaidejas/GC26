using UnityEngine;
using UnityEngine.SceneManagement;

namespace GC26.Flpdrgn
{
    // Препятствие (две башни с проходом): едет влево, даёт очко, за экраном удаляется.
    // Во время рывка дракон его разбивает (Smash).
    public class Obstacle : MonoBehaviour
    {
        [SerializeField] float speed = 2.5f;    // скорость движения влево
        [SerializeField] float destroyX = -5f;  // левее этой точки препятствие уже не видно

        // Камни — сталагмиты (снизу) и сталактиты (сверху) из набора художника: все 13 и все 15 вариантов.
        // Размер НЕ меняется: все картинки в одном масштабе, как нарисованы на листе.
        // Проход подстраивается под выбранную пару камней: лишняя часть камня уходит за шипы / за край экрана.
        // Пару выбираем так, чтобы все варианты выпадали одинаково часто и соседние препятствия не повторялись.
        [SerializeField] SpriteRenderer bottomPillar;
        [SerializeField] Sprite[] stalagmites;
        [SerializeField] SpriteRenderer topPillar;
        [SerializeField] Sprite[] stalactites;
        [SerializeField] float gapHalf = 1.3f;          // половина высоты прохода
        [SerializeField] float floorY = -4.05f;         // верх земли: ниже основание сталагмита спрятано
        [SerializeField] float ceilingY = 4.95f;        // низ потолка: выше основание сталактита спрятано
        [SerializeField] float minGapBottom = -3f;      // нижний край прохода — не ниже (над шипами)
        [SerializeField] float maxGapBottom = 1.2f;     // и не выше (иначе проход упрётся в верхние шипы)

        // Сколько раз выпадал каждый вариант — общая статистика на все препятствия игры.
        // Хранит её ObstacleSpawner (в сцене), а не статика: после выхода из игры ничего не остаётся.
        public class RockStats
        {
            public int[] stalagmiteUses, stalactiteUses;
            public int lastStalagmite = -1, lastStalactite = -1;
            // Контуры хитбоксов, уже посчитанные по картинке: каждую скалу считаем один раз.
            public readonly System.Collections.Generic.Dictionary<Sprite, Vector2[]> outlines =
                new System.Collections.Generic.Dictionary<Sprite, Vector2[]>();
        }
        public RockStats Stats { get; set; } // выдаёт спавнер; препятствие, поставленное руками, заводит свою

        Transform dragon;
        bool passed; // уже дали очко за это препятствие?

        void Start()
        {
            dragon = FindAnyObjectByType<DragonController>().transform;
            PlaceRocks();
        }

        void PlaceRocks()
        {
            if (stalagmites == null || stalactites == null || stalagmites.Length == 0 || stalactites.Length == 0) return;
            if (Stats == null) Stats = new RockStats();
            // Высота прохода зависит от сложности: на Easy шире, на Hard уже.
            float gapHalf = this.gapHalf * (FlpdrgnGame.Instance != null ? FlpdrgnGame.Instance.Tuning.gap : 1f);
            if (Stats.stalagmiteUses == null || Stats.stalagmiteUses.Length != stalagmites.Length) Stats.stalagmiteUses = new int[stalagmites.Length];
            if (Stats.stalactiteUses == null || Stats.stalactiteUses.Length != stalactites.Length) Stats.stalactiteUses = new int[stalactites.Length];

            // Ищем пару: сталагмит i + сталактит j, между остриями которых помещается проход,
            // реже всего встречавшуюся и не такую же, как у предыдущего препятствия.
            int bestI = -1, bestJ = -1;
            float bestScore = float.MaxValue, bestLo = 0f, bestHi = 0f;
            for (int pass = 0; pass < 2 && bestI < 0; pass++)
            {
                bool avoidRepeat = pass == 0; // если без повтора никак — разрешаем повтор
                for (int i = 0; i < stalagmites.Length; i++)
                {
                    if (avoidRepeat && i == Stats.lastStalagmite) continue;
                    float hB = stalagmites[i].bounds.size.y;
                    for (int j = 0; j < stalactites.Length; j++)
                    {
                        if (avoidRepeat && j == Stats.lastStalactite) continue;
                        float hT = stalactites[j].bounds.size.y;
                        // Где может быть нижний край прохода, чтобы остриё сталагмита до него доставало,
                        // а остриё сталактита — до верхнего края.
                        float lo = Mathf.Max(minGapBottom, ceilingY - 2f * gapHalf - hT);
                        float hi = Mathf.Min(maxGapBottom, floorY + hB);
                        if (lo > hi) continue;
                        float score = Stats.stalagmiteUses[i] + Stats.stalactiteUses[j] + Random.value * 0.5f;
                        if (score < bestScore)
                        {
                            bestScore = score; bestI = i; bestJ = j; bestLo = lo; bestHi = hi;
                        }
                    }
                }
            }
            if (bestI < 0) { Debug.LogWarning("Не нашлось пары камней под проход"); return; }

            Debug.Log($"Препятствие: {stalagmites[bestI].name} + {stalactites[bestJ].name}");
            Stats.stalagmiteUses[bestI]++; Stats.stalactiteUses[bestJ]++;
            Stats.lastStalagmite = bestI; Stats.lastStalactite = bestJ;

            float gapBottom = Random.Range(bestLo, bestHi);
            transform.position = new Vector3(transform.position.x, gapBottom + gapHalf, 0f);

            // Сталагмит: опорная точка внизу, остриё ровно у нижнего края прохода.
            Sprite b = stalagmites[bestI];
            SetupPillar(bottomPillar, b, gapBottom - b.bounds.size.y);
            // Сталактит: опорная точка вверху, остриё ровно у верхнего края прохода.
            Sprite t = stalactites[bestJ];
            SetupPillar(topPillar, t, gapBottom + 2f * gapHalf + t.bounds.size.y);
        }

        void SetupPillar(SpriteRenderer pillar, Sprite sprite, float baseY)
        {
            if (pillar == null) return;
            pillar.sprite = sprite;
            pillar.transform.position = new Vector3(transform.position.x, baseY, 0f);
            pillar.transform.rotation = Quaternion.identity;
            pillar.transform.localScale = Vector3.one; // размер как нарисован — без растяжения

            // Хитбокс — точно по контуру картинки (а не грубый многоугольник Unity из 15 точек).
            var collider = pillar.GetComponent<PolygonCollider2D>();
            if (collider == null) collider = pillar.gameObject.AddComponent<PolygonCollider2D>();
            if (!Stats.outlines.TryGetValue(sprite, out Vector2[] outline))
                Stats.outlines[sprite] = outline = Outline(sprite);
            collider.pathCount = 1;
            collider.SetPath(0, outline);
        }

        // Контур скалы по прозрачности: в каждом втором ряду пикселей берём крайний левый и правый
        // непрозрачный пиксель. Скала — столбик без дыр, так что этого достаточно.
        static Vector2[] Outline(Sprite sprite)
        {
            Texture2D texture = sprite.texture;
            Rect rect = sprite.rect;
            float ppu = sprite.pixelsPerUnit;
            Vector2 pivot = sprite.pivot;
            var left = new System.Collections.Generic.List<Vector2>();
            var right = new System.Collections.Generic.List<Vector2>();
            int width = (int)rect.width, height = (int)rect.height;
            for (int y = 0; y < height; y += 2)
            {
                int first = -1, last = -1;
                for (int x = 0; x < width; x++)
                    if (texture.GetPixel((int)rect.x + x, (int)rect.y + y).a > 0.5f)
                    {
                        if (first < 0) first = x;
                        last = x;
                    }
                if (first < 0) continue;
                float py = (y + 1f - pivot.y) / ppu;
                left.Add(new Vector2((first - pivot.x) / ppu, py));
                right.Add(new Vector2((last + 1 - pivot.x) / ppu, py));
            }
            right.Reverse();
            left.AddRange(right);
            return left.ToArray();
        }

        void Update()
        {
            if (FlpdrgnGame.Instance.State != GameState.Playing) return; // после проигрыша всё замирает

            transform.position += Vector3.left * speed * DashAbility.SpeedMultiplier * Time.deltaTime;

            // Центр препятствия оказался левее дракона — значит, дракон пролетел сквозь проход.
            if (!passed && transform.position.x < dragon.position.x)
            {
                passed = true;
                FlpdrgnGame.Instance.AddPoint();
            }

            if (transform.position.x < destroyX)
                Destroy(gameObject);
        }

        // Дракон в рывке врезался в башню: разлетаемся на кусочки, очко всё равно засчитываем.
        public void Smash()
        {
            if (!passed)
            {
                passed = true;
                FlpdrgnGame.Instance.AddPoint();
            }

            foreach (SpriteRenderer pillar in GetComponentsInChildren<SpriteRenderer>())
                SpawnDebris(pillar, dragon.position.y);
            // (осколки — уменьшенные копии картинки камня)

            Destroy(gameObject);
        }

        // Простые «частицы»: маленькие квадратики того же цвета, что башня, разлетаются и падают.
        void SpawnDebris(SpriteRenderer pillar, float nearY)
        {
            Bounds bounds = pillar.bounds;
            for (int i = 0; i < 6; i++)
            {
                var piece = new GameObject("Debris");
                SceneManager.MoveGameObjectToScene(piece, gameObject.scene); // осколки — в сцене игры
                float y = Mathf.Clamp(nearY + Random.Range(-1f, 1f), bounds.min.y, bounds.max.y);
                piece.transform.position = new Vector3(bounds.center.x + Random.Range(-0.4f, 0.4f), y, 0f);
                float spriteHeight = Mathf.Max(0.01f, pillar.sprite.bounds.size.y);
                piece.transform.localScale = Vector3.one * Random.Range(0.3f, 0.55f) / spriteHeight; // осколок ~0,3–0,55 единицы

                var renderer = piece.AddComponent<SpriteRenderer>();
                renderer.sprite = pillar.sprite;
                renderer.color = pillar.color;
                renderer.sortingOrder = 9;

                var body = piece.AddComponent<Rigidbody2D>();
                body.gravityScale = 2f;
                body.linearVelocity = new Vector2(Random.Range(1f, 5f), Random.Range(-2f, 5f));
                body.angularVelocity = Random.Range(-720f, 720f);

                Destroy(piece, 1.2f);
            }
        }
    }
}
