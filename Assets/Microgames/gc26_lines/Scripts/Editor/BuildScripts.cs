using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GC26.Lines.EditorTools
{
    /// <summary>
    /// Builds the game from the command line (Tools~/build.sh calls these): an Xcode project for the iOS
    /// Simulator, an Xcode project for a real iPhone, an Android APK and a Windows EXE (exam).
    /// Only our scene goes in (the shared Build Settings are the organiser's), with the phone-app settings
    /// from PhoneAppSettings. Simulator/device choices are put back afterwards, build.sh restores
    /// ProjectSettings, and the editor is switched back to the Mac platform at the end.
    /// </summary>
    public static class BuildScripts
    {
        public const string IosSimulatorFolder = "Builds/iOS-Simulator";
        public const string IosDeviceFolder = "Builds/iOS-Device";
        public const string AndroidApk = "Builds/Android/Lines.apk";
        public const string WindowsExe = "Builds/Windows/Glowcaps.exe";

        /// <summary>
        /// A Windows EXE (exam: the game as APK and EXE). Starts full screen on the EhuOS desktop, which is laid out
        /// for a PC monitor; our portrait game opens full screen in it as a centred column. Needs Unity's
        /// Windows Build Support (Mono). The window settings are shared ones, put back by build.sh.
        /// </summary>
        public static void Windows()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            {
                Fail("Windows Build Support isn't installed in Unity yet (Unity Hub → Installs → Add modules).");
                return;
            }
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            // Smaller EXE (exam: at most 100 MB): unused engine code stripped, DirectX 11 only (no DirectX 12 files).
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.Standalone, ManagedStrippingLevel.Medium);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });
            ReimportArt(); // so ArtImportSettings' Windows compression is applied to every picture
            try { Build(BuildTarget.StandaloneWindows64, WindowsExe); }
            finally { BackToMac(); }
        }

        /// <summary>Xcode project for the iOS Simulator (Apple silicon Macs).</summary>
        public static void IosSimulator() => BuildIos(true, IosSimulatorFolder);

        /// <summary>
        /// Xcode project for a real iPhone. If LINES_APPLE_TEAM is set (the team ID of your free Apple
        /// account, from Xcode), Xcode signs it automatically with that team.
        /// </summary>
        public static void IosDevice() => BuildIos(false, IosDeviceFolder);

        /// <summary>An APK to install on the Android Emulator or a phone. Needs Unity's Android module (task 29).</summary>
        public static void Android()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Fail("Android Build Support isn't installed in Unity yet (task 29).");
                return;
            }
            try { Build(BuildTarget.Android, AndroidApk); }
            finally { BackToMac(); }
        }

        static void BuildIos(bool simulator, string folder)
        {
            var oldSdk = PlayerSettings.iOS.sdkVersion;
            var oldArch = PlayerSettings.iOS.simulatorSdkArchitecture;
            var team = simulator ? null : Environment.GetEnvironmentVariable("LINES_APPLE_TEAM");
            bool signing = !string.IsNullOrEmpty(team); // signing settings are only touched when a team is given
            var oldTeam = signing ? PlayerSettings.iOS.appleDeveloperTeamID : null;
            bool oldAutoSign = signing && PlayerSettings.iOS.appleEnableAutomaticSigning;
            try
            {
                PlayerSettings.iOS.sdkVersion = simulator ? iOSSdkVersion.SimulatorSDK : iOSSdkVersion.DeviceSDK;
                if (simulator) PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
                if (signing)
                {
                    PlayerSettings.iOS.appleDeveloperTeamID = team;
                    PlayerSettings.iOS.appleEnableAutomaticSigning = true;
                }
                Build(BuildTarget.iOS, folder);
            }
            finally
            {
                PlayerSettings.iOS.sdkVersion = oldSdk;
                PlayerSettings.iOS.simulatorSdkArchitecture = oldArch;
                if (signing)
                {
                    PlayerSettings.iOS.appleDeveloperTeamID = oldTeam;
                    PlayerSettings.iOS.appleEnableAutomaticSigning = oldAutoSign;
                }
                BackToMac();
            }
        }

        /// <summary>LINES_FPS=1 makes a test build with the frame-rate meter on screen (task 35); normal builds have none.</summary>
        public const string FpsDefine = "LINES_FPS";

        /// <summary>The shared EhuOS desktop (from main). Our builds start on it, with Lines as its game.</summary>
        public const string SharedMenuScenePath = "Assets/Core/Scenes/GC26_Menu.unity";
        /// <summary>LINES_ALONE=1 builds Lines alone, without the EhuOS desktop (e.g. to measure the game by itself).</summary>
        public const string AloneVariable = "LINES_ALONE";

        /// <summary>
        /// The scenes of a build: the EhuOS desktop first, then our game (exam: Lobby must lead somewhere, and EhuOS's
        /// Shut down asks "Are you sure?"). Sync writes the desktop's list of games; build.sh puts that file back after.
        /// Without the desktop (or with LINES_ALONE=1) only our game, as before.
        /// </summary>
        static string[] BuildScenes()
        {
            bool alone = Environment.GetEnvironmentVariable(AloneVariable) == "1";
            if (alone || !System.IO.File.Exists(SharedMenuScenePath))
            {
                Debug.Log("Lines: building the game alone");
                return new[] { ProjectSetup.MainScenePath };
            }
            if (!EditorApplication.ExecuteMenuItem("GC26/Sync Microgames"))
                Fail("Lines: GC26 → Sync Microgames is missing, so the EhuOS desktop wouldn't list the game.");
            Debug.Log("Lines: building the EhuOS desktop with Lines in it");
            return new[] { SharedMenuScenePath, ProjectSetup.MainScenePath };
        }

        static void Build(BuildTarget target, string path)
        {
            PhoneAppSettings.Apply();
            var scenes = BuildScenes();
            bool fps = Environment.GetEnvironmentVariable(FpsDefine) == "1";
            if (fps) Debug.Log("Lines: test build with the frame-rate meter");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = target,
                options = BuildOptions.None,
                extraScriptingDefines = fps ? new[] { FpsDefine } : null,
            });
            if (report.summary.result != BuildResult.Succeeded)
                Fail($"Lines: {target} build failed ({report.summary.totalErrors} errors).");
            else
                Debug.Log($"Lines: {target} build finished: {path}");
        }

        static void ReimportArt()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtImportSettings.Folder.TrimEnd('/') }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
        }

        static void BackToMac()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneOSX)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX);
        }

        static void Fail(string message)
        {
            Debug.LogError(message);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
