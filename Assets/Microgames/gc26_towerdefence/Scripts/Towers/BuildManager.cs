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
                foreach (var t in _built) if (t == null) return true;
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
                for (int i = 0; i < _built.Length; i++) if (_built[i] == null) return SlotPosition(i);
                return null;
            }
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

        public Vector3 SlotPosition(int slot) => path.MapToWorld(slotMapPoints[slot]);

        void Update()
        {
            if (_selected >= 0 && (level.IsOver || Time.timeScale == 0f))
                CloseMenu();

            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame) return;
            if (Time.timeScale == 0f || level.IsOver || level.State == LevelState.Waiting) return;

            Vector2 screen = pointer.position.ReadValue();
            if (IsOverUi(screen)) return; // the menu, pause or start buttons handle this tap

            int slot = SlotAt(screen);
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
            if (_built[slot] != null || tower == null) return;
            if (!economy.TrySpend(tower.cost)) return;

            _built[slot] = TowerUnit.Build(tower, slot, SlotPosition(slot), _towerRoot, enemies, art, _effectRoot, pool);
            _slotViews[slot].gameObject.SetActive(false);
            CloseMenu();
        }

        void Upgrade(TowerUnit tower)
        {
            int cost = tower.UpgradeCost;
            if (!tower.CanUpgrade || !economy.TrySpend(cost)) return;
            tower.Upgrade(cost);
            CloseMenu();
        }

        void Sell(TowerUnit tower)
        {
            int slot = tower.SlotIndex;
            economy.Add(tower.SellValue);
            Destroy(tower.gameObject);
            _built[slot] = null;
            _slotViews[slot].gameObject.SetActive(true);
            CloseMenu();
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
            _selected = slot;
            var tower = _built[slot];
            if (tower == null) ShowSlotSelected(slot, true);

            var items = tower == null ? BuildItems(slot) : TowerItems(tower);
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
                    Use = tower.CycleMode, // the menu stays open; the label updates by itself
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
            }
        }

        // A new attempt, maybe on another level: empty field, slots of the current level.
        void OnLevelBegun()
        {
            ClearTowers();
            RebuildSlots();
        }

        /// <summary>Creates one grey square per slot of the current level (levels differ in count and place).</summary>
        /// <summary>Selected look: the slot's drawn selected foundation, or a yellow tint.</summary>
        void ShowSlotSelected(int slot, bool selected)
        {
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
