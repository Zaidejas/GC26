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

        const string ApkPath = "Builds/Manosweeper_Android/Manosweeper.apk";

        // Build Android APK – a standalone Manosweeper APK in Builds/Manosweeper_Android/ (not committed).
        // 64-bit (IL2CPP, ARM64): newer phones can't run 32-bit apps. Signed with Unity's debug key, so it
        // installs from the file (allow "install unknown apps"), but it isn't for Google Play.
        // As with Windows, the shared player settings are put back afterwards, and the Editor is switched
        // back to Windows, so nobody opens the project on Android by surprise.
        [MenuItem("GC26/Minesweeper/Build Android APK")]
        public static void BuildAndroid()
        {
            if (!File.Exists(ScenePath)) CreateMainScene();
            string folder = Path.GetDirectoryName(ApkPath);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);

            var android = NamedBuildTarget.Android;
            string productName = PlayerSettings.productName;
            string bundleVersion = PlayerSettings.bundleVersion;
            int versionCode = PlayerSettings.Android.bundleVersionCode;
            string appId = PlayerSettings.GetApplicationIdentifier(android);
            UIOrientation orientation = PlayerSettings.defaultInterfaceOrientation;
            ScriptingImplementation backend = PlayerSettings.GetScriptingBackend(android);
            AndroidArchitecture archs = PlayerSettings.Android.targetArchitectures;
            ManagedStrippingLevel stripping = PlayerSettings.GetManagedStrippingLevel(android);
            bool splash = PlayerSettings.SplashScreen.show;
            bool appBundle = EditorUserBuildSettings.buildAppBundle;
            BuildReport report;
            try
            {
                PlayerSettings.productName = "Manosweeper";
                PlayerSettings.bundleVersion = MinesweeperVersion.Number;
                PlayerSettings.Android.bundleVersionCode = VersionCode(MinesweeperVersion.Number);
                PlayerSettings.SetApplicationIdentifier(android, "com.gc26.manosweeper");
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
                PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Medium);
                PlayerSettings.SplashScreen.show = false;
                EditorUserBuildSettings.buildAppBundle = false;      // an .apk file, not an .aab for the store

                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = ApkPath,
                    target = BuildTarget.Android,
                    options = BuildOptions.None,
                });
            }
            finally
            {
                PlayerSettings.productName = productName;
                PlayerSettings.bundleVersion = bundleVersion;
                PlayerSettings.Android.bundleVersionCode = versionCode;
                PlayerSettings.SetApplicationIdentifier(android, appId);
                PlayerSettings.defaultInterfaceOrientation = orientation;
                PlayerSettings.SetScriptingBackend(android, backend);
                PlayerSettings.Android.targetArchitectures = archs;
                PlayerSettings.SetManagedStrippingLevel(android, stripping);
                PlayerSettings.SplashScreen.show = splash;
                EditorUserBuildSettings.buildAppBundle = appBundle;
            }

            long size = File.Exists(ApkPath) ? new FileInfo(ApkPath).Length : 0;
            Debug.Log($"[{MinesweeperGame.Id}] Android build {report.summary.result}: v{MinesweeperVersion.Number}, {ApkPath}, {size / (1024f * 1024f):F1} MB, {report.summary.totalErrors} error(s)");
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        // "0.20.2" -> 2002: grows with every version, as Android requires.
        static int VersionCode(string version)
        {
            string[] p = version.Split('.');
            int Part(int i) => i < p.Length && int.TryParse(p[i], out int n) ? n : 0;
            return Part(0) * 10000 + Part(1) * 100 + Part(2);
        }
    }
}
