using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GC26.SoaringPlane.Editor
{
    /// <summary>Batch builds: unity build . --target Android --execute-method GC26.SoaringPlane.Editor.SoaringBuild.Android</summary>
    public static class SoaringBuild
    {
        const string Scene = "Assets/Scenes/SoaringPlane_Main.unity";
        const string Version = "1.3.1";

        [MenuItem("Soaring Plane/Build Android APK")]
        public static void Android() => Run(BuildTarget.Android, "../Builds/Android/SoaringPlane-" + Version + ".apk");

        [MenuItem("Soaring Plane/Build Windows EXE")]
        public static void Windows() => Run(BuildTarget.StandaloneWindows64, "../Builds/Windows/SoaringPlane.exe");

        static void Prepare()
        {
            if (!File.Exists(Scene))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Scene));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                var cam = Camera.main;
                if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color32(28, 31, 34, 255); }
                EditorSceneManager.SaveScene(scene, Scene);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };

            PlayerSettings.companyName = "GC26";
            PlayerSettings.productName = "Soaring Plane";
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.SplashScreen.show = false;
            // App icon (Android launcher and the Windows .exe), painted by soaring-plane.html?icon=1
            const string IconPath = "Assets/Icons/SoaringPlane-icon.png";
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            else Debug.LogWarning("Soaring Plane: icon not found at " + IconPath);
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.gc26.soaringplane");
            PlayerSettings.Android.bundleVersionCode = 5;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.forceInternetPermission = true;      // web fonts; the game also works offline
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;    // the Windows launcher only flashes before the game window opens
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.defaultScreenWidth = 320;
            PlayerSettings.defaultScreenHeight = 200;
            PlayerSettings.resizableWindow = false;
            PlayerSettings.runInBackground = true;
        }

        static void Run(BuildTarget target, string output)
        {
            Prepare();
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = output, target = target, options = BuildOptions.None });
            Debug.Log($"Soaring Plane build {target}: {report.summary.result}, {report.summary.totalSize} bytes -> {Path.GetFullPath(output)}");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
