using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GC26.Towerdefence.Editor
{
    /// <summary>
    /// Builds Last Bastion on its own (only its scene, without the GC26 menu) for the exam deliverables.
    /// Menu: GC26 / Tower Defence / ... The shared Build Settings and Player Settings belong to the organizer
    /// (RULES.md rule 5), so the scene list is passed directly, and the name and version are set only for
    /// the build and put back afterwards. Builds go next to the project, not into the repository:
    /// ../GC26_Builds/towerdefence/&lt;platform&gt;/.
    /// </summary>
    public static class TowerdefenceBuild
    {
        const string Scene = "Assets/Microgames/gc26_towerdefence/Scenes/gc26_towerdefence_Main.unity";
        const string Icon = "Assets/Microgames/gc26_towerdefence/Resources/gc26_towerdefence/gc26_towerdefence_icon.png";
        const string ProductName = "Last Bastion";
        const string FileName = "LastBastion"; // no spaces or Cyrillic (exam rule)
        const string AndroidId = "com.gc26.lastbastion";

        [MenuItem("GC26/Tower Defence/Build Windows (EXE)")]
        public static void BuildWindowsMenu() => BuildWindows(development: false);

        [MenuItem("GC26/Tower Defence/Build Windows (EXE, development)")]
        public static void BuildWindowsDevMenu() => BuildWindows(development: true);

        [MenuItem("GC26/Tower Defence/Build Android (APK)")]
        public static void BuildAndroidMenu() => BuildAndroid();

        [MenuItem("GC26/Tower Defence/Open builds folder")]
        public static void OpenBuildsFolder()
        {
            Directory.CreateDirectory(BuildsRoot);
            EditorUtility.RevealInFinder(BuildsRoot);
        }

        /// <summary>Also callable from the command line: -executeMethod GC26.Towerdefence.Editor.TowerdefenceBuild.BuildWindowsBatch</summary>
        public static void BuildWindowsBatch()
        {
            bool ok = BuildWindows(development: false);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Command line: -buildTarget Android -executeMethod GC26.Towerdefence.Editor.TowerdefenceBuild.BuildAndroidBatch</summary>
        public static void BuildAndroidBatch()
        {
            bool ok = BuildAndroid();
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>
        /// An APK (not an App Bundle) to install on a phone straight from a file: send it by mail or cloud,
        /// open it on the phone, allow installing from that app. Signed with Unity's debug key.
        /// </summary>
        static bool BuildAndroid()
        {
            string apk = Path.Combine(BuildsRoot, "Android", FileName + ".apk");
            string oldId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            bool oldBundle = EditorUserBuildSettings.buildAppBundle;
            try
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidId);
                EditorUserBuildSettings.buildAppBundle = false;
                return Build(BuildTarget.Android, BuildTargetGroup.Android, apk, development: false);
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, oldId);
                EditorUserBuildSettings.buildAppBundle = oldBundle;
            }
        }

        static string BuildsRoot =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "GC26_Builds", "towerdefence"));

        static bool BuildWindows(bool development)
        {
            string folder = Path.Combine(BuildsRoot, development ? "Windows_dev" : "Windows");
            string exe = Path.Combine(folder, FileName + ".exe");
            return Build(BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone, exe, development);
        }

        static bool Build(BuildTarget target, BuildTargetGroup group, string outputPath, bool development)
        {
            if (!File.Exists(Path.Combine(Application.dataPath, "..", Scene)))
            {
                Debug.LogError($"[{TowerdefenceGame.Id}] build: scene not found: {Scene}");
                return false;
            }

            // Remember the shared settings, use ours only for this build, and always put them back.
            var named = NamedBuildTarget.FromBuildTargetGroup(group);
            string oldProduct = PlayerSettings.productName;
            string oldVersion = PlayerSettings.bundleVersion;
            var oldStripping = PlayerSettings.GetManagedStrippingLevel(named);
            var oldIcons = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any); // Unknown = the default icon
            try
            {
                PlayerSettings.productName = ProductName;
                PlayerSettings.bundleVersion = TowerdefenceGame.Version;
                var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Icon);
                if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
                // Strip unused .NET and engine code: the default keeps everything and the build gets
                // close to the 100 MB exam limit (most of it is code we never call).
                PlayerSettings.SetManagedStrippingLevel(named, ManagedStrippingLevel.High);

                Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { Scene },
                    locationPathName = outputPath,
                    target = target,
                    targetGroup = group,
                    options = development ? BuildOptions.Development : BuildOptions.None,
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                var summary = report.summary;
                if (summary.result != BuildResult.Succeeded)
                {
                    Debug.LogError($"[{TowerdefenceGame.Id}] build {target} failed: {summary.result}, {summary.totalErrors} error(s). See the Console.");
                    return false;
                }

                string folder = File.Exists(outputPath) ? Path.GetDirectoryName(outputPath) : outputPath;
                RemoveDoNotShip(folder);
                double mb = SizeOnDisk(outputPath) / (1024.0 * 1024.0);
                Debug.Log($"[{TowerdefenceGame.Id}] build {target} OK: {outputPath} ({mb:0.0} MB on disk, {summary.totalTime.TotalSeconds:0} s)");
                if (mb > 100) Debug.LogWarning($"[{TowerdefenceGame.Id}] the build is {mb:0.0} MB, over the 100 MB exam limit");
                if (!Application.isBatchMode) EditorUtility.RevealInFinder(outputPath);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return false;
            }
            finally
            {
                PlayerSettings.productName = oldProduct;
                PlayerSettings.bundleVersion = oldVersion;
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, oldIcons, IconKind.Any);
                PlayerSettings.SetManagedStrippingLevel(named, oldStripping);
            }
        }
        /// <summary>Burst's debug files ("..._DoNotShip") are not part of the game; remove them from the delivery.</summary>
        static void RemoveDoNotShip(string folder)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return;
            foreach (var dir in Directory.GetDirectories(folder, "*_DoNotShip"))
                Directory.Delete(dir, recursive: true);
        }

        /// <summary>Size of the built file (APK) or of the whole build folder (EXE + data).</summary>
        static long SizeOnDisk(string outputPath)
        {
            if (File.Exists(outputPath) && !outputPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                return new FileInfo(outputPath).Length;
            string folder = File.Exists(outputPath) ? Path.GetDirectoryName(outputPath) : outputPath;
            return Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
        }
    }
}
