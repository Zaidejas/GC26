using System.Collections.Generic;
using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// The pixel HP bar above an enemy, in the colors of Art/Own/Source~/Bar_Health.piskel (16x8, 1 pixel border):
    /// red, the lost part dark. A hit shows the lost part white for a moment; while a Shaman heals it the border is
    /// pink and the growing end is light red. When the enemy dies the bar darkens, goes black and breaks apart.
    /// Enemies with a shield (Warlord) also get a blue shield bar above it.
    /// Drawn pixel by pixel into a small texture of its own: as long as the old bar, a third of the drawing's height
    /// (its pixels are three times smaller than the field's). Hidden until the enemy is first hurt, and again once
    /// it is whole.
    /// </summary>
    public class EnemyHealthBar : MonoBehaviour
    {
        static readonly Color32 Border = new(205, 11, 11, 255);
        static readonly Color32 Fill = new(255, 0, 0, 255);
        static readonly Color32 Lost = new(112, 0, 0, 255);
        static readonly Color32 Hit = new(255, 255, 255, 255);
        static readonly Color32 HealBorder = new(245, 148, 148, 255);
        static readonly Color32 HealEdge = new(230, 86, 86, 255);
        static readonly Color32 DeadBorder = new(70, 2, 2, 255);
        static readonly Color32 DarkBorder = new(40, 1, 1, 255);
        static readonly Color32 Black = new(16, 12, 12, 255);
        static readonly Color32 None = new(0, 0, 0, 0);
        static readonly Color Back = new(0.13f, 0.13f, 0.13f, 0.9f);
        static readonly Color ShieldColor = new(0.26f, 0.65f, 0.96f);

        const int PixelsPerTile = 32, Tall = 8;
        const int Shrink = 3; // 3 pixels of the bar in 1 pixel of the field
        const float Ppu = PixelsPerTile * Shrink;
        const float HitHold = 0.12f;   // seconds the lost part stays all white
        const float HitFade = 1.6f;    // then the white part shrinks by this share of the bar per second
        const float ShieldHeight = 0.08f, Gap = 0.04f;
        const int Order = 40;

        static readonly Dictionary<int, Sprite[]> DeathFrames = new();

        EnemyUnit _unit;
        PlaceholderArt _art;
        int _wide;
        Texture2D _texture;
        Color32[] _pixels;
        float _white;          // the bar was this full before the last hits (the white part ends here)
        float _whiteHoldUntil;
        int _drawn = -1;       // what is on the texture now, to draw only when something changed
        SpriteRenderer _shieldFill;
        SpriteRenderer[] _parts;
        bool _shown = true;
        float _shieldWidth;

        public static EnemyHealthBar Attach(EnemyUnit unit, PlaceholderArt art)
        {
            var root = new GameObject("HealthBar");
            root.transform.SetParent(unit.transform, false);
            // Undo the enemy's own scale so the bar sizes below are in world units.
            float parentScale = Mathf.Max(0.0001f, unit.transform.localScale.x);
            root.transform.localScale = Vector3.one / parentScale;
            float radius = unit.Data.size;
            // A lifted sprite (EnemyData.liftPixels) takes its bar up with it.
            float lift = unit.Data.sheet != null ? (float)unit.Data.liftPixels / unit.Data.pixelsPerTile : 0f;
            // Its lower edge where the thin bar of the prototype was.
            root.transform.localPosition = new Vector3(0f, (radius + 0.08f + 0.5f * Tall / Ppu) / parentScale + lift, 0f);

            var bar = root.AddComponent<EnemyHealthBar>();
            bar._unit = unit;
            bar._art = art;
            float width = Mathf.Max(0.5f, radius * 2f);
            bar._wide = Mathf.Max(16 * Shrink, Mathf.RoundToInt(width * Ppu)); // 16 field pixels, wider for big enemies
            bar._texture = new Texture2D(bar._wide, Tall, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "HealthBar",
            };
            bar._pixels = new Color32[bar._wide * Tall];
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(bar._texture, new Rect(0, 0, bar._wide, Tall), new Vector2(0.5f, 0.5f), Ppu);
            sr.sortingOrder = Order;

            if (unit.Data.shield > 0f)
            {
                bar._shieldWidth = width; // as wide as the HP bar
                float y = 0.5f * Tall / Ppu + Gap + ShieldHeight / 2f;
                bar.NewBar(art, root.transform, y, Back, Order);
                bar._shieldFill = bar.NewBar(art, root.transform, y, ShieldColor, Order + 1);
            }
            bar._parts = root.GetComponentsInChildren<SpriteRenderer>();
            bar.Restart();
            return bar;
        }

        /// <summary>A new life from the pool: full and red.</summary>
        public void Restart()
        {
            _white = 1f;
            _whiteHoldUntil = 0f;
            _drawn = -1;
            LateUpdate();
        }

        SpriteRenderer NewBar(PlaceholderArt art, Transform parent, float y, Color color, int order)
        {
            var sr = art.NewShape("Bar", art.Rect, parent, parent.position, 1f, color, order);
            sr.transform.localPosition = new Vector3(0f, y, 0f);
            sr.transform.localScale = new Vector3(_shieldWidth, ShieldHeight, 1f);
            return sr;
        }

        void LateUpdate()
        {
            if (_unit == null || !_unit.IsAlive) return;

            float hp = _unit.MaxHp > 0f ? Mathf.Clamp01(_unit.Hp / _unit.MaxHp) : 0f;
            if (hp > _white) _white = hp; // healed
            else if (hp < _white - 0.0001f && Time.time >= _whiteHoldUntil && _white > hp)
            {
                // The white part shrinks after its moment; a new hit starts the moment again (see Hit).
                _white = Mathf.Max(hp, _white - HitFade * Time.deltaTime);
            }
            Draw(hp, _white, _unit.IsBeingHealed);
            bool hurt = hp < 1f || _white > hp || (_unit.Data.shield > 0f && _unit.Shield < _unit.Data.shield);
            if (hurt != _shown)
            {
                _shown = hurt;
                foreach (var part in _parts) part.enabled = hurt;
            }

            if (_shieldFill != null)
            {
                float k = _unit.Data.shield > 0f ? Mathf.Clamp01(_unit.Shield / _unit.Data.shield) : 0f;
                var t = _shieldFill.transform;
                t.localScale = new Vector3(_shieldWidth * k, ShieldHeight, 1f);
                t.localPosition = new Vector3(-_shieldWidth / 2f + _shieldWidth * k / 2f, t.localPosition.y, 0f);
            }
        }

        /// <summary>It took damage: the lost part shows white for a moment (EnemyUnit.TakeDamage).</summary>
        public void Hurt()
        {
            if (Time.time >= _whiteHoldUntil && _white - Shown(_unit) > 0.25f)
                _white = Mathf.Min(_white, Shown(_unit) + 0.25f); // an old long tail does not flash again
            _whiteHoldUntil = Time.time + HitHold;
        }

        static float Shown(EnemyUnit u) => u.MaxHp > 0f ? Mathf.Clamp01(u.Hp / u.MaxHp) : 0f;

        int Pixels(float k) => k <= 0f ? 0 : Mathf.Clamp(Mathf.CeilToInt(k * (_wide - 2) - 0.001f), 1, _wide - 2);

        void Draw(float hp, float white, bool healing)
        {
            int red = Pixels(hp), lit = Mathf.Max(red, Pixels(white));
            bool heal = healing && hp < 1f;
            int key = red | lit << 10 | (heal ? 1 << 20 : 0);
            if (key == _drawn) return;
            _drawn = key;
            var border = heal ? HealBorder : Border;
            for (int y = 0; y < Tall; y++)
            for (int x = 0; x < _wide; x++)
            {
                Color32 c;
                if (y == 0 || y == Tall - 1 || x == 0 || x == _wide - 1) c = border;
                else
                {
                    int i = x - 1;
                    c = i < red ? (heal && i == red - 1 ? HealEdge : Fill) : i < lit ? Hit : Lost;
                }
                _pixels[y * _wide + x] = c;
            }
            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
        }

        /// <summary>
        /// The killing blow, played where the bar was (the enemy itself goes back to the pool at once):
        /// the lost part white on a dark border, all dark, black, then it breaks into pieces that fall and go.
        /// </summary>
        public void PlayDeath()
        {
            if (_art == null) return;
            var frames = Death(_wide);
            _art.PlayOnce(frames, 0, frames.Length, 12f, transform.position, 1f, false, Order, _unit.transform.parent);
        }

        static Sprite[] Death(int wide)
        {
            if (DeathFrames.TryGetValue(wide, out var cached)) return cached;
            const int Room = 6 * Shrink; // the pieces fall below the bar (rows are counted from the top until the texture)
            int tall = Tall + Room;
            var steps = new List<Color32[]>();

            Color32[] Bar(Color32 border, Color32 inside)
            {
                var px = new Color32[wide * tall];
                for (int y = 0; y < Tall; y++)
                for (int x = 0; x < wide; x++)
                    px[y * wide + x] = y == 0 || y == Tall - 1 || x == 0 || x == wide - 1 ? border : inside;
                return px;
            }

            steps.Add(Bar(DeadBorder, Hit));
            steps.Add(Bar(DarkBorder, Lost));
            steps.Add(Bar(Black, Black));
            // Broken into pieces 3 to 4 field pixels wide; every other one falls, then all fall, thinning out.
            var rnd = new System.Random(wide);
            var cuts = new List<int> { 0 };
            while (cuts[^1] < wide) cuts.Add(cuts[^1] + (3 + rnd.Next(2)) * Shrink);
            for (int s = 1; s <= 4; s++)
            {
                var px = new Color32[wide * tall];
                for (int p = 0; p + 1 < cuts.Count; p++)
                {
                    if (s >= 3 && (p + s) % 3 == 0) continue; // pieces gone
                    int fall = (s * (p % 2 == 0 ? 1 : 2) - 1) * Shrink;
                    for (int y = 0; y < Tall - (s >= 4 ? 3 : s >= 2 ? 1 : 0); y++)
                    for (int x = cuts[p] + (s >= 2 ? Shrink : 0); x < Mathf.Min(wide, cuts[p + 1]); x++)
                    {
                        int row = y + fall; // rows go down from the top here
                        if (row >= 0 && row < tall) px[row * wide + x] = Black;
                    }
                }
                steps.Add(px);
            }

            var texture = new Texture2D(wide * steps.Count, tall, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "HealthBarDeath",
            };
            var all = new Color32[texture.width * tall];
            for (int i = 0; i < all.Length; i++) all[i] = None;
            for (int s = 0; s < steps.Count; s++)
            for (int y = 0; y < tall; y++)
            for (int x = 0; x < wide; x++)
                all[y * texture.width + s * wide + x] = steps[s][(tall - 1 - y) * wide + x];
            texture.SetPixels32(all);
            texture.Apply(false);
            // The pivot keeps the bar itself where it stood; the room for the falling pieces is below it.
            var pivot = new Vector2(0.5f, (Room + Tall / 2f) / tall);
            var frames = new Sprite[steps.Count];
            for (int s = 0; s < steps.Count; s++)
                frames[s] = Sprite.Create(texture, new Rect(s * wide, 0, wide, tall), pivot, Ppu);
            DeathFrames[wide] = frames;
            return frames;
        }
    }
}
