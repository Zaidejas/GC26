using System.Collections.Generic;
using GC26.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GC26.Towerdefence
{
    /// <summary>
    /// Introduces every enemy once: before the first wave that brings it, a card with its walking picture, its name
    /// and what is special about it (EnemyData.introText). The next wave waits until the card is closed. Which
    /// enemies the player has met is saved, so a card does not come back after a restart. Not in the tutorial.
    /// The mine gets such a card too, in the first build phase with an open tunnel it can be put in.
    /// The same kind of screen as PerkChoiceView, under the HUD.
    /// </summary>
    public class EnemyIntroView : MonoBehaviour
    {
        [SerializeField] LevelFlow level;
        [SerializeField] PlaceholderArt art;
        [Tooltip("Art/Own/32px/UI_Buttons (see UiSkin): the grey frame of the card and the green button.")]
        [SerializeField] Texture2D buttonSheet;
        [Tooltip("Seconds between the start of the build phase and the card.")]
        [SerializeField, Min(0f)] float delay = 0.5f;

        const float CardWidth = 900f, CardHeight = 920f, PictureSize = 384f;
        // Taps meant for the field must not close a card that has just appeared.
        const float SafeSeconds = 0.5f;

        static readonly Color NameColor = new(0.35f, 0.92f, 0.95f);
        static readonly Color BossColor = new(1f, 0.32f, 0.28f);

        CanvasScaler _scaler;
        GameObject _screen;
        RectTransform _card;
        CanvasGroup _group;
        Image _back, _plate, _picture;
        TMP_Text _title, _name, _text;

        readonly Queue<EnemyData> _queue = new();
        int _checkedWave = -1; // LevelFlow.CurrentWave for which the next wave was already looked through
        float _wait;
        EnemyData _shown;
        MineData _shownMine;
        BuildManager _build;
        Sprite[] _frames;
        float _age;

        void Start()
        {
            if (level == null || art == null)
            {
                Debug.LogError($"[{TowerdefenceGame.Id}] EnemyIntroView: assign Level and Art", this);
                enabled = false;
                return;
            }
            Build();
            level.LevelBegun += Forget;
            level.LevelClosed += Forget;
        }

        void OnDestroy()
        {
            if (level == null) return;
            level.LevelBegun -= Forget;
            level.LevelClosed -= Forget;
        }

        void Forget()
        {
            _queue.Clear();
            _checkedWave = -1;
            Hide();
            level.Introducing = false;
        }

        void Update()
        {
            // Debug can end a level while a card is open.
            if (level.State != LevelState.Build)
            {
                if (level.Introducing) Forget();
                return;
            }
            if (_shown != null || _shownMine != null)
            {
                Animate();
                return;
            }
            if (level.Data == null || level.Data.isTutorial || level.Choosing) return;

            if (_checkedWave != level.CurrentWave)
            {
                _checkedWave = level.CurrentWave;
                FindNew();
            }
            if (_queue.Count == 0 && !MineIsNew) return;
            if (!level.Introducing) // a tunnel opened while the enemies of the next wave are known already
            {
                level.Introducing = true;
                _wait = delay;
            }
            if (Time.timeScale == 0f) return;
            _wait -= Time.deltaTime;
            if (_wait > 0f) return;
            if (_queue.Count > 0) Show(_queue.Dequeue());
            else Show(_build.Mine);
        }

        void FindNew()
        {
            _queue.Clear();
            var wave = level.CurrentWave < level.TotalWaves ? level.Data.waves[level.CurrentWave] : null;
            if (wave != null && wave.groups != null)
                foreach (var g in wave.groups)
                    if (g.enemy != null && g.count > 0 && !string.IsNullOrEmpty(g.enemy.introText) &&
                        !_queue.Contains(g.enemy) && PlayerPrefs.GetInt(Key(g.enemy, Smashes(g.enemy)), 0) == 0)
                        _queue.Enqueue(g.enemy);
            level.Introducing = _queue.Count > 0;
            _wait = delay;
        }

        static string MineKey => MicrogameSave.Key(TowerdefenceGame.Id, "met_mine");

        /// <summary>There is a place for a mine, and the player has not read about it yet.</summary>
        bool MineIsNew
        {
            get
            {
                if (_build == null) _build = FindAnyObjectByType<BuildManager>();
                return _build != null && _build.Mine != null && _build.HasFreeMineSpot && PlayerPrefs.GetInt(MineKey, 0) == 0;
            }
        }

        /// <summary>The player has seen the card of this enemy (`smashes`: the boss's card about breaking towers).</summary>
        public static bool WasMet(EnemyData enemy, bool smashes = false) =>
            PlayerPrefs.GetInt(Key(enemy, true), 0) == 1 || (!smashes && PlayerPrefs.GetInt(Key(enemy, false), 0) == 1);

        /// <summary>The boss who breaks towers is introduced again on the first level where he does it.</summary>
        bool Smashes(EnemyData enemy) => enemy.smashEvery > 0f && level.Data.bossSmashes;

        static string Key(EnemyData enemy, bool smashes) =>
            MicrogameSave.Key(TowerdefenceGame.Id, "met_" + enemy.name + (smashes ? "_smash" : ""));

        /// <summary>Debug: every enemy of these levels is introduced again.</summary>
        public static void ResetMet(IEnumerable<LevelData> levels)
        {
            foreach (var data in levels)
            {
                if (data == null || data.waves == null) continue;
                foreach (var wave in data.waves)
                {
                    if (wave == null || wave.groups == null) continue;
                    foreach (var g in wave.groups)
                    {
                        if (g.enemy == null) continue;
                        PlayerPrefs.DeleteKey(Key(g.enemy, false));
                        PlayerPrefs.DeleteKey(Key(g.enemy, true));
                    }
                }
            }
            PlayerPrefs.DeleteKey(MineKey);
            PlayerPrefs.Save();
        }

        void Show(EnemyData enemy)
        {
            _shown = enemy;
            Dress(CardSkin.Enemies);
            bool boss = enemy.smashEvery > 0f, smashes = Smashes(enemy);
            _title.text = boss ? "BOSS" : "New enemy";
            _title.color = boss ? BossColor : Color.white;
            _name.text = enemy.displayName;
            _name.color = boss ? BossColor : NameColor;
            _text.text = smashes && !string.IsNullOrEmpty(enemy.introSmashText) ? enemy.introSmashText : enemy.introText;

            _frames = enemy.sheet != null
                ? art.Frames(enemy.sheet, enemy.frameSize, enemy.frameSize, new Vector2(0.5f, 0.5f), enemy.frameSize) : null;
            _picture.sprite = _frames != null ? _frames[0] : art.Circle;
            _picture.color = _frames != null ? Color.white : enemy.color;
            Appear();
        }

        void Show(MineData mine)
        {
            _shownMine = mine;
            Dress(CardSkin.Towers);
            _title.text = "New weapon";
            _title.color = Color.white;
            _name.text = mine.displayName;
            _name.color = NameColor;
            _text.text = mine.about;
            _frames = MineUnit.Frames(mine, art);
            _picture.sprite = _frames != null ? _frames[0] : art.Circle;
            _picture.color = _frames != null ? Color.white : mine.color;
            Appear();
        }

        /// <summary>The drawn back for this kind of card; dark enemies get a grey plate on the dark red one.</summary>
        void Dress(int kind)
        {
            bool plate = CardSkin.Apply(_back, kind) && kind == CardSkin.Enemies;
            _plate.enabled = plate;
            _picture.rectTransform.sizeDelta = Vector2.one * (plate ? PictureSize - 40f : PictureSize);
        }

        void Appear()
        {
            _screen.SetActive(true);
            _age = 0f;
            Animate();
        }

        /// <summary>The button: the card will not come again; the next one, or the game goes on.</summary>
        void Next()
        {
            if (_shown == null && _shownMine == null) return;
            PlayerPrefs.SetInt(_shownMine != null ? MineKey : Key(_shown, Smashes(_shown)), 1);
            PlayerPrefs.Save();
            Hide();
            _wait = 0f;
            if (_queue.Count == 0) level.Introducing = false;
        }

        void Hide()
        {
            _shown = null;
            _shownMine = null;
            if (_screen != null) _screen.SetActive(false);
        }

        void Animate()
        {
            bool portrait = GameView.IsPortrait;
            _scaler.referenceResolution = portrait ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
            _scaler.matchWidthOrHeight = portrait ? 0f : 1f;

            _age += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(_age / 0.2f);
            _group.alpha = k;
            // Sideways the card is a little smaller, so the wave counter above it stays free.
            _card.localScale = Vector3.one * (Mathf.Lerp(0.85f, 1f, 1f - (1f - k) * (1f - k)) * (portrait ? 1f : 0.9f));
            _group.interactable = _age >= SafeSeconds && Time.timeScale > 0f;

            if (_frames == null) return;
            int frame = _shownMine != null
                // Waits a second, then heats up.
                ? Mathf.Max(0, Mathf.FloorToInt((_age % (1f + _frames.Length / _shownMine.fuseFps) - 1f) * _shownMine.fuseFps))
                : Mathf.FloorToInt(_age * _shown.framesPerSecond) % Mathf.Max(1, _shown.moveFrames);
            if (frame < _frames.Length) _picture.sprite = _frames[frame];
        }

        void Build()
        {
            var canvasGo = new GameObject("EnemyIntroCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 97; // like the bonus cards: over the build menu, under the HUD
            _scaler = canvasGo.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Full screen and dark; also keeps taps off the field.
            var dim = NewRect("Intro", canvasGo.transform);
            Place(dim, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
            _group = dim.gameObject.AddComponent<CanvasGroup>();
            _screen = dim.gameObject;

            _card = NewRect("Card", SafeAreaFitter.Create(dim));
            _card.anchorMin = _card.anchorMax = _card.pivot = new Vector2(0.5f, 0.5f);
            _card.anchoredPosition = new Vector2(0f, -40f);
            _card.sizeDelta = new Vector2(CardWidth, CardHeight);
            var back = _back = _card.gameObject.AddComponent<Image>();
            back.sprite = UiSkin.Frame(buttonSheet, UiSkin.Plain, 5, sliced: true);
            if (back.sprite != null) back.type = Image.Type.Sliced;
            else back.color = new Color(0.25f, 0.25f, 0.25f);

            _title = Label("Title", 56f, Color.white, 30f, 70f);
            _plate = NewRect("Plate", _card).gameObject.AddComponent<Image>();
            _plate.raycastTarget = false;
            _plate.color = new Color(0.35f, 0.35f, 0.35f);
            UiSkin.Apply(_plate, buttonSheet, UiSkin.Plain, 5);
            var plate = _plate.rectTransform;
            plate.anchorMin = plate.anchorMax = plate.pivot = new Vector2(0.5f, 1f);
            plate.anchoredPosition = new Vector2(0f, -105f);
            plate.sizeDelta = Vector2.one * PictureSize;
            _picture = NewRect("Picture", _card).gameObject.AddComponent<Image>();
            _picture.raycastTarget = false;
            var picture = _picture.rectTransform;
            picture.anchorMin = picture.anchorMax = new Vector2(0.5f, 1f);
            picture.pivot = new Vector2(0.5f, 0.5f);
            picture.anchoredPosition = new Vector2(0f, -105f - PictureSize / 2f);
            picture.sizeDelta = Vector2.one * PictureSize;

            _name = Label("Name", 68f, NameColor, 495f, 80f);
            _text = Label("Text", 42f, Color.white, 585f, 170f);
            _text.fontStyle = FontStyles.Normal;
            _text.alignment = TextAlignmentOptions.Top;
            _text.textWrappingMode = TextWrappingModes.Normal;
            _text.enableAutoSizing = true;
            _text.fontSizeMin = 28f;
            _text.fontSizeMax = 42f;

            var rect = NewRect("Ok", _card);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 30f);
            rect.sizeDelta = new Vector2(360f, 120f);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.2f, 0.6f, 0.25f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            UiSkin.Apply(button, buttonSheet, UiSkin.Green, 5, sliced: true);
            var colors = button.colors;
            colors.disabledColor = colors.normalColor; // no grey blink while it appears
            button.colors = colors;
            button.onClick.AddListener(GameSounds.Click);
            button.onClick.AddListener(Next);
            var ok = Label("Label", 56f, Color.white, 0f, 0f, rect);
            ok.text = "OK";
            Place(ok.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            _screen.SetActive(false);
        }

        /// <summary>A line of text across the card, `top` pixels under its upper edge.</summary>
        TMP_Text Label(string name, float size, Color color, float top, float height, Transform parent = null)
        {
            var label = NewRect(name, parent != null ? parent : _card).gameObject.AddComponent<TextMeshProUGUI>();
            TowerdefenceFont.Apply(label);
            label.fontSize = size;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            PixelLabel.Attach(label); // numbers in the drawn digits
            Place(label.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(40f, -top - height), new Vector2(-40f, -top));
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
