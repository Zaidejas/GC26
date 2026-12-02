using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GC26.Spinv
{
    // Сборка EXE для Windows: Tools → Space Invaders → Build Windows EXE. Папка Builds/Windows, файл TinyUFO.exe.
    // Игра вертикальная, поэтому окно, а не полный экран: вертикальное 9:16, его можно растягивать.
    // Настройки игрока ставятся только на время сборки в копии проекта (в репозиторий их не коммитим)
    public static class SpaceInvadersWindowsBuild
    {
        const string OutputPath = "Builds/Windows/TinyUFO.exe";
        public const string ResultPath = "Builds/last_windows_build.txt";
        const string IconPath = SpaceInvadersBuilder.RootDir + "/Sprites/app_icon.png";

        [MenuItem("Tools/Space Invaders/Build Windows EXE")]
        public static void Build()
        {
            Directory.CreateDirectory("Builds/Windows");
            File.Delete(ResultPath);

            PlayerSettings.productName = "Tiny UFO";
            PlayerSettings.companyName = "Gekata";
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null)
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Application);
            AssetDatabase.SaveAssets();

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { SpaceInvadersBuilder.MainScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });

            string result = $"{report.summary.result} errors={report.summary.totalErrors} size={report.summary.totalSize} time={report.summary.totalTime}";
            File.WriteAllText(ResultPath, result);
            Debug.Log("Space Invaders: Windows build " + result);
        }
    }
}
