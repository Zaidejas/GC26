using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace GC26.Subwaysurfers
{
    public struct Location
    {
        public Txt Name;
        public Color Floor;
        public bool Street;   // false — коридор корпуса, true — улица с домами
        public float Length;  // сколько метров длится локация
    }

    // Собирает трассу из чанков по 30 м: держит 6 чанков впереди, пройденные уходят в пул.
    // Обстановка чанка (пол, стены, дома, фонари) — один воксельный меш; препятствия,
    // кредиты и автобусы — отдельные воксельные модели из VoxelModels.
    public class TrackGenerator : MonoBehaviour
    {
        public const float ChunkLength = 30f;
        public const float PlatformHeight = 2.2f;
        const int ChunksAhead = 6;
        const int SafeChunks = 2;
        const float SafeDistance = 50f;   // первые метры забега без препятствий
        const float RowSpacing = 10f;
        const float CoinRowChance = 0.55f;   // доля рядов с дорожкой кредитов
        const float TrackHalfWidth = 4.5f;
        const float PlatformHalfWidth = 1.1f;
        const float RampLength = 6f;
        const int RampSteps = 12;
        const float RampLeadIn = 0.6f;   // верх рампы чуть заходит на платформу, чтобы не цеплять её край
        const int CorridorHeight = 7;    // балки арок выше камеры, даже когда бежим по крышам

        // Автобус стартует в конце последнего из BusClearChunks чанков и едет к игроку
        // по полосе, которую эти чанки оставили пустой
        const float BusMinZ = 150f;
        const float BusChance = 0.3f;
        const int BusClearChunks = 4;
        const int BusCooldownChunks = 3;

        public static readonly Location[] Locations =
        {
            new Location { Name = new Txt("EHU Building", "Корпус ЕГУ"), Floor = Palette.Hex(0xD8C8AE), Street = false, Length = 1200f },
            new Location { Name = new Txt("Town Hall Square", "Ратушная площадь"), Floor = Palette.Cobble, Street = true, Length = 600f },
            new Location { Name = new Txt("Pilies Street", "Улица Пилес"), Floor = Palette.Hex(0x7A746E), Street = true, Length = 600f },
        };

        static readonly Color[] Facades =
        {
            Palette.Facade, Palette.Hex(0xF2E3C6), Palette.Hex(0xE7C9B0), Palette.Hex(0xD8E1E8), Palette.Hex(0xEFD9A7), Palette.Hex(0xE9C2B4),
        };

        static readonly Color[] FrescoColors =
        {
            Palette.Hex(0xA9785A), Palette.Hex(0x7C93A8), Palette.Hex(0xC9A86A), Palette.Hex(0x8E6F8A), Palette.Hex(0x9DAF89), Palette.Hex(0xE8D9B8),
        };

        static readonly Color DarkWood = Palette.Hex(0x5A3A26);
        static readonly Color Wainscot = Palette.Hex(0x8E6F55);
        static readonly Color LightStone = Palette.Hex(0xDCCBB0);
        static readonly Color LampLight = Palette.Hex(0xFFF1B8);
        static readonly Color WindowGlass = Palette.Hex(0x4F6F8F);
        static readonly Color Leaf = Palette.Hex(0x4E8B3A);

        class Chunk
        {
            public float StartZ;
            public readonly List<(string key, GameObject go)> Parts = new List<(string, GameObject)>();
        }

        // Верхний ярус: земля поднимается по рампе от RampStart до RampEnd и держится до TopEnd
        struct Platform
        {
            public float X, RampStart, RampEnd, TopEnd;
        }

        public readonly List<Obstacle> Obstacles = new List<Obstacle>();
        public readonly List<Pickup> Pickups = new List<Pickup>();
        public readonly List<Bus> Buses = new List<Bus>();

        // Обучение: трасса без случайных препятствий, их по одному ставит Tutorial
        public bool Tutorial;

        readonly List<Chunk> chunks = new List<Chunk>();
        readonly List<Platform> platforms = new List<Platform>();
        readonly int[] rowKinds = new int[3];   // -1 — занято (платформа или полоса автобуса), 0 — пусто, 1 — низкое, 2 — верхнее, 3 — стена
        readonly VoxelBuilder scenery = new VoxelBuilder(2026);
        ObjectPool pool;
        float nextZ = -ChunkLength;   // один чанк позади старта: в меню камера смотрит и туда
        int spawnedCount;
        int busLane = -1, busLaneChunksLeft, busCooldown;

        // Локации идут по кругу; у каждой своя длина (корпус — самый длинный)
        static float CycleLength
        {
            get
            {
                float sum = 0f;
                foreach (Location l in Locations) sum += l.Length;
                return sum;
            }
        }

        // Где начинается локация index в первом круге
        public static float LocationStart(int index)
        {
            float z = 0f;
            for (int i = 0; i < index; i++) z += Locations[i].Length;
            return z;
        }

        public static int LocationAt(float z)
        {
            if (z <= 0f) return 0;
            float t = z % CycleLength;
            for (int i = 0; i < Locations.Length; i++)
            {
                if (t < Locations[i].Length) return i;
                t -= Locations[i].Length;
            }
            return 0;
        }

        static bool IsLocationStart(float z)
        {
            float t = z % CycleLength;
            for (int i = 0; i < Locations.Length; i++)
                if (Mathf.Approximately(t, LocationStart(i))) return true;
            return false;
        }

        void Awake()
        {
            pool = new ObjectPool(transform);
        }

        public void Tick(float playerZ, float dt)
        {
            while (nextZ < playerZ + ChunksAhead * ChunkLength) SpawnChunk();
            while (chunks.Count > 0 && chunks[0].StartZ + ChunkLength < playerZ - 15f) Recycle(chunks[0]);
            if (dt > 0f)
                foreach (Bus bus in Buses) bus.Drive(dt);
        }

        // После аварии самоката убираем препятствия на отрезке [fromZ, toZ]: книги, шлагбаумы,
        // стены и автобусы исчезают, дальше трасса идёт как обычно. Платформы остаются —
        // на них держатся рампы и кредиты. Возвращает, сколько препятствий убрано.
        public int ClearObstacles(float fromZ, float toZ)
        {
            int cleared = 0;
            foreach (Obstacle o in Obstacles)
            {
                if (o.Kind == ObstacleKind.Platform || !o.gameObject.activeSelf) continue;
                Bounds box = o.Box;
                if (box.max.z < fromZ || box.min.z > toZ) continue;

                o.MarkGrazed();
                o.gameObject.SetActive(false);   // объект вернётся в пул вместе со своим чанком
                if (o.TryGetComponent(out Bus bus)) bus.Warned = true;
                cleared++;
            }
            return cleared;
        }

        // Высота земли под точкой. Поверхности выше maxY не считаются: в них упираются, а не встают на них
        public float GroundHeight(float x, float z, float maxY)
        {
            float ground = 0f;
            foreach (Platform p in platforms)
            {
                if (Mathf.Abs(x - p.X) > PlatformHalfWidth || z < p.RampStart || z > p.TopEnd) continue;
                float h = z >= p.RampEnd ? PlatformHeight : PlatformHeight * (z - p.RampStart) / (p.RampEnd - p.RampStart);
                if (h <= maxY) ground = Mathf.Max(ground, h);
            }

            // На книги, стены и шлагбаумы можно приземлиться сверху и бежать по ним
            foreach (Obstacle o in Obstacles)
            {
                if (o.Kind == ObstacleKind.Platform || o.Kind == ObstacleKind.Bus || o.Knocked || !o.gameObject.activeSelf) continue;
                Bounds box = o.Box;
                if (x < box.min.x || x > box.max.x || z < box.min.z || z > box.max.z) continue;
                // Только если ноги уже выше крыши препятствия: впрыгнуть на него снизу нельзя
                float feet = maxY - PlayerRunner.MaxStep;
                if (box.max.y <= feet + 0.05f) ground = Mathf.Max(ground, box.max.y);
            }
            return ground;
        }

        void SpawnChunk()
        {
            var chunk = new Chunk { StartZ = nextZ };
            Location loc = Locations[LocationAt(nextZ)];
            scenery.Clear();

            if (loc.Street)
            {
                CobbleFloor(chunk.StartZ, loc.Floor);
                SpawnStreet(chunk);
            }
            else
            {
                TileFloor(chunk.StartZ, loc.Floor);
                SpawnCorridor(chunk);
            }
            for (int side = -1; side <= 1; side += 2)
                scenery.Box(new Vector3(side * PlayerRunner.LaneDistance / 2f - 0.05f, 0f, nextZ), new Vector3(0.1f, 0.03f, ChunkLength), Palette.Hex(0xF2EEE6));

            // На границе локаций — арка в синем цвете ЕГУ
            if (nextZ > 0f && IsLocationStart(nextZ)) SpawnGate(nextZ);

            if (spawnedCount >= SafeChunks && !Tutorial)
            {
                int reservedLane = PlanBusLane();
                if (chunk.StartZ >= 150f) SpawnPlatforms(chunk, loc, reservedLane);
                for (float z = nextZ + RowSpacing / 2f; z < nextZ + ChunkLength; z += RowSpacing)
                    SpawnRow(chunk, z, reservedLane);

                if (reservedLane >= 0 && --busLaneChunksLeft == 0)
                {
                    SpawnBus(chunk, reservedLane, nextZ + ChunkLength - Bus.Length / 2f - 0.5f);
                    busLane = -1;
                    busCooldown = BusCooldownChunks;
                }
            }

            FinishScenery(chunk);
            chunks.Add(chunk);
            nextZ += ChunkLength;
            spawnedCount++;
        }

        // Решает, не начать ли освобождать полосу под автобус; возвращает занятую полосу или -1
        int PlanBusLane()
        {
            if (busLane >= 0) return busLane;
            if (busCooldown > 0)
            {
                busCooldown--;
                return -1;
            }
            if (nextZ < BusMinZ || Random.value > BusChance) return -1;

            busLane = Random.Range(0, 3);
            busLaneChunksLeft = BusClearChunks;
            return busLane;
        }

        // ---------- Обстановка: всё добавляется в один меш чанка ----------

        // Блок на стене: depth — насколько выступает внутрь коридора от плоскости стены
        void WallBox(int side, float depth, float y, float z, float height, float length, Color color)
        {
            float x = side > 0 ? TrackHalfWidth - depth : -TrackHalfWidth;
            scenery.Box(new Vector3(x, y, z), new Vector3(depth, height, length), color);
        }

        // Плитка пола 1×1 м в шахматном порядке
        void TileFloor(float z0, Color color)
        {
            Color dark = color * 0.88f;
            for (int ix = 0; ix < 9; ix++)
                for (int iz = 0; iz < ChunkLength; iz++)
                    scenery.Box(new Vector3(-TrackHalfWidth + ix, -0.2f, z0 + iz), new Vector3(1f, 0.2f, 1f), (ix + iz) % 2 == 0 ? color : dark);
        }

        // Брусчатка: камни 0,75 м чуть разной высоты и оттенка, между ними тёмные щели
        void CobbleFloor(float z0, Color color)
        {
            scenery.Box(new Vector3(-TrackHalfWidth, -0.2f, z0), new Vector3(TrackHalfWidth * 2f, 0.17f, ChunkLength), Palette.Hex(0x4A4744));
            float jitter = scenery.Jitter;
            scenery.Jitter = 0.14f;
            const float stone = 0.75f;
            for (int ix = 0; ix < 12; ix++)
                for (int iz = 0; iz < 40; iz++)
                {
                    float top = Random.Range(-0.03f, 0.02f);
                    scenery.Box(new Vector3(-TrackHalfWidth + ix * stone + 0.04f, -0.2f, z0 + iz * stone + 0.04f), new Vector3(stone - 0.08f, 0.2f + top, stone - 0.08f), color);
                }
            scenery.Jitter = jitter;
        }

        void SpawnCorridor(Chunk chunk)
        {
            float z0 = chunk.StartZ;
            for (int side = -1; side <= 1; side += 2)
            {
                // Стена из блоков 1×1 м: внизу деревянные панели, выше штукатурка
                for (int iy = 0; iy < CorridorHeight; iy++)
                    for (int iz = 0; iz < ChunkLength; iz++)
                    {
                        float x = side > 0 ? TrackHalfWidth : -TrackHalfWidth - 0.5f;
                        scenery.Box(new Vector3(x, iy, z0 + iz), new Vector3(0.5f, 1f, 1f), iy == 0 ? Wainscot : Palette.Facade);
                    }

                for (float c = z0 + 5f; c < z0 + ChunkLength; c += RowSpacing)
                {
                    // Фреска-мозаика 6×4 кусочка в деревянной раме
                    WallBox(side, 0.06f, 2.2f, c - 1.7f, 2.4f, 3.4f, Palette.Hex(0x7A5A3C));
                    for (int mx = 0; mx < 6; mx++)
                        for (int my = 0; my < 4; my++)
                            WallBox(side, 0.1f, 2.4f + my * 0.5f, c - 1.5f + mx * 0.5f, 0.5f, 0.5f, FrescoColors[Random.Range(0, FrescoColors.Length)]);

                    // Пилястра из каменных блоков между фресками
                    for (int iy = 0; iy < CorridorHeight; iy++)
                        WallBox(side, 0.35f, iy, c + 5f - 0.35f, 1f, 0.7f, LightStone);
                }
            }

            // Двери аудиторий — по очереди на левой и правой стене: рама, три доски, ручка
            int doorSide = Random.value < 0.5f ? -1 : 1;
            for (float c = z0 + 8f; c < z0 + ChunkLength; c += RowSpacing)
            {
                WallBox(doorSide, 0.05f, 0f, c - 0.8f, 2.6f, 1.6f, LightStone);
                for (int plank = 0; plank < 3; plank++)
                    WallBox(doorSide, 0.09f, 0f, c - 0.65f + plank * 0.4333f, 2.4f, 0.4333f, plank % 2 == 0 ? DarkWood : DarkWood * 1.12f);
                WallBox(doorSide, 0.15f, 1.1f, c + 0.4f, 0.1f, 0.16f, Palette.Hex(0xD9B44A));
                doorSide = -doorSide;
            }

            // Балки арок со светильниками
            for (float c = z0 + 10f; c <= z0 + ChunkLength; c += RowSpacing)
            {
                scenery.Box(new Vector3(-TrackHalfWidth, CorridorHeight - 0.4f, c - 0.3f), new Vector3(TrackHalfWidth * 2f, 0.4f, 0.6f), LightStone);
                scenery.Centered(new Vector3(0f, CorridorHeight - 0.5f, c), new Vector3(0.1f, 0.2f, 0.1f), Palette.NearBlack);
                scenery.Centered(new Vector3(0f, CorridorHeight - 0.7f, c), new Vector3(0.9f, 0.2f, 0.9f), LampLight);
            }
        }

        void SpawnStreet(Chunk chunk)
        {
            float z0 = chunk.StartZ;
            for (int side = -1; side <= 1; side += 2)
            {
                float edge = side * TrackHalfWidth;

                // Тротуар из плит и бордюр
                float walkX = side > 0 ? TrackHalfWidth - 0.8f : -TrackHalfWidth;
                for (int iz = 0; iz < ChunkLength; iz++)
                    scenery.Box(new Vector3(walkX + 0.03f, 0f, z0 + iz + 0.03f), new Vector3(0.74f, 0.12f, 0.94f), Palette.Hex(0xB8B2A8));
                scenery.Box(new Vector3(side > 0 ? walkX - 0.1f : walkX + 0.8f, 0f, z0), new Vector3(0.1f, 0.14f, ChunkLength), Palette.Hex(0x8F8A82));

                for (float z = z0; z < z0 + ChunkLength; z += 7.5f)
                {
                    House(side, z);
                    if (Random.value < 0.3f) Planter(side * 4.1f, z + 1.5f);
                }

                for (float z = z0 + 3.75f; z < z0 + ChunkLength; z += 15f)
                    StreetLamp(side, z);
            }
        }

        // Дом 7,3 м по фасаду: цоколь, окна с рамами и подоконниками, дверь, карниз, ступенчатая крыша
        void House(int side, float z)
        {
            int height = Random.Range(5, 10);
            int depth = Random.Range(4, 7);
            float face = side * TrackHalfWidth;
            float xMin = side > 0 ? TrackHalfWidth : -TrackHalfWidth - depth;
            Color facade = Facades[Random.Range(0, Facades.Length)];

            scenery.Box(new Vector3(xMin, 0f, z), new Vector3(depth, height, 7.3f), facade);
            // Выступы фасада наружу, к дороге: depth — на сколько выступают
            void FacadeBox(float depthOut, float y, float zMin, float h, float len, Color c)
            {
                float x = side > 0 ? face - depthOut : face;
                scenery.Box(new Vector3(x, y, zMin), new Vector3(depthOut, h, len), c);
            }

            FacadeBox(0.08f, 0f, z, 0.6f, 7.3f, facade * 0.8f);                 // цоколь
            FacadeBox(0.25f, height - 0.35f, z, 0.35f, 7.3f, Palette.Hex(0xF4ECD8));   // карниз

            float[] columns = { 1.2f, 3.65f, 6.1f };
            int doorColumn = Random.Range(0, 3);
            for (int col = 0; col < 3; col++)
            {
                float cz = z + columns[col];
                if (col == doorColumn)
                {
                    FacadeBox(0.06f, 0.6f, cz - 0.6f, 2.2f, 1.2f, Palette.Hex(0xF4ECD8));
                    FacadeBox(0.1f, 0.6f, cz - 0.5f, 2.0f, 1.0f, DarkWood);
                }
                else
                {
                    FacadeBox(0.06f, 0.7f, cz - 0.6f, 1.6f, 1.2f, Palette.Hex(0xF4ECD8));   // витрина
                    FacadeBox(0.03f, 0.8f, cz - 0.5f, 1.4f, 1.0f, WindowGlass * 1.2f);
                }

                for (float y = 3f; y + 1.3f < height - 0.5f; y += 1.9f)
                {
                    FacadeBox(0.1f, y, cz - 0.5f, 1.3f, 1.0f, Palette.Hex(0xF4ECD8));   // рама
                    FacadeBox(0.05f, y + 0.1f, cz - 0.4f, 1.1f, 0.8f, WindowGlass);     // стекло в глубине рамы
                    FacadeBox(0.18f, y - 0.08f, cz - 0.6f, 0.08f, 1.2f, facade * 0.75f); // подоконник
                }
            }

            // Черепичная крыша ступенями, к дороге — нижняя ступень
            for (int step = 0; step < 3; step++)
            {
                float inset = step * 0.7f;
                float x0 = side > 0 ? TrackHalfWidth + inset : -TrackHalfWidth - depth;
                scenery.Box(new Vector3(x0, height + step * 0.4f, z - 0.1f), new Vector3(depth - inset, 0.4f, 7.5f), step % 2 == 0 ? Palette.RoofTerra : Palette.RoofTerra * 0.9f);
            }
            if (Random.value < 0.4f)
                scenery.Box(new Vector3(side > 0 ? xMin + depth - 1.2f : xMin + 0.6f, height + 1.2f, z + Random.Range(1f, 5.5f)), new Vector3(0.6f, 1.0f, 0.6f), Palette.Hex(0x8C4A36));
        }

        void StreetLamp(int side, float z)
        {
            float x = side * 4.05f;
            scenery.Centered(new Vector3(x, 0.1f, z), new Vector3(0.35f, 0.2f, 0.35f), Palette.NearBlack);
            scenery.Centered(new Vector3(x, 1.8f, z), new Vector3(0.15f, 3.6f, 0.15f), Palette.NearBlack);
            scenery.Centered(new Vector3(x - side * 0.3f, 3.6f, z), new Vector3(0.6f, 0.1f, 0.1f), Palette.NearBlack);
            scenery.Centered(new Vector3(x - side * 0.55f, 3.45f, z), new Vector3(0.4f, 0.3f, 0.4f), LampLight);
        }

        // Кадка с кустом и парой цветков
        void Planter(float x, float z)
        {
            scenery.Centered(new Vector3(x, 0.25f, z), new Vector3(0.8f, 0.5f, 0.8f), Palette.RoofTerra);
            for (int i = 0; i < 4; i++)
                scenery.Centered(new Vector3(x + Random.Range(-0.2f, 0.2f), 0.6f + Random.Range(0f, 0.25f), z + Random.Range(-0.2f, 0.2f)), Vector3.one * 0.3f, Leaf);
            scenery.Centered(new Vector3(x + 0.1f, 0.95f, z - 0.1f), Vector3.one * 0.15f, Palette.Hex(0xE04B5A));
            scenery.Centered(new Vector3(x - 0.15f, 0.9f, z + 0.12f), Vector3.one * 0.15f, Palette.JumpYellow);
        }

        // Арка в синем цвете ЕГУ на границе локаций
        void SpawnGate(float z)
        {
            for (int side = -1; side <= 1; side += 2)
                for (int iy = 0; iy < CorridorHeight; iy++)
                    scenery.Box(new Vector3(side > 0 ? TrackHalfWidth - 0.8f : -TrackHalfWidth, iy, z + 0.6f), new Vector3(0.8f, 1f, 0.8f), Palette.EhuBlue);
            scenery.Box(new Vector3(-TrackHalfWidth, CorridorHeight, z + 0.6f), new Vector3(TrackHalfWidth * 2f, 0.8f, 0.8f), Palette.EhuBlue);
            scenery.Box(new Vector3(-TrackHalfWidth + 0.8f, CorridorHeight + 0.2f, z + 0.55f), new Vector3(TrackHalfWidth * 2f - 1.6f, 0.15f, 0.05f), Palette.White);
        }

        void FinishScenery(Chunk chunk)
        {
            GameObject go = pool.Get("scenery", () => VoxelObject.Create("scenery", new Mesh { indexFormat = IndexFormat.UInt32 }, transform));
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            scenery.ToMesh(go.GetComponent<MeshFilter>().sharedMesh);
            chunk.Parts.Add(("scenery", go));
        }

        // ---------- Платформы, ряды препятствий, кредиты, автобусы ----------

        // До двух платформ на чанк, одна полоса всегда остаётся внизу.
        // Пока полоса держится под автобус — не больше одной платформы и не на ней.
        void SpawnPlatforms(Chunk chunk, Location loc, int reservedLane)
        {
            if (Random.value > 0.45f) return;

            int first = Random.Range(0, 3);
            if (first == reservedLane) first = (first + 1) % 3;
            SpawnPlatform(chunk, loc, first, Random.value < 0.85f, chunk.StartZ + 2f);

            if (reservedLane < 0 && Random.value < 0.35f)
            {
                int second = (first + Random.Range(1, 3)) % 3;
                SpawnPlatform(chunk, loc, second, Random.value < 0.5f, chunk.StartZ + 2f + Random.Range(2f, 6f));
            }
        }

        void SpawnPlatform(Chunk chunk, Location loc, int lane, bool withRamp, float startZ)
        {
            float x = (lane - 1) * PlayerRunner.LaneDistance;
            float topStart = withRamp ? startZ + RampLength : startZ;
            // Длина целая: модели шкафов и троллейбусов кэшируются по длине
            int length = Mathf.Min(Random.Range(10, 19), Mathf.FloorToInt(chunk.StartZ + ChunkLength - 2f - topStart));
            float topEnd = topStart + length;
            float h = PlatformHeight;

            Mesh mesh = loc.Street ? VoxelModels.Trolleybus(length) : VoxelModels.Cabinet(length);
            SpawnObstacle(chunk, ObstacleKind.Platform, "platform", mesh, new Vector3(x, h / 2f, topStart + length / 2f));

            // Рампа — лестница из 12 ступеней
            if (withRamp)
            {
                float step = RampLength / RampSteps;
                for (int i = 0; i < RampSteps; i++)
                    scenery.Box(new Vector3(x - PlatformHalfWidth, 0f, startZ + i * step), new Vector3(PlatformHalfWidth * 2f, h * (i + 1) / RampSteps, step), i % 2 == 0 ? Palette.JumpYellow : Palette.Hex(0xE8A830));
            }

            platforms.Add(new Platform
            {
                X = x,
                RampStart = startZ,
                RampEnd = withRamp ? topStart - RampLeadIn : topStart,
                TopEnd = topEnd,
            });

            // Награда за верхний ярус — кредиты по крыше, но не всегда (75%) и не по всей длине:
            // дорожка начинается и кончается в случайных местах, иногда в ней есть разрыв
            if (Random.value > 0.75f) return;
            float coinsFrom = topStart + 1f + 2f * Random.Range(0, 3);
            float coinsTo = topEnd - 0.5f - 2f * Random.Range(0, 3);
            float gap = Random.value < 0.35f ? Random.Range(coinsFrom + 2f, coinsTo - 2f) : float.NegativeInfinity;
            for (float z = coinsFrom; z < coinsTo; z += 2f)
                if (Mathf.Abs(z - gap) > 2.5f)
                    SpawnPickup(chunk, "credit", VoxelModels.Coin, PickupKind.Credit, new Vector3(x, h + 0.9f, z));
        }

        bool PlatformCovers(int lane, float z)
        {
            float x = (lane - 1) * PlayerRunner.LaneDistance;
            foreach (Platform p in platforms)
                if (Mathf.Approximately(p.X, x) && z > p.RampStart - 4f && z < p.TopEnd + 3f) return true;
            return false;
        }

        void SpawnRow(Chunk chunk, float z, int reservedLane)
        {
            // Сложность растёт постепенно: первые 50 м пусто, потом редкие одиночные книги и шлагбаумы,
            // со 150 м — стены, с 300 м — по два препятствия в ряд, с 800 м — по три.
            // Хотя бы одна наземная полоса всегда проходима
            float density = z < SafeDistance ? 0f
                : z < 600f ? Mathf.Lerp(0.18f, 0.35f, Mathf.InverseLerp(SafeDistance, 600f, z))
                : Mathf.Lerp(0.35f, 0.7f, (z - 600f) / 2400f);
            int maxPerRow = z < 300f ? 1 : z < 800f ? 2 : 3;
            int maxKind = z < 150f ? 2 : 3;
            int groundLanes = 0, walls = 0, placed = 0;
            int first = Random.Range(0, 3);
            for (int n = 0; n < 3; n++)
            {
                int i = (first + n) % 3;
                if (i == reservedLane || PlatformCovers(i, z))
                {
                    rowKinds[i] = -1;
                    continue;
                }
                groundLanes++;
                rowKinds[i] = placed < maxPerRow && Random.value < density ? Random.Range(1, maxKind + 1) : 0;
                if (rowKinds[i] != 0) placed++;
                if (rowKinds[i] == 3) walls++;
            }
            if (groundLanes > 0 && walls == groundLanes)
                rowKinds[Array.FindIndex(rowKinds, k => k == 3)] = 0;

            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * PlayerRunner.LaneDistance;
                switch (rowKinds[i])
                {
                    case 1:
                        SpawnObstacle(chunk, ObstacleKind.Low, "books", VoxelModels.Books, new Vector3(x, VoxelModels.BooksHeight / 2f, z));
                        break;
                    case 2:
                        SpawnObstacle(chunk, ObstacleKind.High, "barrier", VoxelModels.Barrier, new Vector3(x, 1.65f, z));
                        break;
                    case 3:
                        SpawnObstacle(chunk, ObstacleKind.Full, "brickWall", VoxelModels.BrickWall, new Vector3(x, 1.3f, z));
                        break;
                }
            }

            // Дорожка кредитов по проходимой наземной полосе: над низким — дугой, под верхним — низко.
            // Не в каждом ряду (примерно в 55%) и разной длины — от 2 до 5 штук
            int lane = Random.Range(0, 3);
            if (rowKinds[lane] == 3 || rowKinds[lane] == -1) lane = Array.FindIndex(rowKinds, k => k >= 0 && k != 3);
            if (lane >= 0 && Random.value < CoinRowChance)
            {
                float laneX = (lane - 1) * PlayerRunner.LaneDistance;
                // Над книгами дуга остаётся симметричной (3 или 5 монет), иначе — кусок дорожки в случайном месте
                int count = rowKinds[lane] == 1 ? (Random.value < 0.5f ? 3 : 5) : Random.Range(2, 6);
                int from = rowKinds[lane] == 1 ? -(count / 2) : Random.Range(-2, 3 - count + 1);
                for (int c = from; c < from + count; c++)
                {
                    float dz = c * 2f;
                    float y = rowKinds[lane] switch
                    {
                        1 => 0.9f + 1.0f * (1f - (dz / 5f) * (dz / 5f)),
                        2 => 0.5f,
                        _ => 0.9f,
                    };
                    SpawnPickup(chunk, "credit", VoxelModels.Coin, PickupKind.Credit, new Vector3(laneX, y, z + dz));
                }
            }

            // Бонус в свободной полосе между рядами: конспект или энергетик
            float roll = Random.value;
            if (roll < 0.05f)
            {
                int free = Array.FindIndex(rowKinds, k => k == 0);
                if (free >= 0)
                    PlacePickup(roll < 0.03f ? PickupKind.Magnet : PickupKind.Energy, free, 1f, z + RowSpacing / 2f);
            }
        }

        void SpawnBus(Chunk chunk, int lane, float z)
        {
            // В корпусе вместо автобуса навстречу бежит студент
            // Встречу решает место, где игрок его увидит, — это заметно ближе точки появления
            bool student = !Locations[LocationAt(z - 60f)].Street;
            string key = student ? "student" : "bus";
            GameObject go = pool.Get(key, () => student ? Bus.BuildStudent(transform) : Bus.Build(transform));
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(new Vector3((lane - 1) * PlayerRunner.LaneDistance, 0f, z), Quaternion.identity);
            Bus bus = go.GetComponent<Bus>();
            bus.ResetState();
            Obstacles.Add(bus.Body);
            Buses.Add(bus);
            chunk.Parts.Add((key, go));
        }

        void SpawnObstacle(Chunk chunk, ObstacleKind kind, string key, Mesh mesh, Vector3 pos)
        {
            GameObject go = MeshPart(chunk, key, mesh, pos, typeof(Obstacle));
            Obstacle o = go.GetComponent<Obstacle>();
            o.ResetState(kind);
            Obstacles.Add(o);
        }

        void SpawnPickup(Chunk chunk, string key, Mesh mesh, PickupKind kind, Vector3 pos)
        {
            GameObject go = MeshPart(chunk, key, mesh, pos, typeof(Pickup));
            Pickup p = go.GetComponent<Pickup>();
            p.ResetState(kind);
            Pickups.Add(p);
        }

        GameObject MeshPart(Chunk chunk, string key, Mesh mesh, Vector3 pos, Type component)
        {
            GameObject go = pool.Get(key, () =>
            {
                GameObject created = VoxelObject.Create(key, mesh, transform);
                if (component != null) created.AddComponent(component);
                if (key == "barrier") VoxelObject.Create("Posts", VoxelModels.BarrierPosts, created.transform);
                return created;
            });
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.identity);
            VoxelObject.SetMesh(go, mesh);
            chunk.Parts.Add((key, go));
            return go;
        }

        // ---------- Обучение: препятствия по заказу ----------

        static Mesh rampMesh;

        // Начало ближайшего чанка не ближе minZ: туда целиком помещается препятствие или платформа
        public float FreeChunkStart(float minZ) => Mathf.Ceil(minZ / ChunkLength) * ChunkLength;

        Chunk ChunkAt(float z) => chunks.Find(c => z >= c.StartZ && z < c.StartZ + ChunkLength) ?? chunks[chunks.Count - 1];

        // lane: 0..2 слева направо
        public void PlaceObstacle(ObstacleKind kind, int lane, float z)
        {
            Chunk chunk = ChunkAt(z);
            float x = (lane - 1) * PlayerRunner.LaneDistance;
            switch (kind)
            {
                case ObstacleKind.Low: SpawnObstacle(chunk, kind, "books", VoxelModels.Books, new Vector3(x, VoxelModels.BooksHeight / 2f, z)); break;
                case ObstacleKind.High: SpawnObstacle(chunk, kind, "barrier", VoxelModels.Barrier, new Vector3(x, 1.65f, z)); break;
                case ObstacleKind.Full: SpawnObstacle(chunk, kind, "brickWall", VoxelModels.BrickWall, new Vector3(x, 1.3f, z)); break;
                case ObstacleKind.Bus: SpawnBus(chunk, lane, z); break;
            }
        }

        public void PlacePickup(PickupKind kind, int lane, float y, float z)
        {
            Vector3 pos = new Vector3((lane - 1) * PlayerRunner.LaneDistance, y, z);
            if (kind != PickupKind.Credit) pos.y += 0.35f;   // бонус висит выше, чтобы его не заслонял Сёма
            switch (kind)
            {
                case PickupKind.Credit: SpawnPickup(ChunkAt(z), "credit", VoxelModels.Coin, kind, pos); break;
                case PickupKind.Magnet: SpawnPickup(ChunkAt(z), "magnet", VoxelModels.Notebook, kind, pos); break;
                case PickupKind.Energy: SpawnPickup(ChunkAt(z), "energy", VoxelModels.EnergyCan, kind, pos); break;
            }
        }

        // Шкаф с рампой; рампа — отдельный объект, потому что меш обстановки чанка уже собран.
        // Возвращает, где кончается крыша
        public float PlacePlatform(int lane, float startZ)
        {
            Chunk chunk = ChunkAt(startZ);
            const int length = 12;
            float x = (lane - 1) * PlayerRunner.LaneDistance;
            float topStart = startZ + RampLength;
            Mesh mesh = Locations[LocationAt(startZ)].Street ? VoxelModels.Trolleybus(length) : VoxelModels.Cabinet(length);
            SpawnObstacle(chunk, ObstacleKind.Platform, "platform", mesh, new Vector3(x, PlatformHeight / 2f, topStart + length / 2f));

            if (rampMesh == null)
            {
                var builder = new VoxelBuilder(7);
                float step = RampLength / RampSteps;
                for (int i = 0; i < RampSteps; i++)
                    builder.Box(new Vector3(-PlatformHalfWidth, 0f, i * step), new Vector3(PlatformHalfWidth * 2f, PlatformHeight * (i + 1) / RampSteps, step), i % 2 == 0 ? Palette.JumpYellow : Palette.Hex(0xE8A830));
                rampMesh = builder.ToMesh();
            }
            MeshPart(chunk, "ramp", rampMesh, new Vector3(x, 0f, startZ), null);

            platforms.Add(new Platform { X = x, RampStart = startZ, RampEnd = topStart - RampLeadIn, TopEnd = topStart + length });
            for (float z = topStart + 1f; z < topStart + length - 0.5f; z += 2f)
                SpawnPickup(chunk, "credit", VoxelModels.Coin, PickupKind.Credit, new Vector3(x, PlatformHeight + 0.9f, z));
            return topStart + length;
        }

        void Recycle(Chunk chunk)
        {
            foreach (var (key, go) in chunk.Parts)
            {
                if (go.TryGetComponent(out Obstacle o)) Obstacles.Remove(o);
                if (go.TryGetComponent(out Pickup p)) Pickups.Remove(p);
                if (go.TryGetComponent(out Bus bus)) Buses.Remove(bus);
                pool.Release(key, go);
            }
            float chunkEnd = chunk.StartZ + ChunkLength;
            platforms.RemoveAll(p => p.TopEnd <= chunkEnd);
            chunks.Remove(chunk);
        }
    }
}
