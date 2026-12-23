using System.Collections.Generic;
using System.Globalization;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static GC26.Findepair.FindepairUIKit;

namespace GC26.Findepair.Editor
{
    /// <summary>
    /// Writes Prefabs/FindepairCanvas.prefab: every screen of the game (splash, menu, board + HUD, pause, win,
    /// settings, how to play, debug) laid out for a 1080 x 1920 reference. The prefab is the layout from then on:
    /// edit it in Unity, and FindepairUI only finds its parts by name and connects the buttons.
    /// Baking again starts the prefab over from this code, so manual edits to it are lost.
    /// </summary>
    public class FindepairUILayout
    {
        public const string PrefabPath = "Assets/Microgames/" + FindepairGame.Id + "/Prefabs/FindepairCanvas.prefab";
        const string MaterialDir = "Assets/Microgames/" + FindepairGame.Id + "/Prefabs/Materials";

        readonly FindepairArt _art;
        readonly Dictionary<string, Material> _neon = new Dictionary<string, Material>();
        RectTransform _canvas;

        FindepairUILayout(FindepairArt art) { _art = art; }

        public const string ScreenDir = "Assets/Microgames/" + FindepairGame.Id + "/Prefabs/Screens";
        public const string CardPrefabPath = "Assets/Microgames/" + FindepairGame.Id + "/Prefabs/FindepairCard.prefab";

        /// <summary>Builds the whole UI from code and saves it as the prefab, each screen a prefab of its own (overwrites them).</summary>
        public static GameObject Bake(FindepairArt art)
        {
            var layout = new FindepairUILayout(art);
            var root = new GameObject("Temp");
            try
            {
                var canvas = layout.Build(root.transform);
                Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
                SplitScreens(canvas.gameObject, overwrite: true);
                var prefab = PrefabUtility.SaveAsPrefabAsset(canvas.gameObject, PrefabPath);
                AssetDatabase.SaveAssets();
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // ---------- Screen prefabs ----------

        static string ScreenPath(FindepairScreen id) => $"{ScreenDir}/FindepairScreen{id}.prefab";

        /// <summary>
        /// Gives the canvas prefab one nested prefab per screen (Prefabs/Screens/FindepairScreenMenu.prefab, ...),
        /// made from the screens already in it, so edits made to the canvas prefab are kept.
        /// Does nothing when the screens are prefabs already.
        /// </summary>
        public static void EnsureScreenPrefabs()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null) return;
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                if (SplitScreens(root, overwrite: false)) PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>Turns each screen under <paramref name="canvas"/> into a prefab instance. True if any changed.</summary>
        static bool SplitScreens(GameObject canvas, bool overwrite)
        {
            bool changed = false;
            Directory.CreateDirectory(ScreenDir);
            foreach (Transform child in canvas.transform)
            {
                var tag = child.GetComponent<FindepairScreenTag>();
                if (tag == null)
                {
                    if (!System.Enum.TryParse(child.name, out FindepairScreen id)) continue;
                    tag = child.gameObject.AddComponent<FindepairScreenTag>();
                    tag.screen = id;
                }
                if (PrefabUtility.IsAnyPrefabInstanceRoot(child.gameObject)) continue;
                string path = ScreenPath(tag.screen);
                if (!overwrite && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                {
                    Debug.LogError($"[{FindepairGame.Id}] {path} exists but the canvas doesn't use it; left as is");
                    continue;
                }
                // The asset is saved active, so it opens normally; the canvas keeps its own on/off state as an override.
                bool active = child.gameObject.activeSelf;
                string name = child.name;
                child.gameObject.SetActive(true);
                PrefabUtility.SaveAsPrefabAssetAndConnect(child.gameObject, path, InteractionMode.AutomatedAction);
                child.name = name;
                child.gameObject.SetActive(active);
                changed = true;
            }
            return changed;
        }

        // ---------- Card prefab ----------

        /// <summary>Builds Prefabs/FindepairCard.prefab from code (overwrites it): one face-down card, no picture yet.</summary>
        public static Card BakeCard(FindepairArt art)
        {
            var rt = new GameObject("FindepairCard", typeof(RectTransform)).GetComponent<RectTransform>();
            try
            {
                rt.sizeDelta = new Vector2(300, 400); // the board sets the real size
                var hit = rt.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                var group = rt.gameObject.AddComponent<CanvasGroup>();

                var glow = Img("Glow", rt, art.glow, Alpha(Pink, 0.6f), true, 0.9f);
                glow.rectTransform.Stretch(-34, -34, -34, -34);

                // Body is what flips; its rounded mask clips the pictures to the card shape.
                var body = Rect("Body", rt).Stretch();
                var mask = body.gameObject.AddComponent<Image>();
                mask.sprite = art.rounded;
                mask.type = Image.Type.Sliced;
                mask.pixelsPerUnitMultiplier = 1f / 0.55f;
                mask.raycastTarget = false;
                body.gameObject.AddComponent<Mask>().showMaskGraphic = false;

                var back = Img("Back", body, art.cardBack, Color.white);
                back.rectTransform.Stretch();

                var front = Img("Front", body, null, Bg);
                front.rectTransform.Stretch();
                var pic = Img("Art", front.transform, art.cards.Length > 0 ? art.cards[0].front : null, Color.white);
                pic.preserveAspect = true;
                pic.rectTransform.Stretch(6, 6, 6, 6);
                front.gameObject.SetActive(false);

                // Glint: a slanted light band that sweeps across the back while the board sits idle.
                var shine = Img("Glint", body, null, new Color(1f, 1f, 1f, 0.38f));
                shine.rectTransform.localRotation = Quaternion.Euler(0, 0, -22f);
                shine.enabled = false;

                var frame = Img("Frame", body, art.frame, Pink, true, 0.55f);
                frame.rectTransform.Stretch();

                // Push pin: the card is "pinned" to the cork board.
                var pin = Img("Pin", rt, art.circle, Pink);
                pin.rectTransform.anchorMin = pin.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                pin.rectTransform.sizeDelta = new Vector2(30, 30);
                pin.rectTransform.anchoredPosition = new Vector2(0, -2);
                var pinShine = Img("Shine", pin.transform, art.circle, new Color(1, 1, 1, 0.85f));
                pinShine.rectTransform.anchorMin = pinShine.rectTransform.anchorMax = new Vector2(0.35f, 0.65f);
                pinShine.rectTransform.sizeDelta = new Vector2(10, 10);

                var button = rt.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.targetGraphic = hit;

                var card = rt.gameObject.AddComponent<Card>();
                var so = new SerializedObject(card);
                so.FindProperty("body").objectReferenceValue = body;
                so.FindProperty("back").objectReferenceValue = back.gameObject;
                so.FindProperty("front").objectReferenceValue = front.gameObject;
                so.FindProperty("picture").objectReferenceValue = pic;
                so.FindProperty("frame").objectReferenceValue = frame;
                so.FindProperty("glow").objectReferenceValue = glow;
                so.FindProperty("shine").objectReferenceValue = shine;
                so.FindProperty("group").objectReferenceValue = group;
                so.FindProperty("button").objectReferenceValue = button;
                so.ApplyModifiedPropertiesWithoutUndo();

                Directory.CreateDirectory(Path.GetDirectoryName(CardPrefabPath));
                var prefab = PrefabUtility.SaveAsPrefabAsset(rt.gameObject, CardPrefabPath);
                AssetDatabase.SaveAssets();
                return prefab.GetComponent<Card>();
            }
            finally
            {
                Object.DestroyImmediate(rt.gameObject);
            }
        }

        RectTransform Build(Transform parent)
        {
            _canvas = Rect("FindepairCanvas", parent);
            var canvas = _canvas.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100; // above the GC26 shell menu
            var scaler = _canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            _canvas.gameObject.AddComponent<GraphicRaycaster>();

            BuildSplash();
            BuildMenu();
            BuildGame();
            BuildSettings();
            BuildFps();

            // In Edit mode the menu is the one shown; the game switches screens itself at runtime.
            foreach (Transform screen in _canvas)
                screen.gameObject.SetActive(screen.name == nameof(FindepairScreen.Menu));
            return _canvas;
        }

        // ---------- Neon text: shared material assets, so the prefab keeps the glow ----------

        TextMeshProUGUI Neon(TextMeshProUGUI t, Color glow, float softness = 0.6f, float dilate = 0.45f)
        {
            string key = string.Format(CultureInfo.InvariantCulture, "{0}_{1:0.00}_{2:0.00}",
                ColorUtility.ToHtmlStringRGBA(glow), softness, dilate);
            if (!_neon.TryGetValue(key, out var mat))
            {
                Directory.CreateDirectory(MaterialDir);
                string path = $"{MaterialDir}/FindepairNeon_{key}.mat";
                mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(t.fontSharedMaterial);
                    AssetDatabase.CreateAsset(mat, path);
                }
                else mat.CopyPropertiesFromMaterial(t.fontSharedMaterial);
                SetNeon(mat, glow, softness, dilate);
                EditorUtility.SetDirty(mat);
                _neon[key] = mat;
            }
            t.fontSharedMaterial = mat;
            return t;
        }

        // ---------- Screens ----------

        RectTransform MakeScreen(FindepairScreen id, Sprite background, float darken)
        {
            var rt = Rect(id.ToString(), _canvas).Stretch();
            var bg = Img("Background", rt, null, Bg);
            bg.rectTransform.Stretch();
            if (background != null)
            {
                var pic = Img("Picture", rt, background, Color.white);
                pic.rectTransform.anchorMin = pic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                var fit = pic.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; // "cover"
                fit.aspectRatio = background.rect.width / background.rect.height;
                Img("Darken", rt, null, Alpha(Bg, darken)).rectTransform.Stretch();
            }
            return rt;
        }

        static RectTransform SafeContent(RectTransform screen, string name = "Content")
        {
            // Stretched here so Edit mode shows the full screen; SafeAreaFitter fits it to the notch at runtime.
            var safe = Rect("SafeArea", screen).Stretch();
            safe.gameObject.AddComponent<SafeAreaFitter>();
            return Rect(name, safe).Stretch(40, 0, 40, 0);
        }

        Button UIButton(string name, Transform parent, string label, Color accent, float width = 560, float height = 140, float fontSize = 46)
        {
            var b = FindepairUIKit.Button(name, parent, label, accent, _art, null, width, height, fontSize);
            var text = b.transform.Find("Label").GetComponent<TextMeshProUGUI>();
            Neon(text, Alpha(accent, 0.9f), 0.7f, 0.3f);
            return b;
        }

        void BuildSplash()
        {
            var s = MakeScreen(FindepairScreen.Splash, null, 0);
            var content = SafeContent(s);
            var logo = Neon(Text("Logo", content, "EMO PARTY", 150, Color.white, FontStyles.Bold | FontStyles.Italic), Pink, 0.75f, 0.5f);
            logo.rectTransform.Place(0.5f, 0.5f, 1000, 300, 6);
            var tap = s.gameObject.AddComponent<Button>(); // tap anywhere skips the splash
            tap.transition = Selectable.Transition.None;
            var bg = s.GetComponentInChildren<Image>();
            bg.raycastTarget = true;
            tap.targetGraphic = bg;
        }

        void BuildMenu()
        {
            var s = MakeScreen(FindepairScreen.Menu, _art.menuWall, 0.55f);
            var glow = Img("PinkGlow", s, _art.flash, Alpha(Pink, 0.25f));
            glow.rectTransform.Place(0.5f, 0.62f, 1600, 1600);

            var decor = Rect("Decor", s).Stretch();
            Sticker(decor, _art.star, Cyan, 0.12f, 0.91f, 100, 18);
            Sticker(decor, _art.heart, Pink, 0.86f, 0.92f, 120, -14);
            Sticker(decor, _art.bolt, Acid, 0.13f, 0.25f, 100, 8);
            Graffiti(decor, _art.graffitiXoxo, "XOXO 2006", Violet, 0.07f, 0.66f, 40, 80);
            Graffiti(decor, _art.graffitiNeverGrowUp, "never grow up", Pink2, 0.76f, 0.09f, 42, 6);
            Flyer(decor, _art.flyerBandWanted, "Band wanted", "drummer, own fringe a must", false, 0.79f, 0.81f, -7);
            Flyer(decor, _art.flyerGig, "Gig", "Friday, garage #3", true, 0.80f, 0.20f, 5);
            Flyer(decor, _art.flyerMixtape, "Mixtape", "will swap CD for a tape", false, 0.20f, 0.10f, 9);

            var content = SafeContent(s);
            var col = Rect("Column", content).Stretch();
            Column(col, 40);
            var logo = Rect("Logo", col);
            logo.Size(900, 470);
            var title = Neon(Text("Title", logo, "EMO\nPARTY", 160, Color.white, FontStyles.Bold | FontStyles.Italic), Pink, 0.75f, 0.5f);
            title.lineSpacing = -28;
            title.rectTransform.Place(0.5f, 0.6f, 900, 380, 6);
            var sub = Neon(Text("Subtitle", logo, "find the pair", 46, Cyan), Alpha(Cyan, 0.8f), 0.7f, 0.2f);
            sub.characterSpacing = 30;
            sub.rectTransform.Place(0.5f, 0.06f, 900, 70, 6);

            UIButton("Play", col, "Play", Pink);
            UIButton("Settings", col, "Settings", Cyan);
            // RULES.md rule 9. Shown only inside the GC26 shell (FindepairUI hides it when the game runs on its own).
            UIButton("Lobby", col, "Lobby", Cyan);
            Text("Record", col, "", 36, Muted).Size(900, 60);
            VersionLabel(content);
            BuildExitConfirm(s);
        }

        void BuildExitConfirm(RectTransform screen)
        {
            var col = Overlay(screen, "ConfirmExit");
            Neon(Text("Question", col, "Exit the game?", 72, Color.white, FontStyles.Bold | FontStyles.Italic), Pink).Size(1000, 120);
            Text("Note", col, "Your record is saved.", 44, Muted).Size(900, 90);
            UIButton("Yes", col, "Yes, exit", Pink);
            UIButton("No", col, "No", Cyan);
        }

        void BuildGame()
        {
            var s = MakeScreen(FindepairScreen.Game, _art.boardCork, 0.66f);
            var edge = Img("CorkFrame", s, _art.frame, Hex("#3B2718"), true, 0.4f);
            edge.rectTransform.Stretch(-6, -6, -6, -6);

            var decor = Rect("Decor", s).Stretch();
            Note(decor, _art.noteMemoryTournament, "Memory tournament", Pink2, 0.12f, 0.83f, 8);
            Note(decor, _art.noteGameOfTheWeek, "Game of the week", Cyan, 0.90f, 0.50f, -6);
            Note(decor, _art.noteMp3, "Don't forget the MP3 charger", Acid, 0.16f, 0.10f, -5);
            PolaroidDeco(decor, 0.84f, 0.13f, 10);
            PolaroidDeco(decor, 0.07f, 0.42f, -8);

            var content = SafeContent(s);

            // HUD: moves, time, pause
            var hud = Rect("HUD", content);
            hud.anchorMin = new Vector2(0, 1); hud.anchorMax = new Vector2(1, 1);
            hud.pivot = new Vector2(0.5f, 1);
            hud.sizeDelta = new Vector2(0, 150);
            hud.anchoredPosition = new Vector2(0, -40);
            var row = hud.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 26;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            row.childAlignment = TextAnchor.MiddleCenter;
            Stat(hud, "Moves");
            Timer(hud);
            var pause = UIButton("Pause", hud, "II", Pink2, 150, 150, 52);
            pause.GetComponent<LayoutElement>().flexibleWidth = 0;
            pause.GetComponent<FindepairPress>().pulse = false; // no pulsing next to the cards while playing

            // Board (cards are added at runtime) and sparkles
            var board = Rect("Board", content).Stretch(0, 40, 0, 220);
            var grid = board.gameObject.AddComponent<GridLayoutGroup>();
            grid.spacing = new Vector2(32, 32);
            grid.padding = new RectOffset(24, 24, 24, 24);
            grid.childAlignment = TextAnchor.MiddleCenter;
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            board.gameObject.AddComponent<BoardFitter>();
            Rect("Sparkles", content).Stretch().gameObject.AddComponent<SparkleBurst>();

            BuildPause(s);
            BuildWin(s);
            BuildLeaveConfirm(s); // last, so it sits above the pause screen
        }

        void BuildPause(RectTransform screen)
        {
            var col = Overlay(screen, "PauseMenu");
            Neon(Text("Title", col, "Paused", 88, Color.white, FontStyles.Bold | FontStyles.Italic), Pink).Size(900, 130);
            UIButton("Resume", col, "Resume", Pink);
            UIButton("Restart", col, "Restart", Cyan);
            UIButton("Menu", col, "Menu", Cyan);
            UIButton("Lobby", col, "Lobby", Cyan);
        }

        void BuildLeaveConfirm(RectTransform screen)
        {
            var col = Overlay(screen, "ConfirmLeave");
            Neon(Text("Question", col, "Exit to the menu?", 72, Color.white, FontStyles.Bold | FontStyles.Italic), Pink).Size(1000, 120);
            // Bright and glowing so the warning reads clearly on the dimmed overlay.
            Neon(Text("Warning", col, "Your progress this round will be lost.", 52, Color.white, FontStyles.Bold),
                Alpha(Cyan, 0.8f), 0.7f, 0.2f).Size(900, 150);
            UIButton("Yes", col, "Yes", Pink);
            UIButton("No", col, "No", Cyan);
        }

        void BuildWin(RectTransform screen)
        {
            var col = Overlay(screen, "Win");
            var overlay = col.parent.parent.parent;
            var confetti = Rect("Confetti", overlay).Stretch();
            confetti.SetAsLastSibling();

            Neon(Text("Title", col, "All pairs found!", 80, Color.white, FontStyles.Bold | FontStyles.Italic), Pink).Size(1000, 120);
            var stars = Rect("Stars", col);
            stars.Size(560, 150);
            var h = stars.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 30; h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = h.childControlHeight = false;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            for (int i = 0; i < 3; i++)
            {
                var star = Img("Star", stars, _art.star, Acid);
                star.rectTransform.sizeDelta = new Vector2(130, 130);
                var halo = Img("Glow", star.transform, _art.flash, Alpha(Acid, 0.45f));
                halo.rectTransform.Stretch(-60, -60, -60, -60);
                halo.transform.SetAsFirstSibling();
            }

            var badgeRt = Rect("BadgeHolder", col);
            badgeRt.Size(400, 90);
            var badge = Img("Badge", badgeRt, _art.rounded, Acid, true, 0.6f);
            badge.rectTransform.Place(0.5f, 0.5f, 360, 84, 4);
            Text("Text", badge.transform, "New record!", 40, Bg, FontStyles.Bold).rectTransform.Stretch();

            Text("Result", col, "Moves: <b>6</b>\nTime: <b>00:30</b>", 48, Ink).Size(900, 140);
            Text("Best", col, "", 36, Muted).Size(900, 50);
            UIButton("PlayAgain", col, "Play again", Pink);
            UIButton("Menu", col, "Menu", Cyan);
            UIButton("Lobby", col, "Lobby", Cyan);
        }

        void BuildSettings()
        {
            var s = MakeScreen(FindepairScreen.Settings, _art.menuWall, 0.62f);
            var content = SafeContent(s);

            var top = Rect("Top", content);
            top.anchorMin = new Vector2(0, 1); top.anchorMax = new Vector2(1, 1);
            top.pivot = new Vector2(0.5f, 1);
            top.sizeDelta = new Vector2(0, 150);
            top.anchoredPosition = new Vector2(0, -50);
            var back = UIButton("Back", top, "<", Pink2, 130, 130, 60);
            ((RectTransform)back.transform).Place(0, 0.5f, 130, 130);
            ((RectTransform)back.transform).pivot = new Vector2(0, 0.5f);
            var title = Neon(Text("Title", top, "Home", 76, Color.white, FontStyles.Bold | FontStyles.Italic, TextAlignmentOptions.Left), Pink);
            title.rectTransform.Stretch(170, 0, 0, 0);

            var list = Rect("List", content);
            list.anchorMin = new Vector2(0, 1); list.anchorMax = new Vector2(1, 1);
            list.pivot = new Vector2(0.5f, 1);
            list.sizeDelta = new Vector2(0, 950);
            list.anchoredPosition = new Vector2(0, -250);
            var col = Column(list, 34, TextAnchor.UpperCenter);
            col.childForceExpandWidth = true;

            Toggle(list, "Sound");
            Toggle(list, "Music");
            Toggle(list, "Vibration");
            Row(list, "How to play");
            Row(list, "Debug menu");

            var reset = UIButton("ResetRecord", content, "Reset record", Cyan);
            ((RectTransform)reset.transform).Place(0.5f, 0, 560, 140);
            ((RectTransform)reset.transform).anchoredPosition = new Vector2(0, 160);
            VersionLabel(content);

            BuildRules(s);
            BuildConfirm(s);
            BuildDebug(s);
        }

        void BuildDebug(RectTransform screen)
        {
            var col = Overlay(screen, "Debug");
            Neon(Text("Title", col, "Debug menu", 80, Color.white, FontStyles.Bold | FontStyles.Italic), Pink).Size(1000, 120);
            UIButton("AutoWin", col, "Auto-play a round", Pink, 760);
            UIButton("Fps", col, "FPS counter: off", Cyan, 760);
            UIButton("FakeRecord", col, "Set record: 5 moves", Cyan, 760);
            UIButton("ResetSave", col, "Clear record", Cyan, 760);
            UIButton("Close", col, "Close", Pink2, 760);
        }

        /// <summary>FPS counter (debug), top-left, above every screen.</summary>
        void BuildFps()
        {
            var fps = Text("FpsCounter", _canvas, "FPS 60", 36, Acid, FontStyles.Bold, TextAlignmentOptions.TopLeft);
            fps.rectTransform.Place(0, 1, 300, 60);
            fps.rectTransform.pivot = new Vector2(0, 1);
            fps.rectTransform.anchoredPosition = new Vector2(24, -24);
        }

        void BuildRules(RectTransform screen)
        {
            var col = Overlay(screen, "Rules");
            var card = Rect("Card", col);
            card.Size(960, 1180);
            NeonPanel(card, _art, Pink, 0.95f, 1.2f);
            var inner = Rect("Inner", card).Stretch(56, 56, 56, 56);
            var c = Column(inner, 30, TextAnchor.UpperCenter);
            c.childForceExpandWidth = true;
            Neon(Text("Title", inner, "How to play", 68, Color.white, FontStyles.Bold | FontStyles.Italic), Pink).Size(-1, 110);
            string[] rules =
            {
                "Tap a card to turn it over.",
                "Turn over a second one: if the pictures match, the pair bursts into sparkles and vanishes.",
                "No match? Remember where they are: the cards turn back over.",
                "Find all 6 pairs in as few moves as you can; one move is two turned cards.",
                "Stars: 3 for up to 9 moves, 2 for 10-13, 1 for more than 13. You can't lose - only beat your record.",
            };
            for (int i = 0; i < rules.Length; i++)
            {
                var item = Rect("Rule" + (i + 1), inner);
                item.Size(-1, i == 1 || i == 4 ? 150 : 110);
                var num = Img("Number", item, _art.circle, Pink);
                num.rectTransform.anchorMin = num.rectTransform.anchorMax = new Vector2(0, 1);
                num.rectTransform.pivot = new Vector2(0, 1);
                num.rectTransform.sizeDelta = new Vector2(62, 62);
                Text("N", num.transform, (i + 1).ToString(), 34, Bg, FontStyles.Bold).rectTransform.Stretch();
                var t = Text("Text", item, rules[i], 38, Ink, FontStyles.Normal, TextAlignmentOptions.TopLeft);
                t.rectTransform.Stretch(90, 0, 16, 4);
            }
            var okRow = Rect("GotItRow", inner);
            okRow.Size(-1, 150);
            var ok = UIButton("GotIt", okRow, "Got it", Pink);
            ((RectTransform)ok.transform).Place(0.5f, 0.5f, 560, 140);
        }

        void BuildConfirm(RectTransform screen)
        {
            var col = Overlay(screen, "ConfirmReset");
            Neon(Text("Question", col, "Reset your record?", 64, Color.white, FontStyles.Bold), Pink).Size(1000, 120);
            UIButton("Yes", col, "Reset", Pink);
            UIButton("No", col, "Cancel", Cyan);
        }

        // ---------- Pieces ----------

        /// <summary>A dimmed full-screen layer (hidden) with a centered column; returns the column.</summary>
        static RectTransform Overlay(RectTransform screen, string name)
        {
            var rt = Rect(name, screen).Stretch();
            var dim = rt.gameObject.AddComponent<Image>();
            dim.color = new Color(0.043f, 0.031f, 0.055f, 0.86f); // blocks taps on the board below
            var content = SafeContent(rt);
            var col = Rect("Column", content).Stretch();
            Column(col, 36);
            rt.gameObject.SetActive(false);
            return col;
        }

        /// <summary>Game version, bottom center of the screen (the text is set at runtime).</summary>
        static void VersionLabel(RectTransform content)
        {
            var t = Text("Version", content, "v" + FindepairGame.Version, 34, Ink);
            t.rectTransform.Place(0.5f, 0, 400, 50);
            t.rectTransform.anchoredPosition = new Vector2(0, 45);
        }

        void Stat(RectTransform parent, string label)
        {
            var rt = Rect(label, parent);
            var le = rt.Size(-1, 150);
            le.flexibleWidth = 1;
            NeonPanel(rt, _art, Violet, 0.82f, 0.9f, 0.45f);
            var l = Text("Label", rt, label.ToUpperInvariant(), 28, Muted, FontStyles.Bold);
            l.characterSpacing = 12;
            l.rectTransform.Stretch(0, 80, 0, 18);
            var v = Text("Value", rt, "0", 58, Color.white, FontStyles.Bold);
            v.rectTransform.Stretch(0, 14, 0, 58);
        }

        /// <summary>Timer panel: the same look and height as the Moves counter, just the number, no label.</summary>
        void Timer(RectTransform parent)
        {
            var rt = Rect("Time", parent);
            var le = rt.Size(-1, 150);
            le.flexibleWidth = 1;
            NeonPanel(rt, _art, Violet, 0.82f, 0.9f, 0.45f);
            var v = Text("Value", rt, FindepairUI.TimerText("00:00"), 54, Color.white, FontStyles.Bold);
            v.textWrappingMode = TextWrappingModes.NoWrap;
            v.rectTransform.Stretch();
        }

        void Toggle(RectTransform parent, string label)
        {
            var rt = (RectTransform)RowBase(parent, label).transform;
            var track = Img("Track", rt, _art.rounded, Dim, true, 1.6f);
            track.rectTransform.anchorMin = track.rectTransform.anchorMax = new Vector2(1, 0.5f);
            track.rectTransform.pivot = new Vector2(1, 0.5f);
            track.rectTransform.sizeDelta = new Vector2(136, 78);
            track.rectTransform.anchoredPosition = new Vector2(-46, 0);
            var knob = Img("Knob", track.transform, _art.circle, Muted);
            var krt = knob.rectTransform;
            krt.anchorMin = krt.anchorMax = new Vector2(0, 0.5f);
            krt.sizeDelta = new Vector2(62, 62);
            krt.anchoredPosition = new Vector2(39, 0);
        }

        void Row(RectTransform parent, string label)
        {
            var b = RowBase(parent, label);
            var chev = Text("Chevron", b.transform, ">", 64, Pink2, FontStyles.Bold, TextAlignmentOptions.Right);
            chev.rectTransform.Stretch(0, 0, 50, 0);
        }

        Button RowBase(RectTransform parent, string label)
        {
            var rt = Rect(label, parent);
            rt.Size(-1, 150);
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            NeonPanel(rt, _art, Dim, 0.85f, 0.8f, 0f);
            var t = Text("Label", rt, label, 46, Ink, FontStyles.Bold, TextAlignmentOptions.Left);
            t.rectTransform.Stretch(50, 0, 220, 0);
            var b = rt.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.targetGraphic = hit;
            rt.gameObject.AddComponent<FindepairPress>();
            return b;
        }

        void Sticker(RectTransform parent, Sprite sprite, Color color, float x, float y, float size, float rotation)
        {
            var halo = Img("Halo", parent, _art.flash, Alpha(color, 0.35f));
            halo.rectTransform.Place(x, y, size * 2.2f, size * 2.2f);
            Img("Sticker", parent, sprite, color).rectTransform.Place(x, y, size, size, rotation);
        }

        /// <summary>A hand-drawn decor picture, kept to its own proportions inside a box of the given size.</summary>
        static void DecorPicture(RectTransform parent, string name, Sprite sprite, float x, float y, float w, float h, float rotation)
        {
            var img = Img(name, parent, sprite, Color.white);
            img.preserveAspect = true;
            img.rectTransform.Place(x, y, w, h, rotation);
        }

        void Graffiti(RectTransform parent, Sprite art, string text, Color color, float x, float y, float size, float rotation)
        {
            if (art != null) { DecorPicture(parent, "Graffiti", art, x, y, 560, 120, rotation); return; }
            var t = Neon(Text("Graffiti", parent, text, size, color, FontStyles.Bold | FontStyles.Italic), Alpha(color, 0.8f), 0.7f, 0.25f);
            t.alpha = 0.85f;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.rectTransform.Place(x, y, 600, size * 1.6f, rotation);
        }

        void Flyer(RectTransform parent, Sprite art, string title, string body, bool dark, float x, float y, float rotation)
        {
            if (art != null) { DecorPicture(parent, "Flyer", art, x, y, 290, 290, rotation); return; }
            var paper = Img("Flyer", parent, null, dark ? Hex("#1D1424") : Paper);
            paper.rectTransform.Place(x, y, 330, 185, rotation);
            if (dark)
            {
                var border = Img("Border", paper.transform, _art.frame, Violet, true, 0.2f);
                border.rectTransform.Stretch();
            }
            var tape = Img("Tape", paper.transform, null, new Color(1, 1, 1, 0.45f));
            tape.rectTransform.Place(0.5f, 1f, 100, 36, 4);
            var t = Text("Title", paper.transform, title.ToUpperInvariant(), 30, dark ? Acid : Pink, FontStyles.Bold, TextAlignmentOptions.TopLeft);
            t.rectTransform.Stretch(22, 0, 16, 22);
            var b = Text("Body", paper.transform, body.ToUpperInvariant(), 25, dark ? Muted : PaperInk, FontStyles.Bold, TextAlignmentOptions.TopLeft);
            b.rectTransform.Stretch(22, 12, 16, 64);
        }

        void Note(RectTransform parent, Sprite art, string text, Color color, float x, float y, float rotation)
        {
            if (art != null) { DecorPicture(parent, "Note", art, x, y, 200, 200, rotation); return; }
            var note = Img("Note", parent, null, Alpha(color, 0.55f));
            note.rectTransform.Place(x, y, 190, 190, rotation);
            var t = Text("Text", note.transform, text.ToUpperInvariant(), 20, Alpha(PaperInk, 0.9f), FontStyles.Bold, TextAlignmentOptions.TopLeft);
            t.rectTransform.Stretch(16, 16, 14, 16);
        }

        static void PolaroidDeco(RectTransform parent, float x, float y, float rotation)
        {
            var frame = Img("Polaroid", parent, null, Alpha(Paper, 0.45f));
            frame.rectTransform.Place(x, y, 165, 195, rotation);
            var photo = Img("Photo", frame.transform, null, Alpha(Color.Lerp(Violet, Pink, 0.5f), 0.7f));
            photo.rectTransform.Stretch(14, 46, 14, 14);
        }
    }
}
