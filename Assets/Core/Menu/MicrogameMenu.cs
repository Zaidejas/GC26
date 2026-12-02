using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace GC26.Core.Menu
{
    /// <summary>
    /// Shell main menu: a header and a grid of game tiles (icon + title), built in code from the registry
    /// that GC26 → Sync Microgames writes. Tapping a tile hides the menu and plays the game through
    /// <see cref="MicrogameRunner"/>; when the game calls exit, the menu comes back.
    /// Icon of a game: Assets/Microgames/&lt;id&gt;/Resources/&lt;id&gt;/&lt;id&gt;_icon.png, PNG 256x256
    /// (optional, a tile with initials otherwise).
    /// </summary>
    [RequireComponent(typeof(MicrogameRunner))]
    public class MicrogameMenu : MonoBehaviour
    {
        [SerializeField] string header = "GAMES";
        [SerializeField, Min(1)] int columns = 3;
        [SerializeField] Color background = new Color32(0x12, 0x14, 0x1A, 0xFF);
        [SerializeField] Color headerColor = new Color32(0x1F, 0x23, 0x2D, 0xFF);
        [SerializeField] Color tileColor = new Color32(0x2A, 0x2F, 0x3B, 0xFF);
        [SerializeField] Color textColor = Color.white;

        const float HeaderHeight = 200f;
        const float Pad = 40f;
        const float Gap = 32f;
        const float LabelHeight = 80f;
        const float FooterHeight = 64f;

        MicrogameRunner runner;
        GameObject view;
        RectTransform safe, headerBleed, content;
        GridLayoutGroup grid;
        Font font;
        float lastWidth = -1f;
        Rect lastSafeArea;
        Vector2Int lastScreen;
        bool playing;

        void Start()
        {
            runner = GetComponent<MicrogameRunner>();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Build();
        }

        void Update()
        {
            ApplySafeArea();

            // Keep tiles square when the window is resized: `columns` tiles per row.
            var width = content ? content.rect.width : 0f;
            if (Mathf.Approximately(width, lastWidth) || width <= 0f) return;
            lastWidth = width;
            var cell = (width - 2 * Pad - Gap * (columns - 1)) / columns;
            grid.constraintCount = columns;
            grid.cellSize = new Vector2(cell, cell + LabelHeight);
        }

        /// <summary>
        /// Header, tiles and version stay inside Screen.safeArea (notch, rounded corners, home bar).
        /// The header colour still runs up under the notch, so the top of the screen is not a black strip.
        /// </summary>
        void ApplySafeArea()
        {
            var area = Screen.safeArea;
            var screen = new Vector2Int(Screen.width, Screen.height);
            if (!safe || (area == lastSafeArea && screen == lastScreen) || screen.x <= 0 || screen.y <= 0) return;
            lastSafeArea = area;
            lastScreen = screen;

            safe.anchorMin = new Vector2(area.xMin / screen.x, area.yMin / screen.y);
            safe.anchorMax = new Vector2(area.xMax / screen.x, area.yMax / screen.y);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            headerBleed.anchorMin = new Vector2(0, area.yMax / screen.y);
            headerBleed.anchorMax = Vector2.one;
            headerBleed.offsetMin = headerBleed.offsetMax = Vector2.zero;
        }

        void Build()
        {
            view = new GameObject("MenuView");
            view.transform.SetParent(transform, false);

            var cam = new GameObject("MenuCamera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            cam.transform.SetParent(view.transform, false);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.orthographic = true;
            cam.cullingMask = 0;

            var es = new GameObject("MenuEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(view.transform, false);

            var canvasGo = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(view.transform, false);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            var root = (RectTransform)canvasGo.transform;

            Stretch(NewImage("Background", root, background).rectTransform);
            headerBleed = NewImage("HeaderBleed", root, headerColor).rectTransform;
            safe = (RectTransform)new GameObject("SafeArea", typeof(RectTransform)).transform;
            safe.SetParent(root, false);
            Stretch(safe);

            // Header
            var head = NewImage("Header", safe, headerColor).rectTransform;
            head.anchorMin = new Vector2(0, 1);
            head.anchorMax = new Vector2(1, 1);
            head.pivot = new Vector2(0.5f, 1);
            head.sizeDelta = new Vector2(0, HeaderHeight);
            var title = NewText("Title", head, header, 84, TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            Stretch(title.rectTransform);

            // Scrollable grid of tiles
            var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect));
            var scrollRt = (RectTransform)scrollGo.transform;
            scrollRt.SetParent(safe, false);
            Stretch(scrollRt);
            scrollRt.offsetMin = new Vector2(0, FooterHeight);
            scrollRt.offsetMax = new Vector2(0, -HeaderHeight);

            // Footer: build version (Player Settings → Version)
            var version = NewText("Version", safe, "v" + Application.version, 32, TextAnchor.MiddleCenter);
            version.color = new Color(textColor.r, textColor.g, textColor.b, 0.5f);
            var vrt = version.rectTransform;
            vrt.anchorMin = Vector2.zero;
            vrt.anchorMax = new Vector2(1, 0);
            vrt.pivot = new Vector2(0.5f, 0);
            vrt.sizeDelta = new Vector2(0, FooterHeight);

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            var viewportRt = (RectTransform)viewport.transform;
            viewportRt.SetParent(scrollRt, false);
            Stretch(viewportRt);

            content = (RectTransform)new GameObject("Content", typeof(RectTransform)).transform;
            content.SetParent(viewportRt, false);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset((int)Pad, (int)Pad, (int)Pad, (int)Pad);
            grid.spacing = new Vector2(Gap, Gap);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.childAlignment = TextAnchor.UpperLeft;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.viewport = viewportRt;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            var games = runner.Registry.games;
            if (games.Length == 0)
            {
                var msg = NewText("Empty", viewportRt, "No games yet.\nGC26 → Sync Microgames", 44, TextAnchor.MiddleCenter);
                msg.color = new Color(textColor.r, textColor.g, textColor.b, 0.6f);
                Stretch(msg.rectTransform);
            }
            foreach (var game in games)
                NewTile(game);
            ApplySafeArea();
        }

        void NewTile(MicrogameManifest game)
        {
            var tile = NewImage(game.id, content, tileColor);
            var button = tile.gameObject.AddComponent<Button>();
            button.targetGraphic = tile;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.88f, 0.9f, 0.95f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            button.colors = colors;
            button.onClick.AddListener(() => StartCoroutine(Run(game)));

            // Icon area: the top square of the tile.
            var iconArea = (RectTransform)new GameObject("IconArea", typeof(RectTransform)).transform;
            iconArea.SetParent(tile.rectTransform, false);
            Stretch(iconArea);
            iconArea.offsetMin = new Vector2(16, LabelHeight);
            iconArea.offsetMax = new Vector2(-16, -16);

            var icon = LoadIcon(game.id);
            if (icon)
            {
                var img = NewImage("Icon", iconArea, Color.white);
                img.sprite = icon;
                img.preserveAspect = true;
                img.raycastTarget = false;
                Stretch(img.rectTransform);
            }
            else
            {
                var hue = (Mathf.Abs(game.id.GetHashCode()) % 360) / 360f;
                var plate = NewImage("IconPlaceholder", iconArea, Color.HSVToRGB(hue, 0.45f, 0.75f));
                plate.raycastTarget = false;
                Stretch(plate.rectTransform);
                var initials = NewText("Initials", plate.rectTransform, Initials(game), 96, TextAnchor.MiddleCenter);
                initials.fontStyle = FontStyle.Bold;
                Stretch(initials.rectTransform);
            }

            var label = NewText("Title", tile.rectTransform, string.IsNullOrEmpty(game.title) ? game.id : game.title, 40, TextAnchor.MiddleCenter);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 20;
            label.resizeTextMaxSize = 40;
            var lrt = label.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = new Vector2(1, 0);
            lrt.pivot = new Vector2(0.5f, 0);
            lrt.offsetMin = new Vector2(12, 0);
            lrt.offsetMax = new Vector2(-12, LabelHeight);
        }

        IEnumerator Run(MicrogameManifest game)
        {
            if (playing) yield break;
            if (!Application.CanStreamedLevelBeLoaded(game.entry_scene))
            {
                Debug.LogError($"[GC26] {game.id}: scene {game.entry_scene} is not in Build Settings. Run GC26 → Sync Microgames.");
                yield break;
            }

            playing = true;
            view.SetActive(false); // the game brings its own camera, EventSystem and listener
            yield return runner.Play(game, score => Debug.Log($"[GC26] {game.id} finished, score {score?.ToString() ?? "none"}"));
            view.SetActive(true);
            playing = false;
        }

        static Sprite LoadIcon(string id)
        {
            var path = $"{id}/{id}_icon";
            var sprite = Resources.Load<Sprite>(path);
            if (sprite) return sprite;
            var tex = Resources.Load<Texture2D>(path);
            return tex ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f)) : null;
        }

        static string Initials(MicrogameManifest game)
        {
            var name = string.IsNullOrEmpty(game.title) ? game.id.Replace("gc26_", "") : game.title;
            var result = "";
            foreach (var word in name.Split(' ', '_', '-'))
                if (word.Length > 0 && result.Length < 2) result += char.ToUpperInvariant(word[0]);
            return result;
        }

        Image NewImage(string name, Transform parent, Color color)
        {
            var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false);
            img.color = color;
            return img;
        }

        Text NewText(string name, Transform parent, string text, int size, TextAnchor align)
        {
            var t = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            t.transform.SetParent(parent, false);
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = textColor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
