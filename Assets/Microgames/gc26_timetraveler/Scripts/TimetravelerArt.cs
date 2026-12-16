using UnityEngine;

namespace GC26.Timetraveler
{
    /// <summary>
    /// Art slots: every visible thing asks for a picture by slot name. If the PNG is missing,
    /// the game keeps drawing its coloured placeholder box, so art can be added one file at a time.
    /// Files go to Resources/gc26_timetraveler/Slots/&lt;slot&gt;.png (see the README there for sizes).
    /// </summary>
    public static class TimetravelerArt
    {
        // ---- runner ----
        public const string Ground = "ground";            // tiled
        public const string Ledge = "ledge";              // tiled
        public const string Rock = "rock";
        public const string Log = "log";
        public const string TallWall = "tallwall";
        public const string GiantWall = "giantwall";
        public const string Bridge = "bridge";            // tiled, tinted with the world colour
        public const string WorldWall = "worldwall";      // tiled, tinted with the world colour
        public const string Blade = "blade";
        public const string Flyer = "flyer";
        public const string Boulder = "boulder";
        public const string Crusher = "crusher";
        public const string Press = "press";
        public const string Coin = "coin";
        public const string Finish = "finish";
        public const string RunnerBackgroundPast = "runner_bg_past";
        public const string RunnerBackgroundFuture = "runner_bg_future";
        public const string RunnerLayerFar = "runner_layer_far";     // parallax, tiled sideways
        public const string RunnerLayerMid = "runner_layer_mid";
        public const string RunnerLayerNear = "runner_layer_near";
        public const string Checkpoint = "checkpoint";
        public const string Spring = "spring";
        public const string Tunnel = "tunnel";            // stretched over the tunnel ceiling
        public const string Portal = "portal";            // entrance and exit of a time portal
        public const string PortalBig = "portal_big";     // the way out after the boss
        public const string TravelerLight = "traveler_light";   // soft glow behind her, run and map
        public const string Pit = "runner_pit";           // seen through gaps in the ground, tiled sideways
        public const string Decor = "decor_";             // decor_1 .. decor_5: plants along the path, looks only
        public const string Boss = "boss_trex_";          // run cycle boss_trex_0 .. 5 and boss_trex_open_0 .. 5 (jaws open)
        public const string BossPaw = "boss_paw";         // claw tips at the right edge

        // ---- world map ----
        public const string MapGround = "map_ground";     // tiled
        public const string MapPath = "map_path";         // tiled
        public const string MapNode = "map_node";
        public const string MapNodeDone = "map_node_done";
        public const string MapNodeLocked = "map_node_locked";
        public const string MapNodeEndless = "map_node_endless";
        public const string MapTree = "map_tree";
        public const string MapGate = "map_gate";         // tiled
        public const string MapPlayer = "map_player";
        public const string MapNpc = "map_npc";
        public const string MapShop = "map_shop";
        public const string MapMinigame = "map_minigame";

        // ---- menu ----
        public const string MenuBackground = "menu_background";
        public const string MenuLogo = "menu_logo";

        // ---- interface ----
        public const string UiButton = "ui_button";       // 48x48, 9-slice, border 15 (and ui_button_down)
        public const string UiHeart = "ui_heart";
        public const string UiShield = "ui_shield";

        const string Folder = TimetravelerGame.Id + "/Slots/";

        /// <summary>The slot's sprite, or null if the artist has not added it yet.</summary>
        public static Sprite Sprite(string slot) => Resources.Load<Sprite>(Folder + slot);

        /// <summary>
        /// A per-timeline variant of a slot: "runner_bg_past_era2" for the Age of Exploration
        /// (era index 1 -> "_era2"), falling back to the plain slot. Timeline 1 always uses the plain slot.
        /// </summary>
        public static Sprite EraSprite(string slot, int era) =>
            (era > 0 ? Sprite(slot + "_era" + (era + 1)) : null) ?? Sprite(slot);

        /// <summary>The slot's whole texture (for screen-space UI), or null.</summary>
        public static Texture2D Texture(string slot)
        {
            var sprite = Sprite(slot);
            return sprite != null ? sprite.texture : null;
        }

        /// <summary>
        /// Puts the slot's picture on a placeholder box (a unit sprite scaled to its size).
        /// The box's own renderer is hidden and a child "Art" renderer is drawn at 16 px per unit, standing on the
        /// box's bottom edge (or tiled over the whole box). Colliders keep the box's size whatever the picture.
        /// A twin named "slot_b" makes it a two-frame animation. Returns false if there is no art yet.
        /// </summary>
        public static bool Dress(GameObject box, string slot, bool tile = false, bool tint = false, int era = 0)
        {
            if (string.IsNullOrEmpty(slot)) return false;
            var sprite = EraSprite(slot, era);
            if (sprite == null) return false;
            var placeholder = box.GetComponent<SpriteRenderer>();

            var art = new GameObject("Art");
            art.transform.SetParent(box.transform, false);
            var sr = art.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (placeholder != null)
            {
                sr.sharedMaterial = placeholder.sharedMaterial;
                sr.sortingOrder = placeholder.sortingOrder;
                sr.color = tint ? placeholder.color : Color.white;
                placeholder.enabled = false;
            }
            art.AddComponent<SlotArt>().Setup(sr, tile, Sprite(sprite.name + "_b"));
            return true;
        }

        /// <summary>The renderer the player actually sees on a box: its art if dressed, else the box itself.</summary>
        public static SpriteRenderer ShownRenderer(GameObject box)
        {
            var art = box.transform.Find("Art");
            if (art != null && art.TryGetComponent<SpriteRenderer>(out var sr)) return sr;
            return box.GetComponent<SpriteRenderer>();
        }
    }

    /// <summary>Keeps a slot picture at its true pixel size on a (scaled) parent box, or tiled over it. Flips two frames if there are two.</summary>
    public class SlotArt : MonoBehaviour
    {
        SpriteRenderer _renderer;
        bool _tile;
        Vector3 _lastParentScale;
        const float FrameTime = 0.14f;
        Sprite _first, _second;

        public void Setup(SpriteRenderer sr, bool tile, Sprite second = null)
        {
            _renderer = sr;
            _first = sr.sprite;
            _second = second;
            _tile = tile;
            if (tile) _renderer.drawMode = SpriteDrawMode.Tiled;
            Fit();
        }

        void LateUpdate()
        {
            if (_second != null) _renderer.sprite = Mathf.Repeat(Time.time, FrameTime * 2f) < FrameTime ? _first : _second;
            // The ground box is stretched while the track grows, so tiled art follows it.
            if (_tile && transform.parent != null && transform.parent.localScale != _lastParentScale) Fit();
        }

        void Fit()
        {
            var parentScale = transform.parent != null ? transform.parent.localScale : Vector3.one;
            _lastParentScale = parentScale;
            var bounds = _renderer.sprite.bounds;
            if (_tile)
            {
                // Undo the parent's scale; draw tiles over the box's world size.
                transform.localScale = new Vector3(1f / parentScale.x, 1f / parentScale.y, 1f);
                _renderer.size = new Vector2(Mathf.Abs(parentScale.x), Mathf.Abs(parentScale.y));
                transform.localPosition = Vector3.zero;
            }
            else
            {
                // Undo the parent's scale: no stretched pixels. Centred, feet on the box's bottom (any pivot).
                transform.localScale = new Vector3(1f / parentScale.x, 1f / parentScale.y, 1f);
                transform.localPosition = new Vector3(-bounds.center.x / parentScale.x, -0.5f - bounds.min.y / parentScale.y, 0f);
            }
        }
    }
}
