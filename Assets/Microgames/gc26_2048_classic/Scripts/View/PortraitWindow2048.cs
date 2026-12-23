using UnityEngine;

namespace GC26._2048Classic
{
    /// <summary>
    /// The standalone Windows build (ColoursPlayerBuild2048 sets GC26_2048_PORTRAIT_WINDOW) opens as a phone-shaped
    /// window: 9:16, 85% of the monitor height. Set at every launch, because Windows remembers the last window size.
    /// </summary>
    static class PortraitWindow2048
    {
#if GC26_2048_PORTRAIT_WINDOW && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply()
        {
            int height = Mathf.RoundToInt(Display.main.systemHeight * 0.85f);
            Screen.SetResolution(Mathf.RoundToInt(height * 9f / 16f), height, FullScreenMode.Windowed);
        }
#endif
    }
}
