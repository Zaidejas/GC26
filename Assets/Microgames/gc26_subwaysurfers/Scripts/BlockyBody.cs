using UnityEngine;

namespace GC26.Subwaysurfers
{
    // Блочный человечек в стиле Crossy Road: руки и ноги висят на «суставах»
    // и машут при беге. Цвета задаёт тот, кто его собирает.
    public class BlockyBody : MonoBehaviour
    {
        public struct Look
        {
            public Color Legs, Shoes, Torso, Arms, Skin, Hair;
        }

        const float SwingAngle = 40f;
        const float SwingSpeed = 13f;

        public Transform Torso { get; private set; }
        public Transform Head { get; private set; }
        public Transform RightHand { get; private set; }

        Transform legL, legR, armL, armR;
        float phase;

        public static BlockyBody Build(Transform parent, Look look)
        {
            var root = new GameObject("Body");
            root.transform.SetParent(parent, false);
            var body = root.AddComponent<BlockyBody>();
            Transform t = root.transform;

            body.legL = Limb(t, "LegL", new Vector3(-0.15f, 0.75f, 0f), new Vector3(0.26f, 0.7f, 0.3f), look.Legs);
            body.legR = Limb(t, "LegR", new Vector3(0.15f, 0.75f, 0f), new Vector3(0.26f, 0.7f, 0.3f), look.Legs);
            Shapes.Create(PrimitiveType.Cube, body.legL, new Vector3(0f, -0.7f, 0.05f), new Vector3(0.28f, 0.12f, 0.4f), look.Shoes, "Shoe");
            Shapes.Create(PrimitiveType.Cube, body.legR, new Vector3(0f, -0.7f, 0.05f), new Vector3(0.28f, 0.12f, 0.4f), look.Shoes, "Shoe");

            body.Torso = Shapes.Create(PrimitiveType.Cube, t, new Vector3(0f, 1.08f, 0f), new Vector3(0.62f, 0.68f, 0.4f), look.Torso, "Torso").transform;

            body.armL = Limb(t, "ArmL", new Vector3(-0.41f, 1.38f, 0f), new Vector3(0.18f, 0.58f, 0.22f), look.Arms);
            body.armR = Limb(t, "ArmR", new Vector3(0.41f, 1.38f, 0f), new Vector3(0.18f, 0.58f, 0.22f), look.Arms);
            Shapes.Create(PrimitiveType.Cube, body.armL, new Vector3(0f, -0.62f, 0f), new Vector3(0.16f, 0.12f, 0.18f), look.Skin, "Hand");
            body.RightHand = Shapes.Create(PrimitiveType.Cube, body.armR, new Vector3(0f, -0.62f, 0f), new Vector3(0.16f, 0.12f, 0.18f), look.Skin, "Hand").transform;

            body.Head = Shapes.Create(PrimitiveType.Cube, t, new Vector3(0f, 1.64f, 0f), new Vector3(0.46f, 0.44f, 0.44f), look.Skin, "Head").transform;
            Shapes.Create(PrimitiveType.Cube, t, new Vector3(0f, 1.88f, -0.02f), new Vector3(0.5f, 0.12f, 0.5f), look.Hair, "Hair");
            Shapes.Create(PrimitiveType.Cube, t, new Vector3(0f, 1.7f, -0.23f), new Vector3(0.5f, 0.3f, 0.06f), look.Hair, "HairBack");
            for (int side = -1; side <= 1; side += 2)
                Shapes.Create(PrimitiveType.Cube, t, new Vector3(side * 0.11f, 1.68f, 0.225f), new Vector3(0.07f, 0.09f, 0.02f), Palette.NearBlack, "Eye");
            return body;
        }

        // Конечность висит на суставе: поворачиваем пустой объект, а куб смещён вниз
        static Transform Limb(Transform parent, string name, Vector3 joint, Vector3 size, Color color)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = joint;
            Shapes.Create(PrimitiveType.Cube, pivot, new Vector3(0f, -size.y / 2f, 0f), size, color, name + "Block");
            return pivot;
        }

        // running — бег по земле, airborne — в прыжке ноги поджаты
        public void Animate(float dt, bool running, bool airborne)
        {
            if (running) phase += dt * SwingSpeed;
            float swing = running ? Mathf.Sin(phase) * SwingAngle : 0f;
            if (airborne)
            {
                SetAngles(-50f, 30f, -150f, -150f);
                return;
            }
            SetAngles(swing, -swing, -swing * 0.8f, swing * 0.8f);
        }

        // На самокате: ноги прямо на деке, руки вперёд-вниз на руль
        public void Ride()
        {
            SetAngles(6f, -6f, -55f, -55f);
        }

        // Подкат (корпус при этом откинут назад целиком, это делает PlayerRunner):
        // левая нога вытянута вперёд вдоль пола, правая ближе к телу,
        // левая рука опирается сзади, правая поднята для равновесия. Входим в позу плавно
        public void Slide(float dt)
        {
            float k = Mathf.Min(1f, 18f * dt);
            Blend(legL, -30f, k);
            Blend(legR, -15f, k);
            Blend(armL, 100f, k);
            Blend(armR, -70f, k);
        }

        static void Blend(Transform limb, float angle, float k) =>
            limb.localRotation = Quaternion.Slerp(limb.localRotation, Quaternion.Euler(angle, 0f, 0f), k);

        void SetAngles(float legLeft, float legRight, float armLeft, float armRight)
        {
            legL.localRotation = Quaternion.Euler(legLeft, 0f, 0f);
            legR.localRotation = Quaternion.Euler(legRight, 0f, 0f);
            armL.localRotation = Quaternion.Euler(armLeft, 0f, 0f);
            armR.localRotation = Quaternion.Euler(armRight, 0f, 0f);
        }
    }
}
