using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GC26.Towerdefence
{
    /// <summary>
    /// "How to play": the rules as one text, opened first, then five sections of pictures (towers with the mine, enemies,
    /// bonus cards, the levels as places, everything else): a grid, and a card about the picked one. Numbers and pictures come from the game's own data, so
    /// they stay right when the balance changes. Enemies the player has not met are dark and have no name
    /// (EnemyIntroView.WasMet). Opened from the main menu and from the pause menu; created by MainMenuView.
    /// </summary>
    public class HandbookView : MonoBehaviour
    {
        /// <summary>One picture of a drawing; places and sizes in tiles from the middle of the drawing.</summary>
        class Layer
        {
            public Sprite[] frames;
            public float fps = 1f;
            public float rest; // seconds on frame 0 before every round
            public Vector2 at, size = Vector2.one;
            public Color tint = Color.white;
        }

        class Entry
        {
            public string name, tag, text;
            public bool locked;
            public bool boss;
            public bool wide; // a 16:9 picture over the whole card, the texts under it
            public readonly List<Layer[]> comes = new(); // a row of small pictures: the enemies of a place
            public string version;       // how this look is called; null = there is only one
            public Entry next, previous; // its other looks, in a circle
            public Layer[] icon;         // in the grid, one tile
            public Layer[] big;          // on the card
            public float bigTiles = 1f;  // how many tiles fit into the card's picture
            public readonly List<(string label, string value, float bar)> stats = new(); // bar 0..1, below 0 = none
        }

        const int Towers = 0, Enemies = 1, Bonuses = 2, Map = 3, Other = 4, Guide = 5; // the first five as in CardSkin
        static readonly string[] SectionNames = { "Towers", "Enemies", "Bonuses", "Map", "Other", "How to play" };
        static readonly int[] TabOrder = { Guide, Towers, Enemies, Bonuses, Map, Other }; // from the top

        // Reference pixels, the short side of the screen is 1080.
        const float Margin = 20f, TitleHeight = 130f, TabSize = 160f, Gap = 16f, CellSize = 250f;
        const float PictureSize = 260f, StatHeight = 54f;

        static readonly Color Gold = new(1f, 0.84f, 0.31f);
        static readonly Color NameColor = new(0.35f, 0.92f, 0.95f);
        static readonly Color BossColor = new(1f, 0.32f, 0.28f);
        static readonly Color Dim = new(1f, 1f, 1f, 0.65f);
        static readonly Color BarColor = new(0.35f, 0.8f, 0.4f);
        // On the yellow card of a place light letters cannot be read.
        static readonly Color InkName = new(0.4f, 0.12f, 0.02f), InkTag = new(0.3f, 0.16f, 0.02f), Ink = new(0.14f, 0.09f, 0.03f);
        static readonly Color Shadow = new(0.05f, 0.05f, 0.07f, 1f);

        IReadOnlyList<LevelData> _levels;
        PlaceholderArt _art;
        Texture2D _sheet;
        int _frameScale = 5, _backScale = 2;
        Sprite[] _icons; // one per section, then the "i"
        Sprite _handle, _track; // the scroll bar; null without its sheet
        const int BarScale = 5; // reference pixels per pixel of the bar
        const float BarWidth = 4 * BarScale, BarGap = 10f;
        float BarRoom => _handle != null ? BarWidth + BarGap : 0f;

        CanvasScaler _scaler;
        GameObject _root;
        RectTransform _box, _tabs, _viewport, _content, _card;
        ScrollRect _scroll;
        TMP_Text _title;
        Vector2 _laidOut;

        readonly List<Entry>[] _sections = new List<Entry>[SectionNames.Length];
        readonly Button[] _tabButtons = new Button[SectionNames.Length];
        readonly List<Button> _cells = new();
        readonly List<(Image image, Layer layer)> _moving = new();
        int _section, _picked;
        bool _dressed; // the cards have their own drawn backs
        float _age;

        public bool IsOpen => _root != null && _root.activeSelf;

        /// <summary>Frame it was closed on, so the same Esc press does not also do something in the menu behind it.</summary>
        public int ClosedFrame { get; private set; } = -1;

        /// <summary>The drawn "i" for the buttons that open this screen; null without the sheet.</summary>
        public Sprite InfoIcon => _icons != null && _icons.Length > SectionNames.Length ? _icons[SectionNames.Length] : null;

        /// <summary>Call right after creating it.</summary>
        public void Use(IReadOnlyList<LevelData> levels, PlaceholderArt art, Texture2D buttonSheet, int frameScale, int backScale,
            Texture2D icons = null, Texture2D scrollBar = null)
        {
            if (scrollBar != null && scrollBar.width >= 8 && scrollBar.height >= 24)
            {
                // Frame 1: the handle in the middle of a 4x24 frame, kept whole at its 1-pixel frame when stretched.
                _handle = Sprite.Create(scrollBar, new Rect(0, 6, 4, 12), new Vector2(0.5f, 0.5f), 100f / BarScale, 0,
                    SpriteMeshType.FullRect, Vector4.one);
                _track = Sprite.Create(scrollBar, new Rect(4, 0, 4, 24), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
            }
            _levels = levels;
            _art = art;
            _sheet = buttonSheet;
            _icons = icons == null || art == null ? null : art.Frames(icons, 16, 16, new Vector2(0.5f, 0.5f), 16f);
            _frameScale = Mathf.Max(1, frameScale);
            _backScale = Mathf.Max(1, backScale);
        }

        public void Open()
        {
            if (_art == null) return;
            if (_root == null) Build();
            _root.SetActive(true);
            // Every time anew: more enemies may have been met since.
            Collect();
            ApplyScaling();
            BuildTabs();
            ShowSection(Guide);
        }

        public void Close()
        {
            if (!IsOpen) return;
            _root.SetActive(false);
            ClosedFrame = Time.frameCount;
        }

        void Update()
        {
            if (!IsOpen) return;
            ApplyScaling();
            var size = _box.rect.size;
            if ((size - _laidOut).sqrMagnitude > 1f) ShowSection(_section, keepPicked: true); // the screen turned
            Animate();
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Close();
        }

        void ApplyScaling()
        {
            bool portrait = GameView.IsPortrait;
            _scaler.referenceResolution = portrait ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
            _scaler.matchWidthOrHeight = portrait ? 0f : 1f;
        }

        // ---------- what is in it ----------

        void Collect()
        {
            _sections[Towers] = CollectTowers();
            _sections[Enemies] = CollectEnemies();
            _sections[Bonuses] = CollectBonuses();
            _sections[Map] = CollectPlaces();
            _sections[Other] = CollectOther();
            _sections[Guide] = new List<Entry>(); // a text, no pictures
        }

        /// <summary>The rules in short, all on one page. {0} lives, {1} and {2}: when the bonus cards come.</summary>
        public const string Rules =
            "<b>Goal:</b> keep the enemies out of your base. You have {0} lives, and every enemy that gets in takes some.\n" +
            Space +
            "<b>1. Build:</b> tap a grey square and choose a tower.\n" +
            "<b>2. Start:</b> press <b>GO</b> when you are ready. There is no time limit.\n" +
            "<b>3. Earn:</b> you get crystals for every enemy and every wave.\n" +
            "<b>4. Improve:</b> tap a tower to upgrade it, sell it (50% back) or change its target.\n" +
            "<b>5. Choose:</b> after wave {1} and then every {2} waves take one of three bonus cards.\n" +
            "<b>6. Win:</b> survive all the waves.\n" +
            Space +
            "<color=#FFD64F><b>Towers</b></color>\n" +
            "<b>Archer</b>: cheap, hits flying enemies.  <b>Cannon</b>: hits a group, but not flying ones.\n" +
            "<b>Frost</b>: slows enemies down.  <b>Tesla</b>: its lightning hits 3 enemies.\n" +
            "<b>Sniper</b>: shoots far, ignores armor.  <b>Mine</b>: only for a tunnel, works once.\n" +
            Space +
            "<color=#FFD64F><b>Enemies</b></color>\n" +
            "<b>Grunt</b>: basic.  <b>Runner</b>: fast.  <b>Brute</b>: two Grunts under a log.\n" +
            "<b>Pterosaur</b>: flies straight to the base.  <b>Shaman</b>: heals enemies near it.\n" +
            "<b>Driller</b>: digs a short way and destroys tower squares. Stop it!\n" +
            "<b>Beetle</b>: runs when its shield breaks.  <b>Stump</b>: calls Grunts.  <b>Bud</b>: drags towers under the ground.\n" +
            Space +
            "<color=#FFD64F><b>Buttons</b></color>\n" +
            "<b>GO</b> or <b>Space</b>: next wave.  <b>1x / 2x</b>: game speed.  <b>Esc</b>: pause.\n" +
            "<b>Lobby</b>: leave the game, back to all the games.";

        /// <summary>A low empty line between two parts of the rules.</summary>
        public const string Space = "<size=40%> \n</size>";

        string GuideText()
        {
            int lives = 0;
            foreach (var level in Levels()) if (!level.isTutorial && lives == 0) lives = level.startLives;
            var perks = LevelPerks.Current;
            return string.Format(Rules, lives, perks != null ? perks.FirstWave : 1, perks != null ? perks.EveryWaves : 3);
        }

        List<Entry> CollectTowers()
        {
            var towers = new List<TowerData>();
            foreach (var level in Levels())
                if (level.towers != null)
                    foreach (var t in level.towers)
                        if (t != null && !towers.Contains(t)) towers.Add(t);
            var build = FindAnyObjectByType<BuildManager>();
            var mine = build != null ? build.Mine : null;

            float damage = mine != null ? mine.damage : 1f, range = 1f, rate = 0.01f;
            foreach (var t in towers)
            {
                damage = Mathf.Max(damage, t.damage);
                range = Mathf.Max(range, t.range);
                rate = Mathf.Max(rate, t.fireRate);
            }

            var list = new List<Entry>();
            foreach (var t in towers)
            {
                var entry = new Entry
                {
                    name = t.displayName,
                    tag = t.hitsAir ? "Hits flying enemies" : "Cannot hit flying enemies",
                    text = t.about,
                    icon = TowerIcon(t),
                    big = TowerPicture(t),
                    bigTiles = 2.15f,
                };
                entry.stats.Add(("Price", Number(t.cost), -1f));
                entry.stats.Add(("Damage", Number(t.damage), t.damage / damage));
                entry.stats.Add(("Range", Number(t.range), t.range / range));
                entry.stats.Add(("Speed", Number(t.fireRate) + "/s", t.fireRate / rate));
                list.Add(entry);
            }
            if (mine != null) list.Add(MineEntry(mine, damage, range));
            return list;
        }

        Entry MineEntry(MineData mine, float maxDamage, float maxRange)
        {
            var picture = new[] { MineLayer(mine, _art) };
            var entry = new Entry
            {
                name = mine.displayName, tag = "Only in a tunnel", text = mine.about, icon = picture, big = picture, bigTiles = 1f,
            };
            entry.stats.Add(("Price", Number(mine.cost), -1f));
            entry.stats.Add(("Damage", Number(mine.damage), mine.damage / maxDamage));
            entry.stats.Add(("Range", Number(mine.radius), mine.radius / maxRange));
            entry.stats.Add(("Fire", $"{Number(mine.burnPerSecond)}/s, {Number(mine.burnSeconds)} s", -1f));
            return entry;
        }

        static Layer MineLayer(MineData mine, PlaceholderArt art)
        {
            var frames = MineUnit.Frames(mine, art);
            return new Layer
            {
                frames = frames ?? new[] { art.Circle }, fps = mine.fuseFps, rest = 1.2f,
                tint = frames != null ? Color.white : mine.color, size = Vector2.one * 0.9f,
            };
        }

        List<Entry> CollectEnemies()
        {
            List<EnemyData> enemies = new(), versions = new();
            foreach (var level in Levels())
                if (level.waves != null)
                    foreach (var wave in level.waves)
                        if (wave != null && wave.groups != null)
                            foreach (var g in wave.groups)
                            {
                                var known = g.enemy != null && g.enemy.versionOf != null ? versions : enemies;
                                if (g.enemy != null && !known.Contains(g.enemy) &&
                                    (!string.IsNullOrEmpty(g.enemy.introText) || !string.IsNullOrEmpty(g.enemy.handbookText)))
                                    known.Add(g.enemy);
                            }
            enemies.Sort((a, b) => a.IsBoss.CompareTo(b.IsBoss) is var boss && boss != 0
                ? boss : a.maxHp.CompareTo(b.maxHp)); // weak ones first, the bosses last

            float hp = 1f, speed = 0.1f;
            foreach (var e in enemies)
            {
                hp = Mathf.Max(hp, e.maxHp + e.shield);
                speed = Mathf.Max(speed, e.speed);
            }

            var list = new List<Entry>();
            foreach (var e in enemies)
            {
                // One without a card before its wave cannot be met there, so it is never dark.
                bool met = string.IsNullOrEmpty(e.introText) || EnemyIntroView.WasMet(e);
                var entry = About(e, met);
                list.Add(entry);
                var other = versions.Find(v => v.versionOf == e);
                if (!met || other == null) continue;
                var twin = About(other, true);
                entry.version = "Classic";
                twin.version = "Program enemy";
                entry.next = entry.previous = twin;
                twin.next = twin.previous = entry;
            }
            return list;

            Entry About(EnemyData e, bool met)
            {
                var picture = EnemyPicture(e, met);
                var entry = new Entry { name = e.displayName, icon = picture, big = picture, locked = !met, boss = e.IsBoss };
                if (!met)
                {
                    entry.name = "???";
                    entry.tag = "Not met yet";
                    entry.text = "Play on to find out who this is!";
                }
                else
                {
                    entry.tag = entry.boss ? "Boss" : e.flying ? "Flies" : "Walks along the road";
                    entry.text = !string.IsNullOrEmpty(e.introText) ? e.introText : e.handbookText;
                    if (entry.boss && !string.IsNullOrEmpty(e.introSmashText) && EnemyIntroView.WasMet(e, smashes: true))
                        entry.text += "\n" + e.introSmashText;
                    // Health grows from wave to wave, so it is compared, not counted. The root keeps small ones visible.
                    entry.stats.Add(("Health", "", Mathf.Sqrt((e.maxHp + e.shield) / hp)));
                    entry.stats.Add(("Speed", "", e.speed / speed));
                    entry.stats.Add(("Takes lives", Number(e.livesLost), -1f));
                    entry.stats.Add(("Gives crystals", Number(e.gold), -1f));
                }
                return entry;
            }
        }

        List<Entry> CollectBonuses()
        {
            var list = new List<Entry>();
            var perks = LevelPerks.Current;
            var cards = FindAnyObjectByType<PerkChoiceView>();
            if (perks == null || perks.All == null) return list;
            foreach (var perk in perks.All)
            {
                if (perk == null) continue;
                var picture = perk.tower != null && perk.icon == null ? TowerIcon(perk.tower)
                    : new[] { new Layer { frames = new[] { cards != null ? cards.Icon(perk) : null } } };
                list.Add(new Entry
                {
                    name = perk.title,
                    tag = "Works until the level ends",
                    text = perk.text + $"\n\n<color=#FFFFFFA0>Pick one of three cards after wave {perks.FirstWave}, then every {perks.EveryWaves} waves.</color>",
                    icon = picture, big = picture, bigTiles = 1.1f,
                });
                if (perk.effect == PerkEffect.Crystals || perk.effect == PerkEffect.Lives) list[^1].tag = "Works at once";
            }
            return list;
        }

        /// <summary>The levels as places: the whole field, what it is like and who comes there.</summary>
        List<Entry> CollectPlaces()
        {
            var list = new List<Entry>();
            foreach (var level in Levels())
            {
                if (level.mapPicture == null) continue;
                var sheet = level.mapPicture;
                var picture = new[]
                {
                    new Layer
                    {
                        frames = _art.Frames(sheet, sheet.width, sheet.height, new Vector2(0.5f, 0.5f), sheet.width),
                        size = new Vector2(1f, (float)sheet.height / sheet.width),
                    },
                };
                int waves = level.waves != null ? level.waves.Length : 0, slots = level.slots != null ? level.slots.Length : 0;
                var entry = new Entry
                {
                    name = level.displayName, tag = level.CountsMines ? $"{waves} waves, {level.mineLimit} mines" : $"{waves} waves, {slots} tower squares", text = level.about,
                    icon = picture, big = picture, wide = true,
                };
                var seen = new HashSet<EnemyData>();
                if (level.waves != null)
                    foreach (var wave in level.waves)
                        if (wave != null && wave.groups != null)
                            foreach (var g in wave.groups)
                                if (g.enemy != null && seen.Add(g.enemy))
                                    // The tutorial's cubes have no card, so they are never "not met".
                                    entry.comes.Add(EnemyPicture(g.enemy, string.IsNullOrEmpty(g.enemy.introText) || EnemyIntroView.WasMet(g.enemy)));
                list.Add(entry);
            }
            return list;
        }

        /// <summary>An enemy walking; one the player has not met is a dark shape that stands still.</summary>
        Layer[] EnemyPicture(EnemyData e, bool met)
        {
            var frames = e.sheet != null
                ? _art.Frames(e.sheet, e.frameSize, e.frameSize, new Vector2(0.5f, 0.5f), e.frameSize) : null;
            var walk = new Sprite[frames != null ? Mathf.Clamp(e.moveFrames, 1, frames.Length) : 1];
            for (int i = 0; i < walk.Length; i++) walk[i] = frames != null ? frames[i] : _art.Circle;
            return new[]
            {
                new Layer
                {
                    frames = walk, fps = met ? e.framesPerSecond : 0f,
                    tint = !met ? Shadow : frames != null ? Color.white : e.color,
                },
            };
        }

        /// <summary>Everything else on the screen: the base, the road, the squares, crystals and lives.</summary>
        List<Entry> CollectOther()
        {
            var list = new List<Entry>();
            var build = FindAnyObjectByType<BuildManager>();
            var hud = FindAnyObjectByType<LevelHud>();
            var tunnels = Tunnels.Current;
            Texture2D road = null, castle = null;
            foreach (var level in Levels())
            {
                if (level.isTutorial) continue;
                if (road == null) road = level.roadSheet;
                if (castle == null) castle = level.baseSheet;
            }

            void Add(string name, string tag, string text, params Layer[] picture)
            {
                foreach (var layer in picture)
                    if (layer.frames == null || layer.frames.Length == 0 || layer.frames[0] == null) return;
                list.Add(new Entry { name = name, tag = tag, text = text, icon = picture, big = picture });
            }

            var slot = build != null ? build.SlotPicture : null;
            Add("Base", "At the end of the road", "Protect it! Every enemy that gets in takes lives.",
                new Layer { frames = First(castle) });
            Add("Road", "From the edge to the base", "Enemies walk along it. Put your towers where it turns.",
                new Layer { frames = First(road) });
            Add("Tower square", "Next to the road", "Tap it to build a tower. Tap the tower to upgrade or sell it, or to choose who it shoots first.",
                new Layer { frames = new[] { slot } });
            if (hud != null)
            {
                Add("GO", "At the bottom of the screen", "Starts the next wave. There is no time limit: build first!",
                    new Layer { frames = hud.GoPicture, fps = 1f });
                Add("Crystals", "At the top of the screen", "They pay for towers. You get them for every enemy and every wave.",
                    new Layer { frames = hud.CrystalsPicture, fps = 1.5f });
                Add("Lives", "At the top of the screen", "No lives left: the level is lost.",
                    new Layer { frames = hud.LivesPicture, fps = 1.5f });
            }
            if (tunnels != null)
            {
                Add("Danger sign", "Over a tower square", "This square will be destroyed soon! Defeat the Driller in time. Nothing stops the Bud's hands.",
                    new Layer { frames = tunnels.SignFrames, fps = 2f });
                Add("Tunnel", "Where a Driller has dug", "A short way for enemies. You can put a mine in it: tap the orange ring.",
                    new Layer { frames = new[] { tunnels.TunnelPicture } });
                Add("Broken square", "Where the boss has been", "Nothing can be built here until the level starts again.",
                    new Layer { frames = new[] { tunnels.WreckPicture } });
            }
            return list;
        }

        IEnumerable<LevelData> Levels()
        {
            if (_levels == null) yield break;
            foreach (var level in _levels) if (level != null) yield return level;
        }

        /// <summary>The first 32x32 frame of a sheet; null without it.</summary>
        Sprite[] First(Texture2D sheet) =>
            sheet == null ? null : new[] { _art.Frames(sheet, 32, 32, new Vector2(0.5f, 0.5f), 32f)[0] };

        static string Number(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        /// <summary>The tower's button of the build menu.</summary>
        Layer[] TowerIcon(TowerData tower)
        {
            var cards = FindAnyObjectByType<PerkChoiceView>();
            var (plate, emblem) = cards != null ? cards.TowerIcon(tower) : (null, null);
            if (plate == null) return new[] { new Layer { frames = new[] { _art.Square }, tint = tower.color } };
            var back = new Layer { frames = new[] { plate } };
            return emblem == null ? new[] { back }
                : new[] { back, new Layer { frames = new[] { emblem }, size = Vector2.one * 0.5f } };
        }

        /// <summary>The tower as it stands on the field, playing its shot again and again.</summary>
        Layer[] TowerPicture(TowerData t)
        {
            var layers = new List<Layer>();
            float ppt = t.pixelsPerTile;
            Vector2 middle = Vector2.zero; // of the base, so it is in the middle of the picture
            if (t.baseSheet != null)
            {
                var size = new Vector2(t.baseFrameWidth, t.baseFrameHeight) / ppt;
                middle = t.baseOffset + Vector2.up * (size.y / 2f);
                var frames = _art.Frames(t.baseSheet, t.baseFrameWidth, t.baseFrameHeight, new Vector2(0.5f, 0f), ppt);
                bool animated = t.baseShotFrame >= 1 && frames.Length > t.baseShotFrame;
                layers.Add(new Layer
                {
                    frames = animated ? frames : new[] { frames[0] }, fps = t.baseShotFps, rest = 1f, size = size,
                });
            }
            if (t.weaponPlate != null)
                layers.Add(new Layer
                {
                    frames = _art.Frames(t.weaponPlate, t.weaponPlate.width, t.weaponPlate.height, new Vector2(0.5f, 0.5f), ppt),
                    at = t.weaponOffset - middle, size = new Vector2(t.weaponPlate.width, t.weaponPlate.height) / ppt,
                });
            var sheet = t.weaponSheets != null && t.weaponSheets.Length > 0 ? t.weaponSheets[0] : null;
            if (sheet != null)
            {
                int directions = Mathf.Max(1, t.weaponDirections);
                int size = directions > 1 ? sheet.width / directions : sheet.height;
                var all = _art.Frames(sheet, size, size, new Vector2(0.5f, 0.5f), ppt);
                var up = new Sprite[Mathf.Max(1, all.Length / directions)];
                for (int i = 0; i < up.Length; i++) up[i] = all[i * directions];
                layers.Add(new Layer
                {
                    frames = up, fps = up.Length > 2 ? t.weaponShotFps : 3f, rest = 1f,
                    at = t.weaponOffset - middle, size = Vector2.one * (size / ppt),
                });
            }
            return layers.Count > 0 ? layers.ToArray() : TowerIcon(t);
        }

        // ---------- showing it ----------

        void ShowSection(int section, bool keepPicked = false)
        {
            _section = section;
            if (!keepPicked) _picked = 0;
            _title.text = SectionNames[section];
            for (int i = 0; i < _tabButtons.Length; i++) Frame(_tabButtons[i], i == section);
            LayOut();
            BuildCells();
            if (!keepPicked) _content.anchoredPosition = Vector2.zero;
            Pick(Mathf.Clamp(_picked, 0, Mathf.Max(0, _sections[section].Count - 1)));
        }

        /// <summary>Sideways the card stands right of the grid, upright under it.</summary>
        void LayOut()
        {
            Canvas.ForceUpdateCanvases(); // right after opening the sizes are not there yet
            var size = _laidOut = _box.rect.size;
            float left = Margin + TabSize + Gap;
            // The buttons are a little too tall for a sideways screen.
            int tabs = _tabButtons.Length;
            float tab = Mathf.Min(TabSize + 20f, (size.y - TitleHeight - Margin - Gap * (tabs - 1)) / tabs);
            for (int i = 0; i < tabs; i++)
            {
                var rect = (RectTransform)_tabButtons[TabOrder[i]].transform;
                rect.anchoredPosition = new Vector2(0f, -i * (tab + Gap));
                rect.sizeDelta = new Vector2(TabSize, tab);
                // 16 pixels drawn 8 or 6 times as big, so they stay even.
                if (_icons != null && rect.Find("Drawing") is RectTransform icon) icon.sizeDelta = Vector2.one * (tab < 160f ? 96f : 128f);
            }
            _viewport.gameObject.SetActive(_section != Guide);
            if (_section == Guide)
            {
                Place(_card, Vector2.zero, Vector2.one, new Vector2(left, Margin), new Vector2(-Margin, -TitleHeight));
                return;
            }
            if (size.x > size.y)
            {
                float card = (size.x - left - Margin) * 0.46f;
                Place(_viewport, Vector2.zero, Vector2.one, new Vector2(left, Margin), new Vector2(-Margin - card - Gap, -TitleHeight));
                Place(_card, new Vector2(1f, 0f), Vector2.one, new Vector2(-Margin - card, Margin), new Vector2(-Margin, -TitleHeight));
            }
            else
            {
                float card = Mathf.Min(760f, size.y * 0.5f);
                Place(_viewport, Vector2.zero, Vector2.one, new Vector2(left, Margin + card + Gap), new Vector2(-Margin, -TitleHeight));
                Place(_card, Vector2.zero, new Vector2(1f, 0f), new Vector2(left, Margin), new Vector2(-Margin, Margin + card));
            }
        }

        void BuildTabs()
        {
            foreach (Transform child in _tabs) Destroy(child.gameObject);
            for (int i = 0; i < _tabButtons.Length; i++)
            {
                int section = i;
                var button = NewButton(SectionNames[i], _tabs, () => ShowSection(section));
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
                _tabButtons[i] = button;
                // Without the icon sheet: the first picture of the section, for the bonuses the first one that is
                // not a tower's.
                bool drawn = _icons != null && i < _icons.Length;
                var first = _sections[i].Find(e => i != Bonuses || e.icon.Length == 1) ?? (_sections[i].Count > 0 ? _sections[i][0] : null);
                if (drawn) Draw(new[] { new Layer { frames = new[] { _icons[i] } } }, rect, new Vector2(0f, 20f), 128f, moving: false);
                else if (first != null) Draw(first.icon, rect, new Vector2(0f, 16f), 100f, moving: false);
                var label = Label("Label", rect, 30f, Color.white);
                label.text = SectionNames[i];
                Shrink(label, 18f, 30f);
                Place(label.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(10f, 10f), new Vector2(-10f, 48f));
            }
        }

        void BuildCells()
        {
            foreach (Transform child in _content) Destroy(child.gameObject);
            _cells.Clear();
            var entries = _sections[_section];
            float width = _viewport.rect.width - BarRoom;
            int columns = Mathf.Max(2, Mathf.RoundToInt((width + Gap) / (CellSize + Gap)));
            float cell = (width - Gap * (columns - 1)) / columns;
            for (int i = 0; i < entries.Count; i++)
            {
                int index = i;
                var entry = entries[i];
                var button = NewButton(entry.name, _content, () => Pick(index));
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(i % columns, -(i / columns)) * (cell + Gap);
                rect.sizeDelta = new Vector2(cell, cell);
                Draw(entry.icon, rect, new Vector2(0f, 20f), cell * (entry.wide ? 0.9f : 0.62f), moving: false);
                var label = Label("Name", rect, 34f, entry.locked ? Dim : Color.white);
                label.text = entry.name;
                Shrink(label, 20f, 34f);
                Place(label.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(12f, 10f), new Vector2(-12f, 52f));
                _cells.Add(button);
            }
            int rows = (entries.Count + columns - 1) / columns;
            _content.sizeDelta = new Vector2(0f, Mathf.Max(0f, rows * (cell + Gap) - Gap));
        }

        void Pick(int index)
        {
            var entries = _sections[_section];
            Pick(index, index < entries.Count ? entries[index] : null);
        }

        /// <summary>`entry`: the one at `index`, or another look of it.</summary>
        void Pick(int index, Entry entry)
        {
            _picked = index;
            for (int i = 0; i < _cells.Count; i++) Frame(_cells[i], i == index);
            foreach (Transform child in _card) Destroy(child.gameObject);
            _moving.Clear();
            _age = 0f;
            if (_section == Guide)
            {
                UiSkin.Apply(_card.GetComponent<Image>(), _sheet, UiSkin.Plain, _frameScale);
                ShowGuide();
                return;
            }
            _dressed = CardSkin.Apply(_card.GetComponent<Image>(), _section);
            if (entry == null) return;

            if (entry.wide)
            {
                ShowPlace(entry);
                return;
            }
            var picture = NewRect("Picture", _card);
            picture.anchorMin = picture.anchorMax = picture.pivot = new Vector2(0f, 1f);
            picture.anchoredPosition = new Vector2(24f, -24f);
            picture.sizeDelta = Vector2.one * PictureSize;
            // Enemies and some bonuses are black like their cards: a grey plate under the picture.
            bool plate = _dressed && (_section == Enemies || _section == Bonuses);
            if (plate) UiSkin.Apply(Plain(picture, new Color(0.35f, 0.35f, 0.35f)), _sheet, UiSkin.Plain, _frameScale);
            Draw(entry.big, picture, Vector2.zero, PictureSize * (plate ? 0.88f : 1f) / entry.bigTiles, moving: true);

            float left = PictureSize + 44f, lift = entry.next != null ? 44f : 0f; // room for the arrows under the texts
            var title = Label("Name", _card, 64f, entry.locked ? Dim : entry.boss ? BossColor : NameColor);
            title.text = entry.name;
            title.fontStyle = FontStyles.Bold;
            title.alignment = TextAlignmentOptions.BottomLeft;
            Shrink(title, 32f, 64f);
            Place(title.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(left, -150f + lift), new Vector2(-24f, -50f + lift));
            var tag = Label("Tag", _card, 36f, Gold);
            tag.text = entry.tag;
            tag.alignment = TextAlignmentOptions.TopLeft;
            tag.textWrappingMode = TextWrappingModes.Normal;
            Shrink(tag, 24f, 36f);
            Place(tag.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(left, -260f + lift), new Vector2(-24f, -160f + lift));
            if (entry.next != null) VersionRow(index, entry, left);

            float y = PictureSize + 44f;
            foreach (var (label, value, bar) in entry.stats)
            {
                Stat(label, value, bar, y);
                y += StatHeight;
            }
            if (entry.stats.Count > 0) y += 16f;
            var text = Label("Text", _card, 40f, Color.white);
            text.text = entry.text;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.textWrappingMode = TextWrappingModes.Normal;
            Shrink(text, 24f, 40f);
            Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(30f, 24f), new Vector2(-30f, -y));
            Animate();
        }

        /// <summary>The look shown now, between two arrows to the others.</summary>
        void VersionRow(int index, Entry entry, float left)
        {
            const float size = 96f, bottom = -PictureSize - 24f;
            void Arrow(string name, Entry to, bool right)
            {
                var button = NewButton(name, _card, () => Pick(index, to));
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(right ? 1f : 0f, 1f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(right ? -24f - size / 2f : left + size / 2f, bottom + size / 2f);
                rect.sizeDelta = Vector2.one * size;
                if (UiSkin.Apply(button, _sheet, UiSkin.Back, 1, sliced: false))
                {
                    if (right) rect.localScale = new Vector3(-1f, 1f, 1f); // the drawn arrow points left
                    return;
                }
                var sign = Label("Label", rect, 56f, Color.white);
                sign.text = right ? ">" : "<";
                Place(sign.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }
            Arrow("Previous", entry.previous, right: false);
            Arrow("Next", entry.next, right: true);
            var label = Label("Version", _card, 40f, Color.white);
            label.text = entry.version;
            Shrink(label, 20f, 40f);
            Place(label.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(left + size + 8f, bottom), new Vector2(-size - 32f, bottom + size));
        }

        /// <summary>The rules on the whole card: drag with a finger or the mouse wheel when they are longer than it.</summary>
        void ShowGuide()
        {
            var window = NewRect("Rules", _card);
            Place(window, Vector2.zero, Vector2.one, new Vector2(34f, 30f), new Vector2(-34f, -30f));
            window.gameObject.AddComponent<RectMask2D>();
            window.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f); // catches drags
            var text = Label("Text", window, 48f, Color.white);
            text.text = GuideText();
            text.alignment = TextAlignmentOptions.TopLeft;
            text.textWrappingMode = TextWrappingModes.Normal;
            var content = text.rectTransform;
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            // As large as fits without scrolling, but never below 38 (then it scrolls).
            var room = window.rect.size;
            while (text.fontSize > 38f && text.GetPreferredValues(text.text, room.x, 0f).y > room.y) text.fontSize -= 2f;
            text.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = window;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            AddBar(scroll, _card, 7f, 30f, 30f);
        }

        /// <summary>
        /// The drawn scroll bar on the right of `parent`: shows how far down the page is and can be dragged.
        /// Hidden while everything fits.
        /// </summary>
        void AddBar(ScrollRect scroll, RectTransform parent, float right, float bottom, float top)
        {
            if (_handle == null) return;
            var bar = NewRect("ScrollBar", parent);
            bar.anchorMin = new Vector2(1f, 0f);
            bar.anchorMax = Vector2.one;
            bar.offsetMin = new Vector2(-right - BarWidth, bottom);
            bar.offsetMax = new Vector2(-right, -top);
            var track = bar.gameObject.AddComponent<Image>();
            track.sprite = _track;
            var area = NewRect("Area", bar);
            Place(area, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var handle = NewRect("Handle", area);
            Place(handle, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var image = handle.gameObject.AddComponent<Image>();
            image.sprite = _handle;
            image.type = Image.Type.Sliced;
            var scrollbar = bar.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = image;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            var colors = scrollbar.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.selectedColor = Color.white;
            scrollbar.colors = colors;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }

        /// <summary>The card of a place: the field on top, then its name, the waves, who comes and the text.</summary>
        void ShowPlace(Entry entry)
        {
            const float edge = 24f, enemySize = 84f;
            var room = _card.rect.size;
            float width = Mathf.Min(room.x - edge * 2f, room.y * 0.45f * 16f / 9f), y = edge + width * 9f / 16f;
            var picture = NewRect("Picture", _card);
            picture.anchorMin = picture.anchorMax = picture.pivot = new Vector2(0.5f, 1f);
            picture.anchoredPosition = new Vector2(0f, -edge);
            picture.sizeDelta = new Vector2(width, y - edge);
            Draw(entry.big, picture, Vector2.zero, width, moving: false);

            void Line(string name, string content, float size, float height, Color color)
            {
                var label = Label(name, _card, size, color);
                label.text = content;
                label.alignment = TextAlignmentOptions.Left;
                Shrink(label, 24f, size);
                Place(label.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(30f, -y - height), new Vector2(-30f, -y));
                y += height;
            }

            y += 8f;
            Line("Name", entry.name, 56f, 64f, _dressed ? InkName : NameColor);
            Line("Tag", entry.tag, 34f, 42f, _dressed ? InkTag : Gold);
            if (entry.comes.Count > 0)
            {
                y += 6f;
                float step = Mathf.Min(enemySize + 14f, (room.x - 60f) / entry.comes.Count);
                for (int i = 0; i < entry.comes.Count; i++)
                {
                    var small = NewRect("Enemy", _card);
                    small.anchorMin = small.anchorMax = small.pivot = new Vector2(0f, 1f);
                    small.anchoredPosition = new Vector2(30f + i * step, -y);
                    small.sizeDelta = Vector2.one * enemySize;
                    Draw(entry.comes[i], small, Vector2.zero, Mathf.Min(enemySize, step), moving: true);
                }
                y += enemySize + 10f;
            }
            var text = Label("Text", _card, 40f, _dressed ? Ink : Color.white);
            text.text = entry.text;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.textWrappingMode = TextWrappingModes.Normal;
            Shrink(text, 24f, 40f);
            Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(30f, 20f), new Vector2(-30f, -y));
            Animate();
        }

        void Stat(string name, string value, float bar, float y)
        {
            var label = Label(name, _card, 36f, Dim);
            label.text = name;
            label.alignment = TextAlignmentOptions.Left;
            Shrink(label, 24f, 36f);
            Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(0.42f, 1f), new Vector2(30f, -y - StatHeight), new Vector2(0f, -y));
            if (bar >= 0f)
            {
                var back = NewRect("Bar", _card);
                Place(back, new Vector2(0.42f, 1f), new Vector2(value.Length > 0 ? 0.8f : 1f, 1f),
                    new Vector2(0f, -y - StatHeight + 14f), new Vector2(value.Length > 0 ? 0f : -30f, -y - 14f));
                Plain(back, new Color(0f, 0f, 0f, 0.5f));
                var fill = NewRect("Fill", back);
                Place(fill, Vector2.zero, new Vector2(Mathf.Clamp(bar, 0.04f, 1f), 1f), Vector2.one * 4f, Vector2.one * -4f);
                Plain(fill, BarColor);
            }
            if (value.Length == 0) return;
            var number = Label("Value", _card, 38f, Color.white);
            number.text = value;
            number.fontStyle = FontStyles.Bold;
            number.alignment = bar >= 0f ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
            Place(number.rectTransform, new Vector2(bar >= 0f ? 0.8f : 0.42f, 1f), Vector2.one,
                new Vector2(0f, -y - StatHeight), new Vector2(-30f, -y));
        }

        /// <summary>Puts a drawing on `parent`, `tile` canvas units per tile.</summary>
        void Draw(Layer[] layers, RectTransform parent, Vector2 center, float tile, bool moving)
        {
            if (layers == null) return;
            foreach (var layer in layers)
            {
                if (layer.frames == null || layer.frames.Length == 0 || layer.frames[0] == null) continue;
                var rect = NewRect("Drawing", parent);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = center + layer.at * tile;
                rect.sizeDelta = layer.size * tile;
                var image = Plain(rect, layer.tint);
                image.sprite = layer.frames[0];
                image.preserveAspect = true;
                if (moving && layer.frames.Length > 1 && layer.fps > 0f) _moving.Add((image, layer));
            }
        }

        void Animate()
        {
            _age += Time.unscaledDeltaTime; // also while the game is paused
            foreach (var (image, layer) in _moving)
            {
                float round = layer.rest + layer.frames.Length / layer.fps;
                float t = Mathf.Repeat(_age, round) - layer.rest;
                int frame = t < 0f ? 0 : Mathf.Min(layer.frames.Length - 1, Mathf.FloorToInt(t * layer.fps));
                image.sprite = layer.frames[frame];
            }
        }

        // ---------- building ----------

        void Build()
        {
            var canvasGo = new GameObject("HandbookCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150; // like the settings: over the main menu and the pause menu
            _scaler = canvasGo.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.AddComponent<GraphicRaycaster>();

            var back = NewRect("Handbook", canvasGo.transform);
            Place(back, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            back.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.1f, 0.08f, 1f);
            _root = back.gameObject;
            _box = SafeAreaFitter.Create(back);

            _title = Label("Title", _box, 72f, Gold);
            _title.fontStyle = FontStyles.Bold;
            Place(_title.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -TitleHeight + 10f), new Vector2(0f, -10f));
            if (SettingsView.BackArrow(_box, _sheet, _backScale, -TitleHeight / 2f, Close) == null)
            {
                var button = NewButton("Back", _box, Close);
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(Margin, -15f);
                rect.sizeDelta = new Vector2(200f, 100f);
                var label = Label("Label", rect, 44f, Color.white);
                label.text = "Back";
                Place(label.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }

            _tabs = NewRect("Sections", _box);
            Place(_tabs, Vector2.zero, new Vector2(0f, 1f), new Vector2(Margin, Margin), new Vector2(Margin + TabSize, -TitleHeight));

            // The grid: drag with a finger or the mouse wheel when it is longer than its place.
            _viewport = NewRect("Grid", _box);
            _viewport.gameObject.AddComponent<RectMask2D>();
            _viewport.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f); // catches drags
            _content = NewRect("Content", _viewport);
            _content.anchorMin = new Vector2(0f, 1f);
            _content.anchorMax = _content.pivot = Vector2.one;
            _scroll = _viewport.gameObject.AddComponent<ScrollRect>();
            _scroll.content = _content;
            _scroll.viewport = _viewport;
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = 40f;
            AddBar(_scroll, _viewport, 0f, 0f, 0f);

            _card = NewRect("Card", _box);
            var image = _card.gameObject.AddComponent<Image>();
            image.color = new Color(0.2f, 0.2f, 0.22f);
            UiSkin.Apply(image, _sheet, UiSkin.Plain, _frameScale);
        }

        Button NewButton(string name, Transform parent, UnityEngine.Events.UnityAction onClick)
        {
            var rect = NewRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(GameSounds.Click);
            button.onClick.AddListener(onClick);
            Frame(button, false);
            return button;
        }

        /// <summary>Green frame for the chosen one, grey for the rest.</summary>
        void Frame(Button button, bool chosen)
        {
            if (button == null) return;
            if (!UiSkin.Apply(button, _sheet, chosen ? UiSkin.Green : UiSkin.Plain, _frameScale, sliced: true))
                UiSkin.Tint(button, chosen ? new Color(0.22f, 0.55f, 0.24f) : new Color(0.35f, 0.35f, 0.38f));
        }

        static void Shrink(TMP_Text text, float min, float max)
        {
            text.enableAutoSizing = true;
            text.fontSizeMin = min;
            text.fontSizeMax = max;
        }

        static Image Plain(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static TMP_Text Label(string name, Transform parent, float size, Color color)
        {
            var label = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            TowerdefenceFont.Apply(label);
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            PixelLabel.Attach(label); // numbers in the drawn digits
            return label;
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }
}
