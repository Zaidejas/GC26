using UnityEngine;

namespace GC26.Timetraveler
{
    /// <summary>
    /// Greybox helpers: coloured boxes with colliders, used until real art arrives.
    /// One shared white sprite and unlit material, created once per session object.
    /// </summary>
    public class RunnerShapes
    {
        public static readonly Color GroundColor = new Color(0.36f, 0.30f, 0.24f);
        public static readonly Color LedgeColor = new Color(0.45f, 0.38f, 0.28f);
        public static readonly Color HazardColor = new Color(0.85f, 0.25f, 0.2f);
        public static readonly Color TravelerColor = new Color(0.98f, 0.55f, 0.3f);

        /// <summary>Timeline whose pictures are used (slot_era2, slot_era3 where they exist).</summary>
        public int Era;

        readonly Sprite _sprite;
        readonly Material _material;

        /// <summary>The shared unlit sprite material (also used by the traveler's sprites).</summary>
        public Material Material => _material;

        public RunnerShapes(HideFlags assetFlags = HideFlags.None)
        {
            var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point, hideFlags = assetFlags };
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            // 1 px = 1 unit, so localScale is the size in world units.
            _sprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);

            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                         ?? Shader.Find("Sprites/Default");
            _material = new Material(shader) { hideFlags = assetFlags };
            _sprite.hideFlags = assetFlags;
        }

        /// <summary>Box whose bottom-left corner is at (x, y). With a <paramref name="slot"/>, the artist's picture
        /// for that slot replaces the coloured box as soon as the PNG exists (see TimetravelerArt).</summary>
        public GameObject Box(Transform parent, string name, float x, float y, float width, float height,
            Color color, bool isTrigger = false, int sortingOrder = 0, string slot = null, bool tile = false,
            bool tint = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x + width / 2f, y + height / 2f, 0f);
            go.transform.localScale = new Vector3(width, height, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _sprite;
            sr.sharedMaterial = _material;
            sr.color = color;
            sr.sortingOrder = sortingOrder;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = Vector2.one; // scaled by the transform
            col.isTrigger = isTrigger;
            TimetravelerArt.Dress(go, slot, tile, tint, Era);
            return go;
        }

        /// <summary>A slot's picture without a box or collider, standing on (x, y). Null if there is no art.</summary>
        public SpriteRenderer Picture(Transform parent, string slot, float x, float y, int sortingOrder)
        {
            var sprite = TimetravelerArt.EraSprite(slot, Era);
            if (sprite == null) return null;
            var go = new GameObject("Picture_" + slot);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x - sprite.bounds.center.x, y - sprite.bounds.min.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = _material;
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        /// <summary>Visual-only box (no collider), centred at (x, y).</summary>
        public SpriteRenderer Visual(Transform parent, string name, Vector2 size, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _sprite;
            sr.sharedMaterial = _material;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            return sr;
        }
    }
}
