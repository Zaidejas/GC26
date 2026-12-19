using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GC26.Towerdefence
{
    /// <summary>
    /// The bonus cards of LevelPerks: a dark screen with three wide buttons (icon, title, what it does), one under
    /// the other, so they fit upright and sideways. It lies under the HUD: crystals, lives and pause stay usable.
    /// Built from code with plain uGUI, like the other screens.
    /// </summary>
    public class PerkChoiceView : MonoBehaviour
    {
        [SerializeField] LevelPerks perks;
        [Tooltip("Art/Own/32px/UI_Buttons (see UiSkin): the grey frame of the cards.")]
        [SerializeField] Texture2D buttonSheet;
        [Tooltip("Art/Own/32px/Menu_Build: a tower's button (TowerData.menuFrame), 32x32 frames.")]
        [SerializeField] Texture2D menuSheet;
        [Tooltip("Art/Own/16px/Menu_Emblems: the emblem over it (TowerData.menuEmblem), 16x16 frames.")]
        [SerializeField] Texture2D emblemSheet;

        // Reference pixels, the short side of the screen is 1080.
        const float CardWidth = 960f, CardHeight = 230f, Gap = 20f, TitleHeight = 90f;
        const int IconScale = 5;
        // Taps meant for the field must not pick a card that has just appeared.
        const float SafeSeconds = 0.4f;

        static readonly Color TitleColor = new(0.35f, 0.92f, 0.95f);

        CanvasScaler _scaler;
        GameObject _screen;
        RectTransform _list;
        CanvasGroup _group;
        float _age;
        readonly List<GameObject> _cards = new();
        readonly Dictionary<(Texture2D, int, int), Sprite> _sprites = new();

        void Start()
        {
            if (perks == null)
            {
                Debug.LogError($"[{TowerdefenceGame.Id}] PerkChoiceView: assign Perks", this);
                return;
            }
            Build();
            perks.Offered += Show;
            perks.Closed += Hide;
        }

        void OnDestroy()
        {
            if (perks != null)
            {
                perks.Offered -= Show;
                perks.Closed -= Hide;
            }
            foreach (var sprite in _sprites.Values)
                if (sprite != null) Destroy(sprite);
        }

        void Show(IReadOnlyList<PerkData> offer)
        {
            Hide();
            // On before the cards are made: a Button finds its Image only when it wakes up, on an active object.
            _screen.SetActive(true);
            float height = TitleHeight + offer.Count * (CardHeight + Gap);
            _list.sizeDelta = new Vector2(CardWidth, height);
            for (int i = 0; i < offer.Count; i++) _cards.Add(Card(offer[i], -TitleHeight - Gap - i * (CardHeight + Gap)));
            _age = 0f;
            Update();
        }

        void Hide()
        {
            foreach (var card in _cards) Destroy(card);
            _cards.Clear();
            _screen.SetActive(false);
        }

        void Update()
        {
            if (_screen == null || !_screen.activeSelf) return;
            bool portrait = GameView.IsPortrait;
            _scaler.referenceResolution = portrait ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
            _scaler.matchWidthOrHeight = portrait ? 0f : 1f;

            // A short pop; the cards take taps once they have been on screen for a moment.
            _age += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(_age / 0.2f);
            _group.alpha = k;
            _list.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, 1f - (1f - k) * (1f - k));
            _group.interactable = _age >= SafeSeconds && Time.timeScale > 0f;
        }

        void Build()
        {
            var canvasGo = new GameObject("PerkCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 97; // over the build menu and the tutorial, under the HUD and its pause menu
            _scaler = canvasGo.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Full screen and dark; also keeps taps off the field.
            var dim = NewRect("Choice", canvasGo.transform);
            Place(dim, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
            _group = dim.gameObject.AddComponent<CanvasGroup>();
            _screen = dim.gameObject;

            _list = NewRect("Cards", SafeAreaFitter.Create(dim));
            _list.anchorMin = _list.anchorMax = _list.pivot = new Vector2(0.5f, 0.5f);
            _list.anchoredPosition = new Vector2(0f, -60f); // sideways the wave counter is above it

            var title = Label("Title", _list, 64f, TextAlignmentOptions.Center, Color.white);
            title.text = "Choose a bonus";
            title.fontStyle = FontStyles.Bold;
            Place(title.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -TitleHeight), Vector2.zero);

            _screen.SetActive(false);
        }

        GameObject Card(PerkData perk, float top)
        {
            var rect = NewRect(perk.name, _list);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, top);
            rect.sizeDelta = new Vector2(CardWidth, CardHeight);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.25f, 0.25f, 0.25f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            UiSkin.Apply(button, buttonSheet, UiSkin.Plain, 5, sliced: true);
            var colors = button.colors;
            colors.disabledColor = colors.normalColor; // no grey blink while it appears
            button.colors = colors;
            button.onClick.AddListener(() => perks.Pick(perk));

            const float iconArea = 220f;
            if (perk.tower != null)
            {
                Icon(rect, Cut(menuSheet, 32, perk.tower.menuFrame), 32 * IconScale, iconArea);
                Icon(rect, Cut(emblemSheet, 16, perk.tower.menuEmblem), 16 * IconScale, iconArea);
            }
            else Icon(rect, Cut(perk.icon, perk.iconFrameSize, perk.iconFrame), 32 * IconScale, iconArea);

            var title = Label("Title", rect, 52f, TextAlignmentOptions.BottomLeft, TitleColor);
            title.text = perk.title;
            title.fontStyle = FontStyles.Bold;
            Place(title.rectTransform, new Vector2(0f, 0.58f), Vector2.one, new Vector2(iconArea, 0f), new Vector2(-28f, -20f));
            var text = Label("Text", rect, 40f, TextAlignmentOptions.TopLeft, Color.white);
            text.text = perk.text;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.enableAutoSizing = true; // a long text shrinks instead of leaving the card
            text.fontSizeMin = 26f;
            text.fontSizeMax = 40f;
            Place(text.rectTransform, Vector2.zero, new Vector2(1f, 0.55f), new Vector2(iconArea, 16f), new Vector2(-28f, 0f));
            return rect.gameObject;
        }

        void Icon(Transform card, Sprite sprite, float size, float area)
        {
            if (sprite == null) return;
            var rect = NewRect("Icon", card);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(area / 2f, 0f);
            rect.sizeDelta = new Vector2(size, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        /// <summary>A tower's button in the build menu and the emblem over it; also for How to play.</summary>
        public (Sprite plate, Sprite emblem) TowerIcon(TowerData tower) =>
            (Cut(menuSheet, 32, tower.menuFrame), Cut(emblemSheet, 16, tower.menuEmblem));

        /// <summary>The picture of a card without a tower.</summary>
        public Sprite Icon(PerkData perk) => Cut(perk.icon, perk.iconFrameSize, perk.iconFrame);

        /// <summary>A square frame of a sheet, left to right and top to bottom; null without the sheet or the frame.</summary>
        Sprite Cut(Texture2D sheet, int size, int frame)
        {
            if (sheet == null || frame < 0) return null;
            int columns = Mathf.Max(1, sheet.width / size), row = frame / columns;
            if ((row + 1) * size > sheet.height) return null;
            var key = (sheet, size, frame);
            if (!_sprites.TryGetValue(key, out var sprite))
                _sprites[key] = sprite = Sprite.Create(sheet, new Rect(frame % columns * size, sheet.height - (row + 1) * size, size, size),
                    new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            return sprite;
        }

        static TMP_Text Label(string name, Transform parent, float size, TextAlignmentOptions alignment, Color color)
        {
            var label = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            TowerdefenceFont.Apply(label);
            label.fontSize = size;
            label.alignment = alignment;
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
