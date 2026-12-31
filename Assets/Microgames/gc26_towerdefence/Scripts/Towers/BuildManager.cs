using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace GC26.Towerdefence
{
    /// <summary>
    /// The 11 build slots by the road. Tap an empty slot to open the build menu, tap a tower in it to build
    /// (if there is enough gold). Tap a built tower for Upgrade / Sell / Target (its range is shown).
    /// Tapping anywhere else closes the menu.
    /// Slots are typed in prototype map coordinates, like EnemyPath (SLOTS in game.js).
    /// </summary>
    public class BuildManager : MonoBehaviour
    {
        [SerializeField] Camera worldCamera;
        [SerializeField] EnemyPath path;
        [SerializeField] LevelFlow level;
        [SerializeField] EconomyManager economy;
        [SerializeField] WaveSpawner enemies;
        [SerializeField] PlaceholderArt art;
        [SerializeField] PoolManager pool;
        [SerializeField] BuildMenuView menu;
        [Tooltip("Optional drawn foundations, one tile each. Every slot gets one of them at random " +
                 "(fixed per level); Weight = how often. Empty = the plain stone squares.")]
        [SerializeField] SlotLook[] slotLooks;

        [System.Serializable]
        public class SlotLook
        {
            public Sprite normal;
            [Tooltip("Shown while this slot's build menu is open. Empty = Normal tinted yellow.")]
            public Sprite selected;
            [Min(0f)] public float weight = 1f;
        }

        [Tooltip("What can be put on a slot a tunnel went through. Empty = nothing.")]
        [SerializeField] MineData mine;
        public MineData Mine => mine;

        /// <summary>For How to play: an empty slot.</summary>
        public Sprite SlotPicture => slotLooks != null && slotLooks.Length > 0 ? slotLooks[0].normal : null;

        [Header("Empty tap (optional)")]
        [Tooltip("Shown where the player taps and nothing is there (or taps away an open menu), so it is clear " +
                 "that only the slots react. Square frames side by side (Art/Own/32px/Tap_Cross). Empty = nothing.")]
        [SerializeField] Texture2D tapCrossSheet;
        [SerializeField, Min(1)] int tapCrossFrameSize = 32;
        [SerializeField, Min(1)] int tapCrossPixelsPerTile = 32;
        [Tooltip("Frames to play, in order: it pops up, twitches and shrinks away.")]
        [SerializeField] int[] tapCrossFrames = { 0, 1, 2, 1, 2, 1, 0 };
        [SerializeField, Min(1f)] float tapCrossFps = 12f;
        [Tooltip("Size of the cross: 1 = one frame per tile.")]
        [SerializeField, Min(0.1f)] float tapCrossScale = 3f;
        Sprite[] _tapCross;

        SlotLook[] _slotLookOf; // the look each slot got
        /// <summary>Towers offered in the build menu, in this order (LevelData.towers).</summary>
        TowerData[] towers => level.Data != null && level.Data.towers != null ? level.Data.towers : System.Array.Empty<TowerData>();

        /// <summary>Build slots in prototype map coordinates (LevelData.slots).</summary>
        Vector2[] slotMapPoints => level.Data != null && level.Data.slots != null ? level.Data.slots : System.Array.Empty<Vector2>();

        /// <summary>Half the size of the tap area around a slot, in tiles.</summary>
        const float TapHalfSize = 0.55f;

        // A slot is a light stone rim (this color) around a dark inside, so it stands out on grass.
        static readonly Color SlotColor = new(0.62f, 0.64f, 0.66f);
        static readonly Color SlotSelectedColor = new(1f, 0.84f, 0.31f);
        static readonly Color SlotInside = new(0.2f, 0.22f, 0.25f);

        SpriteRenderer[] _slotViews;
        TowerUnit[] _built;
        bool[] _ruined;    // by a tunnel or the boss: no towers there until the next attempt
        bool[] _tunnelled; // a tunnel goes through it: a mine can be put there
        MineUnit[] _mines;
        SpriteRenderer[] _mineMarks; // blinking ring on a slot where a mine can be put
        Transform _towerRoot;
        Transform _effectRoot;
        SpriteRenderer _rangePreview;
        int _selected = -1;
        readonly List<RaycastResult> _uiHits = new();

        public IReadOnlyList<TowerData> Towers => towers;
        public bool CanAfford(TowerData tower) => economy.CanAfford(tower.cost);
        public bool CanPay(int crystals) => economy.CanAfford(crystals);

        /// <summary>The camera that shows the field (HUD effects use it to find screen positions).</summary>
        public Camera WorldCamera => worldCamera;

        /// <summary>True when at least one slot has no tower on it.</summary>
        public bool HasFreeSlot
        {
            get
            {
                if (_built == null) return false;
                for (int i = 0; i < _built.Length; i++) if (_built[i] == null && !_ruined[i]) return true;
                return false;
            }
        }

        /// <summary>True when at least one tower stands on the field.</summary>
        public bool HasAnyTower
        {
            get
            {
                if (_built == null) return false;
                foreach (var t in _built) if (t != null) return true;
                return false;
            }
        }

        /// <summary>The radial menu is open; on a tower (true) or on an empty slot.</summary>
        public bool MenuOpen => _selected >= 0 && menu != null && menu.IsOpen;
        public bool MenuOnTower => MenuOpen && _built != null && _built[_selected] != null;
        /// <summary>The tower whose menu is open; null when none is.</summary>
        public TowerUnit MenuTower => MenuOnTower ? _built[_selected] : null;

        /// <summary>Where the first tower on the field stands (the tutorial points at it); null without one.</summary>
        public Vector3? FirstTowerPosition
        {
            get
            {
                if (_built == null) return null;
                foreach (var t in _built) if (t != null) return t.transform.position;
                return null;
            }
        }

        /// <summary>The first slot without a tower (the tutorial points at it); null when all are taken.</summary>
        public Vector3? FirstFreeSlotPosition
        {
            get
            {
                if (_built == null) return null;
                for (int i = 0; i < _built.Length; i++) if (_built[i] == null && !_ruined[i]) return SlotPosition(i);
                return null;
            }
        }

        /// <summary>A slot with a tunnel through it and no mine on it.</summary>
        public bool HasFreeMineSpot
        {
            get
            {
                if (mine == null || _ruined == null) return false;
                for (int i = 0; i < _ruined.Length; i++) if (_tunnelled[i] && _mines[i] == null) return true;
                return false;
            }
        }

        /// <summary>So many mines the crystals are enough for.</summary>
        public int MinesToAfford => economy.Gold / Mathf.Max(1, MineCost);

        bool CountsMines => level.Data != null && level.Data.CountsMines;
        /// <summary>For the HUD: instead of the crystals on a level that counts mines; null elsewhere.</summary>
        public Sprite MinePicture => CountsMines && mine != null ? MineUnit.Frames(mine, art)?[0] : null;

        int MineCost => CountsMines ? 1 : Mathf.RoundToInt(mine.cost * Mathf.Max(0f, 1f - LevelPerks.Sum(PerkEffect.MineDiscount, null)));

        /// <summary>The tower on a slot; null without one.</summary>
        public TowerUnit TowerAt(int slot) => _built != null && slot >= 0 && slot < _built.Length ? _built[slot] : null;

        /// <summary>The slot the boss breaks next: the nearest one with a tower; -1 = none near. `taken`: slots to leave out.</summary>
        public int SlotToSmash(Vector3 from, float reach, System.Predicate<int> taken = null)
        {
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; _built != null && i < _built.Length; i++)
            {
                float d = Vector2.Distance(SlotPosition(i), from);
                if (_built[i] == null || d > reach || d >= bestDistance || (taken != null && taken(i))) continue;
                best = i;
                bestDistance = d;
            }
            return best;
        }

        public int SlotCount => slotMapPoints != null ? slotMapPoints.Length : 0;

        void Awake()
        {
            _towerRoot = new GameObject("Towers").transform;
            _towerRoot.SetParent(transform, false);
            _effectRoot = new GameObject("Effects").transform;
            _effectRoot.SetParent(transform, false);
        }

        void OnEnable()
        {
            if (level != null)
            {
                level.LevelBegun += OnLevelBegun;
                level.LevelClosed += ClearTowers;
            }
            if (path != null) path.LayoutChanged += Relayout;
        }

        void OnDisable()
        {
            if (level != null)
            {
                level.LevelBegun -= OnLevelBegun;
                level.LevelClosed -= ClearTowers;
            }
            if (path != null) path.LayoutChanged -= Relayout;
        }

        void Start()
        {
            if (_slotViews == null) RebuildSlots();
            _rangePreview = art.NewShape("RangePreview", art.Ring, transform, Vector3.zero, 1f, new Color(1f, 1f, 1f, 0.7f), 2);
            _rangePreview.gameObject.SetActive(false);
        }

        /// <summary>Top of what stands on a slot, in tiles above its center (for signs over it).</summary>
        public float SlotTop(int slot) =>
            _built != null && slot < _built.Length && _built[slot] != null ? _built[slot].Data.tapTop : 0.5f;

        public Vector3 SlotPosition(int slot) => path.MapToWorld(slotMapPoints[slot]);

        void Update()
        {
            if (_selected >= 0 && (level.IsOver || Time.timeScale == 0f))
                CloseMenu();
            ShowMineMarks();
            ShowCraters();

            if (!TapInput.Began(out Vector2 screen)) return;
            if (Time.timeScale == 0f || level.IsOver || level.State == LevelState.Waiting) return;

            if (IsOverUi(screen)) return; // the menu, pause or start buttons handle this tap

            int slot = SlotAt(screen);
            if (slot >= 0 && _ruined[slot] && (mine == null || !_tunnelled[slot] || InCrater(slot))) slot = -1;
            if (slot >= 0 && slot != _selected) OpenMenu(slot);
            else
            {
                CloseMenu();
                if (slot < 0) ShowTapCross(screen);
            }
        }

        /// <summary>The "nothing here" cross where the player tapped.</summary>
        void ShowTapCross(Vector2 screen)
        {
            if (tapCrossSheet == null || worldCamera == null || tapCrossFrames == null || tapCrossFrames.Length == 0) return;
            if (_tapCross == null)
            {
                var frames = art.Frames(tapCrossSheet, tapCrossFrameSize, tapCrossFrameSize, new Vector2(0.5f, 0.5f), tapCrossPixelsPerTile);
                _tapCross = new Sprite[tapCrossFrames.Length];
                for (int i = 0; i < tapCrossFrames.Length; i++)
                    _tapCross[i] = frames[Mathf.Clamp(tapCrossFrames[i], 0, frames.Length - 1)];
            }
            Vector3 at = worldCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -worldCamera.transform.position.z));
            at.z = 0f;
            art.PlayOnce(_tapCross, 0, _tapCross.Length, tapCrossFps, at, tapCrossScale, false, 45, _effectRoot);
        }

        void BuildOn(int slot, TowerData tower)
        {
            if (_built[slot] != null || _ruined[slot] || tower == null) return;
            if (!economy.TrySpend(tower.cost)) return;

            _built[slot] = TowerUnit.Build(tower, slot, SlotPosition(slot), _towerRoot, enemies, art, _effectRoot, pool);
            _slotViews[slot].gameObject.SetActive(false);
            GameSounds.Build();
            CloseMenu();
        }

        void Upgrade(TowerUnit tower)
        {
            int cost = tower.UpgradeCost;
            if (!tower.CanUpgrade || !economy.TrySpend(cost)) return;
            tower.Upgrade(cost);
            GameSounds.Upgrade();
            CloseMenu();
        }

        void Sell(TowerUnit tower)
        {
            int slot = tower.SlotIndex;
            economy.Add(tower.SellValue);
            GameSounds.Sell();
            Destroy(tower.gameObject);
            _built[slot] = null;
            _slotViews[slot].gameObject.SetActive(true);
            if (_selected == slot) CloseMenu();
        }

        void PutMine(int slot)
        {
            int cost = MineCost;
            if (!_tunnelled[slot] || _mines[slot] != null || InCrater(slot) || !economy.TrySpend(cost)) return;
            _mines[slot] = MineUnit.Put(mine, slot, cost, SlotPosition(slot), OnlyMines ? 0f : path.Ground.DistanceFrom(SlotPosition(slot)),
                _towerRoot, enemies, art, ForgetMine);
            GameSounds.Build();
            CloseMenu();
        }

        /// <summary>It went off.</summary>
        void ForgetMine(MineUnit unit)
        {
            if (_selected == unit.SlotIndex) CloseMenu();
            _mines[unit.SlotIndex] = null;
            if (CountsMines)
            {
                economy.Add(1);
                _restUntil[unit.SlotIndex] = level.CurrentWave + level.Data.restWaves + 1;
                _blastOf[unit.SlotIndex] = unit.Blast;
                AddCrater(unit);
                return;
            }
            float seconds = level.Data != null ? level.Data.craterSeconds : 0f;
            if (seconds <= 0f) return;
            _craterUntil[unit.SlotIndex] = Time.time + seconds;
            AddCrater(unit);
        }

        void AddCrater(MineUnit unit)
        {
            int slot = unit.SlotIndex;
            if (_craters[slot] != null) Destroy(_craters[slot].gameObject);
            var frames = CraterFrames;
            _craters[slot] = art.NewShape("Crater", frames != null ? frames[0] : art.Circle, _towerRoot, unit.transform.position, 1f,
                frames != null ? Color.white : CraterColor, 1);
            _craterFrame[slot] = 0f;
        }

        Sprite[] CraterFrames => mine.craterSheet == null ? null
            : art.Frames(mine.craterSheet, mine.craterSheet.height, mine.craterSheet.height, new Vector2(0.5f, 0.5f), mine.pixelsPerTile);

        static readonly Color CraterColor = new(0.12f, 0.1f, 0.1f, 0.85f);
        const float CraterSize = 0.9f;
        float[] _craterUntil; // no new mine there before this time (LevelData.craterSeconds)
        int[] _restUntil; // the same in waves (LevelData.restWaves): the first one it is free for again
        int[] _blastOf; // the last mine that went off there
        SpriteRenderer[] _craters;
        float[] _craterFrame; // the drawn frame

        /// <summary>The wave that is running, or the next one between them.</summary>
        int WaveNow => level.CurrentWave + (level.State == LevelState.Build ? 1 : 0);

        /// <summary>Some mines leave their place open; a Blast Cube set off by one may add to its enemies later.</summary>
        bool Rests(int slot) => WaveNow < _restUntil[slot] && !level.LeavesPlaceOpen(_blastOf[slot]);

        bool InCrater(int slot) => CountsMines ? Rests(slot) : Time.time < _craterUntil[slot];

        /// <summary>The crater closes as the time runs out.</summary>
        void ShowCraters()
        {
            for (int i = 0; _craters != null && i < _craters.Length; i++)
            {
                if (_craters[i] == null) continue;
                float left = (_craterUntil[i] - Time.time) / Mathf.Max(0.01f, level.Data != null ? level.Data.craterSeconds : 0f);
                if (CountsMines) left = InCrater(i) ? 1f : 0f;
                var frames = CraterFrames;
                if (frames != null)
                {
                    // Whole as long as the place is closed; it dissolves when it is free again.
                    if (left <= 0f) _craterFrame[i] += mine.craterFps * Time.deltaTime;
                    if (_craterFrame[i] >= frames.Length) Destroy(_craters[i].gameObject);
                    else _craters[i].sprite = frames[Mathf.FloorToInt(_craterFrame[i])];
                    continue;
                }
                if (left <= 0f) Destroy(_craters[i].gameObject);
                else _craters[i].transform.localScale = Vector3.one * (CraterSize * Mathf.Lerp(0.3f, 1f, left));
            }
        }

        int Refund(int slot) => CountsMines ? _mines[slot].Spent : _mines[slot].Spent / 2;

        void SellMine(int slot)
        {
            if (_mines[slot] == null) return;
            economy.Add(Refund(slot));
            GameSounds.Sell();
            Destroy(_mines[slot].gameObject);
            _mines[slot] = null;
            CloseMenu();
        }

        /// <summary>A pulsing ring on every slot in a tunnel that has no mine: something can still be done there.</summary>
        void ShowMineMarks()
        {
            if (_mineMarks == null) return;
            bool playing = level.State == LevelState.Build || level.State == LevelState.Wave;
            for (int i = 0; i < _mineMarks.Length; i++)
            {
                bool show = playing && mine != null && _tunnelled[i] && _mines[i] == null && !InCrater(i) && _craters[i] == null;
                if (show && _mineMarks[i] == null)
                    _mineMarks[i] = art.NewShape("MineMark", art.Ring, transform, SlotPosition(i), 1f, Color.white, 2);
                if (_mineMarks[i] == null) continue;
                _mineMarks[i].enabled = show;
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
                // Darker and stronger on the light ground of the level with several roads.
                _mineMarks[i].color = OnlyMines ? new Color(1f, 0.42f, 0.05f, 0.65f + 0.35f * pulse) : new Color(1f, 0.6f, 0.2f, 0.35f + 0.5f * pulse);
                _mineMarks[i].transform.localScale = Vector3.one * (0.6f + 0.1f * pulse);
            }
        }

        /// <summary>
        /// A tunnel went through this slot or the boss broke it: its tower is sold (returns the crystals paid back,
        /// 0 without one) and no tower can stand there until the next attempt. After the boss the
        /// `broken` picture takes the slot's place and nothing can be put there; after a tunnel the slot is gone and a
        /// mine can be put there.
        /// </summary>
        public int RuinSlot(int slot, Sprite broken, bool tunnel)
        {
            if (_built == null || slot < 0 || slot >= _built.Length) return 0;
            if (_ruined[slot])
            {
                // Broken by the boss before, now a tunnel goes through: nothing is left of it.
                if (!tunnel) return 0;
                _slotViews[slot].gameObject.SetActive(false);
                _tunnelled[slot] = true;
                return 0;
            }
            if (_selected == slot) CloseMenu();
            int refund = 0;
            if (_built[slot] != null)
            {
                refund = _built[slot].SellValue;
                Sell(_built[slot]);
            }
            _ruined[slot] = true;
            _tunnelled[slot] = tunnel;
            var view = _slotViews[slot];
            view.gameObject.SetActive(!tunnel);
            if (tunnel) return refund;
            view.enabled = false;
            foreach (Transform part in view.transform) part.gameObject.SetActive(false);
            art.NewShape("Wreck", broken, view.transform, SlotPosition(slot) + Vector3.back * 0.05f, 1f, Color.white, 1);
            return refund;
        }

        /// <summary>
        /// Range circle on the selected slot: `range` while hovering a menu button,
        /// otherwise (0) the selected tower's own range, or nothing on an empty slot.
        /// </summary>
        void PreviewRange(float range)
        {
            if (_rangePreview == null) return;
            if (range <= 0f && _selected >= 0 && _built[_selected] != null) range = _built[_selected].Range;
            bool show = range > 0f && _selected >= 0;
            _rangePreview.gameObject.SetActive(show);
            if (!show) return;
            _rangePreview.transform.position = SlotPosition(_selected);
            // A pixel circle drawn for this radius (sharp at any range), not a small ring stretched.
            _rangePreview.sprite = art.PixelRing(range);
            _rangePreview.transform.localScale = Vector3.one;
        }

        void OpenMenu(int slot)
        {
            CloseMenu();
            GameSounds.Click();
            _selected = slot;
            var tower = _built[slot];
            if (tower == null) ShowSlotSelected(slot, true);

            var items = _ruined[slot] ? MineItems(slot) : tower == null ? BuildItems(slot) : TowerItems(tower);
            // One tile on screen, so the ring around the slot matches it at any zoom.
            Vector3 center = worldCamera.WorldToScreenPoint(SlotPosition(slot));
            float tile = Mathf.Abs(worldCamera.WorldToScreenPoint(SlotPosition(slot) + Vector3.right).x - center.x);
            menu.Open(center, items, PreviewRange, tile);
            PreviewRange(0f);
        }

        List<RadialItem> BuildItems(int slot)
        {
            var items = new List<RadialItem>();
            foreach (var t in towers)
            {
                if (t == null) continue;
                var tower = t;
                items.Add(new RadialItem
                {
                    Label = tower.displayName,
                    Sub = () => $"{tower.cost}",
                    Color = tower.color,
                    Frame = tower.menuFrame,
                    Emblem = tower.menuEmblem,
                    CanUse = () => economy.CanAfford(tower.cost),
                    Use = () => BuildOn(slot, tower),
                    PreviewRange = tower.range,
                });
            }
            return items;
        }

        /// <summary>On a slot in a tunnel: put a mine, or sell the one lying there.</summary>
        List<RadialItem> MineItems(int slot)
        {
            if (_mines[slot] != null)
                return new List<RadialItem>
                {
                    new()
                    {
                        Label = CountsMines ? "Take back" : "Sell",
                        Sub = () => _mines[slot] != null ? $"+{Refund(slot)}" : "",
                        Color = new Color(0.94f, 0.33f, 0.31f),
                        Frame = menu.SellFrame,
                        Use = () => SellMine(slot),
                    },
                };
            return new List<RadialItem>
            {
                new()
                {
                    Label = mine.displayName,
                    Sub = () => CountsMines ? "" : $"{MineCost}",
                    Color = mine.menuColor,
                    Picture = MenuButton(mine, 0) ?? MineUnit.Frames(mine, art)?[0],
                    GreyPicture = MenuButton(mine, 1),
                    CanUse = () => economy.CanAfford(MineCost),
                    Use = () => PutMine(slot),
                    PreviewRange = mine.radius,
                },
            };
        }

        Sprite MenuButton(MineData mine, int frame)
        {
            var sheet = mine.menuButton;
            if (sheet == null) return null;
            var frames = art.Frames(sheet, sheet.height, sheet.height, new Vector2(0.5f, 0.5f), sheet.height);
            return frame < frames.Length ? frames[frame] : null;
        }

        List<RadialItem> TowerItems(TowerUnit tower)
        {
            int slot = tower.SlotIndex;
            return new List<RadialItem>
            {
                new()
                {
                    Label = tower.CanUpgrade ? "Upgrade" : "Max",
                    Sub = () => tower.CanUpgrade ? $"{tower.UpgradeCost}" : "",
                    Color = new Color(0.4f, 0.73f, 0.42f),
                    Frame = menu.UpgradeFrame,
                    CanUse = () => tower.CanUpgrade && economy.CanAfford(tower.UpgradeCost),
                    Use = () => Upgrade(tower),
                    PreviewRange = tower.CanUpgrade ? tower.RangeAt(tower.Level + 1) : 0f,
                },
                new()
                {
                    Label = "Sell",
                    Sub = () => $"+{tower.SellValue}",
                    Color = new Color(0.94f, 0.33f, 0.31f),
                    Frame = menu.SellFrame,
                    Use = () => Sell(tower),
                },
                new()
                {
                    Label = "Target",
                    Sub = () => tower.Mode.ToString(),
                    Color = new Color(0.56f, 0.79f, 0.98f),
                    Frame = menu.TargetFrame,
                    Use = () => { GameSounds.Click(); tower.CycleMode(); }, // the menu stays open; the label updates by itself
                },
            };
        }

        void CloseMenu()
        {
            if (_selected >= 0 && _slotViews[_selected] != null) ShowSlotSelected(_selected, false);
            _selected = -1;
            PreviewRange(0f);
            menu.Close();
        }

        /// <summary>The screen turned or the level's points were edited: move slots and towers.</summary>
        void Relayout()
        {
            CloseMenu();
            if (_slotViews == null) return;
            if (_slotViews.Length != slotMapPoints.Length)
            {
                Debug.LogWarning($"[{TowerdefenceGame.Id}] the number of slots changed; stop and start Play to apply it", this);
                return;
            }
            for (int i = 0; i < _slotViews.Length; i++)
            {
                _slotViews[i].transform.position = SlotPosition(i);
                if (_built[i] != null) _built[i].transform.position = SlotPosition(i);
                if (_mines[i] != null) _mines[i].transform.position = SlotPosition(i);
                if (_mineMarks[i] != null) _mineMarks[i].transform.position = SlotPosition(i);
                if (_craters[i] != null) _craters[i].transform.position = SlotPosition(i);
            }
        }

        bool OnlyMines => level.Data != null && level.Data.HasWays;

        /// <summary>A level without towers: every slot is a place for a mine from the start.</summary>
        void OpenForMines()
        {
            if (!OnlyMines || mine == null) return;
            for (int i = 0; i < _slotViews.Length; i++)
            {
                _ruined[i] = _tunnelled[i] = true;
                _slotViews[i].gameObject.SetActive(false);
            }
        }

        // A new attempt, maybe on another level: empty field, slots of the current level.
        void OnLevelBegun()
        {
            ClearTowers();
            RebuildSlots();
            OpenForMines();
        }

        /// <summary>Creates one grey square per slot of the current level (levels differ in count and place).</summary>
        /// <summary>Selected look: the slot's drawn selected foundation, or a yellow tint.</summary>
        void ShowSlotSelected(int slot, bool selected)
        {
            if (_ruined[slot]) return; // it has its own look
            var view = _slotViews[slot];
            var look = _slotLookOf != null ? _slotLookOf[slot] : null;
            if (look != null)
            {
                view.sprite = selected && look.selected != null ? look.selected : look.normal;
                view.color = selected && look.selected == null ? SlotSelectedColor : Color.white;
            }
            else view.color = selected ? SlotSelectedColor : SlotColor;
        }

        /// <summary>A look per slot, picked at random with the weights but the same every time for a level.</summary>
        SlotLook[] PickSlotLooks(int count)
        {
            var usable = new List<SlotLook>();
            float total = 0f;
            if (slotLooks != null)
                foreach (var l in slotLooks)
                    if (l != null && l.normal != null && l.weight > 0f) { usable.Add(l); total += l.weight; }
            if (usable.Count == 0) return null;

            int seed = 23;
            if (level.Data != null) foreach (char c in level.Data.name) seed = seed * 31 + c;
            var random = new System.Random(seed);
            var result = new SlotLook[count];
            for (int i = 0; i < count; i++)
            {
                double pick = random.NextDouble() * total;
                foreach (var l in usable)
                {
                    result[i] = l;
                    pick -= l.weight;
                    if (pick <= 0) break;
                }
            }
            return result;
        }

        void RebuildSlots()
        {
            if (_slotViews != null)
                foreach (var view in _slotViews)
                    if (view != null) Destroy(view.gameObject);

            _built = new TowerUnit[slotMapPoints.Length];
            _ruined = new bool[slotMapPoints.Length];
            _tunnelled = new bool[slotMapPoints.Length];
            _mines = new MineUnit[slotMapPoints.Length];
            _craterUntil = new float[slotMapPoints.Length];
            _restUntil = new int[slotMapPoints.Length];
            _blastOf = new int[slotMapPoints.Length];
            _craters = new SpriteRenderer[slotMapPoints.Length];
            _craterFrame = new float[slotMapPoints.Length];
            if (_mineMarks != null)
                foreach (var mark in _mineMarks) if (mark != null) Destroy(mark.gameObject);
            _mineMarks = new SpriteRenderer[slotMapPoints.Length];
            _slotLookOf = PickSlotLooks(slotMapPoints.Length);
            _slotViews = new SpriteRenderer[slotMapPoints.Length];
            for (int i = 0; i < slotMapPoints.Length; i++)
            {
                if (_slotLookOf != null)
                {
                    // Drawn foundation: exactly one tile, like the grass under it.
                    _slotViews[i] = art.NewShape($"Slot {i + 1}", _slotLookOf[i].normal, transform, SlotPosition(i), 1f, Color.white, 1);
                    continue;
                }
                _slotViews[i] = art.NewShape($"Slot {i + 1}", art.Square, transform, SlotPosition(i), 0.78f, SlotColor, 1);
                var inside = art.NewShape("Inside", art.Square, _slotViews[i].transform, SlotPosition(i), 1f, SlotInside, 2);
                inside.transform.localScale = Vector3.one * 0.8f;
            }
        }

        void ClearTowers()
        {
            CloseMenu();
            if (_built == null) return;
            for (int i = 0; i < _built.Length; i++)
            {
                if (_built[i] != null) Destroy(_built[i].gameObject);
                _built[i] = null;
                if (_mines[i] != null) Destroy(_mines[i].gameObject);
                _mines[i] = null;
                _craterUntil[i] = 0f;
                _restUntil[i] = 0;
                if (_craters[i] != null) Destroy(_craters[i].gameObject);
                _ruined[i] = false;
                _tunnelled[i] = false;
                var wreck = _slotViews[i].transform.Find("Wreck");
                if (wreck != null) Destroy(wreck.gameObject);
                _slotViews[i].enabled = true;
                foreach (Transform part in _slotViews[i].transform) part.gameObject.SetActive(true);
                ShowSlotSelected(i, false);
                _slotViews[i].gameObject.SetActive(true);
            }
            foreach (Transform fx in _effectRoot) Destroy(fx.gameObject);
        }

        int SlotAt(Vector2 screen)
        {
            Vector3 world = worldCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -worldCamera.transform.position.z));
            for (int i = 0; i < slotMapPoints.Length; i++)
            {
                Vector3 d = world - SlotPosition(i);
                if (Mathf.Abs(d.x) <= TapHalfSize && Mathf.Abs(d.y) <= TapHalfSize) return i;
            }
            // No slot right there: maybe the upper part of a tower that is taller than its slot.
            for (int i = 0; i < _built.Length; i++)
            {
                if (_built[i] == null) continue;
                Vector3 d = world - SlotPosition(i);
                if (Mathf.Abs(d.x) <= TapHalfSize && d.y > 0f && d.y <= _built[i].Data.tapTop) return i;
            }
            return -1;
        }

        /// <summary>True when a UI element (HUD, build menu) is under this screen point. Works for mouse and touch.</summary>
        bool IsOverUi(Vector2 screen)
        {
            var events = EventSystem.current;
            if (events == null) return false;
            _uiHits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = screen }, _uiHits);
            return _uiHits.Count > 0;
        }
    }
}
