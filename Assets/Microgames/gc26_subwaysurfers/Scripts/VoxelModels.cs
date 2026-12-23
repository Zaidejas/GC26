using System.Collections.Generic;
using UnityEngine;

namespace GC26.Subwaysurfers
{
    // Воксельные модели игровых объектов. Собираются один раз и переиспользуются.
    // Габариты каждой модели совпадают с хитбоксом препятствия: столкновения считаются по границам меша.
    public static class VoxelModels
    {
        static readonly VoxelBuilder builder = new VoxelBuilder(42);
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        static readonly Color Cream = Palette.Hex(0xF4ECD8);
        static readonly Color Glass = Palette.Hex(0x3C5A78);
        static readonly Color GlassLight = Palette.Hex(0x9FC3E0);
        static readonly Color Tyre = Palette.Hex(0x1E1E1E);
        static readonly Color Hub = Palette.Hex(0x9A9A9A);
        static readonly Color Headlight = Palette.Hex(0xFFF3B0);

        static Mesh Cached(string key, System.Action build)
        {
            if (cache.TryGetValue(key, out Mesh mesh)) return mesh;
            builder.Clear();
            build();
            mesh = builder.ToMesh();
            mesh.name = key;
            cache[key] = mesh;
            return mesh;
        }

        // Стопка из 3 книг 1,8 × 0,72 × 0,6 м, центр в нуле — «перепрыгни».
        // Книги лежат корешками к игроку (к -z): на корешке тёмные полосы у краёв и светлая
        // наклейка с названием, страницы видны сзади и с боков. Яркие обложки не сливаются с полом.
        // Выше колена, чтобы было видно, через что прыгаем, но в прыжке (до 1,6 м) Сёма её легко проходит
        public const float BooksHeight = 0.72f;

        public static Mesh Books => Cached("books", () =>
        {
            Color[] covers = { Palette.Hex(0xE8352B), Palette.Hex(0xFFC21A), Palette.Hex(0xFF7A1A) };
            Color band = Palette.Hex(0x2A1C14);
            const float depth = 0.6f;
            float t = BooksHeight / 3f;
            var r = new System.Random(7);
            for (int i = 0; i < 3; i++)
            {
                float w = 1.5f + 0.3f * (float)r.NextDouble();
                float shift = ((float)r.NextDouble() - 0.5f) * (1.8f - w);
                float y = -BooksHeight / 2f + i * t + t / 2f;

                builder.Centered(new Vector3(shift, y, 0f), new Vector3(w, t - 0.01f, depth), covers[i]);   // обложка
                // Страницы: сзади и с боков, чуть утоплены между крышками
                builder.Centered(new Vector3(shift, y, depth / 2f + 0.004f), new Vector3(w - 0.08f, t - 0.07f, 0.01f), Cream);
                for (int side = -1; side <= 1; side += 2)
                    builder.Centered(new Vector3(shift + side * (w / 2f + 0.004f), y, 0.03f), new Vector3(0.01f, t - 0.07f, depth - 0.1f), Cream);
                // Корешок спереди: полосы у краёв и наклейка с названием посередине
                float front = -depth / 2f - 0.006f;
                for (int side = -1; side <= 1; side += 2)
                    builder.Centered(new Vector3(shift + side * (w / 2f - 0.14f), y, front), new Vector3(0.06f, t - 0.01f, 0.012f), band);
                builder.Centered(new Vector3(shift, y, front), new Vector3(0.55f, t * 0.45f, 0.012f), Cream);
            }
        });

        // Шлагбаум 2,2 × 0,8 × 0,4 м в сине-белую полоску — «проскользни снизу»
        public static Mesh Barrier => Cached("barrier", () =>
        {
            const int stripes = 8;
            float w = 2.2f / stripes;
            for (int i = 0; i < stripes; i++)
                builder.Box(new Vector3(-1.1f + i * w, -0.4f, -0.2f), new Vector3(w, 0.8f, 0.4f), i % 2 == 0 ? Palette.SlideBlue : Palette.White);
        });

        // Стойки шлагбаума — отдельный меш дочернего объекта: исчезают и падают вместе с ним,
        // но не входят в его хитбокс (иначе под шлагбаумом нельзя было бы проскользнуть).
        // Координаты относительно центра шлагбаума, который висит на высоте 1,65 м
        public static Mesh BarrierPosts => Cached("barrierPosts", () =>
        {
            for (int side = -1; side <= 1; side += 2)
                builder.Box(new Vector3(side * 1.15f - 0.05f, -1.65f, -0.05f), new Vector3(0.1f, 1.25f, 0.1f), Palette.NearBlack);
        });

        // Кирпичная стена 2,2 × 2,6 × 1,2 м: кирпичи вразбежку, между ними виден тёмный раствор
        public static Mesh BrickWall => Cached("brickWall", () =>
        {
            builder.Centered(new Vector3(0f, -0.05f, 0f), new Vector3(2.1f, 2.5f, 1.1f), Palette.Hex(0x5A2A22));
            const int rows = 8;
            const float rowH = 2.5f / rows, brickW = 0.55f;
            for (int row = 0; row < rows; row++)
            {
                float y = -1.3f + row * rowH;
                float x = row % 2 == 0 ? -1.1f : -1.1f - brickW / 2f;
                for (; x < 1.1f; x += brickW)
                {
                    float x0 = Mathf.Max(x, -1.1f), x1 = Mathf.Min(x + brickW, 1.1f);
                    builder.Box(new Vector3(x0 + 0.02f, y + 0.02f, -0.6f), new Vector3(x1 - x0 - 0.04f, rowH - 0.04f, 1.2f), Palette.BlockRed);
                }
            }
            builder.Box(new Vector3(-1.1f, 1.2f, -0.6f), new Vector3(2.2f, 0.1f, 1.2f), Palette.Hex(0xBDB4A6));   // каменный верх
        });

        // Ряд шкафов 2,2 × 2,2 × length: дверцы с ручками по бокам, светлый верх, табличка спереди
        public static Mesh Cabinet(int length) => Cached("cabinet" + length, () =>
        {
            float half = length / 2f;
            // Корпус чуть короче и ниже габарита: спереди и сверху на нём лежат панели, не перекрываясь
            builder.Box(new Vector3(-1.05f, -1.1f, -half + 0.08f), new Vector3(2.1f, 2.15f, length - 0.08f), Palette.Hex(0x6E4630));
            builder.Box(new Vector3(-1.1f, 1.05f, -half), new Vector3(2.2f, 0.05f, length), Palette.Hex(0xE4DED2));
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side > 0 ? 1.05f : -1.1f;
                for (float z = -half + 0.1f; z + 0.9f <= half; z += 1f)
                {
                    builder.Box(new Vector3(x, -1.0f, z), new Vector3(0.05f, 1.9f, 0.9f), Palette.Hex(0x8B5A3C));
                    builder.Box(new Vector3(side > 0 ? 1.1f : -1.12f, 0f, z + 0.7f), new Vector3(0.02f, 0.18f, 0.08f), Palette.Hex(0xD9B44A));
                }
            }
            builder.Box(new Vector3(-1.1f, -1.1f, -half + 0.03f), new Vector3(2.2f, 2.15f, 0.05f), Palette.Hex(0x8B5A3C));
            builder.Box(new Vector3(-0.8f, 0f, -half), new Vector3(1.6f, 0.6f, 0.03f), Palette.BlockRed);
        });

        // Троллейбус-платформа 2,2 × 2,2 × length: синий низ, полоса окон, белая крыша, фары
        public static Mesh Trolleybus(int length) => Cached("trolley" + length, () =>
        {
            float half = length / 2f;
            Color body = Palette.Hex(0x2F6FB5);
            builder.Box(new Vector3(-1.05f, -1.1f, -half), new Vector3(2.1f, 2.1f, length), body);   // крыша сверху — отдельной полосой
            builder.Box(new Vector3(-1.1f, 1.0f, -half), new Vector3(2.2f, 0.1f, length), Palette.Hex(0xE8E2D6));
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side > 0 ? 1.05f : -1.1f;
                builder.Box(new Vector3(x, -1.1f, -half), new Vector3(0.05f, 1.15f, length), body);
                for (float z = -half + 0.3f; z + 1f <= half - 0.3f; z += 1.25f)
                    builder.Box(new Vector3(x, 0.15f, z), new Vector3(0.05f, 0.7f, 1f), Glass);
            }
            builder.Box(new Vector3(-0.95f, 0.05f, -half - 0.03f), new Vector3(1.9f, 0.8f, 0.03f), GlassLight);
            builder.Box(new Vector3(-0.85f, -0.75f, -half - 0.03f), new Vector3(0.3f, 0.2f, 0.03f), Headlight);
            builder.Box(new Vector3(0.55f, -0.75f, -half - 0.03f), new Vector3(0.3f, 0.2f, 0.03f), Headlight);
        });

        // Встречный автобус 2,3 × 2,9 × 9 м, низ на земле, перед смотрит к -z (на игрока)
        public static Mesh Bus => Cached("bus", () =>
        {
            const float len = 9f, half = len / 2f;
            Color red = Palette.Hex(0xC8402F);
            builder.Box(new Vector3(-1.1f, 0.3f, -half), new Vector3(2.2f, 2.4f, len), red);
            builder.Box(new Vector3(-1.15f, 1.15f, -half), new Vector3(2.3f, 0.12f, len), Palette.White);   // белая полоса по бокам
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side > 0 ? 1.1f : -1.15f;
                for (float z = -half + 1.2f; z + 1.1f <= half - 0.3f; z += 1.4f)
                    builder.Box(new Vector3(x, 1.5f, z), new Vector3(0.05f, 0.85f, 1.1f), Glass);
                foreach (float wz in new[] { -2.8f, 2.8f })
                {
                    builder.Box(new Vector3(side > 0 ? 0.85f : -1.15f, 0f, wz - 0.45f), new Vector3(0.3f, 0.7f, 0.9f), Tyre);
                    builder.Box(new Vector3(side > 0 ? 1.1f : -1.17f, 0.2f, wz - 0.15f), new Vector3(0.07f, 0.3f, 0.3f), Hub);
                }
            }
            builder.Box(new Vector3(-1f, 1.45f, -half - 0.04f), new Vector3(2f, 1.05f, 0.04f), GlassLight);    // лобовое стекло
            builder.Box(new Vector3(-0.7f, 2.52f, -half - 0.05f), new Vector3(1.4f, 0.22f, 0.05f), Palette.Hex(0xFFB020));   // табличка маршрута
            builder.Box(new Vector3(-0.95f, 0.75f, -half - 0.05f), new Vector3(0.4f, 0.22f, 0.05f), Headlight);
            builder.Box(new Vector3(0.55f, 0.75f, -half - 0.05f), new Vector3(0.4f, 0.22f, 0.05f), Headlight);
            builder.Box(new Vector3(-1.15f, 0.3f, -half - 0.08f), new Vector3(2.3f, 0.25f, 0.08f), Palette.Hex(0x3A3A3A));  // бампер
            builder.Box(new Vector3(-0.6f, 2.7f, -1.5f), new Vector3(1.2f, 0.2f, 2.5f), Palette.Hex(0xD9D2C5));          // кондиционер на крыше
        });

        // Монетка-кредит: круглый диск из кубиков 0,1 м, синий ободок и светлая середина. Смотрит на игрока
        public static Mesh Coin => Cached("coin", () =>
        {
            const float cell = 0.1f;
            for (int ix = -3; ix <= 3; ix++)
                for (int iy = -3; iy <= 3; iy++)
                {
                    float r2 = ix * ix + iy * iy;
                    if (r2 > 10f) continue;
                    Color c = r2 > 4f ? Palette.EhuBlue : Palette.LightBlue;
                    builder.Box(new Vector3(ix * cell - cell / 2f, iy * cell - cell / 2f, -0.04f), new Vector3(cell, cell, 0.08f), c);
                }
        });

        // Энергетик: фиолетовая банка с жёлтой молнией и серебристой крышкой
        public static Mesh EnergyCan => Cached("energy", () =>
        {
            builder.Centered(Vector3.zero, new Vector3(0.42f, 0.7f, 0.42f), Palette.EnergyPurple);
            builder.Centered(new Vector3(0f, 0.37f, 0f), new Vector3(0.36f, 0.06f, 0.36f), Palette.Hex(0xC8CCD2));
            builder.Centered(new Vector3(0f, -0.37f, 0f), new Vector3(0.36f, 0.04f, 0.36f), Palette.Hex(0xC8CCD2));
            // Молния ступеньками на обеих сторонах банки
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * 0.215f;
                builder.Centered(new Vector3(0.05f, 0.15f, z), new Vector3(0.1f, 0.2f, 0.02f), Palette.JumpYellow);
                builder.Centered(new Vector3(0f, 0.02f, z), new Vector3(0.2f, 0.08f, 0.02f), Palette.JumpYellow);
                builder.Centered(new Vector3(-0.05f, -0.12f, z), new Vector3(0.1f, 0.2f, 0.02f), Palette.JumpYellow);
            }
        });

        // Конспект: зелёная тетрадь с белым торцом страниц и наклейкой
        public static Mesh Notebook => Cached("notebook", () =>
        {
            builder.Centered(Vector3.zero, new Vector3(0.6f, 0.8f, 0.15f), Palette.MagnetGreen);
            builder.Centered(new Vector3(0.28f, 0f, 0f), new Vector3(0.06f, 0.74f, 0.11f), Cream);
            builder.Centered(new Vector3(0f, 0.15f, -0.08f), new Vector3(0.36f, 0.16f, 0.02f), Palette.White);
        });
    }
}
