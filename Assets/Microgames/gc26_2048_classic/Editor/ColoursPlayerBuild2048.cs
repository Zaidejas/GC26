using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace GC26._2048Classic.EditorTools
{
    /// <summary>
    /// Standalone exam builds of the game alone: Windows EXE and Android APK in Builds/ (git-ignored).
    /// The project rules forbid editing Build Settings, ProjectSettings and Packages, so the entry scene is
    /// passed straight to the build, and the player settings below are set only for the build and put back
    /// afterwards. Builds/size_report.txt lists the heaviest assets of each build.
    /// </summary>
    static class ColoursPlayerBuild2048
    {
        const string ProductName = "Women's 2048";
        const string CompanyName = "GC26";
        const string AndroidId = "com.gc26.colours2048";
        const string ReportPath = "Builds/size_report.txt";

        [MenuItem("GC26/Women's 2048/Build EXE + APK")]
        static void BuildAll()
        {
            var report = new StringBuilder();
            var sizes = new StringBuilder();
            var ok = Build(BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone,
                    $"Builds/Womens2048_v{Game2048Classic.Version}_Windows/Womens2048.exe", report, sizes)
                & Build(BuildTarget.Android, BuildTargetGroup.Android,
                    $"Builds/Womens2048_v{Game2048Classic.Version}.apk", report, sizes);
            File.WriteAllText(ReportPath, report + "\n" + sizes);
            Debug.Log("[gc26_2048_classic] " + report);
            EditorUtility.DisplayDialog(ok ? "Builds ready" : "Build failed", report.ToString(), "OK");
            if (ok) EditorUtility.RevealInFinder(ReportPath);
        }

        /// <summary>
        /// Batch mode, Windows only (the APK is the native build in Android~):
        /// Unity.exe -batchmode -quit -projectPath . -executeMethod GC26._2048Classic.EditorTools.ColoursPlayerBuild2048.BuildWindows
        /// </summary>
        public static void BuildWindows()
        {
            var report = new StringBuilder();
            var sizes = new StringBuilder();
            bool ok = Build(BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone,
                $"Builds/Womens2048_v{Game2048Classic.Version}_Windows/Womens2048.exe", report, sizes);
            File.WriteAllText(ReportPath, report + "\n" + sizes);
            Debug.Log("[gc26_2048_classic] " + report);
            if (!ok) EditorApplication.Exit(1);
        }

        /// <summary>Batch mode, EXE + APK: ... -executeMethod GC26._2048Classic.EditorTools.ColoursPlayerBuild2048.BuildAllBatch</summary>
        public static void BuildAllBatch()
        {
            var report = new StringBuilder();
            var sizes = new StringBuilder();
            var ok = Build(BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone,
                    $"Builds/Womens2048_v{Game2048Classic.Version}_Windows/Womens2048.exe", report, sizes)
                & Build(BuildTarget.Android, BuildTargetGroup.Android,
                    $"Builds/Womens2048_v{Game2048Classic.Version}.apk", report, sizes);
            File.WriteAllText(ReportPath, report + "\n" + sizes);
            Debug.Log("[gc26_2048_classic] " + report);
            if (!ok) EditorApplication.Exit(1);
        }

        static bool Build(BuildTarget target, BuildTargetGroup group, string path, StringBuilder report,
            StringBuilder sizes)
        {
            var activeTarget = EditorUserBuildSettings.activeBuildTarget;
            var activeGroup = EditorUserBuildSettings.selectedBuildTargetGroup;
            var named = NamedBuildTarget.FromBuildTargetGroup(group);
            var name = PlayerSettings.productName;
            var company = PlayerSettings.companyName;
            var version = PlayerSettings.bundleVersion;
            var androidId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            var stripping = PlayerSettings.GetManagedStrippingLevel(named);
            var defaultApis = PlayerSettings.GetUseDefaultGraphicsAPIs(target);
            var apis = PlayerSettings.GetGraphicsAPIs(target);
            var fullScreen = PlayerSettings.fullScreenMode;
            var nativeRes = PlayerSettings.defaultIsNativeResolution;
            var width = PlayerSettings.defaultScreenWidth;
            var height = PlayerSettings.defaultScreenHeight;
            var resizable = PlayerSettings.resizableWindow;
            try
            {
                PlayerSettings.productName = ProductName;
                PlayerSettings.companyName = CompanyName;
                PlayerSettings.bundleVersion = Game2048Classic.Version;
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidId);
                // The project carries the packages of every GC26 game (Visual Scripting, Localization, ...);
                // High stripping drops the code this game never calls. Only on Windows (Mono), where the build
                // was tested and is close to the 100 MB limit; the Android build (IL2CPP) did not respond to
                // touches with High, so it keeps Unity's safe default, Minimal (the APK stays far below 100 MB).
                PlayerSettings.SetManagedStrippingLevel(named,
                    target == BuildTarget.Android ? ManagedStrippingLevel.Minimal : ManagedStrippingLevel.High);
                if (target == BuildTarget.StandaloneWindows64)
                {
                    // A flat 2D UI game needs nothing from DirectX 12: D3D11 alone leaves out the D3D12 folder.
                    PlayerSettings.SetUseDefaultGraphicsAPIs(target, false);
                    PlayerSettings.SetGraphicsAPIs(target, new[] { GraphicsDeviceType.Direct3D11 });
                    // The EXE looks like the phone version: a portrait window (PortraitWindow2048 sizes it at launch).
                    PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                    PlayerSettings.defaultIsNativeResolution = false;
                    PlayerSettings.defaultScreenWidth = 540;
                    PlayerSettings.defaultScreenHeight = 960;
                    PlayerSettings.resizableWindow = false;
                }

                // Unity only adds to an old build folder, so files a setting above left out would stay behind.
                if (target == BuildTarget.StandaloneWindows64 && Directory.Exists(Path.GetDirectoryName(path)))
                    Directory.Delete(Path.GetDirectoryName(path), true);

                var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ColoursBuilder2048.EntryScenePath },
                    locationPathName = path,
                    target = target,
                    targetGroup = group,
                    options = BuildOptions.None,
                    extraScriptingDefines = target == BuildTarget.StandaloneWindows64
                        ? new[] { "GC26_2048_PORTRAIT_WINDOW" } : null,
                });
                var summary = result.summary;
                var mb = target == BuildTarget.Android ? new FileInfo(path).Length : FolderSize(Path.GetDirectoryName(path));
                report.AppendLine($"{target}: {summary.result}, {mb / (1024f * 1024f):0.0} MB on disk, " +
                                  $"{summary.totalErrors} errors -> {path}");
                AppendHeaviest(result, target, sizes);
                return summary.result == BuildResult.Succeeded;
            }
            catch (Exception e)
            {
                report.AppendLine($"{target}: {e.Message}");
                return false;
            }
            finally
            {
                PlayerSettings.productName = name;
                PlayerSettings.companyName = company;
                PlayerSettings.bundleVersion = version;
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, androidId);
                PlayerSettings.SetManagedStrippingLevel(named, stripping);
                PlayerSettings.SetUseDefaultGraphicsAPIs(target, defaultApis);
                if (!defaultApis) PlayerSettings.SetGraphicsAPIs(target, apis);
                PlayerSettings.fullScreenMode = fullScreen;
                PlayerSettings.defaultIsNativeResolution = nativeRes;
                PlayerSettings.defaultScreenWidth = width;
                PlayerSettings.defaultScreenHeight = height;
                PlayerSettings.resizableWindow = resizable;
                AssetDatabase.SaveAssets(); // the build saved the temporary values to ProjectSettings.asset
                if (EditorUserBuildSettings.activeBuildTarget != activeTarget)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(activeGroup, activeTarget);
            }
        }

        static void AppendHeaviest(BuildReport result, BuildTarget target, StringBuilder sizes)
        {
            sizes.AppendLine($"== {target}: 20 heaviest assets ==");
            var assets = result.packedAssets.SelectMany(p => p.contents)
                .GroupBy(c => c.sourceAssetPath)
                .Select(g => (path: g.Key, bytes: g.Sum(c => (long)c.packedSize)))
                .OrderByDescending(a => a.bytes).Take(20);
            foreach (var (assetPath, bytes) in assets)
                sizes.AppendLine($"{bytes / 1024f,10:0} KB  {assetPath}");
            sizes.AppendLine();
        }

        static long FolderSize(string dir) =>
            new DirectoryInfo(dir).GetFiles("*", SearchOption.AllDirectories)
                .Where(f => !f.DirectoryName.Contains("DoNotShip")).Sum(f => f.Length);
    }
}
