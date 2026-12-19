using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GC26.Towerdefence
{
    /// <summary>
    /// Own pixel-art buttons (Art/Own/32px/UI_Buttons): 32x32 frames side by side. Used by the HUD, the main menu,
    /// the settings and the debug menu. Plain frames (grey, green, purple) have a 1 px black frame and are
    /// stretched as 9-slice, so a button of any size keeps the frame one sheet pixel thick.
    /// Without the sheet every screen keeps its plain colours.
    /// </summary>
    public static class UiSkin
    {
        public const int FrameSize = 32;

        // Frames of the sheet, left to right.
        public const int Pause = 0;
        public const int Speed1 = 1;
        public const int Speed2 = 2;
        public const int Plain = 3;          // grey: buttons with text, hints
        public const int ScreenAuto = 4;
        public const int ScreenPortrait = 5;
        public const int ScreenLandscape = 6;
        public const int Debug = 7;          // frame 8 is the same drawing (a future animation)
        public const int DebugPanel = 9;     // dark purple
        public const int DebugButton = 10;   // light purple
        public const int Green = 11;         // Play, Settings, chosen On / Off
        public const int Back = 12;          // settings: back
        public const int BackPressed = 13;

        /// <summary>The DEBUG drawing inside its frame (left, bottom, width, height in sheet pixels).</summary>
        public static readonly RectInt DebugTrim = new(4, 12, 23, 9);

        /// <summary>Darker look of a choice that is not picked (Auto / upright / sideways).</summary>
        public static readonly Color NotChosen = new(0.5f, 0.5f, 0.5f, 1f);

        static readonly Dictionary<(Texture2D, int, int, bool, RectInt), Sprite> Cache = new();

        /// <summary>
        /// A frame of the sheet. Sliced frames get a 1 px border, and `pixelScale` canvas units per sheet pixel,
        /// so the border stays that thick however big the button is.
        /// </summary>
        public static Sprite Frame(Texture2D sheet, int index, int pixelScale = 1, bool sliced = false, RectInt trim = default)
        {
            if (sheet == null || index < 0 || (index + 1) * FrameSize > sheet.width) return null;
            var key = (sheet, index, sliced ? pixelScale : 0, sliced, trim);
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;

            var area = trim.width > 0
                ? new Rect(index * FrameSize + trim.x, sheet.height - FrameSize + trim.y, trim.width, trim.height)
                : new Rect(index * FrameSize, sheet.height - FrameSize, FrameSize, FrameSize);
            var sprite = sliced
                ? Sprite.Create(sheet, area, new Vector2(0.5f, 0.5f), 100f / Mathf.Max(1, pixelScale), 0,
                    SpriteMeshType.FullRect, Vector4.one)
                : Sprite.Create(sheet, area, new Vector2(0.5f, 0.5f), FrameSize, 0, SpriteMeshType.FullRect);
            sprite.name = $"{sheet.name}_{index}";
            Cache[key] = sprite;
            return sprite;
        }

        /// <summary>
        /// Puts a frame on a button: the drawing carries the colour, so the button only darkens it a little
        /// when hovered or pressed. False (and nothing changes) without the sheet.
        /// </summary>
        public static bool Apply(Button button, Texture2D sheet, int index, int pixelScale, bool sliced, RectInt trim = default)
        {
            var sprite = Frame(sheet, index, pixelScale, sliced, trim);
            if (sprite == null || button == null) return false;
            var image = (Image)button.targetGraphic;
            image.sprite = sprite;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.color = Color.white;
            Tint(button, Color.white);
            return true;
        }

        /// <summary>Button colours over a drawn frame: `tint` normally, a bit darker on hover and press.</summary>
        public static void Tint(Button button, Color tint)
        {
            var colors = button.colors;
            colors.normalColor = colors.selectedColor = tint;
            colors.highlightedColor = tint * new Color(0.9f, 0.9f, 0.9f, 1f);
            colors.pressedColor = tint * new Color(0.7f, 0.7f, 0.7f, 1f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.9f);
            colors.colorMultiplier = 1f;
            button.colors = colors;
        }

        /// <summary>A sliced frame as a plain background (hints, panels).</summary>
        public static bool Apply(Image image, Texture2D sheet, int index, int pixelScale)
        {
            var sprite = Frame(sheet, index, pixelScale, sliced: true);
            if (sprite == null || image == null) return false;
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            return true;
        }
    }

    /// <summary>
    /// Own backs of the cards (TowerdefenceGame.CardSheet, Art/Own/16px/Cards), one per kind, in the order of the
    /// sections of How to play; also on the cards that come up in a level (new enemy, the mine, bonuses).
    /// 16x16 frames, stretched by the middle: two sheet pixels on each side keep their size.
    /// </summary>
    public static class CardSkin
    {
        public const int Towers = 0, Enemies = 1, Bonuses = 2, Map = 3, Other = 4;

        const int FrameSize = 16;
        /// <summary>Canvas units per sheet pixel.</summary>
        const int Scale = 8;

        static readonly Dictionary<(Texture2D, int), Sprite> Cache = new();

        /// <summary>
        /// Puts the back on a card. False (and nothing changes) without the sheet. The golden one also gets its
        /// notches as children, so call it once on a new (or emptied) card, before its texts are made.
        /// </summary>
        public static bool Apply(Image card, int kind)
        {
            var game = Object.FindAnyObjectByType<TowerdefenceGame>();
            var sheet = game != null ? game.CardSheet : null;
            if (card == null || sheet == null || (kind + 1) * FrameSize > sheet.width) return false;
            card.sprite = Cut(sheet, kind, new Rect(kind * FrameSize, sheet.height - FrameSize, FrameSize, FrameSize), 2f);
            card.type = Image.Type.Sliced;
            card.color = Color.white;
            if (kind == Bonuses)
            {
                var gold = Cut(sheet, -1, new Rect(kind * FrameSize + 7, sheet.height - 1, 2, 1), 0f);
                Notch(card.transform, gold, new Vector2(0.5f, 1f), new Vector2(2f, 1f));
                Notch(card.transform, gold, new Vector2(0.5f, 0f), new Vector2(2f, 1f));
                Notch(card.transform, gold, new Vector2(0f, 0.5f), new Vector2(1f, 2f));
                Notch(card.transform, gold, new Vector2(1f, 0.5f), new Vector2(1f, 2f));
            }
            return true;
        }

        static Sprite Cut(Texture2D sheet, int key, Rect area, float border)
        {
            if (Cache.TryGetValue((sheet, key), out var sprite) && sprite != null) return sprite;
            sprite = Sprite.Create(sheet, area, new Vector2(0.5f, 0.5f), 100f / Scale, 0, SpriteMeshType.FullRect, Vector4.one * border);
            sprite.name = $"{sheet.name}_{key}";
            return Cache[(sheet, key)] = sprite;
        }

        /// <summary>A bit of the frame in the middle of a side, right inside its line.</summary>
        static void Notch(Transform card, Sprite sprite, Vector2 side, Vector2 size)
        {
            var rect = (RectTransform)new GameObject("Notch", typeof(RectTransform)).transform;
            rect.SetParent(card, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = side;
            rect.anchoredPosition = new Vector2(1f - side.x * 2f, 1f - side.y * 2f) * Scale;
            rect.sizeDelta = size * Scale;
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
        }
    }
}
