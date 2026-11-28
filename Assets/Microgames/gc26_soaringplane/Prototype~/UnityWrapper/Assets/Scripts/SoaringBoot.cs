using System.IO;
using UnityEngine;

namespace GC26.SoaringPlane
{
    /// <summary>
    /// Starts the HTML5 game that ships in StreamingAssets.
    /// Android: a full-screen WebView inside the app (see Plugins/Android/SoaringWebView.java).
    /// Windows: the game opens in its own Microsoft Edge app window (no browser bars), then this
    /// small launcher closes. Saves live in the web storage of that window's profile.
    /// </summary>
    public sealed class SoaringBoot : MonoBehaviour
    {
        const string Page = "soaring-plane.html";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("SoaringBoot");
            DontDestroyOnLoad(go);
            go.AddComponent<SoaringBoot>();
        }

        void Start()
        {
            // The game itself runs in the web view; Unity only has to keep an empty, dark frame alive.
            Application.targetFrameRate = 10;
            QualitySettings.vSyncCount = 0;
            UnityEngine.Rendering.OnDemandRendering.renderFrameInterval = 10;
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var web = new AndroidJavaClass("com.gc26.soaringplane.SoaringWebView"))
                web.CallStatic("open", activity, "file:///android_asset/" + Page + "?app=android");
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
            LaunchWindows();
#else
            Debug.Log("Soaring Plane: open " + Path.Combine(Application.streamingAssetsPath, Page) + " in a browser to play in the Editor.");
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // Fallback for devices where the WebView does not receive the Back key first.
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                using (var web = new AndroidJavaClass("com.gc26.soaringplane.SoaringWebView")) web.CallStatic("back");
        }
#endif

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        static void LaunchWindows()
        {
            string page = Path.Combine(Application.streamingAssetsPath, Page);
            string url = new System.Uri(page).AbsoluteUri + "?app=win";
            string profile = Path.Combine(Application.persistentDataPath, "GameWindow");
            string[] edges =
            {
                Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.ProgramFilesX86), @"Microsoft\Edge\Application\msedge.exe"),
                Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.ProgramFiles), @"Microsoft\Edge\Application\msedge.exe"),
            };
            string edge = System.Array.Find(edges, File.Exists);
            try
            {
                if (edge != null)
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(edge,
                        $"--app=\"{url}\" --window-size=480,920 --user-data-dir=\"{profile}\" --no-first-run --no-default-browser-check --disable-features=Translate")
                    { UseShellExecute = false });
                else
                    Application.OpenURL(url);
            }
            catch (System.Exception e)
            {
                Debug.LogError("Soaring Plane: could not open the game window: " + e.Message);
                Application.OpenURL(url);
            }
            Application.Quit();
        }
#endif
    }
}
