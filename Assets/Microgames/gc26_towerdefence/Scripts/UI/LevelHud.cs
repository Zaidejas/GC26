using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace GC26.Towerdefence
{
    /// <summary>
    /// First version of the HUD, laid out like the prototype:
    /// gold and lives top left, wave X/10 top center, pause top right,
    /// a "start wave" play button bottom right,
    /// and a result screen when the level ends: Victory or Defeat, plus Restart / Main menu.
    /// Pause opens a small menu: Resume, Restart level, Settings, Help (How to play), Exit (with "Are you sure?").
    /// Next to pause, a 1x/2x speed toggle.
    /// Keys: Esc pauses / resumes, Space starts the next wave. A hint line at the bottom says what to do next.
    /// Built from code with plain uGUI: works with touches (Input System) and stays inside the safe area.
    /// Final look and icons come later (W5-W6).
    /// </summary>
    public class LevelHud : MonoBehaviour
    {
        [SerializeField] TowerdefenceGame game;
        [SerializeField] LevelFlow level;
        [SerializeField] EconomyManager economy;

        [Header("Forecast above the GO button (optional)")]
        [Tooltip("Running arrows before the icons of what the next wave brings (Art/Own/16px/Wave_Arrows, 24x16 frames).")]
        [SerializeField] Texture2D forecastArrows;
        [SerializeField, Min(0.1f)] float forecastFps = 12f;
        [Tooltip("The handbook's 16 px icons (Art/Own/16px/Handbook_Icons): the Bonuses one marks a wave with bonus cards after it.")]
        [SerializeField] Texture2D forecastIcons;
        [Tooltip("Signs of the forecast, 16 px frames (Art/Own/16px/Forecast_Icons): an enemy never met, a Driller, a boss.")]
        [SerializeField] Texture2D forecastSigns;

        [Header("Panels (optional; replace the dark boxes)")]
        [Tooltip("Plain panel with a 1-pixel frame (e.g. Art/Own/32px/Panel_Plain): stretched, frame kept. " +
                 "Used for the crystals/lives bar and the wave counter.")]
        [SerializeField] Texture2D hudPanel;
        [SerializeField, Min(1)] int panelFrameSize = 24;
        [Tooltip("Screen units per pixel of the drawing (icons use 3: 32 px drawn at 96).")]
        [SerializeField, Min(1f)] float panelPixelScale = 6f;

        [Header("Buttons (optional; replace the plain grey and green buttons)")]
        [Tooltip("Own button frames (Art/Own/32px/UI_Buttons, see UiSkin): pause, 1x / 2x, and the grey and green " +
                 "frames behind text buttons and the hint.")]
        [SerializeField] Texture2D buttonSheet;
        [Tooltip("Screen units per pixel for the pause and speed buttons (32 px drawn at 128).")]
        [SerializeField, Min(1)] int iconButtonScale = 4;
        [Tooltip("Screen units per pixel of the frame of text buttons and the hint (how thick the black line is).")]
        [SerializeField, Min(1)] int textButtonScale = 5;

        [Header("Start wave button (optional; replaces the green button)")]
        [Tooltip("Button frames side by side, square (e.g. Art/Own/32px/Button_Go). They blink while the wave can be started.")]
        [SerializeField] Texture2D startButtonSheet;
        [SerializeField, Min(1)] int startButtonFrameSize = 31;
        [SerializeField, Min(0.1f)] float startButtonFps = 1f;
        [Tooltip("Screen units per pixel of the drawing.")]
        [SerializeField, Min(1f)] float startButtonPixelScale = 6f;

        [Header("Hourglass (optional; above the pause menu)")]
        [Tooltip("Hourglass frames side by side, square (e.g. Art/Own/32px/Icon_Hourglass).")]
        [SerializeField] Texture2D hourglassIcon;
        [SerializeField, Min(1)] int hourglassFrameSize = 24;
        [Tooltip("Upright frames in the order the sand runs down: full top ... all at the bottom. " +
                 "The sand runs through them, then the code turns the glass over.")]
        [SerializeField] int[] hourglassSandFrames = { 0, 1, 2, 3, 4, 5, 6 };
        [Tooltip("Seconds from one turn of the glass to the next.")]
        [SerializeField, Min(0.2f)] float hourglassSeconds = 2f;
        [Tooltip("Part of that time spent turning the glass over (the rest is the sand running).")]
        [SerializeField, Range(0.1f, 0.9f)] float hourglassFlipShare = 0.2f;
        [SerializeField, Min(8f)] float hourglassSize = 192f;

        [Header("Crystals icon (optional; replaces the word Crystals)")]
        [Tooltip("Icon frames side by side, square (e.g. Art/Own/32px/Icon_Crystals): a shining crystal, then a crate from empty to full.")]
        [SerializeField] Texture2D crystalsIcon;
        [SerializeField, Min(1)] int crystalsIconFrameSize = 32;
        [Tooltip("Shining crystal next to the bonus popup: first frame and frame count.")]
        [SerializeField] Vector2Int crystalsShineFrames = new(0, 3);
        [SerializeField, Min(0.1f)] float crystalsShineFps = 1.5f;
        [Tooltip("Crate frames: empty, a few, more, full. The crate fills with how many of the level's towers you can buy.")]
        [SerializeField] Vector2Int crystalsCrateFrames = new(3, 4);
        [Tooltip("A killed enemy drops a crystal: it pops up, then flies into the crate (seconds of game time).")]
        [SerializeField, Min(0f)] float crystalDropPopSeconds = 0.3f;
        [SerializeField, Min(0.05f)] float crystalDropFlySeconds = 0.55f;
        [SerializeField, Min(8f)] float crystalDropSize = 56f;
        [Tooltip("An enemy that gives at least this many crystals drops a small pile instead of one crystal.")]
        [SerializeField, Min(2)] int crystalPileFrom = 2;
        [SerializeField, Min(1)] int crystalPileCount = 3;

        [Header("Lives icon (optional; replaces the word Lives)")]
        [Tooltip("Icon frames side by side, square (e.g. Art/Own/32px/Icon_Lives).")]
        [SerializeField] Texture2D livesIcon;
        [SerializeField, Min(1)] int livesIconFrameSize = 32;
        [Tooltip("Speed of the calm loop.")]
        [SerializeField, Min(0.1f)] float livesIconFps = 1.5f;
        [Tooltip("Calm loop: first frame and frame count.")]
        [SerializeField] Vector2Int livesIdleFrames = new(0, 4);
        [Tooltip("Frames for lives lost in the current wave: small (\"!\"), medium (\"!!\"), big (\"!!!\").")]
        [SerializeField] int livesSmallDamageFrame = 4;
        [SerializeField] int livesMediumDamageFrame = 5;
        [SerializeField] int livesBigDamageFrame = 6;
        [Tooltip("Lives lost in one wave from which the reaction is medium, and big.")]
        [SerializeField, Min(1)] int livesMediumDamageFrom = 3;
        [SerializeField, Min(1)] int livesBigDamageFrom = 6;
        [Tooltip("Sweat drop: an enemy died this close to the base (tiles left on its way).")]
        [SerializeField] int livesCloseCallFrame = 7;
        [SerializeField, Min(0f)] float livesCloseCallTiles = 2f;
        [Tooltip("Anger: an enemy got in while no tower was built yet, though the player had gold for one and a free slot.")]
        [SerializeField] int livesAngryFrame = 8;
        [Tooltip("How long a reaction stays before the calm loop returns (seconds).")]
        [SerializeField, Min(0.1f)] float livesReactionSeconds = 2.5f;
        [Tooltip("Shown when the level is lost. -1 = none.")]
        [SerializeField] int livesDefeatFrame = 9;

        static readonly Color PanelColor = new(0f, 0f, 0f, 0.55f);
        static readonly Color Gold = new(1f, 0.84f, 0.31f);
        static readonly Color Crystal = new(0.35f, 0.92f, 0.95f);
        static readonly Color Heart = new(1f, 0.55f, 0.55f);
        static readonly Color Green = new(0.22f, 0.55f, 0.24f);
        static readonly Color Grey = new(0.35f, 0.35f, 0.38f);

        CanvasScaler _scaler;
        Canvas _canvas;
        RectTransform _safeArea;
        Rect _appliedSafeArea;
        Vector2Int _appliedScreen;

        TMP_Text _gold;
        Sprite[] _crystalFrames;
        // Panel art, set in BuildUi (Panel() is static).
        static Sprite _plainPanel; // stretched, 1-pixel frame kept
        Image _crateImage;   // HUD: crate that fills with the crystals you have
        Image _bonusCrystal; // shining crystal left of the bonus popup
        RectTransform _dropLayer; // flying crystals from killed enemies
        struct CrystalDrop { public Image image; public Vector2 from; public Vector2 lift; public float age; public bool live; }
        readonly List<CrystalDrop> _drops = new();
        TMP_Text _lives;
        TMP_Text _wave;
        WaveForecast _forecast;
        RectTransform _wavePanel;
        GameObject _resultScreen;
        TMP_Text _resultTitle;
        TMP_Text _resultText;
        Button _startButton;
        Image _startImage;
        Sprite[] _startFrames;
        Image _hourglass;
        float _pausedAt;
        Sprite[] _hourglassFrames;
        GameObject _pauseMenu;
        GameObject _confirmExit;
        TMP_Text _confirmTitle;
        UnityEngine.Events.UnityAction _confirmed; // what Yes does
        TMP_Text _bonus;
        float _goldPunch;
        float _cratePunch;
        float _livesPunch;
        Image _livesImage;
        Sprite[] _livesFrames;
        int _livesReactionFrame = -1;  // the face shown for a moment after an event, -1 = calm
        float _livesReactionUntil;
        int _waveLivesLost;            // lives lost in the current wave
        BuildManager _build;           // to know if a free slot exists (found on first use)
        int _lastGold = -1;
        int _lastLives = -1;
        float _bonusUntil;

        readonly System.Collections.Generic.List<Object> _owned = new();
        bool _paused;
        float _speed = 1f;
        TMP_Text _speedLabel;
        Image _speedImage;
        GameObject _speedButton;
        TMP_Text _hint;
        RectTransform _hintBox;
        string _hintShown;
        float _hintWidth;
        static Texture2D _sheet;
        static int _textScale = 5;
        SettingsView _settings;
        HandbookView _handbook;
        Button _helpButton;
        bool _helpDrawn;
        MainMenuView _mainMenu;

        public bool IsPaused => _paused;

        /// <summary>For How to play: the start button, the shining crystals, the beating heart. Null without the sheets.</summary>
        public Sprite[] GoPicture => _startFrames;
        public Sprite[] CrystalsPicture => Part(_crystalFrames, crystalsShineFrames);
        public Sprite[] LivesPicture => Part(_livesFrames, livesIdleFrames);

        static Sprite[] Part(Sprite[] frames, Vector2Int firstAndCount)
        {
            if (frames == null || firstAndCount.y <= 0 || firstAndCount.x + firstAndCount.y > frames.Length) return null;
            var part = new Sprite[firstAndCount.y];
            System.Array.Copy(frames, firstAndCount.x, part, 0, part.Length);
            return part;
        }

        /// <summary>The crystals and lives panel, and the start wave button (the tutorial points at them).</summary>
        public RectTransform StatsRect { get; private set; }
        public RectTransform StartButtonRect => _startButton != null ? (RectTransform)_startButton.transform : null;
        /// <summary>The tutorial has its own texts: no hint line meanwhile.</summary>
        public bool HideHints { get; set; }
        /// <summary>The tutorial shows the HUD part by part, when it gets to each. Pause is always there.</summary>
        public bool ShowStats { get; set; } = true;
        /// <summary>The wave counter and the start button.</summary>
        public bool ShowWave { get; set; } = true;
        public bool ShowSpeed { get; set; } = true;

        void Start()
        {
            if (level == null || economy == null)
            {
                Debug.LogError($"[{TowerdefenceGame.Id}] LevelHud: assign Level and Economy", this);
                enabled = false;
                return;
            }
            EnsureEventSystem();
            BuildUi();
            level.BonusPaid += ShowBonus;
            level.WaveStarted += OnWaveStartedForIcon;
            level.EnemyLeaked += OnEnemyLeakedForIcon;
            level.EnemyKilled += OnEnemyKilledForIcon;
        }

        void ShowBonus(string reason, int gold)
        {
            if (_bonus == null) return;
            _bonus.text = $"+{gold}  <size=75%>{reason}</size>";
            _bonus.alpha = 1f;
            _bonusUntil = Time.unscaledTime + 2f;
        }

        void OnDisable()
        {
            // Rule 6: never leave the shell paused or sped up (SettingsView restores the orientation).
            Time.timeScale = 1f;
            _paused = false;
        }

        void OnDestroy()
        {
            if (level != null)
            {
                level.BonusPaid -= ShowBonus;
                level.WaveStarted -= OnWaveStartedForIcon;
                level.EnemyLeaked -= OnEnemyLeakedForIcon;
                level.EnemyKilled -= OnEnemyKilledForIcon;
            }
            foreach (var o in _owned)
                if (o != null) Destroy(o);
        }

        void Update()
        {
            if (_gold == null) return;

            // Hidden while the main menu is up (no level running).
            bool inLevel = level.State != LevelState.Waiting;
            if (_canvas.enabled != inLevel) _canvas.enabled = inLevel;
            if (!inLevel) return;

            ApplyScreen();
            HandleKeys();

            _gold.text = _crateImage != null ? $"<b>{economy.Gold}</b>" : $"Crystals  <b>{economy.Gold}</b>";
            _lives.text = _livesImage != null ? $"<b>{level.Lives}</b>" : $"Lives  <b>{level.Lives}</b>";

            // A short "jump" of the number when it changes.
            if (_lastGold >= 0 && economy.Gold != _lastGold) _goldPunch = 1f;
            if (_lastLives >= 0 && level.Lives != _lastLives)
            {
                _livesPunch = 1f;
            }
            UpdateLivesIcon();
            UpdateCrystalIcons();
            UpdateCrystalDrops();
            _cratePunch = Mathf.Max(0f, _cratePunch - Time.unscaledDeltaTime * 5f);
            if (_crateImage != null) _crateImage.rectTransform.localScale = Vector3.one * ((1f + 0.15f * _cratePunch) * (_build != null && _build.MinePicture != null ? 0.8f : 1f)); // the mine fills its frame
            _lastGold = economy.Gold;
            _lastLives = level.Lives;
            _goldPunch = Mathf.Max(0f, _goldPunch - Time.unscaledDeltaTime * 4f);
            _livesPunch = Mathf.Max(0f, _livesPunch - Time.unscaledDeltaTime * 3f);
            _gold.rectTransform.localScale = Vector3.one * (1f + 0.18f * _goldPunch);
            _lives.rectTransform.localScale = Vector3.one * (1f + 0.3f * _livesPunch);
            _wave.text = $"Wave  <b>{level.CurrentWave}/{level.TotalWaves}</b>";

            _startButton.gameObject.SetActive(!level.IsOver && ShowWave);
            StatsRect.gameObject.SetActive(ShowStats);
            _wavePanel.gameObject.SetActive(ShowWave);
            _forecast?.Update(ShowWave);
            _speedButton.SetActive(ShowSpeed);
            _startButton.interactable = level.CanStartWave && !_paused;
            if (_startFrames != null)
            {
                // Blinks while it can be pressed; stands still on the first frame (greyed by the button) otherwise.
                int frame = _startButton.interactable ? Mathf.FloorToInt(Time.unscaledTime * startButtonFps) % _startFrames.Length : 0;
                _startImage.sprite = _startFrames[frame];
            }
            UpdateHourglass();

            if (_bonusUntil > 0f)
            {
                float left = _bonusUntil - Time.unscaledTime;
                if (left <= 0f) { _bonusUntil = 0f; _bonus.text = ""; }
                else _bonus.alpha = Mathf.Clamp01(left / 0.5f); // fade out over the last half second
            }
            if (_bonusCrystal != null)
            {
                _bonusCrystal.enabled = _bonusUntil > 0f;
                var c = _bonusCrystal.color; c.a = _bonus.alpha; _bonusCrystal.color = c;
                // Keep the crystal just left of the text, whatever its length.
                float half = _bonus.preferredWidth * 0.5f;
                ((RectTransform)_bonusCrystal.transform).anchoredPosition = new Vector2(-half - 44f, 300f);
            }

            UpdateResultScreen();

            _speedLabel.text = _speed > 1f ? "2x" : "1x";
            if (_speedImage != null)
                _speedImage.sprite = UiSkin.Frame(_sheet, _speed > 1f ? UiSkin.Speed2 : UiSkin.Speed1);
            var tunnels = Tunnels.Current;
            SetHint(level.State switch
            {
                LevelState.Build when level.Choosing || level.Introducing => "", // the cards say what to do
                LevelState.Build when DigField.Current != null => level.CurrentWave == 0
                    ? "Arrows show where the cubes will go. Put mines, then press GO"
                    : level.NextWaveDigs ? "A Driller comes next! It digs a short way in the middle" : "Look at the arrows, put new mines, then press GO",
                LevelState.Wave when DigField.Current != null => "Destroy 3 enemies with one mine, and its place stays open!",
                LevelState.Build when level.CurrentWave == 0 => "Tap a grey square to build a tower, then press GO",
                LevelState.Build when level.NextWaveSmashes => "The boss comes next! Defeat him before he breaks your towers",
                LevelState.Build when tunnels != null && tunnels.AnyFree && level.NextWaveDigs =>
                    "A Driller comes next! It will destroy the marked square. Kill it first",
                LevelState.Build when tunnels != null && tunnels.FreeMineSpot => "Tap the orange ring to put a mine in the tunnel",
                LevelState.Build => "Tap a tower to upgrade or sell it. Press GO for the next wave",
                LevelState.Wave when tunnels != null && tunnels.Digging => "The Driller is digging a tunnel! Kill it",
                LevelState.Wave => "Tap a tower to change its target",
                _ => "",
            });
        }

        /// <summary>
        /// The hint line. With the button sheet it sits on a grey frame just big enough for the text
        /// (wrapped to the free width left of the start button); the frame hides when there is no hint.
        /// </summary>
        void SetHint(string text)
        {
            if (HideHints) text = "";
            float width = ((RectTransform)_hintBox.parent).rect.width;
            if (text == _hintShown && Mathf.Approximately(width, _hintWidth)) return;
            _hintShown = text;
            _hintWidth = width;
            _hint.text = text;
            var box = _hintBox.GetComponent<Image>();
            if (box == null || box.sprite == null) return;
            box.enabled = !string.IsNullOrEmpty(text);
            const float padX = 28f, padY = 16f;
            var size = _hint.GetPreferredValues(text, Mathf.Max(50f, width - 2f * padX), 0f);
            _hintBox.sizeDelta = new Vector2(Mathf.Min(width, size.x + 2f * padX), size.y + 2f * padY);
        }

        /// <summary>
        /// Crate: empty when no tower of the level is affordable, full when all are, a few or more in between.
        /// The bonus crystal shines in a slow loop.
        /// </summary>
        void UpdateCrystalIcons()
        {
            if (_crystalFrames == null) return;
            if (_crateImage != null)
            {
                int affordable = 0, total = 0;
                if (level.Data != null && level.Data.towers != null)
                    foreach (var tower in level.Data.towers)
                    {
                        if (tower == null) continue;
                        total++;
                        if (economy.CanAfford(tower.cost)) affordable++;
                    }
                if (_build == null) _build = FindAnyObjectByType<BuildManager>();
                if (total == 0 && _build != null && _build.Mine != null) // only mines here
                {
                    total = 3;
                    affordable = Mathf.Min(total, _build.MinesToAfford);
                }
                int steps = Mathf.Max(1, crystalsCrateFrames.y) - 1; // 3 for empty / a few / more / full
                int step = affordable == 0 || total == 0 ? 0
                    : affordable >= total ? steps
                    : Mathf.Clamp(Mathf.CeilToInt((float)affordable / total * (steps - 1)), 1, steps - 1);
                _crateImage.sprite = _build != null && _build.MinePicture != null ? _build.MinePicture : CrystalFrame(crystalsCrateFrames.x + step);
            }
            if (_bonusCrystal != null && _bonusCrystal.enabled)
            {
                int count = Mathf.Max(1, crystalsShineFrames.y);
                _bonusCrystal.sprite = CrystalFrame(crystalsShineFrames.x + Mathf.FloorToInt(Time.unscaledTime * crystalsShineFps) % count);
            }
        }

        Sprite CrystalFrame(int i) => _crystalFrames[Mathf.Clamp(i, 0, _crystalFrames.Length - 1)];

        /// <summary>The icon frame: defeat, a recent reaction, or the calm loop.</summary>
        void UpdateLivesIcon()
        {
            if (_livesImage == null || _livesFrames == null) return;
            int frame;
            if (level.State == LevelState.Lost && livesDefeatFrame >= 0) frame = livesDefeatFrame;
            else if (_livesReactionFrame >= 0 && Time.unscaledTime < _livesReactionUntil) frame = _livesReactionFrame;
            else
            {
                _livesReactionFrame = -1;
                int count = Mathf.Max(1, livesIdleFrames.y);
                frame = livesIdleFrames.x + Mathf.FloorToInt(Time.unscaledTime * livesIconFps) % count;
            }
            _livesImage.sprite = _livesFrames[Mathf.Clamp(frame, 0, _livesFrames.Length - 1)];
        }

        void React(int frame)
        {
            if (frame < 0) return;
            _livesReactionFrame = frame;
            _livesReactionUntil = Time.unscaledTime + livesReactionSeconds;
        }

        void OnWaveStartedForIcon(int wave) => _waveLivesLost = 0;

        /// <summary>An enemy got in: anger if the player has built nothing yet though they could, else alarm by this wave's damage.</summary>
        void OnEnemyLeakedForIcon(EnemyUnit enemy)
        {
            if (enemy.Data.livesLost <= 0) return;
            _waveLivesLost += enemy.Data.livesLost;
            if (BuiltNothingThoughCould()) { React(livesAngryFrame); return; }
            React(_waveLivesLost >= livesBigDamageFrom ? livesBigDamageFrame
                : _waveLivesLost >= livesMediumDamageFrom ? livesMediumDamageFrame
                : livesSmallDamageFrame);
        }

        /// <summary>A close call: the enemy died almost at the base. Does not hide a damage or anger face.</summary>
        void OnEnemyKilledForIcon(EnemyUnit enemy)
        {
            bool busy = _livesReactionFrame >= 0 && _livesReactionFrame != livesCloseCallFrame && Time.unscaledTime < _livesReactionUntil;
            if (!busy && enemy.DistanceLeft <= livesCloseCallTiles) React(livesCloseCallFrame);
            if (level.GoldFor(enemy) <= 0) return;
            int crystals = level.GoldFor(enemy) >= crystalPileFrom ? crystalPileCount : 1;
            for (int i = 0; i < crystals; i++) DropCrystal(enemy.transform.position, i, crystals);
        }

        /// <summary>Starts a crystal at the enemy's place on screen; UpdateCrystalDrops flies it to the crate.</summary>
        void DropCrystal(Vector3 world, int nth, int of)
        {
            if (_crateImage == null || _dropLayer == null) return;
            if (_build == null) _build = FindAnyObjectByType<BuildManager>();
            var cam = _build != null ? _build.WorldCamera : null;
            if (cam == null) return;
            Vector2 screen = cam.WorldToScreenPoint(world);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_dropLayer, screen, GameView.UiCamera(_dropLayer), out var local)) return;

            int index = _drops.FindIndex(d => !d.live);
            if (index < 0)
            {
                var image = IconImage("Crystal", _dropLayer, new Vector2(0.5f, 0.5f), Vector2.zero, crystalDropSize);
                _drops.Add(new CrystalDrop { image = image });
                index = _drops.Count - 1;
            }
            var drop = _drops[index];
            // One of the shining frames, picked at random and kept (no animation in flight).
            drop.image.sprite = CrystalFrame(crystalsShineFrames.x + Random.Range(0, Mathf.Max(1, crystalsShineFrames.y)));
            // A pile spreads out a little and leaves one after another.
            float spread = of > 1 ? (nth - (of - 1) * 0.5f) * 34f : 0f;
            drop.from = local;
            drop.lift = new Vector2(spread + Random.Range(-8f, 8f), 60f + Random.Range(-10f, 14f));
            drop.age = -nth * 0.07f;
            drop.live = true;
            drop.image.enabled = true;
            drop.image.rectTransform.anchoredPosition = local;
            _drops[index] = drop;
        }

        /// <summary>Pop up a little, then curve into the crate and shrink; the crate jumps when it lands.</summary>
        void UpdateCrystalDrops()
        {
            if (_drops.Count == 0) return;
            // Hidden under the pause menu (they stand still there anyway).
            if (_dropLayer.gameObject.activeSelf == _paused) _dropLayer.gameObject.SetActive(!_paused);
            Vector2 target = (Vector2)_dropLayer.InverseTransformPoint(_crateImage.rectTransform.position);
            for (int i = 0; i < _drops.Count; i++)
            {
                var d = _drops[i];
                if (!d.live) continue;
                d.age += Time.deltaTime; // game time: stops on pause, faster at 2x
                var rect = d.image.rectTransform;
                Vector2 popped = d.from + d.lift;
                if (d.age < crystalDropPopSeconds)
                {
                    float k = Mathf.Max(0f, d.age) / Mathf.Max(0.0001f, crystalDropPopSeconds);
                    rect.anchoredPosition = Vector2.Lerp(d.from, popped, 1f - (1f - k) * (1f - k));
                    rect.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, k);
                }
                else
                {
                    float k = Mathf.Clamp01((d.age - crystalDropPopSeconds) / crystalDropFlySeconds);
                    float e = k * k; // speeds up towards the crate
                    Vector2 bend = Vector2.Lerp(popped, target, 0.5f) + new Vector2(0f, 120f);
                    rect.anchoredPosition = Vector2.Lerp(Vector2.Lerp(popped, bend, e), Vector2.Lerp(bend, target, e), e);
                    rect.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, e);
                    if (k >= 1f)
                    {
                        d.live = false;
                        d.image.enabled = false;
                        _cratePunch = 1f;
                    }
                }
                _drops[i] = d;
            }
        }

        /// <summary>
        /// No tower on the field yet, though there is gold for the cheapest one and a free slot.
        /// Only then the face gets angry; once anything is built, leaks show the "!" alarm faces.
        /// </summary>
        bool BuiltNothingThoughCould()
        {
            if (_build == null) _build = FindAnyObjectByType<BuildManager>();
            if (_build == null || _build.HasAnyTower || !_build.HasFreeSlot || level.Data == null || level.Data.towers == null) return false;
            foreach (var tower in level.Data.towers)
                if (tower != null && economy.CanAfford(tower.cost)) return true;
            return false;
        }

        /// <summary>A black outline so a number reads on the stone panel.</summary>
        static void Outline(TMP_Text text)
        {
            text.outlineWidth = 0.22f;
            text.outlineColor = new Color32(0, 0, 0, 255);
        }

        /// <summary>Plain HUD panel as a 9-slice sprite.</summary>
        void CutPanels()
        {
            _plainPanel = null;
            int size = panelFrameSize;
            if (hudPanel != null)
            {
                _plainPanel = Sprite.Create(hudPanel, new Rect(0, hudPanel.height - size, size, size), new Vector2(0.5f, 0.5f),
                    100f / panelPixelScale, 0, SpriteMeshType.FullRect, Vector4.one);
                _owned.Add(_plainPanel);
            }
        }

        /// <summary>Plain HUD panel: stretched, frame kept. Keeps the plain colour when there is no art.</summary>
        static void SkinPlain(Image image)
        {
            if (_plainPanel == null) return;
            image.sprite = _plainPanel;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
        }

        /// <summary>
        /// The hourglass of the pause menu: the sand runs down through the sand frames, then the glass turns over
        /// (rotated in code, 180 degrees) and starts full again. Uses real time, as the game's own stands still.
        /// </summary>
        void UpdateHourglass()
        {
            if (_hourglass == null || !_paused) return;
            float phase = Mathf.Repeat((Time.unscaledTime - _pausedAt) / hourglassSeconds, 1f); // 0 = full, 1 = turned over
            float run = 1f - hourglassFlipShare;
            int last = hourglassSandFrames.Length - 1;
            if (last < 0) return;
            if (phase < run)
            {
                int i = Mathf.Min(last, Mathf.FloorToInt(phase / run * (last + 1)));
                _hourglass.sprite = HourglassFrame(hourglassSandFrames[i]);
                _hourglass.rectTransform.localEulerAngles = Vector3.zero;
            }
            else
            {
                // Turning over: the "all at the bottom" frame, rotated; upside down it reads as "full top".
                float k = (phase - run) / hourglassFlipShare;
                k = k * k * (3f - 2f * k); // ease in and out
                _hourglass.sprite = HourglassFrame(hourglassSandFrames[last]);
                _hourglass.rectTransform.localEulerAngles = new Vector3(0f, 0f, -180f * k);
            }
        }

        Sprite HourglassFrame(int i) => _hourglassFrames[Mathf.Clamp(i, 0, _hourglassFrames.Length - 1)];

        /// <summary>A square pixel-art icon, centred on the given anchor.</summary>
        Image IconImage(string name, Transform parent, Vector2 anchor, Vector2 position, float size)
        {
            var rect = NewRect(name, parent);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(size, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Cuts a sheet of square frames (left to right, top to bottom) into UI sprites, kept for cleanup.</summary>
        Sprite[] CutFrames(Texture2D sheet, int size)
        {
            int cols = Mathf.Max(1, sheet.width / size), rows = Mathf.Max(1, sheet.height / size);
            var frames = new Sprite[cols * rows];
            for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                var sprite = Sprite.Create(sheet, new Rect(c * size, sheet.height - (r + 1) * size, size, size),
                    new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
                frames[r * cols + c] = sprite;
                _owned.Add(sprite);
            }
            return frames;
        }

        void HandleKeys()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame && !level.IsOver)
            {
                if ((Settings != null && (Settings.IsOpen || Settings.ClosedFrame == Time.frameCount)) ||
                    (Handbook != null && (Handbook.IsOpen || Handbook.ClosedFrame == Time.frameCount)))
                {
                    // Esc belongs to the settings or How to play, which close themselves.
                }
                else if (_confirmExit.activeSelf) _confirmExit.SetActive(false); // Esc = No
                else SetPaused(!_paused);
            }
            else if (keyboard.escapeKey.wasPressedThisFrame) ExitToMainMenu(); // from the result screen
            if (keyboard.spaceKey.wasPressedThisFrame && !_paused) level.StartNextWave();
        }

        void ToggleSpeed()
        {
            _speed = _speed > 1f ? 1f : 2f;
            if (!_paused) Time.timeScale = _speed;
        }

        // ---------- actions ----------

        /// <summary>The settings screen; MainMenuView creates it, so it is looked up on first use.</summary>
        SettingsView Settings => _settings != null ? _settings : _settings = FindAnyObjectByType<SettingsView>();

        HandbookView Handbook => _handbook != null ? _handbook : _handbook = FindAnyObjectByType<HandbookView>();

        void SetPaused(bool paused)
        {
            if (paused && !_paused) _pausedAt = Time.unscaledTime;
            _paused = paused;
            Time.timeScale = paused ? 0f : _speed;
            if (paused) DrawHelpIcon();
            _pauseMenu.SetActive(paused);
            if (!paused) _confirmExit.SetActive(false);
        }

        /// <summary>Debug: another level starts, maybe from the pause menu.</summary>
        public void Unpause() { if (_paused) SetPaused(false); }

        void Restart()
        {
            SetPaused(false);
            level.BeginLevel(); // WaveSpawner and BuildManager clear the field
        }

        /// <summary>Back to the game's own main menu (level select); Lobby there returns to GC26.</summary>
        void ExitToMainMenu()
        {
            SetPaused(false);
            level.CloseLevel();
        }

        /// <summary>Rule 9: out of the game, back to the GC26 menu. MainMenuView knows the score to hand over.</summary>
        void ExitToLobby()
        {
            if (_mainMenu == null) _mainMenu = FindAnyObjectByType<MainMenuView>();
            if (_mainMenu == null) return;
            // Opened on its own there is no shell to unload the scene: the game goes to its own menu.
            if (!GC26.Core.MicrogameRunner.IsRunning) ExitToMainMenu();
            _mainMenu.ExitToLobby();
        }

        /// <summary>Leaving a level loses its progress, so it is asked first.</summary>
        void AskToLeave(string question, UnityEngine.Events.UnityAction confirmed)
        {
            _confirmTitle.text = question;
            _confirmed = confirmed;
            _confirmExit.SetActive(true);
        }

        /// <summary>The shell scene has its own EventSystem; create one only when the game runs alone.</summary>
        void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem (towerdefence)");
            go.transform.SetParent(transform, false);
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        // ---------- layout ----------
        // Sizes are in reference pixels: the short side of the screen is always 1080.

        void BuildUi()
        {
            var canvasGo = new GameObject("HudCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            _canvas = canvas;
            _scaler = canvasGo.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.AddComponent<GraphicRaycaster>();

            CutPanels();
            _sheet = buttonSheet;
            _textScale = textButtonScale;
            _safeArea = NewRect("SafeArea", canvasGo.transform);
            Stretch(_safeArea);
            _dropLayer = NewRect("CrystalDrops", canvasGo.transform);
            Stretch(_dropLayer);

            const float m = 24f; // margin from the safe-area edge

            // Top left: gold and lives.
            var stats = Panel("Stats", _safeArea, new Vector2(0f, 1f), new Vector2(m, -m), new Vector2(560f, 110f));
            StatsRect = stats;
            _gold = Label("Crystals", stats, 54f, TextAlignmentOptions.Left, Crystal);
            Place(_gold.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(28f, 0f), Vector2.zero);
            if (crystalsIcon != null)
            {
                // The crate takes the place of the word "Crystals"; the number moves right of it.
                _crystalFrames = CutFrames(crystalsIcon, crystalsIconFrameSize);
                _crateImage = IconImage("CrystalsIcon", stats, new Vector2(0f, 0.5f), new Vector2(68f, 0f), 96f);
                _crateImage.sprite = CrystalFrame(crystalsCrateFrames.x);
                Place(_gold.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(124f, 0f), Vector2.zero);
            }
            _lives = Label("Lives", stats, 54f, TextAlignmentOptions.Left, Heart);
            Place(_lives.rectTransform, new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(12f, 0f), new Vector2(-20f, 0f));
            if (livesIcon != null)
            {
                // The resident icon takes the place of the word "Lives"; the number moves right of it.
                _livesFrames = CutFrames(livesIcon, livesIconFrameSize);
                var livesRect = NewRect("LivesIcon", stats);
                livesRect.anchorMin = livesRect.anchorMax = livesRect.pivot = new Vector2(0.5f, 0.5f);
                livesRect.anchoredPosition = new Vector2(52f, 0f);
                livesRect.sizeDelta = new Vector2(96f, 96f);
                _livesImage = livesRect.gameObject.AddComponent<Image>();
                _livesImage.sprite = _livesFrames[0];
                _livesImage.preserveAspect = true;
                _livesImage.raycastTarget = false;
                Place(_lives.rectTransform, new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(110f, 0f), new Vector2(-20f, 0f));
            }

            // Top center (upright: under the stats): wave counter.
            _wavePanel = Panel("Wave", _safeArea, new Vector2(0.5f, 1f), new Vector2(0f, -m), new Vector2(360f, 110f));
            _wave = Label("Text", _wavePanel, 54f, TextAlignmentOptions.Center, Color.white);
            foreach (var number in new[] { _gold, _lives, _wave }) Outline(number);
            Stretch(_wave.rectTransform);

            // Top right: pause (two bars).
            float iconSize = buttonSheet != null ? UiSkin.FrameSize * iconButtonScale : 110f;
            var pause = NewButton("Pause", _safeArea, new Vector2(1f, 1f), new Vector2(-m, -m), new Vector2(iconSize, iconSize), Grey);
            pause.onClick.AddListener(GameSounds.Click);
            pause.onClick.AddListener(() => SetPaused(true));
            if (!UiSkin.Apply(pause, buttonSheet, UiSkin.Pause, 1, sliced: false))
            {
                Bar(pause.transform, -16f);
                Bar(pause.transform, 16f);
            }

            // Left of pause: game speed 1x / 2x (the drawing, or a text label without the sheet).
            var speed = NewButton("Speed", _safeArea, new Vector2(1f, 1f), new Vector2(-m - iconSize - 16f, -m),
                buttonSheet != null ? new Vector2(iconSize, iconSize) : new Vector2(130f, 110f), Grey);
            speed.onClick.AddListener(GameSounds.Click);
            speed.onClick.AddListener(ToggleSpeed);
            _speedButton = speed.gameObject;
            _speedLabel = Label("Label", speed.transform, 52f, TextAlignmentOptions.Center, Color.white);
            _speedLabel.fontStyle = FontStyles.Bold;
            Stretch(_speedLabel.rectTransform);
            if (UiSkin.Apply(speed, buttonSheet, UiSkin.Speed1, 1, sliced: false))
            {
                _speedImage = (Image)speed.targetGraphic;
                _speedLabel.gameObject.SetActive(false);
            }

            // Bottom: what to do next (left of the start button), on a grey frame that fits the text.
            var hintArea = NewRect("HintArea", _safeArea);
            Place(hintArea, Vector2.zero, new Vector2(1f, 0f), new Vector2(m, m), new Vector2(-m - 200f - 24f, m + 140f));
            _hintBox = NewRect("Hint", hintArea);
            _hintBox.anchorMin = _hintBox.anchorMax = _hintBox.pivot = new Vector2(0.5f, 0f);
            _hintBox.sizeDelta = new Vector2(0f, 110f);
            var hintImage = _hintBox.gameObject.AddComponent<Image>();
            hintImage.raycastTarget = false;
            if (!UiSkin.Apply(hintImage, buttonSheet, UiSkin.Plain, textButtonScale)) hintImage.enabled = false;
            _hint = Label("Text", _hintBox, 38f, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.9f));
            _hint.textWrappingMode = TextWrappingModes.Normal;
            if (hintImage.enabled) Place(_hint.rectTransform, Vector2.zero, Vector2.one, new Vector2(28f, 16f), new Vector2(-28f, -16f));
            else
            {
                // No sheet: the old plain text over the whole free width.
                Place(_hintBox, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 110f));
                Stretch(_hint.rectTransform);
            }

            // Bottom right: start wave (play triangle).
            _startButton = NewButton("StartWave", _safeArea, new Vector2(1f, 0f), new Vector2(-m, m), new Vector2(200f, 200f), Green);
            _startButton.onClick.AddListener(level.StartNextWave);
            // What the next wave brings besides enemies, right above GO (moves and hides with it).
            var forecast = Panel("Forecast", _startButton.transform, Vector2.one, new Vector2(0f, 12f), Vector2.zero);
            forecast.pivot = new Vector2(1f, 0f);
            _forecast = new WaveForecast(level, forecast, forecastArrows, 24, forecastFps, forecastIcons, forecastSigns);
            var icon = NewRect("Play", _startButton.transform);
            icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
            icon.anchoredPosition = new Vector2(10f, 0f); // a triangle looks centered a bit to the right
            icon.sizeDelta = new Vector2(110f, 110f);
            var iconImage = icon.gameObject.AddComponent<Image>();
            iconImage.sprite = PlaySprite();
            iconImage.raycastTarget = false;
            if (startButtonSheet != null)
            {
                // Own art: the drawing is the whole button, so the green square and the triangle go.
                _startFrames = CutFrames(startButtonSheet, startButtonFrameSize);
                _startImage = _startButton.GetComponent<Image>();
                _startImage.sprite = _startFrames[0];
                _startImage.type = Image.Type.Simple;
                ((RectTransform)_startButton.transform).sizeDelta = Vector2.one * startButtonFrameSize * startButtonPixelScale;
                var colors = _startButton.colors;
                colors.normalColor = colors.selectedColor = Color.white;
                colors.highlightedColor = new Color(0.9f, 0.9f, 0.9f);
                colors.pressedColor = new Color(0.65f, 0.65f, 0.65f);
                colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.85f);
                _startButton.colors = colors;
                icon.gameObject.SetActive(false);
            }

            // Bottom center: "+55 Wave 3 cleared", shown for 2 seconds.
            _bonus = Label("Bonus", _safeArea, 60f, TextAlignmentOptions.Center, Crystal);
            _bonus.fontStyle = FontStyles.Bold;
            Place(_bonus.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 260f), new Vector2(0f, 340f));
            if (_crystalFrames != null)
            {
                _bonusCrystal = IconImage("BonusCrystal", _safeArea, new Vector2(0.5f, 0f), new Vector2(0f, 300f), 72f);
                _bonusCrystal.sprite = CrystalFrame(crystalsShineFrames.x);
                _bonusCrystal.enabled = false;
            }

            BuildResultScreen(canvasGo.transform);
            BuildPauseMenu(canvasGo.transform);
        }

        void BuildPauseMenu(Transform canvas)
        {
            // Full-screen dark layer that also blocks taps on the game behind it.
            var dim = NewRect("PauseMenu", canvas);
            Stretch(dim);
            dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
            _pauseMenu = dim.gameObject;

            var box = NewRect("Box", SafeAreaFitter.Create(dim));
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0.5f);
            box.sizeDelta = new Vector2(620f, 840f);
            var boxImage = box.gameObject.AddComponent<Image>();
            boxImage.color = new Color(0f, 0f, 0f, 0.95f);

            var title = Label("Title", box, 72f, TextAlignmentOptions.Center, Color.white);
            title.text = "Paused";
            title.fontStyle = FontStyles.Bold;
            Place(title.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -120f), new Vector2(0f, -20f));
            if (hourglassIcon != null)
            {
                _hourglassFrames = CutFrames(hourglassIcon, hourglassFrameSize);
                // On top of the box; the box moves down by half of it, so the two are centred together
                // (840 + 192 still fits a sideways screen, 1080 high).
                _hourglass = IconImage("Hourglass", box, new Vector2(0.5f, 1f), new Vector2(0f, hourglassSize / 2f), hourglassSize);
                box.anchoredPosition = new Vector2(0f, -hourglassSize / 2f);
                _hourglass.sprite = _hourglassFrames[0];
            }

            MenuButton(box, "Resume", -150f, Green, () => SetPaused(false));
            MenuButton(box, "Restart level", -280f, Grey, Restart);
            // Two in one row: a sixth row would not fit a sideways screen.
            MenuButton(box, "Settings", -410f, Grey, () => { if (Settings != null) Settings.Open(); }, width: 300f, x: -110f);
            _helpButton = MenuButton(box, "Help", -410f, Grey, () => { if (Handbook != null) Handbook.Open(); }, width: 200f, x: 160f);
            MenuButton(box, "Main menu", -540f, Grey, () => AskToLeave("Are you sure?", ExitToMainMenu));
            MenuButton(box, "Lobby", -670f, Grey, () => AskToLeave("Leave the game?", ExitToLobby), LobbyHeight);

            var version = Label("Version", box, 30f, TextAlignmentOptions.BottomRight, new Color(1f, 1f, 1f, 0.45f));
            version.text = "v" + TowerdefenceGame.Version;
            Place(version.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, 10f), new Vector2(-16f, 50f));

            BuildConfirmExit(dim);
            _pauseMenu.SetActive(false);
        }

        void BuildResultScreen(Transform canvas)
        {
            var dim = NewRect("ResultScreen", canvas);
            Stretch(dim);
            dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
            _resultScreen = dim.gameObject;

            var box = NewRect("Box", SafeAreaFitter.Create(dim));
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0.5f);
            box.sizeDelta = new Vector2(760f, 720f);
            var boxImage = box.gameObject.AddComponent<Image>();
            boxImage.color = new Color(0f, 0f, 0f, 0.95f);

            _resultTitle = Label("Title", box, 96f, TextAlignmentOptions.Center, Color.white);
            _resultTitle.fontStyle = FontStyles.Bold;
            Place(_resultTitle.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -150f), new Vector2(0f, -30f));

            _resultText = Label("Text", box, 50f, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.9f));
            Place(_resultText.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(30f, -250f), new Vector2(-30f, -170f));

            MenuButton(box, "Restart level", -290f, Green, Restart);
            MenuButton(box, "Main menu", -420f, Grey, ExitToMainMenu);
            MenuButton(box, "Lobby", -550f, Grey, ExitToLobby, LobbyHeight);

            _resultScreen.SetActive(false);
        }

        void UpdateResultScreen()
        {
            bool over = level.IsOver;
            if (_resultScreen.activeSelf != over) _resultScreen.SetActive(over);
            if (!over) return;

            bool won = level.State == LevelState.Won;
            _resultTitle.text = won ? "Victory!" : "Defeat";
            _resultTitle.color = won ? new Color(0.6f, 0.9f, 0.48f) : Heart;
            _resultText.text = won
                ? $"Lives left: {level.Lives}/{level.StartLives}"
                : $"You reached wave {level.CurrentWave} of {level.TotalWaves}";
        }

        /// <summary>"Are you sure?" over the pause menu: Yes leaves the level (AskToLeave says where to), No goes back.</summary>
        void BuildConfirmExit(Transform pauseLayer)
        {
            var dim = NewRect("ConfirmExit", pauseLayer);
            Stretch(dim);
            dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            _confirmExit = dim.gameObject;

            var box = NewRect("Box", SafeAreaFitter.Create(dim));
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0.5f);
            box.sizeDelta = new Vector2(680f, 440f);
            var boxImage = box.gameObject.AddComponent<Image>();
            boxImage.color = new Color(0f, 0f, 0f, 0.95f);

            var title = Label("Title", box, 64f, TextAlignmentOptions.Center, Color.white);
            _confirmTitle = title;
            title.fontStyle = FontStyles.Bold;
            Place(title.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -110f), new Vector2(0f, -20f));

            var warning = Label("Warning", box, 40f, TextAlignmentOptions.Center, new Color(1f, 0.75f, 0.45f));
            warning.text = "Your progress on this level will be lost.";
            warning.textWrappingMode = TextWrappingModes.Normal;
            Place(warning.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(40f, -230f), new Vector2(-40f, -110f));

            var yes = NewButton("Yes", box, new Vector2(0.5f, 0f), new Vector2(-150f, 40f), new Vector2(260f, 110f), new Color(0.7f, 0.22f, 0.2f));
            yes.onClick.AddListener(GameSounds.Click);
            yes.onClick.AddListener(() => _confirmed?.Invoke());
            var yesLabel = Label("Label", yes.transform, 52f, TextAlignmentOptions.Center, Color.white);
            yesLabel.text = "Yes";
            Stretch(yesLabel.rectTransform);

            var no = NewButton("No", box, new Vector2(0.5f, 0f), new Vector2(150f, 40f), new Vector2(260f, 110f), Grey);
            no.onClick.AddListener(GameSounds.Click);
            no.onClick.AddListener(() => _confirmExit.SetActive(false));
            var noLabel = Label("Label", no.transform, 52f, TextAlignmentOptions.Center, Color.white);
            noLabel.text = "No";
            Stretch(noLabel.rectTransform);

            _confirmExit.SetActive(false);
        }

        /// <summary>The GC26 rules ask for a Lobby button of at least 120 x 120.</summary>
        const float LobbyHeight = 120f;

        Button MenuButton(Transform parent, string text, float top, Color color, UnityEngine.Events.UnityAction onClick,
            float height = 110f, float width = 520f, float x = 0f)
        {
            var button = NewButton(text, parent, new Vector2(0.5f, 1f), new Vector2(x, top), new Vector2(width, height), color);
            button.onClick.AddListener(GameSounds.Click);
            button.onClick.AddListener(onClick);
            var label = Label("Label", button.transform, 52f, TextAlignmentOptions.Center, Color.white);
            label.text = text;
            Stretch(label.rectTransform);
            return button;
        }

        /// <summary>The drawn "i" instead of the word Help; on the first pause, when the main menu has made the screen.</summary>
        void DrawHelpIcon()
        {
            if (_helpDrawn || _helpButton == null || Handbook == null || Handbook.InfoIcon == null) return;
            _helpDrawn = true;
            _helpButton.GetComponentInChildren<TMP_Text>().gameObject.SetActive(false);
            var rect = (RectTransform)new GameObject("Icon", typeof(RectTransform)).transform;
            rect.SetParent(_helpButton.transform, false);
            rect.sizeDelta = new Vector2(96f, 96f);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Handbook.InfoIcon;
            image.raycastTarget = false;
        }

        bool _waveBelow; // several roads: upright, the counter would lie on the place where enemies come out

        void ApplyScreen()
        {
            var screen = GameView.Size;
            Rect safe = GameView.SafeArea;
            bool waveBelow = level != null && level.Data != null && level.Data.HasWays && level.State != LevelState.Waiting;
            if ((safe == _appliedSafeArea && screen == _appliedScreen && waveBelow == _waveBelow) || screen.x <= 0 || screen.y <= 0) return;
            _appliedSafeArea = safe;
            _appliedScreen = screen;
            _waveBelow = waveBelow;

            // Scale by the short side, so the HUD is the same size held upright or sideways.
            bool portrait = screen.y > screen.x;
            _scaler.referenceResolution = portrait ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
            _scaler.matchWidthOrHeight = portrait ? 0f : 1f;

            // Upright there is no room for three boxes in one row: the wave counter goes under gold and lives.
            const float m = 24f;
            var corner = portrait ? new Vector2(0f, 1f) : new Vector2(0.5f, 1f);
            _wavePanel.anchorMin = _wavePanel.anchorMax = _wavePanel.pivot = corner;
            _wavePanel.anchoredPosition = portrait ? new Vector2(m, -m - 110f - 16f) : new Vector2(0f, -m);
            _wavePanel.sizeDelta = new Vector2(360f, portrait && waveBelow ? 84f : 110f);
            if (portrait && waveBelow)
            {
                _wavePanel.anchorMin = _wavePanel.anchorMax = _wavePanel.pivot = Vector2.zero;
                _wavePanel.anchoredPosition = new Vector2(m, m + 116f + 8f); // between the hint of two lines and the bases
            }

            _safeArea.anchorMin = new Vector2(safe.xMin / screen.x, safe.yMin / screen.y);
            _safeArea.anchorMax = new Vector2(safe.xMax / screen.x, safe.yMax / screen.y);
        }

        /// <summary>A white "play" triangle pointing right, drawn once at runtime (no art file needed yet).</summary>
        Sprite PlaySprite() => PolygonSprite(new[] { new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0.5f) });

        /// <summary>
        /// Fills a polygon given in 0..1 coordinates (y up) into a 128 px sprite,
        /// with 4x4 samples per pixel for smooth edges. Works for concave shapes too.
        /// </summary>
        Sprite PolygonSprite(Vector2[] points)
        {
            const int size = 128, samples = 4;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int inside = 0;
                for (int sy = 0; sy < samples; sy++)
                for (int sx = 0; sx < samples; sx++)
                {
                    var p = new Vector2((x + (sx + 0.5f) / samples) / size, (y + (sy + 0.5f) / samples) / size);
                    if (Inside(p, points)) inside++;
                }
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * inside / (samples * samples)));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _owned.Add(texture);
            _owned.Add(sprite);
            return sprite;
        }

        /// <summary>Even-odd rule: count how many polygon edges a ray to the right crosses.</summary>
        static bool Inside(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            }
            return inside;
        }

        // ---------- small builders ----------

        static void Bar(Transform parent, float x)
        {
            var bar = NewRect("Bar", parent);
            bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0.5f);
            bar.anchoredPosition = new Vector2(x, 0f);
            bar.sizeDelta = new Vector2(18f, 56f);
            var image = bar.gameObject.AddComponent<Image>();
            image.color = Color.white;
            image.raycastTarget = false;
        }

        static RectTransform Panel(string name, Transform parent, Vector2 corner, Vector2 offset, Vector2 size)
        {
            var rect = NewRect(name, parent);
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            var image = rect.gameObject.AddComponent<Image>();
            image.color = PanelColor;
            SkinPlain(image);
            return rect;
        }

        static Button NewButton(string name, Transform parent, Vector2 corner, Vector2 offset, Vector2 size, Color color)
        {
            var rect = NewRect(name, parent);
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            rect.gameObject.AddComponent<Image>().color = Color.white;
            var button = rect.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.15f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.3f);
            colors.selectedColor = color; // otherwise the last pressed button stays white
            colors.disabledColor = new Color(0.3f, 0.3f, 0.3f, 0.75f);
            colors.colorMultiplier = 1f;
            button.colors = colors;

            // Own art: the green frame for green buttons, the grey one for the rest (other colours tint it).
            bool green = color == Green;
            if (UiSkin.Apply(button, _sheet, green ? UiSkin.Green : UiSkin.Plain, _textScale, sliced: true)
                && !green && color != Grey)
            {
                var tint = color / Mathf.Max(0.01f, Mathf.Max(color.r, color.g, color.b));
                tint.a = 1f;
                UiSkin.Tint(button, tint);
            }
            return button;
        }

        static TMP_Text Label(string name, Transform parent, float size, TextAlignmentOptions align, Color color)
        {
            var text = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            TowerdefenceFont.Apply(text);
            text.fontSize = size;
            text.alignment = align;
            text.color = color;
            text.richText = true;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            PixelLabel.Attach(text); // numbers in the drawn digits
            return text;
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform rect) => Place(rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }
}
