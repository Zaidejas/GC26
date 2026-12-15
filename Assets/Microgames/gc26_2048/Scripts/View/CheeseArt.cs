using System.Collections.Generic;
using UnityEngine;

namespace GC26._2048
{
    /// <summary>
    /// Palette and sprites: item art from Resources/gc26_2048/, rounded boxes drawn at start.
    /// Textures made here are destroyed in <see cref="Dispose"/> so nothing outlives the scene.
    /// </summary>
    public class CheeseArt
    {
        public static readonly Color32 Page = new Color32(0x2f, 0x4a, 0x24, 0xff);
        public static readonly Color32 Sky = new Color32(0xcd, 0xea, 0xf3, 0xff);
        public static readonly Color32 Meadow = new Color32(0x93, 0xc8, 0x62, 0xff);
        public static readonly Color32 MeadowDeep = new Color32(0x5f, 0x9a, 0x3a, 0xff);
        public static readonly Color32 Wood = new Color32(0xc9, 0x8a, 0x4b, 0xff);
        public static readonly Color32 Plank = new Color32(0xef, 0xd3, 0xa4, 0xff);
        public static readonly Color32 Slot = new Color32(0xd9, 0xb3, 0x7c, 0xff);
        public static readonly Color32 Cheese = new Color32(0xff, 0xc9, 0x3c, 0xff);
        public static readonly Color32 CheeseDeep = new Color32(0xd9, 0x9a, 0x12, 0xff);
        public static readonly Color32 Ink = new Color32(0x3a, 0x2a, 0x1c, 0xff);
        public static readonly Color32 InkDim = new Color32(0x6e, 0x5a, 0x45, 0xff);
        public static readonly Color32 Panel = new Color32(0xff, 0xf9, 0xea, 0xff);
        public static readonly Color32 Warn = new Color32(0xd9, 0x48, 0x2b, 0xff);
        public static readonly Color32 Shade = new Color32(0x2b, 0x20, 0x14, 0x80);
        public static readonly Color32 Light = new Color32(0xf4, 0xfb, 0xe9, 0xff);

        static readonly Color32[] TileColors =
        {
            new Color32(0xff, 0xff, 0xff, 0xff),
            new Color32(0xe2, 0xf5, 0xcf, 0xff), // grass
            new Color32(0xff, 0xf1, 0xc2, 0xff), // hay
            new Color32(0xf4, 0xed, 0xe6, 0xff), // cow
            new Color32(0xe3, 0xe9, 0xef, 0xff), // milk can
            new Color32(0xe6, 0xf4, 0xfb, 0xff), // bottle
            new Color32(0xff, 0xe1, 0xdc, 0xff), // sour cream
            new Color32(0xee, 0xe0, 0xfa, 0xff), // cottage cheese
            new Color32(0xff, 0xf1, 0xc2, 0xff)  // cheese
        };

        readonly Sprite[] items = new Sprite[CheeseRules.CheeseLevel + 1];
        readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
        readonly List<Object> owned = new List<Object>();
        readonly string gameId;

        /// <summary>Rounded box with a dark outline, 9-sliced; tint it with Image.color.</summary>
        public Sprite Box { get; }
        /// <summary>Rounded box without outline.</summary>
        public Sprite Soft { get; }
        public Sprite Mouse { get; }
        /// <summary>Mouse head and paws, cut flat at the bottom: peeks in from a screen edge when the player is idle.</summary>
        public Sprite MouseFace { get; }
        /// <summary>The whole mouse that runs over the field and eats cheese.</summary>
        public Sprite MouseRun { get; }
        /// <summary>Soft round light, white in the middle and fading out to the edge; tint it with Image.color.</summary>
        public Sprite Glow { get; }
        /// <summary>Rounded frame, outline only (transparent inside), 9-sliced; tint it with Image.color.</summary>
        public Sprite Ring { get; }
        /// <summary>Circle with a dark outline (a level point on the map); tint it with Image.color.</summary>
        public Sprite Circle { get; }
        /// <summary>Plain circle without outline (the dots of the path between levels).</summary>
        public Sprite Dot { get; }
        /// <summary>Padlock in the ink colour of the button icons (a level that is not open yet).</summary>
        public Sprite Lock { get; }
        /// <summary>The cat ability button: awake (can be called, or guarding) and asleep (used this level).</summary>
        public Sprite Cat { get; }
        public Sprite CatSleep { get; }
        /// <summary>Rules page 1: a small field with grass and hay and arrows to the four sides.</summary>
        public Sprite RulesSwipe { get; }
        /// <summary>The stone that lies in a cell of the field and never moves (level 2).</summary>
        public Sprite Stone { get; }

        public CheeseArt(string gameId)
        {
            this.gameId = gameId;
            for (int level = 1; level <= CheeseRules.CheeseLevel; level++)
                items[level] = LoadSprite($"{gameId}/item_{level}");
            Mouse = LoadSprite($"{gameId}/mouse_hole");
            MouseFace = LoadSprite($"{gameId}/mouse_face");
            MouseRun = LoadSprite($"{gameId}/mouse_run");
            Cat = LoadSprite($"{gameId}/cat_face");
            CatSleep = LoadSprite($"{gameId}/cat_sleep");
            RulesSwipe = LoadSprite($"{gameId}/rules_swipe");
            Stone = LoadSprite($"{gameId}/stone");
            Box = MakeRounded(96, 30, 7, true);
            Soft = MakeRounded(96, 30, 0, false);
            Glow = MakeGlow(128);
            Ring = MakeRing(96, 30, 10);
            Circle = MakeRounded(128, 64, 8, true, false);
            Dot = MakeRounded(32, 16, 0, false, false);
            Lock = MakeLock(128);
        }

        public Sprite Item(int level) => level > 0 && level < items.Length ? items[level] : null;

        /// <summary>Button icon from Resources/gc26_2048/icons/icon_&lt;name&gt; (play, plus, restart, rules, settings,
        /// exit, home, menu, close, check, sound_on, sound_off, language).</summary>
        public Sprite Icon(string name)
        {
            if (!icons.TryGetValue(name, out var sprite))
            {
                sprite = LoadSprite($"{gameId}/icons/icon_{name}");
                icons[name] = sprite;
            }
            return sprite;
        }

        public static Color TileColor(int level) => TileColors[Mathf.Clamp(level, 0, TileColors.Length - 1)];

        public void Dispose()
        {
            foreach (var o in owned)
                if (o != null) Object.Destroy(o);
            owned.Clear();
        }

        Sprite LoadSprite(string path)
        {
            var sprite = Resources.Load<Sprite>(path);
            if (sprite != null) return sprite;
            var tex = Resources.Load<Texture2D>(path);
            if (tex == null)
            {
                Debug.LogWarning($"[gc26_2048] missing art: Resources/{path}");
                return null;
            }
            sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            owned.Add(sprite);
            return sprite;
        }

        Sprite MakeRing(int size, int radius, int thickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "gc26_2048_ring"
            };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                float dx = Mathf.Max(radius - fx, 0f, fx - (size - radius));
                float dy = Mathf.Max(radius - fy, 0f, fy - (size - radius));
                float d = Mathf.Sqrt(dx * dx + dy * dy) - radius; // < 0 inside the outer edge
                float outer = Mathf.Clamp01(0.5f - d);
                float inner = Mathf.Clamp01(0.5f - (d + thickness)); // inside the inner edge
                px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * outer * (1f - inner)));
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            owned.Add(tex);
            float b = radius + 2;
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            owned.Add(sprite);
            return sprite;
        }

        Sprite MakeGlow(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "gc26_2048_glow"
            };
            var px = new Color32[size * size];
            float half = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half, dy = (y + 0.5f - half) / half;
                float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float a = 1f - d;
                a = a * a * (3f - 2f * a); // smooth fall-off, no hard rim
                px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            owned.Add(tex);
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            owned.Add(sprite);
            return sprite;
        }

        Sprite MakeLock(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "gc26_2048_lock"
            };
            var px = new Color32[size * size];
            Color32 ink = Ink;
            float k = size / 128f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float fx = (x + 0.5f) / k, fy = (y + 0.5f) / k; // in 128-unit space, y up
                // body: rounded rectangle 28..100 × 14..72, radius 10
                float bx = Mathf.Max(38f - fx, 0f, fx - 90f), by = Mathf.Max(24f - fy, 0f, fy - 62f);
                float body = Mathf.Sqrt(bx * bx + by * by) - 10f;
                // keyhole cut out of the body
                float hole = Mathf.Min(Mathf.Sqrt((fx - 64f) * (fx - 64f) + (fy - 48f) * (fy - 48f)) - 8f,
                    Mathf.Max(Mathf.Abs(fx - 64f) - 4f, Mathf.Max(30f - fy, fy - 48f)));
                body = Mathf.Max(body, -hole);
                // shackle: a 10-thick arc of radius 24 over the body, legs down into it
                float sx = fx - 64f, sy = fy - 80f;
                float arc = sy >= 0f ? Mathf.Abs(Mathf.Sqrt(sx * sx + sy * sy) - 24f) - 6f
                    : Mathf.Max(Mathf.Abs(Mathf.Abs(sx) - 24f) - 6f, sy < -14f ? 1e3f : -1f);
                float d = Mathf.Min(body, arc) * k;
                byte a = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(0.5f - d));
                px[y * size + x] = new Color32(ink.r, ink.g, ink.b, a);
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            owned.Add(tex);
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            owned.Add(sprite);
            return sprite;
        }

        Sprite MakeRounded(int size, int radius, int outline, bool withOutline, bool sliced = true)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "gc26_2048_rounded"
            };
            var px = new Color32[size * size];
            Color ink = Ink;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                float dx = Mathf.Max(radius - fx, 0f, fx - (size - radius));
                float dy = Mathf.Max(radius - fy, 0f, fy - (size - radius));
                float d = Mathf.Sqrt(dx * dx + dy * dy) - radius; // < 0 inside
                float alpha = Mathf.Clamp01(0.5f - d);
                Color c = Color.white;
                if (withOutline)
                    c = Color.Lerp(ink, Color.white, Mathf.Clamp01(-d - outline + 0.5f));
                c.a = alpha;
                px[y * size + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            owned.Add(tex);
            float b = sliced ? radius + 2 : 0;
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            owned.Add(sprite);
            return sprite;
        }
    }
}
