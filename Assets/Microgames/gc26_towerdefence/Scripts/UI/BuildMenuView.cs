using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GC26.Towerdefence
{
    /// <summary>One round button in the radial menu.</summary>
    public class RadialItem
    {
        public string Label;
        /// <summary>Second line (price, refund, mode); read every frame so it stays current.</summary>
        public Func<string> Sub;
        public Color Color;
        /// <summary>Frame of the menu sheet drawn as the button; -1 = a plain circle in Color.</summary>
        public int Frame = -1;
        /// <summary>Emblem frame drawn over the button instead of the label (price below the button); -1 = none.</summary>
        public int Emblem = -1;
        /// <summary>A drawing of its own instead of a frame of the menu sheet (the mine); the price goes below it.</summary>
        public Sprite Picture;
        /// <summary>Its greyed-out look while it cannot be used; null = Picture darkened.</summary>
        public Sprite GreyPicture;
        /// <summary>Button is greyed out while this returns false (e.g. not enough gold).</summary>
        public Func<bool> CanUse = () => true;
        public Action Use;
        /// <summary>Range shown while the mouse is over the button; 0 = keep the current preview.</summary>
        public float PreviewRange;
    }

    /// <summary>
    /// The radial menu around a slot: on an empty slot one button per tower (name + cost),
    /// on a built tower Upgrade / Sell / Target. BuildManager decides the items; this only draws them.
    /// Hovering a button with a mouse previews its range (touch screens have no hover).
    /// Buttons use the frames of Menu Sheet (drawn art, shown as drawn); without it, or for an item without a
    /// frame, a circle in the item's color. A ring from the same sheet marks the chosen slot.
    /// </summary>
    public class BuildMenuView : MonoBehaviour
    {
        [SerializeField] PlaceholderArt art;

        [Header("Own art (optional)")]
        [Tooltip("Square frames side by side (e.g. Art/Own/32px/Menu_Build): the ring around the slot, the tower " +
                 "buttons (TowerData.menuFrame), and the Sell / Upgrade / Target buttons.")]
        [SerializeField] Texture2D menuSheet;
        [SerializeField, Min(1)] int menuFrameSize = 32;
        [Tooltip("Tower buttons (squares): canvas units per sheet pixel (whole numbers keep the pixels even), " +
                 "sheet pixels on each side kept free of text (the dashed frame), and the text sizes.")]
        [SerializeField, Min(1)] int towerPixelScale = 7;
        [SerializeField, Min(0)] int towerTextInset = 6;
        [SerializeField, Min(10f)] float towerTitleSize = 40f;
        [SerializeField, Min(10f)] float towerPriceSize = 36f;
        [Tooltip("Sell / Upgrade / Target buttons (circles): the same settings.")]
        [SerializeField, Min(1)] int actionPixelScale = 5;
        [SerializeField, Min(0)] int actionTextInset = 3;
        [SerializeField, Min(10f)] float actionTitleSize = 36f;
        [SerializeField, Min(10f)] float actionPriceSize = 32f;
        [Tooltip("Distance from the slot to the button centers (canvas units).")]
        [SerializeField, Min(50f)] float radius = 240f;
        [SerializeField] int ringFrame = 0;
        [SerializeField] int sellFrame = 6;
        [SerializeField] int upgradeFrame = 7;
        [SerializeField] int targetFrame = 8;
        [Tooltip("Emblems over the tower buttons (e.g. Art/Own/16px/Menu_Emblems), white on transparent, " +
                 "same pixel size as the buttons. TowerData.menuEmblem picks the frame.")]
        [SerializeField] Texture2D emblemSheet;
        [SerializeField, Min(1)] int emblemFrameSize = 16;
        [Tooltip("Ring size compared with one tile on screen.")]
        [SerializeField, Min(0.5f)] float ringTiles = 1.42f;

        [Header("Tower buttons and prices (optional)")]
        [Tooltip("Square frames side by side (Art/Own/32px/Menu_Towers): grey tower icons (TowerData.menuEmblem " +
                 "picks the frame) and the grey plate under them. A tower the player cannot pay for shows these " +
                 "instead of its colored button and white emblem. Same pixel size as the tower buttons.")]
        [SerializeField] Texture2D towerSheet;
        [SerializeField] int towerPlateFrame = 5;
        [Tooltip("Plate behind the price under each tower button (e.g. Art/Own/32px/Panel_Plain): the top-left " +
                 "Plate Frame Size square, stretched with its 1-pixel frame kept. Empty = no plate.")]
        [SerializeField] Texture2D pricePlate;
        [SerializeField, Min(1)] int pricePlateFrameSize = 24;
        [Tooltip("Canvas units per pixel of the price digits (PixelFont) and of the plate frame.")]
        [SerializeField, Min(1)] int pricePixelScale = 3;
        [SerializeField] Color priceColor = Color.white;
        [Tooltip("Not enough gold: the price turns this color.")]
        [SerializeField] Color shortPriceColor = new(1f, 0.3f, 0.26f);

        public int SellFrame => sellFrame;
        public int UpgradeFrame => upgradeFrame;
        public int TargetFrame => targetFrame;

        const float ButtonSize = 170f; // the plain round buttons
        const int PictureScale = 10; // canvas units per pixel of RadialItem.Picture

        Sprite[] _menuFrames;
        Image _slotRing;

        RectTransform _canvasRect;
        CanvasScaler _scaler;
        RectTransform _ring;
        // Each button with what redraws it every frame (price text, greyed or red look).
        readonly List<(Button button, RadialItem item, Action<bool> refresh)> _buttons = new();
        Sprite[] _emblems;
        Sprite[] _towerFrames;
        Sprite _plate;
        Action<float> _preview;

        public bool IsOpen => _ring != null && _ring.gameObject.activeSelf;

        /// <summary>The open menu's button number `index` (the tutorial points at it); null when there is none.</summary>
        public RectTransform ButtonRect(int index) =>
            IsOpen && index >= 0 && index < _buttons.Count ? (RectTransform)_buttons[index].button.transform : null;

        void Awake()
        {
            var canvasGo = new GameObject("BuildMenuCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90; // under the HUD and the pause menu
            _scaler = canvasGo.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.AddComponent<GraphicRaycaster>();
            _canvasRect = (RectTransform)canvasGo.transform;

            _ring = new GameObject("Ring", typeof(RectTransform)).GetComponent<RectTransform>();
            _ring.SetParent(_canvasRect, false);
            _ring.anchorMin = _ring.anchorMax = new Vector2(0.5f, 0.5f);
            _ring.sizeDelta = Vector2.zero;
            _ring.gameObject.SetActive(false);

            if (menuSheet != null && art != null)
                _menuFrames = art.Frames(menuSheet, menuFrameSize, menuFrameSize, new Vector2(0.5f, 0.5f), menuFrameSize);
            if (emblemSheet != null && art != null)
                _emblems = art.Frames(emblemSheet, emblemFrameSize, emblemFrameSize, new Vector2(0.5f, 0.5f), emblemFrameSize);
            if (towerSheet != null && art != null)
                _towerFrames = art.Frames(towerSheet, menuFrameSize, menuFrameSize, new Vector2(0.5f, 0.5f), menuFrameSize);
            if (pricePlate != null)
                _plate = Sprite.Create(pricePlate, new Rect(0, pricePlate.height - pricePlateFrameSize, pricePlateFrameSize, pricePlateFrameSize),
                    new Vector2(0.5f, 0.5f), 100f / pricePixelScale, 0, SpriteMeshType.FullRect, Vector4.one);
            if (MenuFrame(ringFrame) is { } ring)
            {
                // Behind the buttons, and not moved with them when the ring of buttons is pushed off the edge.
                _slotRing = new GameObject("SlotRing", typeof(RectTransform)).AddComponent<Image>();
                _slotRing.rectTransform.SetParent(_canvasRect, false);
                _slotRing.rectTransform.SetAsFirstSibling();
                _slotRing.rectTransform.anchorMin = _slotRing.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                _slotRing.sprite = ring;
                _slotRing.raycastTarget = false;
                _slotRing.gameObject.SetActive(false);
            }
        }

        /// <summary>A frame of the menu sheet, or null without the sheet or for -1.</summary>
        Sprite MenuFrame(int index) =>
            _menuFrames != null && index >= 0 && index < _menuFrames.Length ? _menuFrames[index] : null;

        void Update()
        {
            if (!IsOpen) return;
            foreach (var (button, item, refresh) in _buttons)
            {
                button.interactable = item.CanUse();
                refresh(button.interactable);
            }
        }

        /// <param name="screenPoint">Center of the ring (the slot on screen).</param>
        /// <param name="preview">Called with a range to preview on hover, or 0 when the pointer leaves.</param>
        /// <param name="tilePixels">One map tile in screen pixels, for the ring around the slot.</param>
        public void Open(Vector2 screenPoint, IReadOnlyList<RadialItem> items, Action<float> preview, float tilePixels = 0f)
        {
            _preview = preview;
            // Same scaling rule as the HUD: the short side of the screen is 1080 reference pixels.
            bool portrait = GameView.IsPortrait;
            _scaler.referenceResolution = portrait ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
            _scaler.matchWidthOrHeight = portrait ? 0f : 1f;
            Canvas.ForceUpdateCanvases();

            RebuildButtons(items);

            var uiCamera = GameView.UiCamera(_canvasRect);
            // Keep the whole ring inside the safe area (no notch or rounded corners).
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPoint, uiCamera, out var local);
            if (_slotRing != null && tilePixels > 0f)
            {
                float units = tilePixels / Mathf.Max(0.0001f, _canvasRect.GetComponent<Canvas>().scaleFactor) * ringTiles;
                _slotRing.rectTransform.anchoredPosition = local;
                _slotRing.rectTransform.sizeDelta = new Vector2(units, units);
                _slotRing.gameObject.SetActive(true);
            }
            Rect safe = GameView.SafeArea;
            safe.position += GameView.Area.position;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, safe.min, uiCamera, out var lo);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, safe.max, uiCamera, out var hi);
            float edge = radius + Mathf.Max(ButtonSize, menuFrameSize * Mathf.Max(towerPixelScale, actionPixelScale)) / 2f + 12f;
            if (PixelFont.Ready) edge += PriceHeight + 8f; // prices under the tower buttons
            local.x = lo.x + edge <= hi.x - edge ? Mathf.Clamp(local.x, lo.x + edge, hi.x - edge) : (lo.x + hi.x) / 2f;
            local.y = lo.y + edge <= hi.y - edge ? Mathf.Clamp(local.y, lo.y + edge, hi.y - edge) : (lo.y + hi.y) / 2f;
            _ring.anchoredPosition = local;
            _ring.gameObject.SetActive(true);
            Update();
        }

        public void Close()
        {
            if (_ring != null) _ring.gameObject.SetActive(false);
            if (_slotRing != null) _slotRing.gameObject.SetActive(false);
        }

        void RebuildButtons(IReadOnlyList<RadialItem> items)
        {
            foreach (var (button, _, _) in _buttons) Destroy(button.gameObject);
            _buttons.Clear();

            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                float angle = Mathf.PI / 2f - i * 2f * Mathf.PI / items.Count; // first one on top, then clockwise
                var rect = new GameObject(item.Label, typeof(RectTransform)).GetComponent<RectTransform>();
                rect.SetParent(_ring, false);
                rect.sizeDelta = new Vector2(ButtonSize, ButtonSize);
                rect.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;

                var image = rect.gameObject.AddComponent<Image>();
                bool action = item.Frame == sellFrame || item.Frame == upgradeFrame || item.Frame == targetFrame;
                var drawn = item.Picture != null ? item.Picture : MenuFrame(item.Frame);
                // A tower with its grey look in the tower sheet: colored button + white emblem while affordable,
                // grey plate + grey icon when not; the price on a plate below.
                Sprite greyIcon = !action && drawn != null ? Frame(_towerFrames, item.Emblem) : null;
                Sprite greyPlate = Frame(_towerFrames, towerPlateFrame);
                Sprite whiteEmblem = Frame(_emblems, item.Emblem);
                bool tower = greyIcon != null && greyPlate != null && whiteEmblem != null;
                image.sprite = drawn != null ? drawn : art.Circle;
                image.color = Color.white;
                int scale = action ? actionPixelScale : towerPixelScale;
                if (drawn != null)
                {
                    float size = item.Picture != null ? item.Picture.rect.width * PictureScale : menuFrameSize * scale;
                    rect.sizeDelta = new Vector2(size, size);
                }
                var button = rect.gameObject.AddComponent<Button>();
                var colors = button.colors;
                // Drawn buttons keep their own colors: only darker when pressed, grey when not affordable.
                Color normal = drawn != null ? Color.white : item.Color;
                colors.normalColor = normal;
                colors.highlightedColor = drawn != null ? new Color(0.9f, 0.9f, 0.9f) : Color.Lerp(normal, Color.white, 0.2f);
                colors.pressedColor = Color.Lerp(normal, Color.black, 0.3f);
                colors.selectedColor = normal;
                colors.disabledColor = tower || item.GreyPicture != null ? Color.white // the grey art says it, no extra darkening
                    : drawn != null ? new Color(0.4f, 0.4f, 0.4f, 0.9f) : new Color(0.35f, 0.35f, 0.35f, 0.85f);
                button.colors = colors;
                button.onClick.AddListener(() =>
                {
                    if (item.CanUse()) item.Use?.Invoke();
                });

                if (item.PreviewRange > 0f)
                {
                    var hover = rect.gameObject.AddComponent<EventTrigger>();
                    AddTrigger(hover, EventTriggerType.PointerEnter, () => _preview?.Invoke(item.PreviewRange));
                    AddTrigger(hover, EventTriggerType.PointerExit, () => _preview?.Invoke(0f));
                }

                // Text stays inside the drawn frame; long words shrink to fit instead of running over it.
                float textWidth = drawn != null
                    ? (menuFrameSize - 2 * (action ? actionTextInset : towerTextInset)) * scale
                    : ButtonSize;
                if (tower)
                {
                    var iconImage = Picture(rect, whiteEmblem, emblemFrameSize * scale);
                    var price = PixelFont.Ready
                        ? new PixelNumber(rect, _plate, pricePixelScale, -rect.sizeDelta.y / 2f - 8f) : null;
                    var priceLabel = price == null ? PriceLabel(rect, scale) : null;
                    _buttons.Add((button, item, can =>
                    {
                        image.sprite = can ? drawn : greyPlate;
                        iconImage.sprite = can ? whiteEmblem : greyIcon;
                        iconImage.rectTransform.sizeDelta = Vector2.one * ((can ? emblemFrameSize : menuFrameSize) * scale);
                        string text = item.Sub != null ? item.Sub() : "";
                        price?.Show(text, can ? priceColor : shortPriceColor);
                        if (priceLabel != null)
                        {
                            priceLabel.text = text;
                            priceLabel.color = can ? priceColor : shortPriceColor;
                        }
                    }));
                    continue;
                }

                if (item.Picture != null)
                {
                    var number = PixelFont.Ready
                        ? new PixelNumber(rect, _plate, pricePixelScale, -rect.sizeDelta.y / 2f - 8f) : null;
                    var numberLabel = number == null ? PriceLabel(rect, scale) : null;
                    _buttons.Add((button, item, can =>
                    {
                        if (item.GreyPicture != null) image.sprite = can ? drawn : item.GreyPicture;
                        string text = item.Sub != null ? item.Sub() : "";
                        number?.Show(text, can ? priceColor : shortPriceColor);
                        if (numberLabel == null) return;
                        numberLabel.text = text;
                        numberLabel.color = can ? priceColor : shortPriceColor;
                    }));
                    continue;
                }

                Image emblem = null;
                Sprite emblemSprite = drawn != null && _emblems != null && item.Emblem >= 0 && item.Emblem < _emblems.Length
                    ? _emblems[item.Emblem] : null;
                TMP_Text sub;
                if (emblemSprite != null)
                {
                    // Emblem in the middle at the button's pixel size; the price under the button, outside it.
                    emblem = new GameObject("Emblem", typeof(RectTransform)).AddComponent<Image>();
                    emblem.rectTransform.SetParent(rect, false);
                    emblem.rectTransform.sizeDelta = Vector2.one * (emblemFrameSize * scale);
                    emblem.sprite = emblemSprite;
                    emblem.raycastTarget = false;
                    sub = Label(rect, "", action ? actionPriceSize : towerPriceSize, new Color(1f, 0.84f, 0.31f), rect.sizeDelta.x);
                    sub.rectTransform.anchoredPosition = new Vector2(0f, -rect.sizeDelta.y / 2f - 24f);
                }
                else
                {
                    var title = Label(rect, item.Label, action ? actionTitleSize : towerTitleSize, Color.white, textWidth);
                    title.rectTransform.anchoredPosition = new Vector2(0f, 18f);
                    sub = Label(rect, "", action ? actionPriceSize : towerPriceSize, new Color(1f, 0.84f, 0.31f), textWidth);
                    sub.rectTransform.anchoredPosition = new Vector2(0f, -26f);
                }

                var subLabel = sub;
                var emblemImage = emblem;
                _buttons.Add((button, item, can =>
                {
                    // The emblem greys out with its button.
                    if (emblemImage != null) emblemImage.color = can ? Color.white : new Color(0.5f, 0.5f, 0.5f, 0.9f);
                    subLabel.text = item.Sub != null ? item.Sub() : "";
                }));
            }
        }

        /// <summary>Height of the price under a tower button with its plate (canvas units).</summary>
        float PriceHeight => (PixelFont.Height + 6) * pricePixelScale;

        /// <summary>Without the digit sheet: the price under the button in the font.</summary>
        TMP_Text PriceLabel(RectTransform rect, int scale)
        {
            var label = Label(rect, "", towerPriceSize, priceColor, rect.sizeDelta.x);
            label.rectTransform.anchoredPosition = new Vector2(0f, -rect.sizeDelta.y / 2f - 24f);
            return label;
        }

        static Sprite Frame(Sprite[] frames, int index) =>
            frames != null && index >= 0 && index < frames.Length ? frames[index] : null;

        static Image Picture(Transform parent, Sprite sprite, float size)
        {
            var image = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.sizeDelta = Vector2.one * size;
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>
        /// A price drawn with PixelFont (outlined glyphs) on a small plate, hanging under a point; one image per glyph.
        /// </summary>
        class PixelNumber
        {
            readonly RectTransform _root;
            readonly Image _plate;
            readonly int _scale;
            readonly List<Image> _images = new();
            string _shown;

            public PixelNumber(Transform parent, Sprite plate, int scale, float top)
            {
                _root = new GameObject("Price", typeof(RectTransform)).GetComponent<RectTransform>();
                _root.SetParent(parent, false);
                _root.anchoredPosition = new Vector2(0f, top);
                _root.sizeDelta = Vector2.zero;
                _scale = scale;
                if (plate != null)
                {
                    _plate = Picture(_root, plate, 0f);
                    _plate.type = Image.Type.Sliced;
                    _plate.rectTransform.pivot = new Vector2(0.5f, 1f);
                }
            }

            public void Show(string text, Color color)
            {
                if (text != _shown)
                {
                    _shown = text;
                    int width = -1; // in glyph pixels, no gap after the last one
                    foreach (char c in text) width += PixelFont.Advance(c);
                    width = Mathf.Max(0, width);
                    // Plate: its 1-pixel frame, then the glyph outline and room around the digits
                    // (4 pixels on each side, 3 above and below).
                    var plateSize = new Vector2((width + 8) * _scale, (PixelFont.Height + 6) * _scale);
                    if (_plate != null)
                    {
                        _plate.gameObject.SetActive(text.Length > 0);
                        _plate.rectTransform.sizeDelta = plateSize;
                    }
                    while (_images.Count < text.Length) _images.Add(Picture(_root, null, 0f));
                    float x = -width * _scale / 2f - _scale; // left edge of the first cell (glyph starts 1 pixel in)
                    float y = -plateSize.y / 2f - PixelFont.Rows * _scale / 2f;
                    for (int i = 0; i < _images.Count; i++)
                    {
                        bool used = i < text.Length && PixelFont.Glyph(text[i], true) != null;
                        _images[i].gameObject.SetActive(used);
                        if (!used) continue;
                        var image = _images[i];
                        image.sprite = PixelFont.Glyph(text[i], true);
                        image.rectTransform.pivot = Vector2.zero;
                        image.rectTransform.sizeDelta = new Vector2(PixelFont.Cell, PixelFont.Rows) * _scale;
                        image.rectTransform.anchoredPosition = new Vector2(x, y);
                        x += PixelFont.Advance(text[i]) * _scale;
                    }
                }
                foreach (var image in _images) image.color = color;
            }
        }

        static void AddTrigger(EventTrigger trigger, EventTriggerType type, Action action)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => action());
            trigger.triggers.Add(entry);
        }

        static TMP_Text Label(Transform parent, string text, float size, Color color, float width)
        {
            var label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            TowerdefenceFont.Apply(label);
            label.transform.SetParent(parent, false);
            label.rectTransform.sizeDelta = new Vector2(width, 50f);
            label.enableAutoSizing = true;
            label.fontSizeMin = size * 0.5f;
            label.fontSizeMax = size;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            // Black outline, as on the HUD numbers, so names and prices read on bright buttons too.
            label.outlineWidth = 0.22f;
            label.outlineColor = new Color32(0, 0, 0, 255);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            PixelLabel.Attach(label); // "+75" and the upgrade price in the drawn digits
            return label;
        }
    }
}
