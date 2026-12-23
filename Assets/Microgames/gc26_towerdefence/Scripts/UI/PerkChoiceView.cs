using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GC26.Towerdefence
{
    /// <summary>
    /// The bonus cards of LevelPerks, like cards in a hand (sketch: Art/Own/Source~/Perk_Choice_Sketch.piskel): one
    /// in front, the others turned behind it. The arrows, a swipe, a tap on a card behind or the arrow keys bring the
    /// next one to the front; the yellow button (Enter) takes the one in front. It lies under the HUD: crystals, lives
    /// and pause stay usable. Built from code with plain uGUI, like the other screens.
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
        [Tooltip("Pictures of cards without a tower: on a grey plate; off = on the upper half filled dark olive.")]
        [SerializeField] bool iconPlate;

        // Reference pixels, the short side of the screen is 1080.
        const float CardWidth = 440f, CardHeight = 700f, Edge = 8f, TitleHeight = 80f, ButtonHeight = 120f, Gap = 28f;
        const int IconScale = 8;
        /// <summary>How the cards behind lie: turned outwards, smaller and darker.</summary>
        const float Turn = 11f, BehindScale = 0.86f, BehindShade = 0.5f;
        const float SwipeLength = 60f;
        // Taps meant for the field must not pick a card that has just appeared.
        const float SafeSeconds = 0.4f;

        static readonly Color TitleColor = new(1f, 0.84f, 0.2f);
        static readonly Color Olive = new Color32(75, 73, 0, 255); // the lower half of the card
        static readonly Color Gold = new Color32(255, 197, 0, 255); // the frame's color
        static readonly Color DarkOlive = new Color32(38, 36, 6, 255); // behind a picture without the grey plate
        static readonly Color Yellow = new Color32(234, 255, 0, 255);
        /// <summary>The important words: the tower and the numbers.</summary>
        const string Accent = "#FF8A2A";

        class Card
        {
            public PerkData perk;
            public RectTransform rect;
            public Image shade;
            public float place; // -1 left behind, 0 in front, 1 right behind; slides to its place
        }

        /// <summary>Catches a drag anywhere on the screen and tells which way it went.</summary>
        class Swipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            public System.Action<int> swiped;
            public void OnBeginDrag(PointerEventData e) { }
            public void OnDrag(PointerEventData e) { }
            public void OnEndDrag(PointerEventData e)
            {
                float x = (e.position.x - e.pressPosition.x) / Mathf.Max(0.01f, GetComponentInParent<Canvas>().rootCanvas.scaleFactor);
                if (Mathf.Abs(x) >= SwipeLength) swiped?.Invoke(x < 0f ? 1 : -1);
            }
        }

        CanvasScaler _scaler;
        GameObject _screen;
        RectTransform _list;
        CanvasGroup _group;
        float _age;
        readonly List<Card> _cards = new();
        GameObject _left, _right;
        int _front;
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
            for (int i = 0; i < offer.Count; i++) _cards.Add(NewCard(offer[i], i));
            _front = 0;
            _left.SetActive(offer.Count > 1);
            _right.SetActive(offer.Count > 1);
            // They come out from behind the front one.
            foreach (var card in _cards) card.place = 0f;
            _age = 0f;
            Update();
        }

        void Hide()
        {
            foreach (var card in _cards) Destroy(card.rect.gameObject);
            _cards.Clear();
            _screen.SetActive(false);
        }

        void Update()
        {
            if (_screen == null || !_screen.activeSelf) return;
            bool portrait = GameView.IsPortrait;
            _scaler.referenceResolution = portrait ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
            _scaler.matchWidthOrHeight = portrait ? 0f : 1f;

            float width = ((RectTransform)_list.parent).rect.width, room = ((RectTransform)_list.parent).rect.height;
            // Upright the cards are as wide as the screen allows; sideways the wave counter above them stays free.
            float fit = portrait ? Mathf.Min(1.1f, width / 980f) : Mathf.Min(1f, (room - 150f) / (TitleHeight + CardHeight + Gap + ButtonHeight));
            _list.anchoredPosition = new Vector2(0f, portrait ? 0f : -60f);

            // A short pop; the cards take taps once they have been on screen for a moment.
            _age += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(_age / 0.2f);
            _group.alpha = k;
            _list.localScale = Vector3.one * (fit * Mathf.Lerp(0.9f, 1f, 1f - (1f - k) * (1f - k)));
            _group.interactable = _age >= SafeSeconds && Time.timeScale > 0f;
            Fan(portrait ? 255f : 330f);

            var keyboard = Keyboard.current;
            if (keyboard == null || !_group.interactable) return;
            if (keyboard.leftArrowKey.wasPressedThisFrame) Turned(-1);
            else if (keyboard.rightArrowKey.wasPressedThisFrame) Turned(1);
            else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) Take();
        }

        /// <summary>Where card i lies: 0 in front, -1 behind on the left, 1 behind on the right.</summary>
        int Place(int i)
        {
            int n = _cards.Count, behind = (i - _front + n) % n;
            return behind == 0 ? 0 : behind == 1 ? 1 : -1;
        }

        /// <summary>The next (1) or the one before (-1) comes to the front.</summary>
        void Turned(int step)
        {
            if (!_group.interactable || _cards.Count < 2) return;
            _front = (_front + step + _cards.Count) % _cards.Count;
        }

        void Take()
        {
            if (_group.interactable && _front < _cards.Count) perks.Pick(_cards[_front].perk);
        }

        /// <summary>Slides the cards to their places; the nearer to the middle, the higher it lies.</summary>
        void Fan(float spread)
        {
            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                card.place = Mathf.MoveTowards(card.place, Place(i), Time.unscaledDeltaTime * 6f);
                float far = Mathf.Abs(card.place);
                card.rect.anchoredPosition = new Vector2(card.place * spread, -TitleHeight - CardHeight / 2f - far * 10f);
                card.rect.localRotation = Quaternion.Euler(0f, 0f, -Turn * card.place);
                card.rect.localScale = Vector3.one * Mathf.Lerp(1f, BehindScale, far);
                card.shade.color = new Color(0f, 0f, 0f, BehindShade * far);
            }
            // First the cards behind, then the one in front (or the one that is nearest to it, on its way).
            for (int i = 0; i < _cards.Count; i++) if (i != _front) _cards[i].rect.SetAsLastSibling();
            if (_front < _cards.Count) _cards[_front].rect.SetAsLastSibling();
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
            dim.gameObject.AddComponent<Swipe>().swiped = Turned;

            _list = NewRect("Cards", SafeAreaFitter.Create(dim));
            _list.anchorMin = _list.anchorMax = _list.pivot = new Vector2(0.5f, 0.5f);
            _list.sizeDelta = new Vector2(CardWidth, TitleHeight + CardHeight + Gap + ButtonHeight);

            var title = Label("Title", _list, 64f, TextAlignmentOptions.Center, Color.white);
            title.text = "Choose a bonus";
            title.fontStyle = FontStyles.Bold;
            Place(title.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -TitleHeight + 16f), new Vector2(0f, 16f));

            // Under the cards: an arrow, the button, an arrow.
            var take = NewRect("Take", _list);
            take.anchorMin = take.anchorMax = take.pivot = new Vector2(0.5f, 0f);
            take.sizeDelta = new Vector2(300f, ButtonHeight);
            take.gameObject.AddComponent<Image>().color = Color.black; // its line
            var face = NewRect("Face", take);
            Place(face, Vector2.zero, Vector2.one, Vector2.one * Edge, Vector2.one * -Edge);
            var faceImage = face.gameObject.AddComponent<Image>();
            var button = take.gameObject.AddComponent<Button>();
            button.targetGraphic = faceImage;
            Steady(button, Yellow);
            button.onClick.AddListener(GameSounds.Click);
            button.onClick.AddListener(Take);
            var label = Label("Label", take, 56f, TextAlignmentOptions.Center, Color.black);
            label.text = "Take";
            label.fontStyle = FontStyles.Bold;
            Place(label.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _left = Arrow(-1);
            _right = Arrow(1);

            _screen.SetActive(false);
        }

        /// <summary>A white arrow as in the sketch: lines of pixels, shorter to the tip.</summary>
        GameObject Arrow(int side)
        {
            const float pixel = 18f;
            var rect = NewRect(side < 0 ? "Left" : "Right", _list);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(side * 225f, 0f);
            rect.sizeDelta = new Vector2(130f, ButtonHeight);
            var area = rect.gameObject.AddComponent<Image>(); // a big place for a finger
            area.color = Color.clear;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = area;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(GameSounds.Click);
            button.onClick.AddListener(() => Turned(side));
            for (int column = 0; column < 3; column++)
            {
                var part = NewRect("Pixel", rect);
                part.anchorMin = part.anchorMax = part.pivot = new Vector2(0.5f, 0.5f);
                part.anchoredPosition = new Vector2(side * (column - 1) * pixel, 0f);
                part.sizeDelta = new Vector2(pixel, pixel * (5 - 2 * column));
                part.gameObject.AddComponent<Image>().raycastTarget = false;
            }
            return rect.gameObject;
        }

        /// <summary>The picture above, the name and what it does below; golden frame.</summary>
        Card NewCard(PerkData perk, int index)
        {
            var rect = NewRect(perk.name, _list);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(CardWidth, CardHeight);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = Color.black;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            // Only brings it to the front, so a tap by mistake takes nothing.
            button.onClick.AddListener(GameSounds.Click);
            button.onClick.AddListener(() => { if (_group.interactable) _front = index; });

            var lower = NewRect("Lower", rect);
            Place(lower, Vector2.zero, new Vector2(1f, 0.5f), Vector2.one * Edge, new Vector2(-Edge, 0f));
            Fill(lower, Olive);
            var line = NewRect("Line", rect);
            Place(line, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(Edge, -Edge / 2f), new Vector2(-Edge, Edge / 2f));
            Fill(line, Gold);
            if (!CardSkin.Apply(image, CardSkin.Bonuses)) UiSkin.Apply(image, buttonSheet, UiSkin.Plain, 5);

            if (perk.tower != null && perk.icon == null)
            {
                Icon(rect, Cut(menuSheet, 32, perk.tower.menuFrame), 32 * IconScale);
                Icon(rect, Cut(emblemSheet, 16, perk.tower.menuEmblem), 16 * IconScale);
            }
            else
            {
                // Some pictures are black like the card, so they may lie on a grey plate.
                if (iconPlate) Icon(rect, UiSkin.Frame(buttonSheet, UiSkin.Plain, 5, sliced: true), 34 * IconScale, sliced: true);
                else
                {
                    var upper = NewRect("Upper", rect);
                    upper.SetSiblingIndex(lower.GetSiblingIndex()); // under the gold line and the frame's corners
                    Place(upper, new Vector2(0f, 0.5f), Vector2.one, new Vector2(Edge, 0f), new Vector2(-Edge, -Edge));
                    Fill(upper, DarkOlive);
                }
                Icon(rect, Cut(perk.icon, perk.iconFrameSize, perk.iconFrame), 32 * IconScale);
            }

            var title = Label("Title", rect, 52f, TextAlignmentOptions.Center, TitleColor);
            title.text = perk.title;
            title.fontStyle = FontStyles.Bold;
            Shrink(title, 34f, 52f);
            Place(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(24f, -100f), new Vector2(-24f, -20f));
            var text = Label("Text", rect, 44f, TextAlignmentOptions.Top, Color.white);
            text.text = Marked(perk.text);
            text.textWrappingMode = TextWrappingModes.Normal;
            Shrink(text, 28f, 44f); // a long text shrinks instead of leaving the card
            Place(text.rectTransform, Vector2.zero, new Vector2(1f, 0.5f), new Vector2(28f, 28f), new Vector2(-28f, -116f));

            var shade = NewRect("Shade", rect);
            Place(shade, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return new Card { perk = perk, rect = rect, shade = Fill(shade, Color.clear) };
        }

        /// <summary>The tower at the start ("Cannon:") and every number get the accent color.</summary>
        static string Marked(string text) =>
            Regex.Replace(text, @"^\w+(?=:)|\d+%?", match => $"<color={Accent}>{match.Value}</color>");

        static Image Fill(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static void Shrink(TMP_Text text, float min, float max)
        {
            text.enableAutoSizing = true;
            text.fontSizeMin = min;
            text.fontSizeMax = max;
        }

        /// <summary>No grey blink while the screen appears.</summary>
        static void Steady(Button button, Color color)
        {
            UiSkin.Tint(button, color);
            var colors = button.colors;
            colors.disabledColor = colors.normalColor;
            button.colors = colors;
        }

        /// <summary>A picture in the middle of the card's upper half.</summary>
        void Icon(Transform card, Sprite sprite, float size, bool sliced = false)
        {
            if (sprite == null) return;
            var rect = NewRect("Icon", card);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.75f);
            rect.sizeDelta = new Vector2(size, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            if (sliced) image.type = Image.Type.Sliced;
            image.preserveAspect = !sliced;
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
