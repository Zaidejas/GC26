using UnityEngine;
using UnityEngine.UIElements;

namespace GC26.Soaringplane
{
    /// <summary>Time spent in our own drawing code, read by the -soaring-perf probe.</summary>
    public static class Probe { public static long game, paint; }

    /// <summary>
    /// Starts the game: loads the baked data and the save, builds the UI Toolkit panel and runs the frame loop.
    /// The 480 × 960 stage is scaled to fit the screen and letterboxed, like the canvas of the HTML version.
    /// </summary>
    [ExecuteAlways]
    public sealed class SoaringBoot : MonoBehaviour
    {
        public static SoaringBoot I { get; private set; }
        public VisualElement Root, Stage; public GameView View; Game game;
        PanelSettings panel; float fpsT; int fpsN; Vector2Int lastScreen;

        /// <summary>The scene holds the SoaringPlane object; this only covers a scene that lacks it.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
#if GC26_MICROGAME
            return;   // in GC26 the shell loads our scene; never start inside its menu
#endif
            if (I) return;
            var go = new GameObject("SoaringPlane"); go.AddComponent<UIDocument>(); go.AddComponent<SoaringBoot>();
        }

        void OnEnable()
        {
            if (!Application.isPlaying) { EditorPreview(); return; }
            if (I && I != this) return;
            I = this;
#if GC26_MICROGAME
            oldFps = Application.targetFrameRate; oldVSync = QualitySettings.vSyncCount; oldSleep = Screen.sleepTimeout;   // put back in OnDisable (GC26 rule 6)
#endif
            Application.targetFrameRate = 60; QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
#if ENABLE_LEGACY_INPUT_MANAGER
            Input.backButtonLeavesApp = false;
#endif
            Save.ReadOnly = false;
            Data.Load(); var save = Save.Load(); L.Use(save.lang);
            Snd.Create(gameObject); Snd.On = save.sound; Snd.MusicVol = save.music / 100f; Snd.FxVol = save.fx / 100f; Snd.Apply();

            panel = Instantiate(Resources.Load<PanelSettings>("gc26_soaringplane/UI/SoaringPanel"));   // made by SoaringBuild.Prepare
            var doc = GetComponent<UIDocument>(); if (!doc) doc = gameObject.AddComponent<UIDocument>();
            doc.panelSettings = panel;
            BuildStage(doc);
            View.RegisterCallback<PointerDownEvent>(e => Press());
            View.RegisterCallback<PointerUpEvent>(e => game.Release());
            Screens.Start(this);
            Fit();
            StartCoroutine(TestShot());
        }

        void BuildStage(UIDocument doc)
        {
            Root = doc.rootVisualElement; Root.Clear(); Root.styleSheets.Add(Resources.Load<StyleSheet>("gc26_soaringplane/UI/Soaring"));
            Root.style.backgroundColor = Color.black;
            Stage = new VisualElement(); Stage.AddToClassList("stage"); Root.Add(Stage);
            game = new Game(); game.Init();
            View = new GameView(); Stage.Add(View);
        }

        // ---------------------------------------------------------------- the Editor's Game view, outside Play mode
        // The menu is built and animated in the Editor too, so the scene shows the game without pressing Play.
        // Nothing is saved and no sound plays here.
#if UNITY_EDITOR
        Vector2 previewSize; double previewLast;

        void EditorPreview()
        {
            var doc = GetComponent<UIDocument>(); if (!doc || !doc.panelSettings) return;
            Save.ReadOnly = true;
            Data.Load(); var save = Save.Load(); L.Use(save.lang);
            BuildStage(doc);
            Screens.Start(this, preview: true);
            previewSize = Vector2.zero; previewLast = UnityEditor.EditorApplication.timeSinceStartup;
            UnityEditor.EditorApplication.update -= EditorTick; UnityEditor.EditorApplication.update += EditorTick;
        }

        void OnDisable()
        {
            if (Application.isPlaying) { RestoreGlobals(); return; }
            UnityEditor.EditorApplication.update -= EditorTick; Root?.Clear(); Root = null;
        }

        void EditorTick()
        {
            if (!this || Root == null || Root.panel == null) return;
            // the panel asset keeps scale 1 here, so the stage itself is scaled to the Game view
            var size = UnityEditor.Handles.GetMainGameViewSize();
            if (size != previewSize && size.x > 0 && size.y > 0)
            {
                previewSize = size; float sc = Mathf.Min(size.x / Data.W, size.y / Data.H);
                Stage.style.transformOrigin = new TransformOrigin(0, 0); Stage.style.scale = new Scale(new Vector3(sc, sc, 1));
                Stage.style.left = (size.x - Data.W * sc) / 2; Stage.style.top = (size.y - Data.H * sc) / 2;
            }
            double now = UnityEditor.EditorApplication.timeSinceStartup; float dt = Mathf.Min((float)(now - previewLast), 1 / 20f); previewLast = now;
            game.Update(dt); if (!Screens.CoversGame) View.Tick(); Screens.Tick(dt);   // no redraw behind a page that hides the sky
            UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
        }
#else
        void EditorPreview() { }
        void OnDisable() { if (Application.isPlaying) RestoreGlobals(); }
#endif

        // ---------------------------------------------------------------- GC26 microgame: Lobby and exit
#if GC26_MICROGAME
        int oldFps, oldVSync, oldSleep;
        /// <summary>Set by SoaringplaneMicrogame.Begin: hands the score back to the GC26 shell.</summary>
        public static System.Action<int> Exit;
        void RestoreGlobals() { if (I != this) return; Application.targetFrameRate = oldFps; QualitySettings.vSyncCount = oldVSync; Screen.sleepTimeout = oldSleep; }
#else
        void RestoreGlobals() { }
#endif

        /// <summary>The Lobby button (GC26) or the quit box's Yes (own app): saves, then leaves.</summary>
        public static void Leave()
        {
            Save.Now?.Persist();
#if GC26_MICROGAME
            var exit = Exit; Exit = null; exit?.Invoke(Save.Now?.best ?? 0);
#elif UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>
        /// Test switches for checking screens without clicking: -soaring-open &lt;screen&gt; [-soaring-unlock] [-soaring-shot &lt;png&gt;].
        /// The save is never written in a test run.
        /// </summary>
        System.Collections.IEnumerator TestShot()
        {
            var args = System.Environment.GetCommandLineArgs(); string Arg(string k) { int i = System.Array.IndexOf(args, k); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
            string open = Arg("-soaring-open"), shot = Arg("-soaring-shot"); if (open == null) yield break;
#if GC26_MICROGAME
            if (GC26.Core.MicrogameRunner.IsRunning) yield break;   // test switches only when the scene runs on its own
#endif
            Save.ReadOnly = true;
            if (System.Array.IndexOf(args, "-soaring-unlock") >= 0) Screens.TestUnlock();
            var lang = Arg("-soaring-lang"); if (lang != null) Screens.TestLang(lang);
            yield return new WaitForSeconds(2.5f); Screens.TestOpen(open);
            var perf = Arg("-soaring-perf");
            if (perf != null)
            {   // frame-time probe: uncapped, invincible flight, one log line a second
                Application.targetFrameRate = -1; Dbg.god = true;
                for (int sec = 0; sec < int.Parse(perf); sec++)
                {
                    Probe.paint = Probe.game = 0; int n = 0, gc0 = System.GC.CollectionCount(0); float sum = 0, worst = 0, end = Time.realtimeSinceStartup + 1;
                    while (Time.realtimeSinceStartup < end) { yield return null; float d = Time.unscaledDeltaTime * 1000; n++; sum += d; worst = Mathf.Max(worst, d);  }
                    Debug.Log($"PERF {open} avg {sum / n:F2} ms  worst {worst:F1} ms  fps {n}  gc0 {System.GC.CollectionCount(0) - gc0}  mem {System.GC.GetTotalMemory(false) / 1048576} MB  game {Probe.game * 1000.0 / System.Diagnostics.Stopwatch.Frequency / n:F2} ms  paint {Probe.paint * 1000.0 / System.Diagnostics.Stopwatch.Frequency / n:F2} ms");
                }
                Application.Quit(); yield break;
            }
            yield return new WaitForSeconds(2.5f);
            if (shot != null)
            {
                yield return new WaitForEndOfFrame();
                var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); tex.Apply();
                System.IO.File.WriteAllBytes(shot, tex.EncodeToPNG()); Application.Quit();
            }
        }

        /// <summary>A tap or a held key on the flight view.</summary>
        void Press()
        {
            if (game.state == State.Ready || game.state == State.Playing) game.Flap();
        }

        void Fit()
        {
            lastScreen = new Vector2Int(Screen.width, Screen.height);
            float s = Mathf.Min(Screen.width / Data.W, Screen.height / Data.H);
            panel.scale = s;
            // the panel's units are now canvas units; centre the stage in what is left
            float w = Screen.width / s, h = Screen.height / s;
            Stage.style.left = (w - Data.W) / 2; Stage.style.top = (h - Data.H) / 2;
        }

        void Update()
        {
            if (!Application.isPlaying || I != this) return;
            if (Screen.width != lastScreen.x || Screen.height != lastScreen.y) Fit();
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1 / 20f);
            if (game.state == State.Ready || game.state == State.Playing)
            {
                if (KeyDown(0) || KeyDown(1) || KeyDown(2)) Press();
                if (KeyUp(0) || KeyUp(1) || KeyUp(2)) game.Release();
            }
            if (KeyDown(3)) Screens.Back();   // Esc, and Android Back
            if (!Screens.Paused) game.Update(dt); if (!Screens.CoversGame) View.Tick(); Screens.Tick(dt);   // no redraw behind a page that hides the sky
            fpsN++; fpsT += Time.unscaledDeltaTime; if (fpsT >= .5f) { View.FpsNow = Mathf.RoundToInt(fpsN / fpsT); fpsN = 0; fpsT = 0; }
        }

        // keys 0-2 flap (Space, Up, W), 3 is Esc / Back; GC26 has only the Input System, the own app only the old Input Manager
#if ENABLE_LEGACY_INPUT_MANAGER
        static readonly KeyCode[] Keys = { KeyCode.Space, KeyCode.UpArrow, KeyCode.W, KeyCode.Escape };
        static bool KeyDown(int k) => Input.GetKeyDown(Keys[k]);
        static bool KeyUp(int k) => Input.GetKeyUp(Keys[k]);
#else
        static UnityEngine.InputSystem.Controls.KeyControl Key(int k) { var kb = UnityEngine.InputSystem.Keyboard.current; return kb == null ? null : k switch { 0 => kb.spaceKey, 1 => kb.upArrowKey, 2 => kb.wKey, _ => kb.escapeKey }; }
        static bool KeyDown(int k) => Key(k)?.wasPressedThisFrame == true;
        static bool KeyUp(int k) => Key(k)?.wasReleasedThisFrame == true;
#endif

        /// <summary>Android back (key, gesture or predictive back), sent by SoaringActivity.java.</summary>
        public void OnAndroidBack() => Screens.Back();

        void OnApplicationPause(bool paused) { if (paused) Save.Now?.Persist(); }
        void OnApplicationQuit() => Save.Now?.Persist();
    }
}
