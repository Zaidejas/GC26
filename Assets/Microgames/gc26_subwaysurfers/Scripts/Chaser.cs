using UnityEngine;

namespace GC26.Subwaysurfers
{
    // Преследователь — преподаватель: держится далеко позади, после спотыкания догоняет на 10 секунд.
    // Это не физический объект — просто дистанция до игрока.
    public class Chaser : MonoBehaviour
    {
        // Персонаж вымышленный, имя задаётся только здесь
        public const string ShortNameEn = "Deadline", ShortNameRu = "Дедлайн";
        public static string FullName => L.T("Professor Deadline", "Профессор Дедлайн");
        public static string ShortName => L.T(ShortNameEn, ShortNameRu);

        const float FarGap = 11f;
        const float NearGap = 2.6f;
        const float CatchGap = 1.1f;
        const float AlertTime = 10f;

        public float AlertTimer { get; private set; }
        public bool IsClose => AlertTimer > 0f;

        const float JumpForce = 9f;
        const float Gravity = -25f;

        public TrackGenerator Track;   // по трассе он видит препятствия впереди

        float gap = FarGap;
        float y, vy;
        BlockyBody body;

        void Awake()
        {
            // Преподаватель: костюм, белая рубашка, галстук, бумаги в руке.
            Color jacket = Palette.Hex(0x3A3F47);
            body = BlockyBody.Build(transform, new BlockyBody.Look
            {
                Legs = Palette.Hex(0x4A4E57),
                Shoes = Palette.Hex(0x2A1C14),
                Torso = jacket,
                Arms = jacket,
                Skin = Palette.Skin,
                Hair = Palette.Hex(0x5B4A3A),
            });
            Shapes.Create(PrimitiveType.Cube, transform, new Vector3(0f, 1.2f, 0.205f), new Vector3(0.2f, 0.36f, 0.02f), Palette.White, "Shirt");
            Shapes.Create(PrimitiveType.Cube, transform, new Vector3(0f, 1.15f, 0.22f), new Vector3(0.08f, 0.28f, 0.02f), Palette.Hex(0x7A2430), "Tie");
            Shapes.Create(PrimitiveType.Cube, body.RightHand, new Vector3(0f, -0.05f, 0.18f), new Vector3(0.06f, 0.4f, 0.32f), Palette.White, "Papers");
        }

        public void Alert()
        {
            AlertTimer = AlertTime;
        }

        public void Calm()
        {
            AlertTimer = 0f;
        }

        public void Tick(Transform player, float dt, bool caught)
        {
            AlertTimer = Mathf.Max(0f, AlertTimer - dt);
            float target = caught ? CatchGap : IsClose ? NearGap : FarGap;
            gap = Mathf.MoveTowards(gap, target, 6f * dt);

            Vector3 p = transform.position;
            float z = player.position.z - gap;
            float speed = dt > 0f ? Mathf.Max(0f, (z - p.z) / dt) : 0f;

            // Препятствия не проходит насквозь: стены, шкафы и встречных обходит по соседней полосе,
            // книги перепрыгивает, под шлагбаумом пригибается
            float targetX = caught || Track == null ? player.position.x : PickLaneX(p.x, z, player.position.x);
            p.x = Mathf.MoveTowards(p.x, targetX, 9f * dt);

            bool crouch = false;
            float ground = 0f;
            if (Track != null && !caught)
            {
                ground = Track.GroundHeight(p.x, z, y + PlayerRunner.MaxStep);
                float jumpReach = 0.6f + speed * 0.12f;
                foreach (Obstacle o in Track.Obstacles)
                {
                    if (!o.gameObject.activeSelf) continue;
                    Bounds box = o.Box;
                    if (p.x < box.min.x - 0.3f || p.x > box.max.x + 0.3f) continue;
                    float ahead = box.min.z - z;
                    if (o.Kind == ObstacleKind.Low && !o.Knocked && ahead > 0f && ahead < jumpReach && y <= ground + 0.05f && y < box.max.y)
                        vy = JumpForce;
                    if (o.Kind == ObstacleKind.High && ahead < 0.8f + speed * 0.06f && box.max.z > z - 0.6f)
                        crouch = true;
                }
            }

            vy += Gravity * dt;
            y += vy * dt;
            if (y <= ground)
            {
                y = ground;
                vy = 0f;
            }
            bool grounded = y <= ground + 0.05f;

            p.y = caught ? 0f : y + (grounded && !crouch ? Mathf.Abs(Mathf.Sin(Time.time * 12f)) * 0.08f : 0f);
            p.z = z;
            transform.position = p;
            transform.localScale = new Vector3(1f, Mathf.MoveTowards(transform.localScale.y, crouch ? 0.55f : 1f, 6f * dt), 1f);

            body.Animate(dt, !caught && grounded, !grounded);
        }

        // Ближайшая к игроку полоса, где впереди нет стены, шкафа выше ног или встречного
        float PickLaneX(float x, float z, float playerX)
        {
            float best = x, bestCost = float.MaxValue;
            for (int lane = -1; lane <= 1; lane++)
            {
                float lx = lane * PlayerRunner.LaneDistance;
                if (Blocked(lx, z)) continue;
                float cost = Mathf.Abs(lx - playerX) + Mathf.Abs(lx - x) * 0.3f;
                if (cost < bestCost) { bestCost = cost; best = lx; }
            }
            // Игрок между полосами (меняет полосу) — тянемся прямо за ним, если его полоса свободна
            if (!Blocked(playerX, z) && Mathf.Abs(best - playerX) < PlayerRunner.LaneDistance * 0.6f) best = playerX;
            return best;
        }

        bool Blocked(float x, float z)
        {
            foreach (Obstacle o in Track.Obstacles)
            {
                if (!o.gameObject.activeSelf) continue;
                bool wall = o.Kind == ObstacleKind.Full || o.Kind == ObstacleKind.Bus || o.Kind == ObstacleKind.Platform;
                if (!wall) continue;
                Bounds box = o.Box;
                if (x < box.min.x - 0.45f || x > box.max.x + 0.45f) continue;
                if (box.max.y <= y + 0.1f) continue;   // уже стоит на нём сверху
                float look = o.Kind == ObstacleKind.Bus ? 12f : 4f;
                // Шкаф с рампой: если перед ним лестница, по ней забегаем — не преграда
                if (o.Kind == ObstacleKind.Platform && Track.GroundHeight(x, box.min.z - 0.3f, 10f) > box.max.y - 0.3f) continue;
                if (box.max.z > z - 0.6f && box.min.z < z + look) return true;
            }
            return false;
        }
    }
}
