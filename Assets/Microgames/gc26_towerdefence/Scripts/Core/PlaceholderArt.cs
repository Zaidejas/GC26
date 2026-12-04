using System.Collections.Generic;
using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// Simple white shapes drawn at runtime (circle, rounded square, ring), tinted by SpriteRenderer/Image color.
    /// They stand in for art until W5. All sprites are 1 world unit wide.
    /// </summary>
    public class PlaceholderArt : MonoBehaviour
    {
        const int Size = 64;

        [Tooltip("Optional. Flashes are reused from here instead of created and destroyed.")]
        [SerializeField] PoolManager pool;

        Sprite _circle;
        Sprite _square;
        Sprite _ring;
        Sprite _rect;
        readonly List<Object> _owned = new();

        /// <summary>A plain square with sharp corners (bars).</summary>
        public Sprite Rect => _rect != null ? _rect : _rect = Make((x, y) => 1f);

        Sprite _star;

        /// <summary>A five-pointed star (level ratings).</summary>
        public Sprite Star => _star != null ? _star : _star = Make((x, y) =>
        {
            // 4x4 samples per pixel for smooth edges.
            int inside = 0;
            for (int sy = 0; sy < 4; sy++)
            for (int sx = 0; sx < 4; sx++)
                if (InStar((x - 0.5f + (sx + 0.5f) / 4f) / Size, (y - 0.5f + (sy + 0.5f) / 4f) / Size)) inside++;
            return inside / 16f;
        });

        static readonly Vector2[] StarPoints = BuildStar();

        static Vector2[] BuildStar()
        {
            var points = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? 0.5f : 0.21f;
                points[i] = new Vector2(0.5f + Mathf.Cos(angle) * r, 0.47f + Mathf.Sin(angle) * r);
            }
            return points;
        }

        /// <summary>Even-odd test against the star outline, in 0..1 coordinates.</summary>
        static bool InStar(float px, float py)
        {
            bool inside = false;
            var p = StarPoints;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if ((p[i].y > py) != (p[j].y > py) &&
                    px < (p[j].x - p[i].x) * (py - p[i].y) / (p[j].y - p[i].y) + p[i].x)
                    inside = !inside;
            return inside;
        }

        public Sprite Circle => _circle != null ? _circle : _circle = Make((x, y) => Mathf.Clamp01(Size / 2f - Dist(x, y)));

        public Sprite Square => _square != null ? _square : _square = Make((x, y) =>
        {
            // Rounded square: corner radius 8 px.
            const float r = 8f;
            float dx = Mathf.Max(Mathf.Abs(x - Size / 2f) - (Size / 2f - r), 0f);
            float dy = Mathf.Max(Mathf.Abs(y - Size / 2f) - (Size / 2f - r), 0f);
            return Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy));
        });

        /// <summary>A thin circle outline, for range previews and splash flashes.</summary>
        public Sprite Ring => _ring != null ? _ring : _ring = Make((x, y) =>
        {
            float d = Dist(x, y);
            return Mathf.Clamp01(Size / 2f - d) * Mathf.Clamp01(d - (Size / 2f - 3f));
        });

        readonly Dictionary<int, Sprite> _pixelRings = new();

        /// <summary>
        /// A crisp pixel-art circle of the given radius in tiles: one pixel thick on a 32-pixels-per-tile grid
        /// (like the own art), with a faint fill inside. Made once per radius and cached; use it at scale 1.
        /// </summary>
        public Sprite PixelRing(float radiusTiles, int pixelsPerTile = 32)
        {
            int r = Mathf.Max(2, Mathf.RoundToInt(radiusTiles * pixelsPerTile));
            if (_pixelRings.TryGetValue(r * 1000 + pixelsPerTile, out var cached)) return cached;
            int size = 2 * r + 3;
            float c = size / 2f;
            var pixels = new Color32[size * size];
            var edge = new Color32(255, 255, 255, 255);
            var fill = new Color32(255, 255, 255, 28);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, c));
                pixels[y * size + x] = Mathf.Abs(d - r) < 0.5f ? edge : d < r ? fill : default;
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), pixelsPerTile, 0, SpriteMeshType.FullRect);
            _owned.Add(texture);
            _owned.Add(sprite);
            _pixelRings[r * 1000 + pixelsPerTile] = sprite;
            return sprite;
        }

        static float Dist(float x, float y) => Vector2.Distance(new Vector2(x, y), new Vector2(Size / 2f, Size / 2f));

        Sprite Make(System.Func<float, float, float> alphaAt)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                pixels[y * Size + x] = new Color32(255, 255, 255, (byte)(alphaAt(x + 0.5f, y + 0.5f) * 255));
            texture.SetPixels32(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
            _owned.Add(texture);
            _owned.Add(sprite);
            return sprite;
        }

        readonly Dictionary<(Texture2D, int, int, Vector2, float), Sprite[]> _sheets = new();

        /// <summary>
        /// All frames of a sprite sheet, read left to right and top to bottom, cut once and cached.
        /// 64 pixels = 1 world unit (one map tile), like the import settings.
        /// </summary>
        public Sprite[] Frames(Texture2D sheet, int frameWidth, int frameHeight, Vector2 pivot, float pixelsPerTile = 64f)
        {
            var key = (sheet, frameWidth, frameHeight, pivot, pixelsPerTile);
            if (_sheets.TryGetValue(key, out var cached)) return cached;

            int cols = Mathf.Max(1, sheet.width / frameWidth), rows = Mathf.Max(1, sheet.height / frameHeight);
            var frames = new Sprite[cols * rows];
            for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                var rect = new Rect(c * frameWidth, sheet.height - (r + 1) * frameHeight, frameWidth, frameHeight);
                var sprite = Sprite.Create(sheet, rect, pivot, pixelsPerTile, 0, SpriteMeshType.FullRect);
                sprite.name = $"{sheet.name}_{r * cols + c}";
                frames[r * cols + c] = sprite;
                _owned.Add(sprite);
            }
            _sheets[key] = frames;
            return frames;
        }

        /// <summary>Plays frames[start .. start+count) once at a position (death animations), pooled.</summary>
        public void PlayOnce(Sprite[] frames, int start, int count, float fps, Vector3 position, float scale,
            bool flipX, int order, Transform parent)
        {
            if (frames == null || start < 0 || start + count > frames.Length) return;
            const string key = "anim-once";
            GameObject go = pool != null
                ? pool.Get(key, parent, () => NewShape("AnimOnce", null, null, Vector3.zero, 1f, Color.white, order).gameObject)
                : NewShape("AnimOnce", null, parent, Vector3.zero, 1f, Color.white, order).gameObject;
            go.transform.position = position;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.GetComponent<SpriteRenderer>();
            sr.flipX = flipX;
            sr.sortingOrder = order;
            sr.color = Color.white;
            var anim = go.GetComponent<SpriteAnimationOnce>();
            if (anim == null) anim = go.AddComponent<SpriteAnimationOnce>();
            anim.Play(frames, start, count, fps, pool, key);
        }

        /// <summary>A plain colored sprite object, e.g. a slot, a projectile or a flash.</summary>
        public SpriteRenderer NewShape(string name, Sprite sprite, Transform parent, Vector3 position, float size, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * size;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>A short-lived straight line between two points (shots, chains).</summary>
        public void FlashLine(Vector3 from, Vector3 to, Color color, float width, float seconds, Transform parent)
        {
            Vector3 d = to - from;
            var sr = Flash("flash:line", Square, parent, (from + to) / 2f, color, seconds);
            sr.transform.localScale = new Vector3(d.magnitude, width, 1f);
            sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        /// <summary>A short-lived ring (splash).</summary>
        /// <summary>A short-lived zigzag line (Tesla): three pieces bent left and right.</summary>
        public void FlashLightning(Vector3 from, Vector3 to, Color color, float width, float seconds, Transform parent)
        {
            Vector3 d = to - from;
            Vector3 side = new Vector3(-d.y, d.x, 0f).normalized * Mathf.Min(0.25f, d.magnitude * 0.15f);
            Vector3 a = from + d * 0.33f + side * Random.Range(0.5f, 1f);
            Vector3 b = from + d * 0.66f - side * Random.Range(0.5f, 1f);
            FlashLine(from, a, color, width, seconds, parent);
            FlashLine(a, b, color, width, seconds, parent);
            FlashLine(b, to, color, width, seconds, parent);
        }

        public void FlashRing(Vector3 center, float radius, Color color, float seconds, Transform parent)
        {
            var sr = Flash("flash:ring", Ring, parent, center, color, seconds);
            sr.transform.localScale = Vector3.one * radius * 2f;
            sr.transform.rotation = Quaternion.identity;
        }

        /// <summary>A shape that disappears after `seconds`: from the pool if there is one.</summary>
        SpriteRenderer Flash(string key, Sprite sprite, Transform parent, Vector3 position, Color color, float seconds)
        {
            SpriteRenderer sr;
            if (pool != null)
            {
                var go = pool.Get(key, parent, () => NewShape("Flash", sprite, null, Vector3.zero, 1f, Color.white, 31).gameObject);
                sr = go.GetComponent<SpriteRenderer>();
                pool.ReleaseAfter(key, go, seconds);
            }
            else
            {
                sr = NewShape("Flash", sprite, parent, position, 1f, color, 31);
                Destroy(sr.gameObject, seconds);
            }
            sr.transform.position = position;
            sr.color = color;
            return sr;
        }

        void OnDestroy()
        {
            foreach (var o in _owned)
                if (o != null) Destroy(o);
        }
    }
}
