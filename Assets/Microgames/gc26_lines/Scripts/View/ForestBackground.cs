using UnityEngine;
using UnityEngine.UI;

namespace GC26.Lines.View
{
    /// <summary>
    /// The dim magic forest behind every screen (GDD → Art), exported from the prototype. The start screen
    /// shows the version with tall glowing mushrooms; the game, How to play and Leaderboard show the plain
    /// one, so nothing sits behind the board or the buttons. The picture covers the whole screen (cropped
    /// at the top and bottom on 16:9, at the sides on 20:9), like CSS "background-size: cover". Each picture is
    /// two halves of 1024×1024 (the exam allows no texture over 1024), drawn edge to edge as one 1024×2048 picture.
    /// </summary>
    public sealed class ForestBackground : MonoBehaviour
    {
        public const string MenuArt = "gc26_lines/Backgrounds/forest_menu", PlainArt = "gc26_lines/Backgrounds/forest_plain";
        public const string TopHalf = "_top", BottomHalf = "_bottom";

        RectTransform picture;
        Image top, bottom;
        Sprite menuTop, menuBottom, plainTop, plainBottom;
        Vector2 screenSize = new Vector2(1080, 1920);

        public bool ShowsMenuVersion { get; private set; }
        /// <summary>The top half on show (tests).</summary>
        public Sprite Current => top.sprite;
        public Sprite CurrentBottom => bottom.sprite;

        public static ForestBackground Create(Camera camera)
        {
            var go = new GameObject("Forest background");
            var view = go.AddComponent<ForestBackground>();
            view.Build(camera);
            return view;
        }

        void Build(Camera camera)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 9f;
            canvas.sortingOrder = -100; // behind the board and every other screen
            gameObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

            picture = (RectTransform)new GameObject("Picture", typeof(RectTransform)).transform;
            picture.SetParent(transform, false);
            picture.anchorMin = picture.anchorMax = picture.pivot = new Vector2(0.5f, 0.5f);
            top = Half("Top", 0.5f, 1f);
            bottom = Half("Bottom", 0f, 0.5f);
            menuTop = Resources.Load<Sprite>(MenuArt + TopHalf);
            menuBottom = Resources.Load<Sprite>(MenuArt + BottomHalf);
            plainTop = Resources.Load<Sprite>(PlainArt + TopHalf);
            plainBottom = Resources.Load<Sprite>(PlainArt + BottomHalf);
            bool art = menuTop != null && menuBottom != null && plainTop != null && plainBottom != null;
            top.enabled = bottom.enabled = art; // without the art, the camera colour shows
            Show(menu: true);
        }

        // One half of the picture: it fills the top or the bottom half of the picture's rectangle.
        Image Half(string name, float fromY, float toY)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(picture, false);
            rt.anchorMin = new Vector2(0f, fromY);
            rt.anchorMax = new Vector2(1f, toY);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var half = rt.gameObject.AddComponent<Image>();
            half.raycastTarget = false;
            return half;
        }

        public void ApplyLayout(BoardLayout layout)
        {
            screenSize = layout.ScreenSize;
            Fit();
        }

        /// <summary>The start screen's version (with mushrooms) or the plain one for the other screens.</summary>
        public void Show(bool menu)
        {
            ShowsMenuVersion = menu;
            top.sprite = menu ? menuTop : plainTop;
            bottom.sprite = menu ? menuBottom : plainBottom;
            Fit();
        }

        void Fit()
        {
            if (top.sprite == null || bottom.sprite == null) return;
            var art = new Vector2(top.sprite.rect.width, top.sprite.rect.height + bottom.sprite.rect.height);
            float scale = Mathf.Max(screenSize.x / art.x, screenSize.y / art.y);
            picture.sizeDelta = art * scale;
            picture.anchoredPosition = Vector2.zero;
        }
    }
}
