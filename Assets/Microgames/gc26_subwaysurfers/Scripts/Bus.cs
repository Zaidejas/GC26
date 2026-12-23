using UnityEngine;

namespace GC26.Subwaysurfers
{
    // Встречное препятствие: на улицах — автобус, в корпусе ЕГУ — бегущий навстречу студент.
    // Едет к игроку по своей полосе; полосу перед ним генератор заранее освобождает.
    public class Bus : MonoBehaviour
    {
        public const float Length = 9f;
        const float BusSpeed = 9f;
        const float StudentSpeed = 6f;

        static readonly Color[] Shirts =
        {
            Palette.Hex(0x3C7DD9), Palette.Hex(0x2E9E6A), Palette.Hex(0xD9A23C), Palette.Hex(0x8E5BC9), Palette.Hex(0xE0E0E0), Palette.Hex(0xC94B4B),
        };
        static readonly Color[] Pants = { Palette.Hex(0x2F3A56), Palette.Hex(0x4A4E57), Palette.Hex(0x6B5A45), Palette.Hex(0x22252B) };
        static readonly Color[] Hair = { Palette.Hex(0x3B2A1E), Palette.Hex(0x6E4B2A), Palette.Hex(0xD8B66A), Palette.Hex(0x1E1E1E), Palette.Hex(0xA0522D) };
        static readonly Color[] Bags = { Palette.Hex(0x1F4E79), Palette.Hex(0x7A2E2E), Palette.Hex(0x2F5233), Palette.Hex(0x444444) };

        public Obstacle Body { get; private set; }
        public bool Warned;
        public bool IsStudent { get; private set; }
        public float HalfLength => IsStudent ? 0.3f : Length / 2f;

        BlockyBody runner;

        // Собирается один раз, дальше переиспользуется из пула
        public static GameObject Build(Transform parent)
        {
            GameObject root = VoxelObject.Create("bus", VoxelModels.Bus, parent);
            root.AddComponent<Bus>().Body = root.AddComponent<Obstacle>();
            return root;
        }

        // Студент в случайной одежде и с рюкзаком, лицом к игроку
        public static GameObject BuildStudent(Transform parent)
        {
            var root = new GameObject("student");
            root.transform.SetParent(parent, false);
            var model = new GameObject("Model").transform;
            model.SetParent(root.transform, false);
            model.localRotation = Quaternion.Euler(0f, 180f, 0f);

            Color shirt = Shirts[Random.Range(0, Shirts.Length)];
            BlockyBody body = BlockyBody.Build(model, new BlockyBody.Look
            {
                Legs = Pants[Random.Range(0, Pants.Length)],
                Shoes = Palette.Hex(0xF2F2F2),
                Torso = shirt,
                Arms = shirt,
                Skin = Palette.Skin,
                Hair = Hair[Random.Range(0, Hair.Length)],
            });
            Shapes.Create(PrimitiveType.Cube, model, new Vector3(0f, 1.1f, -0.29f), new Vector3(0.5f, 0.56f, 0.2f), Bags[Random.Range(0, Bags.Length)], "Backpack");

            var bus = root.AddComponent<Bus>();
            bus.IsStudent = true;
            bus.runner = body;
            bus.Body = root.AddComponent<Obstacle>();
            bus.Body.FixedSize = new Vector3(0.75f, 1.95f, 0.6f);
            return root;
        }

        public void ResetState()
        {
            Warned = false;
            Body.ResetState(ObstacleKind.Bus);
        }

        public void Drive(float dt)
        {
            float delta = -(IsStudent ? StudentSpeed : BusSpeed) * dt;
            transform.position += new Vector3(0f, 0f, delta);
            Body.MoveDelta = delta;
            if (runner != null) runner.Animate(dt, true, false);
        }
    }
}
