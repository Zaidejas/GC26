using System.Collections.Generic;
using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// The pixel HP bar above an enemy, in the colors of Art/Own/Source~/Bar_Health.piskel (16x8, 1 pixel border):
    /// red, the lost part dark. A hit shows the lost part white for a moment; while a Shaman heals it the border is
    /// pink and the growing end is light red. When the enemy dies the bar darkens, goes black and breaks apart.
    /// While an enemy has a shield (Warlord) the bar is black and shows the shield, with an emblem on its left that gets
    /// darker as the shield goes down. With the shield gone the emblem breaks apart and the bar becomes the HP bar.
    /// While it is healed, the healer's cross beats over it; a healer has its token over the bar.
    /// The bar of a shell with others inside (EnemyData.breaksInto, Brute) is grey.
    /// A boss has a bar of his own, from Art/Own/Source~/Bar_Boss.piskel (31 wide, as big as the field's pixels), seen from the
    /// start, with notches in its border every 20%. The Stump's is yellow with a mark at every call (EnemyData.callEvery): yellow ahead, white at the hit, then dark.
    /// The Bud's (EnemyData.grabBar, Art/Own/Source~/Bar_Bud.piskel) is put together from its pictures: a mark is dark until its
    /// attack, orange while the token flashes and then grey; the token on its right shows how many attacks are left and flashes at each.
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
        static readonly Color32 ShellBorder = new(84, 84, 88, 255);
        static readonly Color32 ShellFill = new(176, 176, 182, 255);
        static readonly Color32 ShellLost = new(52, 52, 56, 255);
        static readonly Color32 DeadBorder = new(70, 2, 2, 255);
        static readonly Color32 DarkBorder = new(40, 1, 1, 255);
        static readonly Color32 Black = new(16, 12, 12, 255);
        static readonly Color32 None = new(0, 0, 0, 0);
        static readonly Color32 ShieldBorder = new(55, 55, 55, 255);
        static readonly Color32 ShieldFill = new(16, 16, 16, 255);
        static readonly Color32 ShieldLost = new(110, 110, 110, 255);

        static readonly Color32 BossFill = new(210, 0, 0, 255);
        static readonly Color32 BossLost = new(120, 0, 0, 255);
        static readonly Color32 BossBorder = new(61, 0, 0, 255);
        static readonly Color32 MarkBorder = new(255, 231, 0, 255);
        static readonly Color32 MarkHit = new(231, 231, 231, 255);
        static readonly Color32 MarkLost = new(0, 45, 42, 255);
        const int Notches = 5; // parts of a boss's scale, when he has no marks of his own
        const int BossWide = 31, BossTall = 12; // the drawing is 16 tall: 2 plain rows less above and below the marks

        const int GrabWide = 33, GrabTall = 16;
        const int GrabFull = 0, GrabHit = 1, GrabLost = 2, GrabLast = 3, GrabBlack = 4, GrabMarks = 5; // pictures of the sheet
        const float TokenFlash = 0.45f;
        Color32[] _drawing; // the Bud's pictures side by side; null = another bar
        SpriteRenderer _token;
        Sprite[] _tokenFrames;
        int _grabbed; // attacks or calls made
        int CallCount => Mathf.RoundToInt(1f / _unit.Data.callEvery);
        float _above, _below; // local heights of the Bud's bar: usual, and under it while the upper panels would cover the usual place
        float _flashUntil;

        const int PixelsPerTile = 32, Tall = 8;
        const int Shrink = 3; // 3 pixels of the bar in 1 pixel of the field
        const float Ppu = PixelsPerTile * Shrink;
        const float HitHold = 0.12f;   // seconds the lost part stays all white
        const float HitFade = 1.6f;    // then the white part shrinks by this share of the bar per second
        // Shield_Emblem: 6 drawn frames, then the breaking ones. The drawing is 22 wide, its middle is at (16, 17).
        const int EmblemWide = 32, EmblemTall = 48, EmblemShades = 6, EmblemGap = 3;
        const float EmblemPpu = 48f; // twice as big as the bar's pixels: its thin lines would run together
        const float EmblemFps = 8f;
        const int Order = 40;

        static readonly Dictionary<(int, int), Sprite[]> DeathFrames = new(); // by width and number of marks; -1 = not a boss

        const float PulseFps = 8f;
        const int PulseRest = 3;   // steps without the cross
        const int PulseOrder = 22; // over the enemies, under shots and bars
        SpriteRenderer _pulse;
        SpriteRenderer _healToken; // over a healer; breaks when it dies
        Sprite[] _healFrames;

        EnemyUnit _unit;
        PlaceholderArt _art;
        int _wide, _tall;
        float _ppu;
        bool _boss;
        int _marks; // a boss who calls others: so many calls, a mark at each; 0 = only the notches
        Texture2D _texture;
        Color32[] _pixels;
        float _white;          // the bar was this full before the last hits (the white part ends here)
        float _whiteHoldUntil;
        int _drawn = -1;       // what is on the texture now, to draw only when something changed
        SpriteRenderer _renderer;
        SpriteRenderer _emblem; // null without a shield
        Sprite[] _emblemFrames;
        bool _shielded;         // the bar shows the shield, not the HP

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
            var bar = root.AddComponent<EnemyHealthBar>();
            bar._boss = unit.Data.IsBoss;
            bar._marks = unit.Data.Calls ? Mathf.RoundToInt(1f / unit.Data.callEvery)
                : unit.Data.grabEvery > 0f ? Mathf.RoundToInt(1f / unit.Data.grabEvery) : 0;
            if (unit.Data.grabBar != null) bar._drawing = unit.Data.grabBar.GetPixels32();
            bar._tall = bar._drawing != null ? GrabTall : bar._boss ? BossTall : Tall;
            bar._ppu = bar._boss ? PixelsPerTile : Ppu;
            // Its lower edge where the thin bar of the prototype was.
            root.transform.localPosition = new Vector3(0f, (radius + 0.08f + 0.5f * bar._tall / bar._ppu) / parentScale + lift, 0f);
            bar._above = root.transform.localPosition.y;
            bar._below = -(0.85f + 0.5f * bar._tall / bar._ppu) / parentScale; // under its longest root
            bar._unit = unit;
            bar._art = art;
            float width = Mathf.Max(0.5f, radius * 2f);
            bar._wide = bar._drawing != null ? GrabWide : bar._boss ? BossWide : Mathf.Max(16 * Shrink, Mathf.RoundToInt(width * Ppu)); // 16 field pixels, wider for big enemies
            bar._texture = new Texture2D(bar._wide, bar._tall, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "HealthBar",
            };
            bar._pixels = new Color32[bar._wide * bar._tall];
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(bar._texture, new Rect(0, 0, bar._wide, bar._tall), new Vector2(0.5f, 0.5f), bar._ppu);
            sr.sortingOrder = Order;

            if (unit.Data.shield > 0f && unit.Data.shieldEmblem != null)
            {
                bar._emblemFrames = art.Frames(unit.Data.shieldEmblem, EmblemWide, EmblemTall,
                    new Vector2(0.5f, 1f - 17f / EmblemTall), EmblemPpu);
                bar._emblem = art.NewShape("Shield", bar._emblemFrames[0], root.transform, Vector3.zero, 1f, Color.white, Order + 1);
                bar._emblem.transform.localPosition = new Vector3(-bar._wide / 2f / bar._ppu - EmblemGap / Ppu - 11f / EmblemPpu, 0f, 0f);
            }
            if (unit.Data.healToken != null)
            {
                bar._healFrames = art.Frames(unit.Data.healToken, 18, 18, new Vector2(0.5f, 0.5f), PixelsPerTile);
                bar._healToken = art.NewShape("HealToken", bar._healFrames[0], root.transform, Vector3.zero, 1f, Color.white, Order + 1);
                bar._healToken.transform.localPosition = new Vector3(0f, 0.5f * bar._tall / bar._ppu + 0.3f, 0f); // over the bar
            }
            var token = unit.Data.Calls ? unit.Data.callToken : unit.Data.grabToken;
            if (token != null)
            {
                bar._tokenFrames = art.Frames(token, 33, 18, new Vector2(2f / 33f, 0.5f), PixelsPerTile);
                bar._token = art.NewShape("Token", bar._tokenFrames[0], root.transform, Vector3.zero, 1f, Color.white, Order + 1);
                bar._token.transform.localPosition = new Vector3(bar._wide / 2f / bar._ppu, 0f, 0f);
            }
            bar._renderer = sr;
            bar.Restart();
            return bar;
        }

        /// <summary>A new life from the pool: full, with its shield.</summary>
        public void Restart()
        {
            _shielded = _emblem != null && _unit.Shield > 0f;
            _white = 1f;
            _whiteHoldUntil = 0f;
            _drawn = -1;
            _grabbed = 0;
            _flashUntil = 0f;
            LateUpdate();
        }

        void LateUpdate()
        {
            if (_unit == null || !_unit.IsAlive) return;

            CheckShield();
            if (_drawing != null) KeepInSight();
            float k = Share;
            if (k > _white) _white = k; // healed
            else if (k < _white - 0.0001f && Time.time >= _whiteHoldUntil)
            {
                // The white part shrinks after its moment; a new hit starts the moment again (see Hurt).
                _white = Mathf.Max(k, _white - HitFade * Time.deltaTime);
            }
            ShowToken();
            Draw(k, _white, _unit.IsBeingHealed);
            ShowPulse();
            // Without its shield it stays visible: the bar is a new one, even when still full.
            bool show = !_unit.Hidden && (_boss || k < 1f || _white > k || (_emblem != null && !_shielded));
            _renderer.enabled = show;
            if (_emblem == null) return;
            _emblem.enabled = show && _shielded;
            if (_shielded)
                _emblem.sprite = _emblemFrames[Mathf.Clamp((int)((1f - k) * EmblemShades), 0, EmblemShades - 1)];
        }

        void KeepInSight()
        {
            var view = FieldCameraFit.Current;
            float top = transform.parent.TransformPoint(0f, _above, 0f).y + 0.5f * _tall / _ppu;
            transform.localPosition = new Vector3(0f, view != null && top > view.HudBottom ? _below : _above, 0f);
        }

        /// <summary>The Bud's attacks left or the Stump's next call; a flash when one begins.</summary>
        void ShowToken()
        {
            if (_token == null) return;
            int done = _unit.Data.Calls ? _unit.CallsMade : _unit.Grabbed;
            if (done != _grabbed)
            {
                _grabbed = done;
                _flashUntil = Time.time + TokenFlash;
            }
            if (_unit.Data.Calls)
            {
                // It shows how many come next; the flash, how many have just been called.
                _token.sprite = _tokenFrames[Mathf.Clamp(Time.time < _flashUntil ? CallCount + _grabbed - 1 : _grabbed, 0, _tokenFrames.Length - 1)];
                return;
            }
            int all = (_tokenFrames.Length - 1) / 2, frame = _grabbed == 0 ? 0
                : Time.time < _flashUntil ? all + _grabbed - 1 : _grabbed >= all ? 2 * all : _grabbed;
            _token.sprite = _tokenFrames[Mathf.Clamp(frame, 0, _tokenFrames.Length - 1)];
        }

        /// <summary>The healer's cross beats over the one it heals, in the middle of it.</summary>
        void ShowPulse()
        {
            var sheet = _unit.IsBeingHealed && _unit.HealedBy != null ? _unit.HealedBy.healPulse : null;
            if (_pulse == null)
            {
                if (sheet == null || _art == null) return;
                _pulse = _art.NewShape("HealPulse", null, transform, Vector3.zero, 1f, Color.white, PulseOrder);
            }
            _pulse.enabled = sheet != null;
            if (sheet == null) return;
            var frames = _art.Frames(sheet, sheet.height, sheet.height, new Vector2(0.5f, 0.5f), PixelsPerTile);
            int step = Mathf.FloorToInt(Time.time * PulseFps) % (frames.Length + PulseRest);
            _pulse.enabled = step < frames.Length;
            if (_pulse.enabled) _pulse.sprite = frames[step];
            _pulse.transform.position = _unit.transform.position;
        }

        /// <summary>How full the bar is: the shield while there is one, then the HP.</summary>
        float Share => _shielded
            ? Mathf.Clamp01(_unit.Shield / _unit.Data.shield)
            : _unit.MaxHp > 0f ? Mathf.Clamp01(_unit.Hp / _unit.MaxHp) : 0f;

        /// <summary>The shield is gone: the emblem breaks apart where it was and the bar shows the HP from now on.</summary>
        void CheckShield()
        {
            if (!_shielded || _unit.Shield > 0f) return;
            _shielded = false;
            _white = 1f;
            _emblem.enabled = false;
            _art.PlayOnce(_emblemFrames, EmblemShades, _emblemFrames.Length - EmblemShades, EmblemFps,
                _emblem.transform.position, 1f, false, Order + 1, _unit.transform.parent);
        }

        /// <summary>It took damage: the lost part shows white for a moment (EnemyUnit.TakeDamage).</summary>
        public void Hurt()
        {
            CheckShield();
            if (Time.time >= _whiteHoldUntil && _white - Share > 0.25f)
                _white = Mathf.Min(_white, Share + 0.25f); // an old long tail does not flash again
            _whiteHoldUntil = Time.time + HitHold;
        }

        // A boss's marks stand at equal shares of the whole bar, borders included.
        int Pixels(float k) => k <= 0f ? 0 : Mathf.Clamp(Mathf.CeilToInt(k * (_wide - (_boss ? 1 : 2)) - 0.001f), 1, _wide - 2);

        /// <summary>The mark whose drawing covers this pixel of a boss's bar: 1, 2... from the left, 0 = none. `edge`: its notch in the border.</summary>
        static int MarkAt(int x, int y, int wide, int marks, out bool edge)
        {
            edge = false;
            if (marks < 2) return 0;
            int mark = Mathf.RoundToInt((float)x * marks / (wide - 1)), aside = Mathf.Abs(x - mark * (wide - 1) / marks);
            if (mark <= 0 || mark >= marks || aside > 1) return 0;
            int row = Mathf.Min(y, BossTall - 1 - y); // the same from above and from below
            edge = aside == 0 && row <= 2;
            return edge || row == BossTall / 2 - 1 || (row == BossTall / 2 - 2 && aside == 0) ? mark : 0;
        }

        static bool OnBorder(int x, int y, int wide, int tall, bool boss) =>
            y == 0 || y == tall - 1 || x == 0 || x == wide - 1
            || (boss && (x == 1 || x == wide - 2) && (y == 1 || y == tall - 2)); // rounded corners

        void Draw(float share, float white, bool healing)
        {
            int red = Pixels(share), lit = Mathf.Max(red, Pixels(white));
            bool heal = healing && !_shielded && share < 1f;
            int key = red | lit << 10 | (heal ? 1 << 20 : 0) | (_shielded ? 1 << 21 : 0) | _grabbed << 22 | (Time.time < _flashUntil ? 1 << 26 : 0);
            if (key == _drawn) return;
            _drawn = key;
            if (_drawing != null)
            {
                DrawFromPictures(red, lit);
                return;
            }
            bool shell = _unit.Data.breaksInto != null;
            var border = _shielded ? ShieldBorder : heal ? HealBorder : shell ? ShellBorder
                : _marks > 0 ? MarkBorder : _boss ? BossBorder : Border;
            Color32 fill = _shielded ? ShieldFill : shell ? ShellFill : _boss ? BossFill : Fill,
                lost = _shielded ? ShieldLost : shell ? ShellLost : _boss ? BossLost : Lost;
            for (int y = 0; y < _tall; y++)
            for (int x = 0; x < _wide; x++)
            {
                Color32 c;
                int mark = MarkAt(x, y, _wide, _shielded || !_boss ? 0 : _marks > 0 ? _marks : Notches, out bool edge);
                if (OnBorder(x, y, _wide, _tall, _boss)) c = border;
                else if (mark > 0 && (edge || _marks > 0))
                {
                    int at = mark * (_wide - 1) / Mathf.Max(1, _marks); // reached: those of this mark have come out
                    c = edge || at < red ? border : at <= lit && lit > red ? MarkHit : MarkLost;
                }
                else
                {
                    int i = x - 1;
                    c = i < red ? (heal && i == red - 1 ? HealEdge : fill) : i < lit ? Hit : lost;
                }
                _pixels[y * _wide + x] = c;
            }
            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
        }

        void DrawFromPictures(int red, int lit)
        {
            for (int y = 0; y < _tall; y++)
            for (int x = 0; x < _wide; x++)
            {
                var at = Picture(_drawing, GrabMarks, x, y);
                int mark = at.a > 0 ? at.r / 80 : 0; // 1, 2... from the left, the right one goes first; Unity colours the clear pixels too
                bool used = mark > 0 && mark >= _marks - _grabbed;
                int i = Mathf.Clamp(x - 1, 0, _wide - 3);
                int picture = mark > 0
                    ? !used ? GrabFull : mark == _marks - _grabbed && Time.time < _flashUntil ? GrabHit : GrabLost
                    : i < red ? GrabFull : i < lit ? GrabHit : GrabLost;
                _pixels[y * _wide + x] = Picture(_drawing, picture, x, y);
            }
            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
        }

        static Color32 Picture(Color32[] drawing, int picture, int x, int y) =>
            drawing[y * (drawing.Length / GrabTall) + picture * GrabWide + x];

        /// <summary>
        /// The killing blow, played where the bar was (the enemy itself goes back to the pool at once):
        /// the lost part white on a dark border, all dark, black, then it breaks into pieces that fall and go.
        /// </summary>
        public void PlayDeath()
        {
            if (_art == null) return;
            CheckShield();
            if (_healToken != null)
                _art.PlayOnce(_healFrames, 1, _healFrames.Length - 1, 6f, _healToken.transform.position, 1f, false, Order + 1, _unit.transform.parent);
            if (_token != null && _unit.Data.Calls)
            {
                // The last call: it flashes with its number, then breaks.
                int last = CallCount * 2 - 1;
                _art.PlayOnce(_tokenFrames, last, _tokenFrames.Length - last, 5f, _token.transform.position, 1f, false, Order + 1, _unit.transform.parent);
            }
            var frames = Death(_wide, _boss ? _marks : -1, _drawing);
            _art.PlayOnce(frames, 0, frames.Length, 12f, transform.position, 1f, false, Order, _unit.transform.parent);
        }

        static Sprite[] Death(int wide, int marks, Color32[] drawing)
        {
            if (DeathFrames.TryGetValue((wide, marks), out var cached) && cached[0] != null) return cached;
            bool boss = marks >= 0;
            int high = drawing != null ? GrabTall : boss ? BossTall : Tall, dot = boss ? 1 : Shrink, thin = boss ? 2 : 1;
            float ppu = boss ? PixelsPerTile : Ppu;
            int room = 6 * Shrink; // the pieces fall below the bar (rows are counted from the top until the texture)
            int tall = high + room;
            var steps = new List<Color32[]>();

            Color32[] Bar(Color32 border, Color32 inside, int parts = 0)
            {
                var px = new Color32[wide * tall];
                for (int y = 0; y < high; y++)
                for (int x = 0; x < wide; x++)
                {
                    int mark = MarkAt(x, y, wide, !boss ? 0 : parts > 0 ? parts : Notches, out bool edge);
                    px[y * wide + x] = OnBorder(x, y, wide, high, boss) || edge ? border
                        : mark > 0 && parts > 0 ? MarkLost : inside;
                }
                return px;
            }

            Color32[] Drawn(int picture)
            {
                var px = new Color32[wide * tall];
                for (int y = 0; y < high; y++)
                for (int x = 0; x < wide; x++) px[y * wide + x] = Picture(drawing, picture, x, high - 1 - y);
                return px;
            }

            if (drawing != null)
                steps.AddRange(new[] { Drawn(GrabLast), Drawn(GrabLast), Drawn(GrabLost), Drawn(GrabLost), Drawn(GrabBlack) });
            else if (!boss)
            {
                steps.Add(Bar(DeadBorder, Hit));
                steps.Add(Bar(DarkBorder, Lost));
            }
            else
            {
                // The last frames of the drawing, each long enough to be seen.
                var first = marks > 0 ? Bar(MarkHit, BossLost, marks) : Bar(BossBorder, Hit);
                var second = marks > 0 ? Bar(MarkLost, BossLost, marks) : Bar(BossBorder, BossLost);
                steps.AddRange(new[] { first, first, second, second });
            }
            if (drawing == null) steps.Add(Bar(Black, Black));
            // Broken into pieces 3 to 4 field pixels wide; every other one falls, then all fall, thinning out.
            var rnd = new System.Random(wide);
            var cuts = new List<int> { 0 };
            while (cuts[^1] < wide) cuts.Add(cuts[^1] + (3 + rnd.Next(2)) * dot);
            for (int s = 1; s <= 4; s++)
            {
                var px = new Color32[wide * tall];
                for (int p = 0; p + 1 < cuts.Count; p++)
                {
                    if (s >= 3 && (p + s) % 3 == 0) continue; // pieces gone
                    int fall = (s * (p % 2 == 0 ? 1 : 2) - 1) * (boss ? 2 : Shrink);
                    for (int y = 0; y < high - thin * (s >= 4 ? 3 : s >= 2 ? 1 : 0); y++)
                    for (int x = cuts[p] + (s >= 2 ? dot : 0); x < Mathf.Min(wide, cuts[p + 1]); x++)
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
            var pivot = new Vector2(0.5f, (room + high / 2f) / tall);
            var frames = new Sprite[steps.Count];
            for (int s = 0; s < steps.Count; s++)
                frames[s] = Sprite.Create(texture, new Rect(s * wide, 0, wide, tall), pivot, ppu);
            DeathFrames[(wide, marks)] = frames;
            return frames;
        }
    }
}
