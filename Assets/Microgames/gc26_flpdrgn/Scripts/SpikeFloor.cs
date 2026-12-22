using UnityEngine;

namespace GC26.Flpdrgn
{
    // Каменная кромка пола или потолка: полосы стоят встык и едут влево вместе с миром.
    // Уехавшая за левый край полоса переставляется в конец — получается бесконечная кромка.
    // У каждой полосы хитбокс по контуру камня: коснулся — минус жизнь (это делает DragonController).
    // Тот же скрипт двигает и пиксельную панораму фона — там скорость меньше (параллакс) и коллайдеров нет.
    // С каждым этапом пещера плавно темнеет и холодеет: полосы тонируются цветом этапа.
    public class SpikeFloor : MonoBehaviour
    {
        [SerializeField] Transform[] tiles;    // полосы слева направо
        [SerializeField] float tileWidth = 8f; // ширина одной полосы в единицах
        [SerializeField] float speed = 2.5f;   // как у камней, чтобы кромка не «плыла» относительно них

        // Цвет пещеры на этапах 1…5: розовый → лиловый → синий, всё темнее.
        static readonly Color[] StageTints =
        {
            Color.white,
            new Color(0.88f, 0.78f, 1f),
            new Color(0.72f, 0.72f, 1f),
            new Color(0.58f, 0.62f, 0.92f),
            new Color(0.48f, 0.52f, 0.82f),
        };

        SpriteRenderer[] renderers;
        Color tint = Color.white;

        void Start()
        {
            renderers = new SpriteRenderer[tiles.Length];
            for (int i = 0; i < tiles.Length; i++)
            {
                renderers[i] = tiles[i].GetComponentInChildren<SpriteRenderer>();
                // Хитбокс кромки — точно по зубцам картинки (у фона коллайдера нет, его не трогаем).
                var collider = tiles[i].GetComponentInChildren<PolygonCollider2D>();
                if (collider != null && renderers[i] != null)
                {
                    collider.pathCount = 1;
                    collider.SetPath(0, Outline(renderers[i].sprite));
                }
            }
        }

        // Контур горизонтальной полосы по прозрачности: в каждом втором столбце пикселей берём
        // верхний и нижний непрозрачный пиксель — сверху получаются зубцы, снизу ровный край.
        static Vector2[] Outline(Sprite sprite)
        {
            Texture2D texture = sprite.texture;
            Rect rect = sprite.rect;
            float ppu = sprite.pixelsPerUnit;
            Vector2 pivot = sprite.pivot;
            var top = new System.Collections.Generic.List<Vector2>();
            var bottom = new System.Collections.Generic.List<Vector2>();
            int width = (int)rect.width, height = (int)rect.height;
            for (int x = 0; x <= width; x += 2)
            {
                int column = Mathf.Min(x, width - 1);
                int low = -1, high = -1;
                for (int y = 0; y < height; y++)
                    if (texture.GetPixel((int)rect.x + column, (int)rect.y + y).a > 0.5f)
                    {
                        if (low < 0) low = y;
                        high = y;
                    }
                if (low < 0) continue;
                float px = (x - pivot.x) / ppu;
                top.Add(new Vector2(px, (high + 1 - pivot.y) / ppu));
                bottom.Add(new Vector2(px, (low - pivot.y) / ppu));
            }
            bottom.Reverse();
            top.AddRange(bottom);
            return top.ToArray();
        }

        void Update()
        {
            FlpdrgnGame game = FlpdrgnGame.Instance;
            Color target = StageTints[Mathf.Clamp(game.Stage - 1, 0, StageTints.Length - 1)];
            if (tint != target)
            {
                tint = Color.Lerp(tint, target, Time.unscaledDeltaTime * 1.5f);
                if (((Vector4)(tint - target)).sqrMagnitude < 0.0001f) tint = target;
                foreach (SpriteRenderer r in renderers) if (r != null) r.color = tint;
            }

            if (game.State != GameState.Playing) return;

            float step = speed * DashAbility.SpeedMultiplier * Time.deltaTime;
            float total = tileWidth * tiles.Length;
            foreach (Transform tile in tiles)
            {
                Vector3 position = tile.position;
                position.x -= step;
                // Полоса целиком ушла влево за экран — переносим её в хвост цепочки.
                if (position.x < -tileWidth * 1.5f) position.x += total;
                tile.position = position;
            }
        }
    }
}
