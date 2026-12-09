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

        public int SellFrame => sellFrame;
        public int UpgradeFrame => upgradeFrame;
        public int TargetFrame => targetFrame;

        const float ButtonSize = 170f; // the plain round buttons

        Sprite[] _menuFrames;
        Image _slotRing;

        RectTransform _canvasRect;
        CanvasScaler _scaler;
        RectTransform _ring;
        readonly List<(Button button, TMP_Text sub, RadialItem item, Image emblem)> _buttons = new();
        Sprite[] _emblems;
        Action<float> _preview;

        public bool IsOpen => _ring != null && _ring.gameObject.activeSelf;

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
            foreach (var (button, sub, item, emblem) in _buttons)
            {
                button.interactable = item.CanUse();
                // The emblem greys out with its button.
                if (emblem != null) emblem.color = button.interactable ? Color.white : new Color(0.5f, 0.5f, 0.5f, 0.9f);
                sub.text = item.Sub != null ? item.Sub() : "";
            }
        }

        /// <param name="screenPoint">Center of the ring (the slot on screen).</param>
        /// <param name="preview">Called with a range to preview on hover, or 0 when the pointer leaves.</param>
        /// <param name="tilePixels">One map tile in screen pixels, for the ring around the slot.</param>
        public void Open(Vector2 screenPoint, IReadOnlyList<RadialItem> items, Action<float> preview, float tilePixels = 0f)
        {
            _preview = preview;
            // Same scaling rule as the HUD: the short side of the screen is 1080 reference pixels.
            bool portrait = Screen.height > Screen.width;
            _scaler.referenceResolution = portrait ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
            _scaler.matchWidthOrHeight = portrait ? 0f : 1f;
            Canvas.ForceUpdateCanvases();

            RebuildButtons(items);

            // Keep the whole ring inside the safe area (no notch or rounded corners).
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPoint, null, out var local);
            if (_slotRing != null && tilePixels > 0f)
            {
                float units = tilePixels / Mathf.Max(0.0001f, _canvasRect.lossyScale.x) * ringTiles;
                _slotRing.rectTransform.anchoredPosition = local;
                _slotRing.rectTransform.sizeDelta = new Vector2(units, units);
                _slotRing.gameObject.SetActive(true);
            }
            Rect safe = Screen.safeArea;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, safe.min, null, out var lo);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, safe.max, null, out var hi);
            float edge = radius + Mathf.Max(ButtonSize, menuFrameSize * Mathf.Max(towerPixelScale, actionPixelScale)) / 2f + 12f;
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
            foreach (var (button, _, _, _) in _buttons) Destroy(button.gameObject);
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
                var drawn = MenuFrame(item.Frame);
                image.sprite = drawn != null ? drawn : art.Circle;
                image.color = Color.white;
                bool action = item.Frame == sellFrame || item.Frame == upgradeFrame || item.Frame == targetFrame;
                int scale = action ? actionPixelScale : towerPixelScale;
                if (drawn != null)
                {
                    float size = menuFrameSize * scale;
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
                colors.disabledColor = drawn != null ? new Color(0.4f, 0.4f, 0.4f, 0.9f) : new Color(0.35f, 0.35f, 0.35f, 0.85f);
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

                _buttons.Add((button, sub, item, emblem));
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
            return label;
        }
    }
}
