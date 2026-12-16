using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GC26.Findepair.Editor
{
    /// <summary>
    /// GC26 → Findepair → Rebuild Scene and Assets: sets the PNG import settings, creates the CardData
    /// assets, makes or refreshes Prefabs/FindepairGame.prefab (the whole game, UI canvas prefab inside)
    /// and writes Scenes/gc26_findepair_Main.unity with one instance of it.
    /// Safe to run again after replacing pictures in Art/.
    /// Batch mode: Unity.exe -batchmode -projectPath . -executeMethod GC26.Findepair.Editor.FindepairSceneBuilder.Build -quit
    /// </summary>
    public static class FindepairSceneBuilder
    {
        const string Root = "Assets/Microgames/" + FindepairGame.Id;
        const string ScenePath = Root + "/Scenes/" + FindepairGame.Id + "_Main.unity";

        static readonly (string id, string name, string file, string color)[] Cards =
        {
            ("EmoCat", "Emo kitty", "emo_cat", "#FF2FB3"),
            ("EmoBear", "Emo bear", "emo_bear", "#FF7AD9"),
            ("Polaroid", "Polaroid", "polaroid", "#FF2FB3"),
            ("Mp3Player", "MP3 player", "mp3_player", "#2DE2E6"),
            ("EnergyCan", "Energy drink", "energy_drink", "#9B5CFF"),
            ("BowSkull", "Bow skull", "bow_skull", "#FCEBFF"),
        };

        /// <summary>FindepairArt field → sprite under Art/ (without .png).</summary>
        static readonly (string field, string sprite)[] Sprites =
        {
            ("cardBack", "Cards/card_back"),
            ("menuWall", "Backgrounds/menu_wall"),
            ("boardCork", "Backgrounds/board_cork"),
            ("sparkle", "FX/sparkle"),
            ("flash", "FX/flash"),
            ("heart", "FX/heart"),
            ("star", "FX/star"),
            ("bolt", "FX/bolt"),
            ("graffitiXoxo", "Decor/graffiti_xoxo_2006"),
            ("graffitiNeverGrowUp", "Decor/graffiti_never_grow_up"),
            ("flyerBandWanted", "Decor/flyer_band_wanted"),
            ("flyerGig", "Decor/flyer_gig"),
            ("flyerMixtape", "Decor/flyer_mixtape"),
            ("noteMemoryTournament", "Decor/note_memory_tournament"),
            ("noteGameOfTheWeek", "Decor/note_game_of_the_week"),
            ("noteMp3", "Decor/note_mp3_character"),
            ("rounded", "UI/rounded"),
            ("frame", "UI/frame"),
            ("glow", "UI/glow"),
            ("circle", "UI/circle"),
        };

        [MenuItem("GC26/Findepair/Rebuild Scene and Assets")]
        public static void Build()
        {
            ImportArt();
            MakeCardData();
            FindepairUILayout.EnsureScreenPrefabs(); // older canvas prefabs: one prefab per screen, edits kept
            int pairs = MakeScene();
            Debug.Log($"[{FindepairGame.Id}] built {ScenePath} with {pairs} pairs");
        }

        /// <summary>
        /// GC26 → Findepair → Rebake UI and Card Prefabs: builds FindepairCanvas.prefab, the screen prefabs and
        /// FindepairCard.prefab again from code (FindepairUILayout), then the scene. Throws away hand edits made to them.
        /// Batch mode: -executeMethod GC26.Findepair.Editor.FindepairSceneBuilder.RebakeUI
        /// </summary>
        [MenuItem("GC26/Findepair/Rebake UI and Card Prefabs (discards prefab edits)")]
        public static void RebakeUI()
        {
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Rebake UI and card prefabs",
                    "FindepairCanvas, the screen prefabs and FindepairCard will be built again from code. " +
                    "Changes you made to them in Unity will be lost.",
                    "Rebake", "Cancel"))
                return;
            ImportArt();
            var game = new GameObject("Temp").AddComponent<FindepairGame>();
            try
            {
                var so = new SerializedObject(game);
                foreach (var (field, sprite) in Sprites)
                    so.FindProperty("art." + field).objectReferenceValue = Art(sprite);
                so.ApplyModifiedPropertiesWithoutUndo();
                FindepairUILayout.Bake(game.Art);
                FindepairUILayout.BakeCard(game.Art);
            }
            finally { Object.DestroyImmediate(game.gameObject); }
            Build();
        }

        /// <summary>GC26 → Findepair → Play: opens the game scene and enters Play Mode.</summary>
        [MenuItem("GC26/Findepair/Play")]
        public static void OpenAndPlay()
        {
            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.EnterPlaymode();
        }

        // ---------- Art import ----------

        static void ImportArt()
        {
            foreach (var path in Directory.GetFiles(Root + "/Art", "*.png", SearchOption.AllDirectories))
            {
                var p = path.Replace('\\', '/');
                var ti = (TextureImporter)AssetImporter.GetAtPath(p);
                if (ti == null) continue;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Bilinear;
                ti.spritePixelsPerUnit = 100;

                string folder = Path.GetFileName(Path.GetDirectoryName(p));
                string file = Path.GetFileNameWithoutExtension(p);
                int max = folder == "Backgrounds" || folder == "Cards" ? 1024 : folder == "Decor" ? 512 : 256; // exam limit: textures up to 1024 px
                ti.maxTextureSize = max;
                ti.textureCompression = folder == "UI" ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
                ti.spriteBorder = file switch
                {
                    "rounded" => new Vector4(56, 56, 56, 56),
                    "frame" => new Vector4(56, 56, 56, 56),
                    "glow" => new Vector4(88, 88, 88, 88),
                    _ => Vector4.zero,
                };
                if (folder == "Cards" || folder == "Backgrounds")
                {
                    ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                    {
                        name = "Android",
                        overridden = true,
                        maxTextureSize = max,
                        format = TextureImporterFormat.ASTC_6x6,
                    });
                }
                ti.SaveAndReimport();
            }
        }

        static Sprite Art(string relative)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/Art/{relative}.png");
            if (s == null) Debug.LogError($"[{FindepairGame.Id}] missing sprite Art/{relative}.png");
            return s;
        }

        // ---------- Card data ----------

        const string CardDir = Root + "/Data/Cards";

        static void MakeCardData()
        {
            Directory.CreateDirectory(CardDir);
            foreach (var c in Cards)
            {
                string path = $"{CardDir}/{c.id}.asset";
                var data = AssetDatabase.LoadAssetAtPath<CardData>(path);
                bool isNew = data == null;
                if (isNew) data = ScriptableObject.CreateInstance<CardData>();
                data.id = c.id;
                data.displayName = c.name;
                data.front = Art("Cards/" + c.file);
                data.glow = FindepairUIKit.Hex(c.color);
                if (isNew) AssetDatabase.CreateAsset(data, path);
                else EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets();
        }

        // ---------- Scene ----------

        /// <summary>The scene is just one instance of the game prefab.</summary>
        static int MakeScene()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            // NewScene unloads unused assets, so the CardData assets are loaded only after it.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            int pairs = MakeGamePrefab();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GamePrefabPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            go.name = "Findepair";

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            return pairs;
        }

        // ---------- Game prefab ----------

        /// <summary>The whole game: FindepairGame with its art, and the UI canvas prefab nested inside.</summary>
        public const string GamePrefabPath = Root + "/Prefabs/FindepairGame.prefab";

        /// <summary>
        /// Makes Prefabs/FindepairGame.prefab, or refreshes the one there: its card and sprite links (from Art/ and
        /// Data/) and its link to the nested UI canvas. Everything else edited on the prefab stays.
        /// </summary>
        static int MakeGamePrefab()
        {
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(GamePrefabPath) != null;
            var root = exists ? PrefabUtility.LoadPrefabContents(GamePrefabPath) : new GameObject("Findepair");
            try
            {
                if (!root.TryGetComponent(out FindepairGame game)) game = root.AddComponent<FindepairGame>();
                var so = new SerializedObject(game);
                var list = so.FindProperty("art.cards");
                list.arraySize = Cards.Length;
                for (int i = 0; i < Cards.Length; i++)
                {
                    var data = AssetDatabase.LoadAssetAtPath<CardData>($"{CardDir}/{Cards[i].id}.asset");
                    if (data == null) Debug.LogError($"[{FindepairGame.Id}] missing card data {Cards[i].id}");
                    list.GetArrayElementAtIndex(i).objectReferenceValue = data;
                }
                foreach (var (field, sprite) in Sprites)
                    so.FindProperty("art." + field).objectReferenceValue = Art(sprite);
                so.ApplyModifiedPropertiesWithoutUndo();

                // The card prefab is edited by hand too: made only when missing.
                var card = AssetDatabase.LoadAssetAtPath<Card>(FindepairUILayout.CardPrefabPath);
                if (card == null) card = FindepairUILayout.BakeCard(game.Art);
                so.Update();
                so.FindProperty("art.cardPrefab").objectReferenceValue = card;
                so.ApplyModifiedPropertiesWithoutUndo();

                // The UI prefab is the layout and is edited by hand, so it is only made here when it doesn't exist yet.
                var canvas = AssetDatabase.LoadAssetAtPath<GameObject>(FindepairUILayout.PrefabPath);
                if (canvas == null) canvas = FindepairUILayout.Bake(game.Art);
                Transform ui = null;
                foreach (Transform child in root.transform)
                    if (PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject) == canvas) ui = child;
                if (ui == null) ui = ((GameObject)PrefabUtility.InstantiatePrefab(canvas, root.transform)).transform;
                so.Update();
                so.FindProperty("ui").objectReferenceValue = ui;
                so.ApplyModifiedPropertiesWithoutUndo();

                Directory.CreateDirectory(Path.GetDirectoryName(GamePrefabPath));
                PrefabUtility.SaveAsPrefabAsset(root, GamePrefabPath);
                return list.arraySize;
            }
            finally
            {
                if (exists) PrefabUtility.UnloadPrefabContents(root);
                else Object.DestroyImmediate(root);
            }
        }
    }
}
