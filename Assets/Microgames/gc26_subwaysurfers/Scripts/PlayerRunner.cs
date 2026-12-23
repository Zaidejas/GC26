using UnityEngine;

namespace GC26.Subwaysurfers
{
    // Студент Сёма: три полосы, прыжок, подкат. Столкновения считает RunSession по Box.
    public class PlayerRunner : MonoBehaviour
    {
        public const float LaneDistance = 2.5f;
        const float LaneSwitchSpeed = 14f;
        const float JumpForce = 9f;
        const float Gravity = -25f;
        const float FastFallSpeed = -14f;
        const float SlideTime = 0.75f;
        const float InputBuffer = 0.15f;
        const float StandHeight = 1.8f;
        const float SlideHeight = 0.9f;
        const float Width = 0.8f;
        public const float MaxStep = 0.6f;   // выше этого на поверхность не встаём, а упираемся в неё
        const float RideHeight = 0.19f; // подошвы чуть выше деки самоката (её верх на 0,17 м)
        const float SlideLean = -55f;   // наклон корпуса назад в подкате
        const float SlideDrop = -0.22f; // и насколько опустить модель, чтобы бёдра, стопы и опорная рука легли к полу; голова ~0,93 м

        public float ForwardSpeed;
        public int Lane { get; private set; }   // -1, 0, 1
        public bool Grounded => y <= ground + 0.05f;
        public bool Sliding => slideTimer > 0f;

        // Высота земли под точкой (x, z) без поверхностей выше maxY; задаёт RunSession
        public System.Func<float, float, float, float> GroundAt;

        float y, vy, ground, slideTimer, jumpBufferTimer;
        int previousLane;
        bool preview;
        Transform model;
        Transform scooter;
        BlockyBody body;

        public bool Riding => scooter != null && scooter.gameObject.activeSelf;

        public Bounds Box
        {
            get
            {
                float h = Sliding ? SlideHeight : StandHeight;
                Vector3 p = transform.position;
                return new Bounds(new Vector3(p.x, y + h / 2f, p.z), new Vector3(Width, h, Width));
            }
        }

        void Awake()
        {
            ApplySkin(SkinCatalog.All[Progress.EquippedSkin]);
            BuildScooter();
        }

        // Электросамокат из кубиков: стоит под ногами, пока идёт поездка
        void BuildScooter()
        {
            scooter = new GameObject("Scooter").transform;
            scooter.SetParent(transform, false);
            Color frame = Palette.ScooterOrange;   // тот же цвет, что у полоски самоката
            Shapes.Create(PrimitiveType.Cube, scooter, new Vector3(0f, 0.12f, 0f), new Vector3(0.32f, 0.07f, 1.0f), frame, "Deck");
            Shapes.Create(PrimitiveType.Cube, scooter, new Vector3(0f, 0.16f, -0.05f), new Vector3(0.26f, 0.02f, 0.7f), Palette.NearBlack, "Grip");
            foreach (float z in new[] { -0.45f, 0.48f })
            {
                Shapes.Create(PrimitiveType.Cube, scooter, new Vector3(0f, 0.1f, z), new Vector3(0.1f, 0.2f, 0.2f), Palette.NearBlack, "Wheel");
                Shapes.Create(PrimitiveType.Cube, scooter, new Vector3(0f, 0.1f, z), new Vector3(0.11f, 0.08f, 0.08f), Palette.Hex(0x9A9A9A), "Hub");
            }
            Shapes.Create(PrimitiveType.Cube, scooter, new Vector3(0f, 0.68f, 0.48f), new Vector3(0.07f, 1.05f, 0.07f), Palette.Hex(0x8A8F96), "Stem");
            Shapes.Create(PrimitiveType.Cube, scooter, new Vector3(0f, 1.2f, 0.48f), new Vector3(0.62f, 0.07f, 0.07f), Palette.Hex(0x8A8F96), "Handlebar");
            for (int side = -1; side <= 1; side += 2)
                Shapes.Create(PrimitiveType.Cube, scooter, new Vector3(side * 0.31f, 1.2f, 0.48f), new Vector3(0.1f, 0.09f, 0.09f), Palette.NearBlack, "HandGrip");
            Shapes.Create(PrimitiveType.Cube, scooter, new Vector3(0f, 0.95f, 0.53f), new Vector3(0.14f, 0.1f, 0.04f), Palette.Hex(0xFFF3B0), "Headlight");
            scooter.gameObject.SetActive(false);
        }

        public void SetScooter(bool on)
        {
            scooter.gameObject.SetActive(on);
        }

        // Пересобирает модель в цветах скина и добавляет его детали
        public void ApplySkin(Skin skin)
        {
            if (model != null) Destroy(model.gameObject);
            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            body = BlockyBody.Build(model, skin.Look);
            AddDetails(model, skin);
            SetPreview(preview);
        }

        // Детали скина в координатах модели. Голова — куб 0,46 × 0,44 × 0,44 с центром на 1,64 м
        // (лицо смотрит в +z, макушка на 1,86, волосы до 1,94), корпус — 0,62 × 0,68 × 0,4 с центром на 1,08
        static void AddDetails(Transform m, Skin skin)
        {
            SkinExtra extras = skin.Extras;
            Color accent = skin.Accent, hair = skin.Look.Hair, dark = Palette.NearBlack;
            Color cream = Palette.Hex(0xF4ECD8), silver = Palette.Hex(0xC0C4CA);
            bool Has(SkinExtra flag) => (extras & flag) != 0;
            void Cube(string name, float x, float y, float z, float sx, float sy, float sz, Color c) =>
                Shapes.Create(PrimitiveType.Cube, m, new Vector3(x, y, z), new Vector3(sx, sy, sz), c, name);

            // Одежда
            if (Has(SkinExtra.EhuStripe)) Cube("EhuStripe", 0f, 1.15f, 0.21f, 0.46f, 0.08f, 0.02f, Palette.White);
            if (Has(SkinExtra.Stripes))
            {
                Cube("Stripe", 0f, 0.92f, 0f, 0.64f, 0.07f, 0.42f, accent);
                Cube("Stripe", 0f, 1.22f, 0f, 0.64f, 0.07f, 0.42f, accent);
            }
            if (Has(SkinExtra.Zipper)) Cube("Zipper", 0f, 1.08f, 0.205f, 0.03f, 0.62f, 0.02f, silver);
            if (Has(SkinExtra.Flowers))
            {
                var spots = new[] { (-0.17f, 1.26f, 0.21f), (0.12f, 1.12f, 0.21f), (-0.08f, 0.94f, 0.21f), (0.2f, 0.84f, 0.21f), (-0.15f, 1.15f, -0.21f), (0.14f, 0.92f, -0.21f) };
                for (int i = 0; i < spots.Length; i++)
                    Cube("Flower", spots[i].Item1, spots[i].Item2, spots[i].Item3, 0.11f, 0.11f, 0.02f, i % 2 == 0 ? accent : Palette.White);
            }
            if (Has(SkinExtra.Apron))
            {
                Cube("Apron", 0f, 1.0f, 0.21f, 0.5f, 0.6f, 0.02f, cream);
                Cube("Paint", -0.12f, 1.1f, 0.222f, 0.1f, 0.1f, 0.01f, accent);
                Cube("Paint", 0.1f, 0.95f, 0.222f, 0.09f, 0.09f, 0.01f, Palette.EhuBlue);
                Cube("Paint", -0.05f, 0.82f, 0.222f, 0.08f, 0.08f, 0.01f, Palette.JumpYellow);
            }
            if (Has(SkinExtra.Bowtie))
            {
                Cube("Bowtie", -0.07f, 1.37f, 0.215f, 0.12f, 0.1f, 0.03f, accent);
                Cube("Bowtie", 0.07f, 1.37f, 0.215f, 0.12f, 0.1f, 0.03f, accent);
                Cube("BowtieKnot", 0f, 1.37f, 0.225f, 0.05f, 0.06f, 0.03f, accent * 0.8f);
            }
            if (Has(SkinExtra.Scarf))
            {
                Cube("Scarf", 0f, 1.4f, 0f, 0.52f, 0.14f, 0.46f, accent);
                Cube("ScarfEnd", 0.13f, 1.18f, 0.225f, 0.13f, 0.34f, 0.05f, accent);
                Cube("ScarfStripe", 0.13f, 1.08f, 0.25f, 0.13f, 0.05f, 0.01f, Palette.White);
            }

            // Лицо
            if (Has(SkinExtra.Glasses))
            {
                for (int side = -1; side <= 1; side += 2)
                    Cube("GlassesFrame", side * 0.11f, 1.68f, 0.235f, 0.15f, 0.12f, 0.02f, dark);
                Cube("GlassesBridge", 0f, 1.7f, 0.235f, 0.08f, 0.03f, 0.02f, dark);
            }
            if (Has(SkinExtra.Sunglasses)) Cube("Sunglasses", 0f, 1.69f, 0.235f, 0.44f, 0.11f, 0.02f, dark);

            // Волосы и головные уборы
            if (Has(SkinExtra.Mohawk)) Cube("Mohawk", 0f, 2.02f, -0.02f, 0.12f, 0.22f, 0.44f, accent);
            if (Has(SkinExtra.Ponytail))
            {
                Cube("Ponytail", 0f, 1.62f, -0.3f, 0.14f, 0.34f, 0.14f, hair);
                Cube("PonytailBand", 0f, 1.8f, -0.27f, 0.16f, 0.06f, 0.1f, accent);
            }
            if (Has(SkinExtra.LongHair))
            {
                Cube("LongHair", 0f, 1.48f, -0.25f, 0.5f, 0.6f, 0.08f, hair);
                for (int side = -1; side <= 1; side += 2)
                    Cube("LongHairSide", side * 0.25f, 1.55f, -0.06f, 0.06f, 0.42f, 0.32f, hair);
            }
            if (Has(SkinExtra.Headband)) Cube("Headband", 0f, 1.8f, 0f, 0.5f, 0.07f, 0.48f, accent);
            if (Has(SkinExtra.Beanie))
            {
                Cube("Beanie", 0f, 1.92f, -0.01f, 0.54f, 0.24f, 0.52f, accent);
                Cube("BeanieCuff", 0f, 1.82f, -0.01f, 0.56f, 0.08f, 0.54f, Palette.White);
                Cube("Pompom", 0f, 2.1f, -0.01f, 0.14f, 0.14f, 0.14f, Palette.White);
            }
            if (Has(SkinExtra.Mortarboard))
            {
                Cube("CapBase", 0f, 1.93f, 0f, 0.5f, 0.12f, 0.5f, Palette.Hex(0x1E1E1E));
                Cube("CapBoard", 0f, 2.01f, 0f, 0.82f, 0.05f, 0.82f, Palette.Hex(0x1E1E1E));
                Cube("Tassel", 0.38f, 1.88f, 0.1f, 0.04f, 0.26f, 0.04f, accent);
            }
            if (Has(SkinExtra.Cap) || Has(SkinExtra.CapBack))
            {
                Cube("Cap", 0f, 1.95f, 0f, 0.52f, 0.14f, 0.5f, accent);
                Cube("CapBrim", 0f, 1.89f, Has(SkinExtra.Cap) ? 0.32f : -0.32f, 0.44f, 0.04f, 0.24f, accent);
            }
            if (Has(SkinExtra.Beret))
            {
                Cube("Beret", 0.05f, 1.95f, -0.02f, 0.56f, 0.1f, 0.54f, accent);
                Cube("BeretTip", 0.05f, 2.02f, -0.02f, 0.06f, 0.06f, 0.06f, accent);
            }
            if (Has(SkinExtra.Headphones))
            {
                for (int side = -1; side <= 1; side += 2)
                    Cube("Headphone", side * 0.27f, 1.66f, 0f, 0.08f, 0.18f, 0.18f, dark);
                Cube("HeadphoneBand", 0f, 1.97f, 0f, 0.52f, 0.05f, 0.08f, dark);
            }
        }

        // В меню и магазине Сёма стоит лицом к камере — на нём видно надетый скин
        public void SetPreview(bool on)
        {
            preview = on;
            if (model == null) return;
            model.localRotation = Quaternion.Euler(0f, on ? 180f : 0f, 0f);
            if (on) body.Animate(0f, false, false);
        }

        // Задел стену боком при смене полосы — возвращаемся на прежнюю
        public void BounceBack()
        {
            Lane = previousLane;
        }

        // Второй шанс: ставим Сёму на поверхность высотой groundY (например, на шкаф, в который он врезался),
        // без прыжка и подката
        public void Respawn(float groundY)
        {
            y = ground = groundY;
            vy = 0f;
            slideTimer = jumpBufferTimer = 0f;
            previousLane = Lane;
            Vector3 p = transform.position;
            p.y = y;
            transform.position = p;
        }

        public void Tick(InputReader input, float dt)
        {
            if (input.Lane != 0)
            {
                previousLane = Lane;
                Lane = Mathf.Clamp(Lane + input.Lane, -1, 1);
            }
            if (input.Jump) jumpBufferTimer = InputBuffer;
            if (input.Slide)
            {
                if (!Grounded) vy = Mathf.Min(vy, FastFallSpeed);   // быстрое приземление
                slideTimer = SlideTime;
            }

            Vector3 p = transform.position;
            p.x += (Lane * LaneDistance - p.x) * Mathf.Min(1f, LaneSwitchSpeed * dt);
            p.z += ForwardSpeed * dt;
            ground = GroundAt != null ? GroundAt(p.x, p.z, y + MaxStep) : 0f;

            // Буфер: прыжок, нажатый чуть раньше приземления, всё равно сработает
            jumpBufferTimer -= dt;
            if (jumpBufferTimer > 0f && Grounded)
            {
                vy = JumpForce;
                slideTimer = 0f;
                jumpBufferTimer = 0f;
            }

            // По рампе земля поднимается — встаём на неё; с края платформы — падаем вниз
            vy += Gravity * dt;
            y += vy * dt;
            if (y <= ground)
            {
                y = ground;
                if (vy < 0f) vy = 0f;
            }
            slideTimer -= dt;

            p.y = y;
            transform.position = p;

            if (Riding)
            {
                // На самокате стоим на деке, руки на руле; подкат — присед, а не завал назад,
                // иначе тело проваливается в самокат
                model.localRotation = Quaternion.identity;
                model.localScale = new Vector3(1f, Sliding ? 0.5f : 1f, 1f);
                model.localPosition = new Vector3(0f, RideHeight, 0f);
                body.Ride();
                return;
            }

            // Подкат: корпус плавно откидывается назад на 55°, ноги вперёд по полу, рука опирается сзади.
            // На бегу машем руками и ногами, в прыжке поджимаем ноги
            model.localScale = Vector3.one;
            float k = Mathf.Min(1f, 18f * dt);
            model.localRotation = Quaternion.Slerp(model.localRotation, Quaternion.Euler(Sliding ? SlideLean : 0f, 0f, 0f), k);
            if (Sliding)
            {
                body.Slide(dt);
                model.localPosition = new Vector3(0f, SlideDrop, 0f);
                return;
            }
            bool running = Grounded;
            body.Animate(dt, running, !Grounded);
            float bob = running ? Mathf.Abs(Mathf.Sin(Time.time * 13f)) * 0.06f : 0f;
            model.localPosition = new Vector3(0f, bob, 0f);
        }
    }
}
