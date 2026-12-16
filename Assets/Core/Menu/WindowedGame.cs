using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace GC26.Core.Menu
{
    /// <summary>
    /// A game scene shown inside a desktop window instead of the whole screen.
    /// - Adapt: the game's cameras draw into the window rectangle (Camera.rect), and its screen-space canvases
    ///   are moved onto the game camera, so taps, clicks and ScreenToWorldPoint keep working without remapping.
    ///   The game's EventSystem and AudioListener are switched off: the shell's ones serve every window.
    /// - Freeze / Unfreeze: a window out of focus stops completely (scripts, rendering, physics, sound) and keeps
    ///   its own Time.timeScale, so two games never fight over the screen, the clock or the colliders.
    /// </summary>
    public class WindowedGame
    {
        const float RescanEvery = 0.25f;

        public readonly MicrogameManifest game;
        public readonly GameWindow window;
        public Scene scene;
        public bool Loaded => scene.IsValid() && scene.isLoaded;
        public bool Frozen { get; private set; }
        public bool closeRequested;
        /// <summary>Runs over the whole screen instead of a window (see <see cref="NeedsFullscreen"/>).</summary>
        public bool fullscreen;

        /// <summary>
        /// True when the game cannot live in a window: its display mode is "fullscreen" (see DisplaySettings),
        /// or it draws with OnGUI (IMGUI) or UI Toolkit, which always cover the whole screen whatever the camera does.
        /// </summary>
        public static bool NeedsFullscreen(string mode, Scene scene, out string reason)
        {
            reason = null;
            if (mode == DisplaySettings.Fullscreen)
            {
                reason = "display mode is fullscreen";
                return true;
            }
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!mb) continue;
                var type = mb.GetType();
                if (type.FullName == "UnityEngine.UIElements.UIDocument") { reason = "draws with UI Toolkit"; return true; }
                if (type.Namespace != null && type.Namespace.StartsWith("UnityEngine")) continue;
                for (var t = type; t != null && t != typeof(MonoBehaviour); t = t.BaseType)
                    if (t.GetMethod("OnGUI", any | BindingFlags.DeclaredOnly) != null)
                    {
                        reason = $"draws with OnGUI ({type.Name})";
                        return true;
                    }
            }
            return false;
        }

        float timeScale = 1f, nextScan;
        Camera hostCamera;
        readonly List<Camera> cameras = new List<Camera>();
        readonly List<Canvas> canvases = new List<Canvas>();
        readonly HashSet<Canvas> moved = new HashSet<Canvas>();

        readonly List<(Behaviour c, bool on)> frozenBehaviours = new List<(Behaviour, bool)>();
        readonly List<(Renderer c, bool on)> frozenRenderers = new List<(Renderer, bool)>();
        readonly List<(Collider c, bool on)> frozenColliders = new List<(Collider, bool)>();
        readonly List<(Rigidbody2D c, bool on)> frozenBodies = new List<(Rigidbody2D, bool)>();
        readonly List<AudioSource> pausedAudio = new List<AudioSource>();
        readonly List<ParticleSystem> pausedParticles = new List<ParticleSystem>();

        public WindowedGame(MicrogameManifest game, GameWindow window)
        {
            this.game = game;
            this.window = window;
        }

        /// <summary>Puts the game into the given part of the screen (normalized viewport). Call every frame.</summary>
        public void Adapt(Rect viewport, bool force = false)
        {
            if (!Loaded || Frozen || fullscreen) return;
            if (force || Time.unscaledTime >= nextScan) Scan();

            Camera main = null;
            foreach (var cam in cameras)
            {
                if (!cam || cam.targetTexture || cam == hostCamera) continue;
                cam.rect = viewport;
                if (cam.isActiveAndEnabled && (!main || cam.CompareTag("MainCamera") || cam.depth < main.depth)) main = cam;
            }
            // A game with no camera drawing to the screen (UI only, or a world rendered into a RenderTexture
            // and shown through an overlay canvas) gets a camera of its own for the window, inside its scene,
            // so it unloads with the game. It draws only the game's screen UI.
            if (!main)
            {
                if (!hostCamera)
                {
                    var go = new GameObject("EhuOS Window Camera");
                    SceneManager.MoveGameObjectToScene(go, scene);
                    hostCamera = go.AddComponent<Camera>();
                    hostCamera.clearFlags = CameraClearFlags.SolidColor;
                    hostCamera.backgroundColor = Color.black;
                    // Far from the game world: it sees the canvases bound to it and nothing else.
                    go.transform.position = new Vector3(1e5f, 1e5f, 0f);
                    hostCamera.cullingMask = 0; // canvas layers are added below
                    hostCamera.orthographic = true;
                    hostCamera.nearClipPlane = 0.1f;
                    hostCamera.farClipPlane = 10f;
                    hostCamera.depth = 100;
                }
                main = hostCamera;
            }
            if (hostCamera) hostCamera.rect = viewport;

            foreach (var canvas in canvases)
            {
                if (!canvas || !canvas.isRootCanvas) continue;
                if (canvas.renderMode == RenderMode.ScreenSpaceOverlay || (moved.Contains(canvas) && canvas.worldCamera != main))
                {
                    var order = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? canvas.sortingOrder : canvas.sortingOrder - 30000;
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = main;
                    canvas.planeDistance = main.nearClipPlane + 0.05f;
                    // Screen UI stays above the game world, as it was in overlay mode.
                    canvas.sortingLayerID = SortingLayer.layers[SortingLayer.layers.Length - 1].id;
                    canvas.sortingOrder = Mathf.Clamp(order + 30000, -32768, 32767);
                    moved.Add(canvas);
                }
                // A camera draws a camera-space canvas only when the canvas layer is in its culling mask.
                if (canvas.worldCamera == main) main.cullingMask |= 1 << canvas.gameObject.layer;
            }
        }

        void Scan()
        {
            nextScan = Time.unscaledTime + RescanEvery;
            cameras.Clear();
            canvases.Clear();
            foreach (var root in scene.GetRootGameObjects())
            {
                cameras.AddRange(root.GetComponentsInChildren<Camera>(true));
                canvases.AddRange(root.GetComponentsInChildren<Canvas>(true));
                foreach (var es in root.GetComponentsInChildren<EventSystem>(true)) es.enabled = false;
                foreach (var module in root.GetComponentsInChildren<BaseInputModule>(true)) module.enabled = false;
                foreach (var listener in root.GetComponentsInChildren<AudioListener>(true)) listener.enabled = false;
            }
        }

        public void Freeze()
        {
            if (Frozen || !Loaded) return;
            Frozen = true;
            timeScale = Time.timeScale;

            foreach (var root in scene.GetRootGameObjects())
            foreach (var c in root.GetComponentsInChildren<Component>(true))
            {
                switch (c)
                {
                    case AudioSource a:
                        if (a.isPlaying) { a.Pause(); pausedAudio.Add(a); }
                        break;
                    case EventSystem _:
                    case BaseInputModule _:
                    case AudioListener _:
                        break; // stay off while hosted
                    case Behaviour b:
                        frozenBehaviours.Add((b, b.enabled));
                        b.enabled = false;
                        break;
                    case Renderer r:
                        frozenRenderers.Add((r, r.enabled));
                        r.enabled = false;
                        break;
                    case Collider col:
                        frozenColliders.Add((col, col.enabled));
                        col.enabled = false;
                        break;
                    case Rigidbody2D body:
                        frozenBodies.Add((body, body.simulated));
                        body.simulated = false;
                        break;
                }
                if (c is ParticleSystem ps && ps.isPlaying) { ps.Pause(true); pausedParticles.Add(ps); }
            }
        }

        public void Unfreeze()
        {
            if (!Frozen) return;
            Frozen = false;

            foreach (var (c, on) in frozenBodies) if (c) c.simulated = on;
            foreach (var (c, on) in frozenColliders) if (c) c.enabled = on;
            foreach (var (c, on) in frozenRenderers) if (c) c.enabled = on;
            foreach (var (c, on) in frozenBehaviours) if (c) c.enabled = on;
            foreach (var a in pausedAudio) if (a) a.UnPause();
            foreach (var ps in pausedParticles) if (ps) ps.Play(true);
            frozenBodies.Clear();
            frozenColliders.Clear();
            frozenRenderers.Clear();
            frozenBehaviours.Clear();
            pausedAudio.Clear();
            pausedParticles.Clear();

            Time.timeScale = timeScale;
            if (Loaded) SceneManager.SetActiveScene(scene); // new objects of the game go into its own scene
            nextScan = 0f;
        }
    }
}
