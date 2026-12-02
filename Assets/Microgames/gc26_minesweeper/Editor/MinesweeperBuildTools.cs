using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace GC26.Minesweeper.EditorTools
{
    // GC26 → Minesweeper menu:
    //   Create Main Scene     – makes Scenes/gc26_minesweeper_Main.unity (camera + MinesweeperGame)
    //   Build Windows Player  – a standalone Manosweeper build in Builds/Manosweeper_Windows/ (not committed)
    // Neither changes Build Settings or ProjectSettings (class rules): the build lists its scene itself,
    // and the player settings it needs are put back afterwards.
    public static class MinesweeperBuildTools
    {
        const string ScenePath = "Assets/Microgames/" + MinesweeperGame.Id + "/Scenes/" + MinesweeperGame.Id + "_Main.unity";
        const string BuildPath = "Builds/Manosweeper_Windows/Manosweeper.exe";

        [MenuItem("GC26/Minesweeper/Create Main Scene")]
        public static void CreateMainScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Only needed when the scene runs on its own; it just clears the screen behind the UI.
            var camGo = new GameObject("MinesweeperCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x12, 0x15, 0x1C, 0xFF);
            cam.orthographic = true;
            cam.cullingMask = 0;

            new GameObject("MinesweeperGame").AddComponent<MinesweeperGame>();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[{MinesweeperGame.Id}] created {ScenePath}");
        }

        [MenuItem("GC26/Minesweeper/Build Windows Player")]
        public static void BuildWindows()
        {
            if (!File.Exists(ScenePath)) CreateMainScene();

            // A clean folder, so files from an older build (e.g. the DirectX 12 ones) don't stay and count.
            // If Manosweeper is still running from that folder its files are locked: stop BEFORE deleting
            // anything, or the folder ends up half deleted and the old game no longer starts.
            string folder = Path.GetDirectoryName(BuildPath);
            if (File.Exists(BuildPath))
            {
                try { using (File.Open(BuildPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { } }
                catch (IOException)
                {
                    Debug.LogError($"[{MinesweeperGame.Id}] build stopped: Manosweeper is still running from {folder}. Close it and build again.");
                    if (Application.isBatchMode) EditorApplication.Exit(1);
                    return;
                }
            }
            if (Directory.Exists(folder)) Directory.Delete(folder, true);

            // Remember the shared settings, change them for this build only, then put them back.
            string productName = PlayerSettings.productName;
            string bundleVersion = PlayerSettings.bundleVersion;
            FullScreenMode mode = PlayerSettings.fullScreenMode;
            int width = PlayerSettings.defaultScreenWidth, height = PlayerSettings.defaultScreenHeight;
            bool resizable = PlayerSettings.resizableWindow;
            bool splash = PlayerSettings.SplashScreen.show;
            var standalone = NamedBuildTarget.Standalone;
            ManagedStrippingLevel stripping = PlayerSettings.GetManagedStrippingLevel(standalone);
            bool defaultApis = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64);
            GraphicsDeviceType[] apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64);
            BuildReport report;
            try
            {
                PlayerSettings.productName = "Manosweeper";
                PlayerSettings.bundleVersion = MinesweeperVersion.Number;   // Application.version in the build
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                PlayerSettings.defaultScreenWidth = 540;
                PlayerSettings.defaultScreenHeight = 960;
                PlayerSettings.resizableWindow = true;

                // Smaller build (must stay under 100 MB): no splash screen (its logo is a 2.7 MB texture),
                // unused .NET code stripped, and only DirectX 11 (drops the DirectX 12 / DirectStorage files).
                PlayerSettings.SplashScreen.show = false;
                PlayerSettings.SetManagedStrippingLevel(standalone, ManagedStrippingLevel.Medium);
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });

                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = BuildPath,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None,
                });
            }
            finally
            {
                PlayerSettings.productName = productName;
                PlayerSettings.bundleVersion = bundleVersion;
                PlayerSettings.fullScreenMode = mode;
                PlayerSettings.defaultScreenWidth = width;
                PlayerSettings.defaultScreenHeight = height;
                PlayerSettings.resizableWindow = resizable;
                PlayerSettings.SplashScreen.show = splash;
                PlayerSettings.SetManagedStrippingLevel(standalone, stripping);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, apis);
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, defaultApis);
            }

            // The size players get: the whole folder, without the "DoNotShip" debug files.
            long shipped = 0;
            if (Directory.Exists(folder))
                foreach (string f in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
                    if (!f.Contains("DoNotShip")) shipped += new FileInfo(f).Length;
            Debug.Log($"[{MinesweeperGame.Id}] build {report.summary.result}: v{MinesweeperVersion.Number}, {BuildPath}, {shipped / (1024f * 1024f):F1} MB to ship, {report.summary.totalErrors} error(s)");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
