using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GC26.Findepair.Editor
{
    /// <summary>
    /// Small standalone Windows build of this game alone. The size comes down by stripping unused .NET code.
    /// The project-wide player setting for that is put back afterwards (GC26 rule: ProjectSettings stay untouched).
    /// Batch mode: set FINDEPAIR_BUILD to the .exe path, then
    /// Unity.exe -batchmode -quit -projectPath . -executeMethod GC26.Findepair.Editor.FindepairBuild.Windows
    /// </summary>
    public static class FindepairBuild
    {
        const string ScenePath = "Assets/Microgames/" + FindepairGame.Id + "/Scenes/" + FindepairGame.Id + "_Main.unity";
        const string SettingsPath = "ProjectSettings/ProjectSettings.asset";
        const long MaxBytes = 100_000_000; // exam limit: 100 MB

        [MenuItem("GC26/Findepair/Build Windows (small)")]
        public static void Windows()
        {
            string exe = System.Environment.GetEnvironmentVariable("FINDEPAIR_BUILD");
            if (string.IsNullOrEmpty(exe)) exe = $"Build/EmoParty_v{FindepairGame.Version}/EmoParty.exe";

            var target = NamedBuildTarget.Standalone;
            var oldStripping = PlayerSettings.GetManagedStrippingLevel(target);
            byte[] settingsFile = File.ReadAllBytes(SettingsPath);
            bool ok = false;
            try
            {
                PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.Medium);

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = exe,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None,
                });
                ok = report.summary.result == BuildResult.Succeeded;
                long size = ok ? Size(Path.GetDirectoryName(exe)) : 0;
                string line = $"[{FindepairGame.Id}] build {report.summary.result}: {size / 1e6:0.0} MB in {exe}";
                if (!ok || size > MaxBytes) Debug.LogError(line); else Debug.Log(line);
            }
            finally
            {
                PlayerSettings.SetManagedStrippingLevel(target, oldStripping);
                AssetDatabase.SaveAssets();
                File.WriteAllBytes(SettingsPath, settingsFile); // byte for byte, so git shows no change
            }
            if (Application.isBatchMode && !ok) EditorApplication.Exit(1);
        }

        /// <summary>Everything that ships (the Burst "DoNotShip" folder doesn't).</summary>
        static long Size(string dir) => new DirectoryInfo(dir).GetFiles("*", SearchOption.AllDirectories)
            .Where(f => !f.FullName.Contains("DoNotShip")).Sum(f => f.Length);
    }
}
