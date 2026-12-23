using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace GC26._2048Classic.EditorTools
{
    /// <summary>
    /// GC26 → Colours (nastya) → Rebuild assets and scene.
    /// Creates the rounded sprite and the theme (only if missing), rebuilds the Cell and Tile prefabs
    /// and the entry scene with every reference wired. Re-running it overwrites manual edits
    /// of the prefabs and the scene, so tweak colors in the theme asset instead.
    /// Batch mode: -executeMethod GC26._2048Classic.EditorTools.ColoursBuilder2048.Build
    /// </summary>
    public static class ColoursBuilder2048
    {
        const string Root = "Assets/Microgames/gc26_2048_classic";
        const string SpritePath = Root + "/Art/gc26_2048_classic_RoundedRect.png";
        const string GlowSpritePath = Root + "/Art/gc26_2048_classic_Glow.png";
        // Icons drawn by Docs~/generate_icons.py
        const string UndoIconPath = Root + "/Art/gc26_2048_classic_UndoIcon.png";
        const string NewGameIconPath = Root + "/Art/gc26_2048_classic_NewGameIcon.png";
        const string PauseIconPath = Root + "/Art/gc26_2048_classic_PauseIcon.png";
        const string ExitIconPath = Root + "/Art/gc26_2048_classic_ExitIcon.png";
        const string SettingsIconPath = Root + "/Art/gc26_2048_classic_SettingsIcon.png";
        const string SoundOnIconPath = Root + "/Art/gc26_2048_classic_SoundOnIcon.png";
        const string SoundOffIconPath = Root + "/Art/gc26_2048_classic_SoundOffIcon.png";
        const string ThemePath = Root + "/Art/gc26_2048_classic_Theme.asset";
        const string CellPrefabPath = Root + "/Prefabs/gc26_2048_classic_Cell.prefab";
        const string TilePrefabPath = Root + "/Prefabs/gc26_2048_classic_Tile.prefab";
        const string ScenePath = Root + "/Scenes/gc26_2048_classic_Main.unity";
        const string ActionsPath = Root + "/Input/gc26_2048_classic_Controls.inputactions";
        const string AudioDir = Root + "/Audio/";
        const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        const int SpriteSize = 64;
        const int SpriteRadius = 20;

        static TMP_FontAsset _font;
        static Sprite _sprite;
        static Sprite _glowSprite;
        static Theme2048 _theme;
        static Theme2048[] _themes;

        [MenuItem("GC26/Colours (nastya)/Rebuild assets and scene")]
        static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        /// <summary>True when the saved entry scene was built for the current <see cref="Game2048Classic.SceneVersion"/>.</summary>
        public static bool IsSceneUpToDate()
        {
            if (!File.Exists(ScenePath)) return false;
            // The project uses text serialization (RULES, setup step 1), so the stamp is a plain YAML line.
            // Multiline regex, so both LF and CRLF checkouts match.
            return System.Text.RegularExpressions.Regex.IsMatch(File.ReadAllText(ScenePath),
                @"^\s*sceneVersion: " + Game2048Classic.SceneVersion + @"\s*$",
                System.Text.RegularExpressions.RegexOptions.Multiline);
        }

        public const string EntryScenePath = ScenePath;

        public static void Build()
        {
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            _sprite = EnsureSprite();
            _glowSprite = EnsureGlowSprite();
            _theme = EnsureTheme();
            _themes = ColoursThemes2048.EnsureAll(_theme);
            BuildCellPrefab();
            BuildTilePrefab();
            BuildScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[gc26_2048_classic] assets and scene rebuilt");
        }

        // ---------- assets ----------

        static Sprite EnsureSprite()
        {
            if (!File.Exists(SpritePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SpritePath));
                var tex = new Texture2D(SpriteSize, SpriteSize, TextureFormat.RGBA32, false);
                var pixels = new Color32[SpriteSize * SpriteSize];
                for (int y = 0; y < SpriteSize; y++)
                {
                    for (int x = 0; x < SpriteSize; x++)
                    {
                        float px = x + 0.5f, py = y + 0.5f;
                        float cx = Mathf.Clamp(px, SpriteRadius, SpriteSize - SpriteRadius);
                        float cy = Mathf.Clamp(py, SpriteRadius, SpriteSize - SpriteRadius);
                        float d = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
                        byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(SpriteRadius - d + 0.5f) * 255f);
                        pixels[y * SpriteSize + x] = new Color32(255, 255, 255, a);
                    }
                }
                tex.SetPixels32(pixels);
                File.WriteAllBytes(SpritePath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(SpritePath);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = new Vector4(SpriteRadius + 2, SpriteRadius + 2, SpriteRadius + 2, SpriteRadius + 2);
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        }

        const int GlowSize = 96;
        const int GlowBorder = 40;

        /// <summary>A soft rounded halo for high tiles (T51): opaque inside, fading out over ~24 px.</summary>
        static Sprite EnsureGlowSprite()
        {
            if (!File.Exists(GlowSpritePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(GlowSpritePath));
                var tex = new Texture2D(GlowSize, GlowSize, TextureFormat.RGBA32, false);
                var pixels = new Color32[GlowSize * GlowSize];
                const float inner = GlowBorder - 4f; // the inner rounded rect starts here
                const float radius = 10f;
                const float falloff = 13f;
                for (int y = 0; y < GlowSize; y++)
                {
                    for (int x = 0; x < GlowSize; x++)
                    {
                        float px = x + 0.5f, py = y + 0.5f;
                        float cx = Mathf.Clamp(px, inner + radius, GlowSize - inner - radius);
                        float cy = Mathf.Clamp(py, inner + radius, GlowSize - inner - radius);
                        float d = Mathf.Max(0f, Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy)) - radius);
                        float a = Mathf.Exp(-(d / falloff) * (d / falloff));
                        pixels[y * GlowSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                    }
                }
                tex.SetPixels32(pixels);
                File.WriteAllBytes(GlowSpritePath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(GlowSpritePath);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(GlowSpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = new Vector4(GlowBorder, GlowBorder, GlowBorder, GlowBorder);
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(GlowSpritePath);
        }

        /// <summary>A plain (not 9-sliced) UI icon from a PNG in Art/.</summary>
        static Sprite IconSprite(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                Debug.LogError($"[gc26_2048_classic] missing {path}: run python Docs~/generate_icons.py");
                return null;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Theme2048 EnsureTheme()
        {
            var theme = AssetDatabase.LoadAssetAtPath<Theme2048>(ThemePath);
            if (theme != null) return theme;
            Directory.CreateDirectory(Path.GetDirectoryName(ThemePath));
            theme = ScriptableObject.CreateInstance<Theme2048>();
            AssetDatabase.CreateAsset(theme, ThemePath);
            return theme;
        }

        static void BuildCellPrefab()
        {
            var go = Node("gc26_2048_classic_Cell", null);
            var image = Img(go, _theme.emptyCell);
            image.raycastTarget = false;
            SavePrefab(go, CellPrefabPath);
        }

        static void BuildTilePrefab()
        {
            var go = Node("gc26_2048_classic_Tile", null);

            // Children draw in order, so the glow goes first, behind the tile body.
            var glowGo = Node("Glow", go.transform);
            var glowRect = Stretch(glowGo, Vector2.zero, Vector2.one);
            glowRect.offsetMin = new Vector2(-26f, -26f); // about the gap between cells
            glowRect.offsetMax = new Vector2(26f, 26f);
            var glow = glowGo.AddComponent<Image>();
            glow.sprite = _glowSprite;
            glow.type = Image.Type.Sliced;
            glow.raycastTarget = false;
            glow.enabled = false;

            var body = Node("Body", go.transform);
            Stretch(body, Vector2.zero, Vector2.one);
            var image = Img(body, _theme.StyleFor(2).tile);
            image.raycastTarget = false;
            var outline = body.AddComponent<Outline>();
            outline.useGraphicAlpha = true;
            outline.enabled = false;

            var label = Text(Node("Label", go.transform), "2", 110f, _theme.StyleFor(2).text, TextAlignmentOptions.Center, true);
            Stretch(label.gameObject, Vector2.zero, Vector2.one);

            var view = go.AddComponent<TileView2048>();
            Wire(view, "background", image);
            Wire(view, "label", label);
            Wire(view, "glow", glow);
            Wire(view, "outline", outline);
            SavePrefab(go, TilePrefabPath);
        }

        // ---------- scene ----------

        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Load the prefabs after NewScene: references taken before it do not survive the scene switch.
            var cellPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CellPrefabPath).GetComponent<Image>();
            var tilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TilePrefabPath).GetComponent<TileView2048>();

            // Own camera for standalone testing only (TDD 9): no AudioListener, no MainCamera tag.
            var camGo = new GameObject("gc26_2048_classic_Camera");
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = _theme.background;
            cam.orthographic = true;

            var root = new GameObject("gc26_2048_classic_Root");
            var game = root.AddComponent<Game2048Classic>();
            var input = root.AddComponent<Input2048>();
            Wire(input, "actions", AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath));

            // Canvas: Screen Space - Camera, so it unloads with the scene and never covers the shell (TDD 6.1).
            var canvasGo = Node("gc26_2048_classic_Canvas", root.transform);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var background = Node("Background", canvasGo.transform);
            Stretch(background, Vector2.zero, Vector2.one);
            Bg(background);

            // HUD, board and hint live inside the safe area (T58); the background and overlay blockers stay full-screen.
            var safe = Node("SafeArea", canvasGo.transform);
            Stretch(safe, Vector2.zero, Vector2.one);
            safe.AddComponent<SafeArea2048>();

            var hud = BuildHud(safe.transform);
            var boardView = BuildBoard(safe.transform, cellPrefab, tilePrefab);
            var facts = BuildFactPanel(safe.transform, tilePrefab);
            var hint = BuildHint(safe.transform);
            Wire(hud, "hintText", hint);
            Wire(hud, "exitButton", CornerIconButton(safe.transform, "ExitButton", ExitIconPath, Vector2.zero));
            var sound = CornerIconButton(safe.transform, "SoundButton", SoundOnIconPath, Vector2.right);
            Wire(hud, "soundButton", sound);
            Wire(hud, "soundIcon", sound.transform.Find("Icon").GetComponent<Image>());
            Wire(hud, "soundOnSprite", IconSprite(SoundOnIconPath));
            Wire(hud, "soundOffSprite", IconSprite(SoundOffIconPath));
            var overlays = BuildOverlays(canvasGo.transform);
            var confirmPanel = BuildConfirm(canvasGo.transform, hud, out var yes, out var no);
            var splash = BuildSplash(canvasGo.transform);
            Wire(hud, "confirmPanel", confirmPanel);
            Wire(hud, "confirmYesButton", yes);
            Wire(hud, "confirmNoButton", no);

            // Own EventSystem, switched off when the shell already has one (TDD 7.3).
            var es = new GameObject("gc26_2048_classic_EventSystem");
            es.transform.SetParent(root.transform, false);
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
            es.AddComponent<EventSystemGuard2048>();

            Wire(game, "theme", _theme);
            WireArray(game, "themes", _themes);
            Wire(game, "boardView", boardView);
            Wire(game, "hud", hud);
            Wire(game, "factPanel", facts);
            Wire(game, "overlays", overlays);
            Wire(game, "splash", splash);
            Wire(game, "input", input);
            Wire(game, "sfx", BuildSfx(root, canvasGo.transform));
            Wire(game, "ownCamera", cam);
            Wire(game, "canvas", canvas);
            var stamp = new SerializedObject(game);
            stamp.FindProperty("sceneVersion").intValue = Game2048Classic.SceneVersion;
            stamp.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        static Hud2048 BuildHud(Transform canvas)
        {
            var go = Node("Hud", canvas);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(-80f, HudHeight);
            rect.anchoredPosition = new Vector2(0f, -HudTop);
            var hud = go.AddComponent<Hud2048>();

            // One row: Score, Best, then the Undo (back arrow), New game (circular arrow) and Pause icons.
            var score = ScoreBox(go.transform, "ScoreBox", "SCORE", new Vector2(0f, 0f), new Vector2(0.255f, 1f));
            var best = ScoreBox(go.transform, "BestBox", "BEST", new Vector2(0.275f, 0f), new Vector2(0.53f, 1f));
            var undo = IconButton(go.transform, "UndoButton", UndoIconPath, new Vector2(0.56f, 0f), new Vector2(0.695f, 1f), out var undoIcon);
            var newGame = IconButton(go.transform, "NewGameButton", NewGameIconPath, new Vector2(0.7125f, 0f), new Vector2(0.8475f, 1f), out _);
            var pause = IconButton(go.transform, "PauseButton", PauseIconPath, new Vector2(0.865f, 0f), new Vector2(1f, 1f), out _);
            Wire(hud, "undoIcon", undoIcon);
            Wire(hud, "undoButton", undo);

            Wire(hud, "scoreText", score);
            Wire(hud, "bestText", best);
            Wire(hud, "newGameButton", newGame);
            Wire(hud, "pauseButton", pause);
            return hud;
        }

        const float HudTop = 50f;
        const float HudHeight = 150f;
        const float IconSize = 72f;
        const float CornerButtonSize = 110f;
        const float CornerMargin = 40f;

        /// <summary>A HUD button with an icon instead of a word.</summary>
        static Button IconButton(Transform parent, string name, string iconPath, Vector2 min, Vector2 max, out Image icon)
        {
            var button = MakeButton(parent, name, "", min, max);
            Object.DestroyImmediate(button.transform.Find("Label").gameObject);
            var go = Node("Icon", button.transform);
            ((RectTransform)go.transform).sizeDelta = new Vector2(IconSize, IconSize);
            icon = go.AddComponent<Image>();
            icon.sprite = IconSprite(iconPath);
            icon.color = _theme.hudText;
            Tag(icon, ThemeColor2048.Text);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            return button;
        }

        /// <summary>
        /// A square icon button in a corner: bottom-left (0, 0) for the door that leaves this screen,
        /// bottom-right (1, 0) for the sound headphones, top-right (1, 1) for the settings gear.
        /// </summary>
        static Button CornerIconButton(Transform parent, string name, string iconPath, Vector2 corner)
        {
            var button = IconButton(parent, name, iconPath, corner, corner, out _);
            var rect = (RectTransform)button.transform;
            rect.pivot = corner;
            rect.sizeDelta = new Vector2(CornerButtonSize, CornerButtonSize);
            var inward = Vector2.one - 2f * corner; // +1 away from the left/bottom edge, -1 from the right/top
            rect.anchoredPosition = new Vector2(CornerMargin * inward.x, CornerMargin * 0.5f * inward.y);
            return button;
        }

        /// <summary>
        /// The door in the bottom-left corner of the start menu, with the word "Lobby" next to it (GC26 rule 9:
        /// the start screen needs a button labelled exactly "Lobby").
        /// </summary>
        static Button LobbyCornerButton(Transform parent, string name)
        {
            var button = CornerIconButton(parent, name, ExitIconPath, Vector2.zero);
            ((RectTransform)button.transform).sizeDelta = new Vector2(CornerButtonSize * 2.6f, 120f); // rule 9: at least 120 high
            var icon = (RectTransform)button.transform.Find("Icon");
            icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
            icon.anchoredPosition = new Vector2(CornerButtonSize * 0.5f, 0f);
            var label = Text(Node("Label", button.transform), "Lobby", 40f, ThemeColor2048.Text, TextAlignmentOptions.Left, true);
            Stretch(label.gameObject, Vector2.zero, Vector2.one);
            label.margin = new Vector4(CornerButtonSize, 0f, 12f, 0f);
            return button;
        }

        /// <summary>
        /// A full-screen safe area inside a full-screen panel, for its corner icons: they stay clear of the notch,
        /// rounded corners and the gesture bar.
        /// </summary>
        static Transform PanelSafeArea(Transform panel)
        {
            var safe = Node("SafeArea", panel);
            Stretch(safe, Vector2.zero, Vector2.one);
            safe.AddComponent<SafeArea2048>();
            return safe.transform;
        }

        /// <summary>A button in its own theme colour, with a text colour that reads on it.</summary>
        static Button Paint(Button button, ThemeColor2048 background, ThemeColor2048 text)
        {
            Tag(button.targetGraphic, background).color = _theme.ColorFor(background);
            Tag(button.GetComponentInChildren<TMP_Text>(), text).color = _theme.ColorFor(text);
            return button;
        }

        static TMP_Text ScoreBox(Transform parent, string name, string caption, Vector2 min, Vector2 max)
        {
            var box = Node(name, parent);
            Stretch(box, min, max);
            Img(box, ThemeColor2048.Board).raycastTarget = false;
            var label = Text(Node("Caption", box.transform), caption, 34f, ThemeColor2048.MutedText, TextAlignmentOptions.Center, true);
            Stretch(label.gameObject, new Vector2(0f, 0.58f), new Vector2(1f, 0.95f));
            var value = Text(Node("Value", box.transform), "0", 64f, ThemeColor2048.Text, TextAlignmentOptions.Center, true);
            Stretch(value.gameObject, new Vector2(0f, 0.05f), new Vector2(1f, 0.62f));
            value.enableAutoSizing = true;
            value.fontSizeMin = 28f;
            value.fontSizeMax = 64f;
            return value;
        }

        static BoardView2048 BuildBoard(Transform canvas, Image cellPrefab, TileView2048 tilePrefab)
        {
            var area = Node("BoardArea", canvas);
            var areaRect = Stretch(area, Vector2.zero, Vector2.one);
            // Below the one-row HUD; under it the fact panel, then the bottom band with the exit door and the hint.
            areaRect.offsetMin = new Vector2(40f, FactBottom + FactHeight + FactGap);
            areaRect.offsetMax = new Vector2(-40f, -(HudTop + HudHeight + 40f));

            var board = Node("Board", area.transform);
            Stretch(board, Vector2.zero, Vector2.one);
            var fitter = board.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 1f;
            var image = Img(board, _theme.board);
            image.raycastTarget = false;

            var cells = Node("Cells", board.transform);
            Stretch(cells, Vector2.zero, Vector2.one);
            var tiles = Node("Tiles", board.transform);
            Stretch(tiles, Vector2.zero, Vector2.one);

            var view = board.AddComponent<BoardView2048>();
            Wire(view, "boardImage", image);
            Wire(view, "cellsRoot", cells.transform);
            Wire(view, "tilesRoot", tiles.transform);
            Wire(view, "cellPrefab", cellPrefab);
            Wire(view, "tilePrefab", tilePrefab);
            Wire(view, "bumpTarget", areaRect); // the fitter owns the board's own rect
            return view;
        }

        /// <summary>T52: two 2D AudioSources (merges change pitch) and the clips, imported as TDD 10 says.</summary>
        static Sfx2048 BuildSfx(GameObject root, Transform canvas)
        {
            var go = new GameObject("gc26_2048_classic_Sfx");
            go.transform.SetParent(root.transform, false);
            var sfx = go.AddComponent<Sfx2048>();
            Wire(sfx, "source", Source(go));
            Wire(sfx, "mergeSource", Source(go));
            foreach (var (field, file) in new[]
                     {
                         ("slide", "Slide"), ("merge", "Merge"), ("invalid", "Invalid"),
                         ("win", "Win"), ("lose", "Lose"), ("click", "Click"),
                     })
                Wire(sfx, field, Clip(file));
            Wire(sfx, "buttonsRoot", canvas);
            return sfx;
        }

        static AudioSource Source(GameObject go)
        {
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        internal static AudioClip Clip(string name)
        {
            string path = AudioDir + "gc26_2048_classic_" + name + ".wav";
            if (AssetImporter.GetAtPath(path) is AudioImporter importer)
            {
                importer.forceToMono = true;
                var settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.7f;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) Debug.LogError($"[gc26_2048_classic] missing {path}: run python Docs~/generate_sfx.py");
            return clip;
        }

        /// <summary>
        /// The game title: "Women's", and "2048" on the next line, right-aligned to the end of "Women's",
        /// same font and size. A vertical layout sized to its widest line keeps them aligned for any font.
        /// </summary>
        static GameObject BuildTitle(Transform parent, float size, bool gradient = false)
        {
            var go = Node("Title", parent);
            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;   // both lines get the width of the widest one
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            layout.spacing = -size * 0.25f;          // the two lines sit close together
            var fitter = go.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var color = gradient ? Color.white : _theme.hudText; // vertex colors multiply with it
            var name = Text(Node("Name", go.transform), "Women's", size, color, TextAlignmentOptions.Left, true);
            var number = Text(Node("Number", go.transform), "2048", size, color, TextAlignmentOptions.Right, true);
            if (gradient)
            {
                Wire(name.gameObject.AddComponent<TextGradient2048>(), "theme", _theme);
                Wire(number.gameObject.AddComponent<TextGradient2048>(), "theme", _theme);
            }
            return go;
        }

        /// <summary>T5A: full-screen splash over everything; the whole screen is one button that skips it.</summary>
        static Splash2048 BuildSplash(Transform canvas)
        {
            var panel = Node("Splash", canvas);
            Stretch(panel, Vector2.zero, Vector2.one);
            var image = Bg(panel);
            var skip = panel.AddComponent<Button>();
            skip.transition = Selectable.Transition.None;
            skip.targetGraphic = image;
            var group = panel.AddComponent<CanvasGroup>();

            var title = BuildTitle(panel.transform, 180f, gradient: true);
            var rect = (RectTransform)title.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, 60f);

            var splash = panel.AddComponent<Splash2048>();
            Wire(splash, "group", group);
            Wire(splash, "skipArea", skip);
            panel.SetActive(false);
            return splash;
        }

        const float FactBottom = CornerButtonSize + CornerMargin;
        const float FactHeight = 420f;
        const float FactGap = 30f;

        /// <summary>The women's history fact of the biggest tile, between the board and the bottom band.</summary>
        const float FactTileSize = 160f;

        static FactPanel2048 BuildFactPanel(Transform canvas, TileView2048 tilePrefab)
        {
            var go = Node("FactPanel", canvas);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = new Vector2(40f, FactBottom);
            rect.offsetMax = new Vector2(-40f, FactBottom + FactHeight);

            // Children draw in order, so the glow goes first, behind the panel.
            var glowGo = Node("Glow", go.transform);
            var glowRect = Stretch(glowGo, Vector2.zero, Vector2.one);
            glowRect.offsetMin = new Vector2(-26f, -26f);
            glowRect.offsetMax = new Vector2(26f, 26f);
            var glow = glowGo.AddComponent<Image>();
            glow.sprite = _glowSprite;
            glow.type = Image.Type.Sliced;
            glow.raycastTarget = false;
            glow.enabled = false;

            var box = Node("Box", go.transform);
            Stretch(box, Vector2.zero, Vector2.one);
            Img(box, ThemeColor2048.Board).raycastTarget = false;

            // The text fills the box: auto size picks the biggest font that fits inside the margins, so a short fact
            // reads large and a long one still fits. Centred vertically, so any slack is shared top and bottom.
            var text = Text(Node("Text", go.transform), "", 40f, ThemeColor2048.Text, TextAlignmentOptions.Left, false);
            Stretch(text.gameObject, Vector2.zero, Vector2.one);
            text.margin = new Vector4(44f + FactTileSize + 36f, 34f, 44f, 34f); // the tile is on the left
            text.textWrappingMode = TextWrappingModes.Normal;
            text.enableAutoSizing = true;
            text.fontSizeMin = 18f;
            text.fontSizeMax = 64f;
            text.lineSpacing = 0f;
            text.paragraphSpacing = 14f; // a breath between the title and the body

            // The value of the fact as a board tile, on the left, centred vertically.
            var tile = (TileView2048)PrefabUtility.InstantiatePrefab(tilePrefab, go.transform);
            var tileRect = tile.Rect;
            tileRect.anchorMin = tileRect.anchorMax = tileRect.pivot = new Vector2(0f, 0.5f);
            tileRect.anchoredPosition = new Vector2(44f, 0f);
            tileRect.sizeDelta = new Vector2(FactTileSize, FactTileSize);
            tile.gameObject.SetActive(false);

            var panel = go.AddComponent<FactPanel2048>();
            Wire(panel, "text", text);
            Wire(panel, "tile", tile);
            Wire(panel, "glow", glow);
            return panel;
        }

        static TMP_Text BuildHint(Transform canvas)
        {
            // Under the board, in the band the board area leaves free at the bottom (T47),
            // kept clear of the exit door in the bottom-left corner on both sides so it stays centered.
            var hint = Text(Node("Hint", canvas), "",
                40f, ThemeColor2048.MutedText, TextAlignmentOptions.Center, false);
            var rect = (RectTransform)hint.transform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            float clear = CornerMargin + CornerButtonSize + 20f;
            rect.sizeDelta = new Vector2(-2f * clear, CornerButtonSize);
            rect.anchoredPosition = new Vector2(0f, CornerMargin * 0.5f);
            hint.enableAutoSizing = true;
            hint.fontSizeMin = 24f;
            hint.fontSizeMax = 40f;
            hint.textWrappingMode = TextWrappingModes.Normal; // tutorial instructions can take two lines
            return hint;
        }

        // Every button in every window has the same size (menu, dialogs, confirm).
        const float DialogWidth = 820f;
        const float DialogButtonWidth = 600f;
        const float DialogButtonHeight = 120f;
        const float DialogButtonGap = 24f;
        const float DialogPadding = 48f;
        const float DialogTitleHeight = 130f;

        static Overlays2048 BuildOverlays(Transform canvas)
        {
            var root = Node("Overlays", canvas);
            Stretch(root, Vector2.zero, Vector2.one);
            var overlays = root.AddComponent<Overlays2048>();

            // Start menu (GDD 4.0): opaque, four buttons in the middle (three in their own colours), the settings gear in
            // the top-right corner, the quit door in the bottom-left corner, version at the bottom.
            var menu = Node("MenuPanel", root.transform);
            Stretch(menu, Vector2.zero, Vector2.one);
            Bg(menu);
            Wire(overlays, "menuPanel", menu.AddComponent<CanvasGroup>());
            var menuButtons = Node("Buttons", menu.transform);
            var menuButtonsRect = (RectTransform)menuButtons.transform;
            menuButtonsRect.anchorMin = menuButtonsRect.anchorMax = new Vector2(0.5f, 0.5f);
            menuButtonsRect.sizeDelta = new Vector2(DialogButtonWidth, ButtonsHeight(4));
            Wire(overlays, "menuNewGameButton", Paint(DialogButton(menuButtons.transform, 0, 4, "NewGameButton", "New Game"),
                ThemeColor2048.MenuNewGame, ThemeColor2048.MenuNewGameText));
            Wire(overlays, "continueButton", Paint(DialogButton(menuButtons.transform, 1, 4, "ContinueButton", "Continue"),
                ThemeColor2048.MenuContinue, ThemeColor2048.MenuContinueText));
            Wire(overlays, "levelsButton", DialogButton(menuButtons.transform, 2, 4, "LevelsButton", "Levels"));
            Wire(overlays, "tutorialButton", Paint(DialogButton(menuButtons.transform, 3, 4, "TutorialButton", "Tutorial"),
                ThemeColor2048.MenuTutorial, ThemeColor2048.MenuTutorialText));
            var menuSafe = PanelSafeArea(menu.transform);
            Wire(overlays, "settingsButton", CornerIconButton(menuSafe, "SettingsButton", SettingsIconPath, Vector2.one));
            Wire(overlays, "quitButton", LobbyCornerButton(menuSafe, "QuitButton"));
            Wire(overlays, "gemsText", BuildGemCounter(menuSafe));
            var version = Text(Node("Version", menu.transform), "v" + Game2048Classic.Version, 32f, ThemeColor2048.MutedText,
                TextAlignmentOptions.Bottom, false);
            Stretch(version.gameObject, new Vector2(0f, 0.02f), new Vector2(1f, 0.08f));
            Wire(overlays, "versionText", version);
            menu.SetActive(false);

            // Settings: a full screen like the start menu (the phone's Back button also leaves it).
            var settings = Node("SettingsPanel", root.transform);
            Stretch(settings, Vector2.zero, Vector2.one);
            Bg(settings);
            Wire(overlays, "settingsPanel", settings.AddComponent<CanvasGroup>());
            var settingsTitle = Text(Node("Title", settings.transform), "Settings", 110f, ThemeColor2048.Text,
                TextAlignmentOptions.Center, true);
            var settingsTitleRect = Stretch(settingsTitle.gameObject, new Vector2(0f, 0.74f), new Vector2(1f, 0.86f));
            settingsTitleRect.offsetMin = new Vector2(40f, 0f);
            settingsTitleRect.offsetMax = new Vector2(-40f, 0f);
            var settingsButtons = Node("Buttons", settings.transform);
            var settingsButtonsRect = (RectTransform)settingsButtons.transform;
            settingsButtonsRect.anchorMin = settingsButtonsRect.anchorMax = new Vector2(0.5f, 0.42f);
            settingsButtonsRect.sizeDelta = new Vector2(DialogButtonWidth, ButtonsHeight(4));
            var settingsSound = DialogButton(settingsButtons.transform, 0, 4, "SoundButton", "Sound Effects: On");
            Wire(overlays, "settingsSoundButton", settingsSound);
            Wire(overlays, "settingsSoundLabel", settingsSound.GetComponentInChildren<TMP_Text>());
            var settingsLanguage = DialogButton(settingsButtons.transform, 1, 4, "LanguageButton", "Language: English");
            Wire(overlays, "settingsLanguageButton", settingsLanguage);
            Wire(overlays, "settingsLanguageLabel", settingsLanguage.GetComponentInChildren<TMP_Text>());
            Wire(overlays, "themesButton", DialogButton(settingsButtons.transform, 2, 4, "ThemesButton", "Themes"));
            Wire(overlays, "settingsDebugButton", DialogButton(settingsButtons.transform, 3, 4, "DebugButton", "Debug Menu"));
            Wire(overlays, "settingsBackButton", CornerIconButton(PanelSafeArea(settings.transform), "BackButton", ExitIconPath, Vector2.zero));
            settings.SetActive(false);

            // Themes: a full screen like the settings, one button per theme, each in its own theme's colours.
            var themes = Node("ThemesPanel", root.transform);
            Stretch(themes, Vector2.zero, Vector2.one);
            Bg(themes);
            Wire(overlays, "themesPanel", themes.AddComponent<CanvasGroup>());
            var themesTitle = Text(Node("Title", themes.transform), "Themes", 110f, ThemeColor2048.Text,
                TextAlignmentOptions.Center, true);
            var themesTitleRect = Stretch(themesTitle.gameObject, new Vector2(0f, 0.74f), new Vector2(1f, 0.86f));
            themesTitleRect.offsetMin = new Vector2(40f, 0f);
            themesTitleRect.offsetMax = new Vector2(-40f, 0f);
            var themesButtons = Node("Buttons", themes.transform);
            var themesButtonsRect = (RectTransform)themesButtons.transform;
            themesButtonsRect.anchorMin = themesButtonsRect.anchorMax = new Vector2(0.5f, 0.42f);
            themesButtonsRect.sizeDelta = new Vector2(DialogButtonWidth, ButtonsHeight(_themes.Length));
            var themeButtons = new Object[_themes.Length];
            for (int i = 0; i < _themes.Length; i++)
            {
                var t = _themes[i];
                var button = DialogButton(themesButtons.transform, i, _themes.Length,
                    "Theme" + t.displayName.Replace(" ", "") + "Button", t.displayName);
                // A preview: the theme's own button and text colours, never recoloured (no ThemeColorTag2048).
                foreach (var tag in button.GetComponentsInChildren<ThemeColorTag2048>(true)) Object.DestroyImmediate(tag);
                button.targetGraphic.color = t.button;
                button.GetComponentInChildren<TMP_Text>().color = t.hudText;
                // The chosen theme gets a light frame (Overlays2048.SetSelectedTheme).
                var frame = button.gameObject.AddComponent<Outline>();
                frame.effectColor = new Color(1f, 1f, 1f, 0.9f);
                frame.effectDistance = new Vector2(6f, -6f);
                frame.enabled = i == 0;
                themeButtons[i] = button;
            }
            WireArray(overlays, "themeButtons", themeButtons);
            Wire(overlays, "themesBackButton", CornerIconButton(PanelSafeArea(themes.transform), "BackButton", ExitIconPath, Vector2.zero));
            themes.SetActive(false);

            // Levels: a full screen like the themes, one button per board size; the current one has a frame.
            var levels = Node("LevelsPanel", root.transform);
            Stretch(levels, Vector2.zero, Vector2.one);
            Bg(levels);
            Wire(overlays, "levelsPanel", levels.AddComponent<CanvasGroup>());
            var levelsTitle = Text(Node("Title", levels.transform), "Levels", 110f, ThemeColor2048.Text,
                TextAlignmentOptions.Center, true);
            var levelsTitleRect = Stretch(levelsTitle.gameObject, new Vector2(0f, 0.74f), new Vector2(1f, 0.86f));
            levelsTitleRect.offsetMin = new Vector2(40f, 0f);
            levelsTitleRect.offsetMax = new Vector2(-40f, 0f);
            var levelsButtons = Node("Buttons", levels.transform);
            var levelsButtonsRect = (RectTransform)levelsButtons.transform;
            levelsButtonsRect.anchorMin = levelsButtonsRect.anchorMax = new Vector2(0.5f, 0.42f);
            int levelCount = Levels2048.Sizes.Length;
            levelsButtonsRect.sizeDelta = new Vector2(DialogButtonWidth, ButtonsHeight(levelCount));
            var levelButtons = new Object[levelCount];
            for (int i = 0; i < levelCount; i++)
            {
                int size = Levels2048.Sizes[i];
                var button = DialogButton(levelsButtons.transform, i, levelCount, $"Level{size}x{size}Button",
                    Levels2048.Caption(size));
                var frame = button.gameObject.AddComponent<Outline>(); // Overlays2048.SetSelectedLevel
                frame.effectColor = new Color(1f, 1f, 1f, 0.9f);
                frame.effectDistance = new Vector2(6f, -6f);
                frame.enabled = i == 0;
                levelButtons[i] = button;
            }
            WireArray(overlays, "levelButtons", levelButtons);
            Wire(overlays, "levelsBackButton", CornerIconButton(PanelSafeArea(levels.transform), "BackButton", ExitIconPath, Vector2.zero));
            levels.SetActive(false);

            // Debug menu
            var debug = OverlayPanel(root.transform, "DebugPanel", "Debug Menu", 4, 70f, out var debugDialog,
                "Test boards: press Left after choosing one.");
            Wire(overlays, "debugPanel", debug);
            Wire(overlays, "debugAlmostWinButton", DialogButton(debugDialog, 0, 4, "AlmostWinButton", "Board: One Move to 2048"));
            Wire(overlays, "debugAlmostOverButton", DialogButton(debugDialog, 1, 4, "AlmostOverButton", "Board: One Move to Game Over"));
            Wire(overlays, "debugResetButton", DialogButton(debugDialog, 2, 4, "ResetButton", "Reset All Progress"));
            Wire(overlays, "debugBackButton", DialogButton(debugDialog, 3, 4, "BackButton", "Back"));

            // End of the tutorial (GDD 4.0.1)
            var goal = OverlayPanel(root.transform, "GoalPanel", "Make 2048!", 1, 150f, out var goalDialog,
                "Join tiles until one of them reaches 2048.\nTip: keep your biggest tile in a corner.");
            Wire(overlays, "goalPanel", goal);
            Wire(overlays, "goalButton", DialogButton(goalDialog, 0, 1, "GoButton", "Let's Go"));

            // Win (T40)
            // The message is the Apollo fact on the first level (Facts2048.Hamilton), so it gets room.
            var win = OverlayPanel(root.transform, "WinPanel", "You made 2048!", 2, 600f, out var winDialog,
                "Keep going for a bigger tile?");
            Wire(overlays, "winPanel", win);
            var winMessage = winDialog.Find("Message").GetComponent<TMP_Text>();
            winMessage.fontSizeMin = 20f;
            winMessage.fontSizeMax = 48f; // auto size fills the message area
            winMessage.paragraphSpacing = 14f;
            Wire(overlays, "winMessageText", winMessage);
            Wire(overlays, "winTitleText", winDialog.Find("Title").GetComponent<TMP_Text>());
            Wire(overlays, "keepGoingButton", DialogButton(winDialog, 0, 2, "KeepGoingButton", "Keep Going"));
            Wire(overlays, "winNewGameButton", DialogButton(winDialog, 1, 2, "NewGameButton", "New Game"));

            // Game over (T41)
            var over = OverlayPanel(root.transform, "GameOverPanel", "No more moves", 2, 160f, out var overDialog,
                "Score  0\nBest  0");
            Wire(overlays, "gameOverPanel", over);
            Wire(overlays, "gameOverScoreText", overDialog.Find("Message").GetComponent<TMP_Text>());
            Wire(overlays, "tryAgainButton", DialogButton(overDialog, 0, 2, "TryAgainButton", "Try Again"));
            Wire(overlays, "gameOverMenuButton", DialogButton(overDialog, 1, 2, "MenuButton", "Menu"));

            // Pause (T42)
            // The sound toggle is not here: it is the headphones in the bottom-right corner of the board.
            var pause = OverlayPanel(root.transform, "PausePanel", "Paused", 2, 0f, out var pauseDialog);
            Wire(overlays, "pausePanel", pause);
            Wire(overlays, "resumeButton", DialogButton(pauseDialog, 0, 2, "ResumeButton", "Resume"));
            Wire(overlays, "pauseMenuButton", DialogButton(pauseDialog, 1, 2, "MenuButton", "Menu"));

            // "+N gems": the last child, so it floats over the win and game over windows.
            var toast = Node("GemToast", root.transform);
            var toastRect = (RectTransform)toast.transform;
            toastRect.anchorMin = toastRect.anchorMax = new Vector2(0.5f, 0.72f);
            toastRect.sizeDelta = new Vector2(600f, 120f);
            var toastGroup = toast.AddComponent<CanvasGroup>();
            toastGroup.blocksRaycasts = false;
            toastGroup.interactable = false;
            var toastText = Text(Node("Text", toast.transform), "+0 gems", 80f, GemColor, TextAlignmentOptions.Center, true);
            Stretch(toastText.gameObject, Vector2.zero, Vector2.one);
            Wire(overlays, "gemToast", toastGroup);
            Wire(overlays, "gemToastText", toastText);
            toast.SetActive(false);

            return overlays;
        }

        static readonly Color GemColor = new Color(0.35f, 0.9f, 1f);

        /// <summary>Start menu, top-left corner: a gem (a turned square) and the number of gems.</summary>
        static TMP_Text BuildGemCounter(Transform parent)
        {
            var go = Node("Gems", parent);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(360f, CornerButtonSize);
            rect.anchoredPosition = new Vector2(CornerMargin, -CornerMargin * 0.5f);

            var gem = Node("Icon", go.transform);
            var gemRect = (RectTransform)gem.transform;
            gemRect.anchorMin = gemRect.anchorMax = new Vector2(0f, 0.5f);
            gemRect.sizeDelta = new Vector2(52f, 52f);
            gemRect.anchoredPosition = new Vector2(CornerButtonSize * 0.5f, 0f);
            gemRect.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Img(gem, GemColor).raycastTarget = false;

            var count = Text(Node("Count", go.transform), "0", 64f, ThemeColor2048.Text, TextAlignmentOptions.Left, true);
            var countRect = Stretch(count.gameObject, Vector2.zero, Vector2.one);
            countRect.offsetMin = new Vector2(CornerButtonSize, 0f);
            return count;
        }

        static float ButtonsHeight(int count) => count * DialogButtonHeight + (count - 1) * DialogButtonGap;

        /// <summary>
        /// A full-screen dark blocker with a centered dialog: title, an optional message, then <paramref name="buttons"/>
        /// rows for <see cref="DialogButton"/>. The dialog height follows its content, so buttons never change size.
        /// </summary>
        static CanvasGroup OverlayPanel(Transform parent, string name, string title, int buttons, float messageHeight,
            out Transform dialog, string message = null)
        {
            var panel = Node(name, parent);
            Stretch(panel, Vector2.zero, Vector2.one);
            panel.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f); // blocks clicks behind it
            var group = panel.AddComponent<CanvasGroup>();

            float buttonsTop = DialogPadding + ButtonsHeight(buttons);
            float height = buttonsTop + (messageHeight > 0f ? messageHeight + DialogPadding : DialogPadding) + DialogTitleHeight;
            var box = Node("Dialog", panel.transform);
            ((RectTransform)box.transform).sizeDelta = new Vector2(DialogWidth, height);
            Img(box, ThemeColor2048.Board);

            var titleText = Text(Node("Title", box.transform), title, 72f, ThemeColor2048.Text, TextAlignmentOptions.Center, true);
            var titleRect = Stretch(titleText.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f));
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.sizeDelta = new Vector2(-80f, DialogTitleHeight);
            titleRect.anchoredPosition = new Vector2(0f, -16f);
            titleText.enableAutoSizing = true;
            titleText.fontSizeMin = 40f;
            titleText.fontSizeMax = 72f;

            if (message != null)
            {
                var text = Text(Node("Message", box.transform), message, 40f, ThemeColor2048.MutedText, TextAlignmentOptions.Center, false);
                var rect = Stretch(text.gameObject, new Vector2(0f, 0f), new Vector2(1f, 0f));
                rect.pivot = new Vector2(0.5f, 0f);
                rect.sizeDelta = new Vector2(-96f, messageHeight);
                rect.anchoredPosition = new Vector2(0f, buttonsTop + DialogPadding * 0.5f);
                text.textWrappingMode = TextWrappingModes.Normal;
                text.enableAutoSizing = true;
                text.fontSizeMin = 26f;
                text.fontSizeMax = 40f;
            }

            panel.SetActive(false);
            dialog = box.transform;
            return group;
        }

        /// <summary>Button number <paramref name="index"/> (0 = top) of <paramref name="count"/>, all the same size, at the bottom.</summary>
        static Button DialogButton(Transform parent, int index, int count, string name, string caption)
        {
            var button = MakeButton(parent, name, caption, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
            var rect = (RectTransform)button.transform;
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(DialogButtonWidth, DialogButtonHeight);
            bool inDialog = parent.name == "Dialog";
            rect.anchoredPosition = new Vector2(0f,
                (inDialog ? DialogPadding : 0f) + (count - 1 - index) * (DialogButtonHeight + DialogButtonGap));
            return button;
        }

        static GameObject BuildConfirm(Transform canvas, Hud2048 hud, out Button yes, out Button no)
        {
            var group = OverlayPanel(canvas, "ConfirmPanel", "Start a new game?", 2, 70f, out var dialog,
                "The current game will be lost.");
            yes = DialogButton(dialog, 0, 2, "YesButton", "New Game");
            no = DialogButton(dialog, 1, 2, "NoButton", "Cancel");
            // The texts change per question (new game, quit, leave, reset).
            Wire(hud, "confirmTitle", dialog.Find("Title").GetComponent<TMP_Text>());
            Wire(hud, "confirmMessage", dialog.Find("Message").GetComponent<TMP_Text>());
            Wire(hud, "confirmYesLabel", yes.GetComponentInChildren<TMP_Text>());
            return group.gameObject;
        }

        // ---------- helpers ----------

        static GameObject Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 }; // built-in UI layer
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        static RectTransform Stretch(GameObject go, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)go.transform;
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        static Image Img(GameObject go, Color color)
        {
            var image = go.AddComponent<Image>();
            image.sprite = _sprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            return image;
        }

        /// <summary>Marks a graphic with its theme colour, so the Themes screen can recolour it (ThemeColorTag2048).</summary>
        static T Tag<T>(T graphic, ThemeColor2048 role) where T : Graphic
        {
            if (!graphic.TryGetComponent<ThemeColorTag2048>(out var tag)) tag = graphic.gameObject.AddComponent<ThemeColorTag2048>();
            tag.role = role;
            return graphic;
        }

        static Image Img(GameObject go, ThemeColor2048 role) => Tag(Img(go, _theme.ColorFor(role)), role);

        /// <summary>A full-screen background in the theme's background colour.</summary>
        static Image Bg(GameObject go)
        {
            var image = go.AddComponent<Image>();
            image.color = _theme.background;
            return Tag(image, ThemeColor2048.Background);
        }

        static TextMeshProUGUI Text(GameObject go, string text, float size, ThemeColor2048 role, TextAlignmentOptions align, bool bold) =>
            Tag(Text(go, text, size, _theme.ColorFor(role), align, bold), role);

        static TextMeshProUGUI Text(GameObject go, string text, float size, Color color, TextAlignmentOptions align, bool bold)
        {
            var t = go.AddComponent<TextMeshProUGUI>();
            if (_font != null) t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        static Button MakeButton(Transform parent, string name, string caption, Vector2 min, Vector2 max)
        {
            var go = Node(name, parent);
            Stretch(go, min, max);
            var image = Img(go, ThemeColor2048.Button);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            var label = Text(Node("Label", go.transform), caption, 40f, ThemeColor2048.Text, TextAlignmentOptions.Center, true);
            Stretch(label.gameObject, Vector2.zero, Vector2.one);
            label.margin = new Vector4(8f, 0f, 8f, 0f);
            label.enableAutoSizing = true;
            label.fontSizeMin = 24f;
            label.fontSizeMax = 40f;
            return button;
        }

        static void SavePrefab(GameObject go, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }

        static void WireArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null || !prop.isArray)
            {
                Debug.LogError($"[gc26_2048_classic] {target.GetType().Name} has no array field '{field}'");
                return;
            }
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Wire(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[gc26_2048_classic] {target.GetType().Name} has no field '{field}'");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
