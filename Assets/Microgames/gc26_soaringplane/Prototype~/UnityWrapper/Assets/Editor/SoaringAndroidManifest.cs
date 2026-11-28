#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;

namespace GC26.SoaringPlane.Editor
{
    /// <summary>
    /// Unity writes android:hardwareAccelerated="false" on its activity. The game is drawn by a WebView canvas,
    /// which then falls back to slow software drawing, so the generated Gradle project is switched to the GPU.
    /// </summary>
    public sealed class SoaringAndroidManifest : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            foreach (var dir in new[] { path, Path.Combine(path, "..", "launcher") })
            {
                string manifest = Path.Combine(dir, "src", "main", "AndroidManifest.xml");
                if (!File.Exists(manifest)) continue;
                string xml = File.ReadAllText(manifest);
                string fixedXml = xml.Replace("android:hardwareAccelerated=\"false\"", "android:hardwareAccelerated=\"true\"")
                    // our activity catches every kind of Back press and asks the game before quitting
                    .Replace("android:name=\"com.unity3d.player.UnityPlayerGameActivity\"", "android:name=\"com.gc26.soaringplane.SoaringActivity\"");
                if (fixedXml != xml) { File.WriteAllText(manifest, fixedXml); UnityEngine.Debug.Log("Soaring Plane: manifest patched (GPU drawing, SoaringActivity) in " + manifest); }
            }
        }
    }
}
#endif
