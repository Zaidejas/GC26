using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace GC26.Minesweeper
{
    // Full HD portrait screenshots: Manosweeper.exe -minesweeperShots <folder>
    // Renders the UI into a 1080×1920 image (whatever the window size), plays a short scripted game,
    // saves 1_menu.png, 2_game_beginner.png, 3_game_expert.png, then quits. Saved data is left as it was.
    public partial class MinesweeperGame
    {
        const int ShotWidth = 1080, ShotHeight = 1920;

        static string ShotsFolder()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-minesweeperShots") return args[i + 1];
            return null;
        }

        IEnumerator FullHdShots(string folder)
        {
            Directory.CreateDirectory(folder);
            Application.runInBackground = true;          // keep recording if the window loses focus
            int hintBefore = PlayerPrefs.GetInt(ZoomHintKey, 0);
            PlayerPrefs.SetInt(ZoomHintKey, 1);          // no zoom hint pop-up in the shots
            tutorialSeen = true;                           // and no tutorial bubble
            yield return new WaitForSecondsRealtime(1f);

            yield return CaptureFullHd(Path.Combine(folder, "1_menu.png"));

            // Beginner, partly played: the first tap, a few safe cells and a yellow flag.
            StartGame(MinesweeperDifficulty.Beginner);
            yield return null;
            OnTap(4, 4);
            for (int i = 0; i < 3; i++) DebugNextSafeCell();
            MinesweeperCellView flag = FindObviousRedFlag();
            if (flag != null) OnSecondaryClick(flag.X, flag.Y);
            elapsed = 23f;
            yield return CaptureFullHd(Path.Combine(folder, "2_game_beginner.png"));

            // Expert, partly played.
            StartGame(MinesweeperDifficulty.Expert);
            yield return null;
            OnTap(board.Width / 2, board.Height / 2);
            for (int i = 0; i < 25; i++) DebugNextSafeCell();
            for (int i = 0; i < 4; i++)
            {
                MinesweeperCellView f = FindObviousRedFlag();
                if (f != null) OnSecondaryClick(f.X, f.Y);
            }
            elapsed = 87f;
            yield return CaptureFullHd(Path.Combine(folder, "3_game_expert.png"));

            // Losing, three times, each with a different line from loss_lines.txt (4_lose_1.png …).
            for (int k = 0; k < 3 && k < lossLines.Length; k++)
            {
                StartGame(MinesweeperDifficulty.Beginner);
                yield return null;
                OnTap(4, 4);
                for (int i = 0; i < 2; i++) DebugNextSafeCell();
                DebugLoseNow();
                endLine.text = lossLines[(lossLines.Length - 1 - k * 2 + lossLines.Length * 3) % lossLines.Length];
                endLine.gameObject.SetActive(true);
                elapsed = 14f + 9f * k;
                yield return CaptureFullHd(Path.Combine(folder, $"4_lose_{k + 1}.png"));
            }

            if (hintBefore == 1) PlayerPrefs.SetInt(ZoomHintKey, 1); else PlayerPrefs.DeleteKey(ZoomHintKey);
            PlayerPrefs.Save();
            QuitApp();
        }

        // ---- Demo for the gameplay video: Manosweeper.exe -minesweeperDemo
        // The game plays itself in a tall window (756×1344 = 0.7 × Full HD) so OBS can record it:
        // about 1.5 s of the level screen, then a Beginner round played with a visible "finger"
        // (taps, yellow flags) until it's won, then the end panel. Quits a few seconds later.
        // Saved data (best time, hints) is put back afterwards.

        static bool DemoMode() => Array.IndexOf(Environment.GetCommandLineArgs(), "-minesweeperDemo") >= 0;

        RectTransform demoFinger;

        IEnumerator Demo()
        {
            Screen.SetResolution(756, 1344, FullScreenMode.Windowed);
            string bestKey = BestKey(MinesweeperDifficulty.Beginner);
            int bestBefore = PlayerPrefs.GetInt(bestKey, -1), hintBefore = PlayerPrefs.GetInt(ZoomHintKey, 0);
            tutorialSeen = true;
            flagTapHintShown = true;
            BuildDemoFinger();
            yield return new WaitForSecondsRealtime(4f);         // recording starts during this wait
            yield return DemoRound(3.0f, 3f);

            if (bestBefore >= 0) PlayerPrefs.SetInt(bestKey, bestBefore); else PlayerPrefs.DeleteKey(bestKey);
            if (hintBefore == 1) PlayerPrefs.SetInt(ZoomHintKey, 1); else PlayerPrefs.DeleteKey(ZoomHintKey);
            PlayerPrefs.Save();
            QuitApp();
        }

        // The demo: the menu, Play, Beginner, taps and yellow flags for "playSeconds", the win, then a new game
        // that hits a red flag (the loss panel and its line), then Lobby and its "Are you sure?" dialog, shown
        // for "endSeconds". About 13.5 seconds in all.
        IEnumerator DemoRound(float playSeconds, float endSeconds)
        {
            yield return Wait(1.0f);                             // the menu
            yield return DemoTapAt(playButton, ShowLevels);                 // Play, then the level
            yield return Wait(0.4f);
            yield return DemoTapAt((RectTransform)levelLabels[0].transform.parent, () => StartGame(MinesweeperDifficulty.Beginner));
            yield return Wait(0.4f);

            yield return DemoTapCell(4, 4);                      // first tap: always safe, opens an area
            float end = Time.unscaledTime + playSeconds;
            int step = 0;
            while (!IsOver && Time.unscaledTime < end)
            {
                MinesweeperCellView flag = (++step % 3 == 0) ? FindObviousRedFlag() : null;
                if (flag != null) yield return DemoTapCell(flag.X, flag.Y, longPress: true);
                else
                {
                    Vector2Int? safe = DemoNextSafeCell();
                    if (safe == null) break;
                    yield return DemoTapCell(safe.Value.x, safe.Value.y);
                }
            }
            if (!IsOver) DebugWinNow();                          // finish the round in time for the video
            yield return Wait(1.4f);                             // "You won!"

            yield return DemoTapAt(EndPanelButton("NewGame"), NewRound);    // a new game, lost this time
            yield return Wait(0.3f);
            yield return DemoTapCell(4, 4);
            yield return DemoTapSafe();
            Vector2Int? mine = DemoRedFlagNextToOpened();
            if (mine != null) yield return DemoTapCell(mine.Value.x, mine.Value.y);
            yield return Wait(1.8f);                             // "You hit a red flag!" and its line

            yield return DemoTapAt(EndPanelButton("Lobby"), RequestLobby);  // leaving asks first
            demoFinger.gameObject.SetActive(false);
            yield return Wait(endSeconds);
        }

        RectTransform EndPanelButton(string name)
        {
            foreach (var b in endPanel.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                if (b.name == name) return (RectTransform)b.transform;
            throw new InvalidOperationException($"end panel button {name} not found");
        }

        // A hidden red flag next to the opened area: the cell a careless player would tap.
        Vector2Int? DemoRedFlagNextToOpened()
        {
            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++)
                {
                    MinesweeperCell c = board.GetCell(x, y);
                    if (!c.IsMine || c.IsFlagged) continue;
                    foreach (var n in board.Neighbours(x, y))
                        if (board.GetCell(n.x, n.y).IsRevealed) return new Vector2Int(x, y);
                }
            return null;
        }

        // ---- Gameplay video: Manosweeper.exe -minesweeperVideo <folder>
        // The demo round rendered at Full HD portrait (1080×1920), 30 frames a second, exactly 14 seconds of
        // real time: frame_00001.png … frame_00420.png. The game runs at its normal speed: each frame is copied
        // from the GPU without waiting (AsyncGPUReadback) and turned into a PNG on a background thread.
        // If the game ever draws slower than 30 a second, the last picture is repeated. ffmpeg makes the MP4.
        const int VideoFps = 30, VideoFrames = 14 * VideoFps;

        static string VideoFolder()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-minesweeperVideo") return args[i + 1];
            return null;
        }

        int videoWritten, videoRepeated;

        IEnumerator MakeVideo(string folder)
        {
            Directory.CreateDirectory(folder);
            Application.runInBackground = true;          // keep recording if the window loses focus
            string bestKey = BestKey(MinesweeperDifficulty.Beginner);
            int bestBefore = PlayerPrefs.GetInt(bestKey, -1), hintBefore = PlayerPrefs.GetInt(ZoomHintKey, 0);
            tutorialSeen = true;
            flagTapHintShown = true;
            BuildDemoFinger();
            yield return new WaitForSecondsRealtime(1f);
            StartCapture(ShotWidth, ShotHeight);
            yield return null; yield return null;

            videoWritten = videoRepeated = 0;
            StartCoroutine(DemoRound(3.0f, 10f));               // the Lobby dialog stays until the video ends
            yield return VideoGrabFrames(folder);
            while (System.Threading.Volatile.Read(ref videoWritten) < VideoFrames) yield return null;

            StopGifCapture();
            Debug.Log($"[{Id}] video frames written: {videoWritten} ({VideoFps} fps, {videoRepeated} repeated) in {folder}");
            if (bestBefore >= 0) PlayerPrefs.SetInt(bestKey, bestBefore); else PlayerPrefs.DeleteKey(bestKey);
            if (hintBefore == 1) PlayerPrefs.SetInt(ZoomHintKey, 1); else PlayerPrefs.DeleteKey(ZoomHintKey);
            PlayerPrefs.Save();
            QuitApp();
        }

        // Every drawn frame: how many video frames are due by now (usually 0 or 1 at 60 fps); one GPU copy
        // serves them all.
        IEnumerator VideoGrabFrames(string folder)
        {
            float start = Time.unscaledTime;
            int requested = 0;
            while (requested < VideoFrames)
            {
                yield return new WaitForEndOfFrame();
                int due = Mathf.Min(VideoFrames, Mathf.FloorToInt((Time.unscaledTime - start) * VideoFps) + 1);
                if (due <= requested) continue;
                int first = requested + 1, count = due - requested;
                requested = due;
                if (count > 1) videoRepeated += count - 1;
                UnityEngine.Rendering.AsyncGPUReadback.Request(gifTexture, 0, TextureFormat.RGBA32, req =>
                {
                    if (req.hasError) { Debug.LogError($"[{Id}] video frame {first} could not be read"); return; }
                    byte[] pixels = req.GetData<byte>().ToArray();
                    System.Threading.Tasks.Task.Run(() =>
                    {
                        byte[] png = ImageConversion.EncodeArrayToPNG(pixels,
                            UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB, ShotWidth, ShotHeight);
                        for (int n = first; n < first + count; n++)
                            File.WriteAllBytes(Path.Combine(folder, $"frame_{n:00000}.png"), png);
                        System.Threading.Interlocked.Add(ref videoWritten, count);
                    });
                });
            }
        }

        // A safe hidden cell next to the opened area (what a player would open next).
        Vector2Int? DemoNextSafeCell()
        {
            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++)
                {
                    MinesweeperCell c = board.GetCell(x, y);
                    if (c.IsMine || c.IsRevealed || c.IsFlagged) continue;
                    foreach (var n in board.Neighbours(x, y))
                        if (board.GetCell(n.x, n.y).IsRevealed) return new Vector2Int(x, y);
                }
            return null;
        }

        IEnumerator DemoTapCell(int x, int y, bool longPress = false)
        {
            yield return DemoTapAt(cells[x, y].Rect, () =>
            {
                if (longPress) OnLongPress(x, y); else OnTap(x, y);
            }, longPress);
        }

        float demoSpeed = 1f;                    // >1 = quicker taps (the win clip)

        // The finger glides to "target", presses (a long press holds longer), and "action" happens.
        // Works in world space, so it's right whether the canvas draws to the window or to a capture texture.
        IEnumerator DemoTapAt(RectTransform target, Action action, bool longPress = false)
        {
            Vector3 to = target.TransformPoint(target.rect.center);
            var root = (RectTransform)demoFinger.parent;
            Vector3 from = demoFinger.gameObject.activeSelf ? demoFinger.position
                         : to + root.TransformVector(new Vector3(120f, -260f, 0f));
            demoFinger.gameObject.SetActive(true);
            float glide = 0.22f / demoSpeed;
            for (float t = 0; t < glide; t += Time.unscaledDeltaTime)
            {
                demoFinger.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / glide));
                yield return null;
            }
            demoFinger.position = to;
            float hold = longPress ? longPressSeconds : 0.08f;
            if (longPress && target.GetComponent<MinesweeperCellView>() is MinesweeperCellView cell) SetPressedCell(cell);
            for (float t = 0; t < hold; t += Time.unscaledDeltaTime)
            {
                float s = Mathf.Lerp(1f, 0.75f, Mathf.Clamp01(t / 0.08f));
                demoFinger.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            SetPressedCell(null);
            action();
            demoFinger.localScale = Vector3.one;
            yield return Wait(0.18f / demoSpeed);
        }

        // ---- GIF clips: Manosweeper.exe -minesweeperGifs <folder>
        // Four short looping clips (540×960, 10 frames a second), each played by itself with a visible finger:
        //   tutorial.gif, gameplay_yellow_flag.gif, lose.gif, win.gif
        // Frames come straight from the game (the canvas draws into a texture), MinesweeperGifEncoder writes them.

        const int GifWidth = 540, GifHeight = 960;
        const float GifFrameSeconds = 0.1f;

        static string GifsFolder()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-minesweeperGifs") return args[i + 1];
            return null;
        }

        Camera gifCamera;
        RenderTexture gifTexture;
        readonly System.Collections.Generic.List<byte[]> gifFrames = new System.Collections.Generic.List<byte[]>();
        bool gifRecording;

        IEnumerator MakeGifs(string folder)
        {
            Directory.CreateDirectory(folder);
            Application.runInBackground = true;          // keep recording if the window loses focus
            string bestKey = BestKey(MinesweeperDifficulty.Beginner);
            int bestBefore = PlayerPrefs.GetInt(bestKey, -1), hintBefore = PlayerPrefs.GetInt(ZoomHintKey, 0);
            flagTapHintShown = true;
            BuildDemoFinger();
            yield return new WaitForSecondsRealtime(1f);
            StartGifCapture();
            yield return null; yield return null;

            // 1. Tutorial: first tap, the number, marking a red flag, good luck.
            tutorialSeen = false;
            StartGame(MinesweeperDifficulty.Beginner);
            yield return GifRecord(folder, "tutorial.gif", GifTutorial());

            // 2. Playing, with yellow flags: long press, then the Flag button and a tap.
            tutorialSeen = true;
            StartGame(MinesweeperDifficulty.Beginner);
            yield return GifRecord(folder, "gameplay_yellow_flag.gif", GifGameplay());

            // 3. Losing: a few safe cells, then a red flag.
            StartGame(MinesweeperDifficulty.Beginner);
            yield return GifRecord(folder, "lose.gif", GifLose());

            // 4. Winning: quick taps until every safe cell is open.
            StartGame(MinesweeperDifficulty.Beginner);
            demoSpeed = 2f;
            yield return GifRecord(folder, "win.gif", GifWin());
            demoSpeed = 1f;

            StopGifCapture();
            if (bestBefore >= 0) PlayerPrefs.SetInt(bestKey, bestBefore); else PlayerPrefs.DeleteKey(bestKey);
            if (hintBefore == 1) PlayerPrefs.SetInt(ZoomHintKey, 1); else PlayerPrefs.DeleteKey(ZoomHintKey);
            PlayerPrefs.Save();
            QuitApp();
        }

        IEnumerator GifTutorial()
        {
            yield return Wait(1.6f);                              // "Tap any cell to start…"
            yield return DemoTapCell(2, 7);                       // low on the board, clear of the bubble
            yield return Wait(2.2f);                              // "This cell has N red flags around it…"
            yield return DemoTapAt((RectTransform)tutorialOkButton.transform, OnTutorialButton);
            yield return Wait(2.4f);                              // "…must hide a red flag. Long press it…"
            if (tutorialStep == 3 && tutorialTarget != null)
                yield return DemoTapCell(tutorialTarget.X, tutorialTarget.Y, longPress: true);
            yield return Wait(1.8f);                              // "Avoid the red flags! Good luck!"
            if (tutorialStep == 4) yield return DemoTapAt((RectTransform)tutorialOkButton.transform, OnTutorialButton);
            demoFinger.gameObject.SetActive(false);
            yield return Wait(0.8f);
        }

        IEnumerator GifGameplay()
        {
            yield return Wait(0.6f);
            yield return DemoTapCell(4, 4);
            for (int i = 0; i < 2; i++) yield return DemoTapSafe();
            MinesweeperCellView f = FindObviousRedFlag();
            if (f != null) { yield return DemoTapCell(f.X, f.Y, longPress: true); yield return Wait(0.5f); }
            for (int i = 0; i < 2; i++) yield return DemoTapSafe();
            // Flag mode: the Flag button, then a tap puts the flag.
            f = FindObviousRedFlag();
            if (f != null)
            {
                yield return DemoTapAt(flagOutline.GetComponent<RectTransform>(), () => SetFlagMode(true));
                yield return DemoTapCell(f.X, f.Y);
                yield return Wait(0.4f);
                yield return DemoTapAt(revealOutline.GetComponent<RectTransform>(), () => SetFlagMode(false));
            }
            for (int i = 0; i < 2; i++) yield return DemoTapSafe();
            demoFinger.gameObject.SetActive(false);
            yield return Wait(1f);
        }

        IEnumerator GifLose()
        {
            yield return Wait(0.6f);
            yield return DemoTapCell(4, 4);
            for (int i = 0; i < 2; i++) yield return DemoTapSafe();
            Vector2Int? mine = DemoRedFlagNextToOpened();

            if (mine != null) yield return DemoTapCell(mine.Value.x, mine.Value.y);
            demoFinger.gameObject.SetActive(false);
            yield return Wait(2.8f);                              // the loss panel and its line
        }

        IEnumerator GifWin()
        {
            yield return Wait(0.5f);
            yield return DemoTapCell(4, 4);
            for (int step = 0; step < 60 && !IsOver; step++)
            {
                MinesweeperCellView f = FindObviousRedFlag();
                if (f != null && step % 4 == 3) { yield return DemoTapCell(f.X, f.Y, longPress: true); continue; }
                Vector2Int? safe = DemoNextSafeCell() ?? AnySafeCell();
                if (safe == null) break;
                yield return DemoTapCell(safe.Value.x, safe.Value.y);
            }
            if (!IsOver) DebugWinNow();
            demoFinger.gameObject.SetActive(false);
            yield return Wait(2.8f);                              // "You won!"
        }

        IEnumerator DemoTapSafe()
        {
            Vector2Int? safe = DemoNextSafeCell();
            if (safe != null) yield return DemoTapCell(safe.Value.x, safe.Value.y);
        }

        Vector2Int? AnySafeCell()
        {
            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++)
                {
                    MinesweeperCell c = board.GetCell(x, y);
                    if (!c.IsMine && !c.IsRevealed && !c.IsFlagged) return new Vector2Int(x, y);
                }
            return null;
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }

        // Records "scene" frame by frame, then writes the GIF.
        IEnumerator GifRecord(string folder, string file, IEnumerator scene)
        {
            yield return null; yield return null;                 // the new board is laid out
            gifFrames.Clear();
            gifRecording = true;
            StartCoroutine(GifGrabFrames());
            yield return scene;
            gifRecording = false;
            yield return null;
            MinesweeperGifEncoder.Write(Path.Combine(folder, file), GifWidth, GifHeight, gifFrames, Mathf.RoundToInt(GifFrameSeconds * 100f));
            Debug.Log($"[{Id}] wrote {file}: {gifFrames.Count} frames");
            gifFrames.Clear();
        }

        IEnumerator GifGrabFrames()
        {
            var tex = new Texture2D(GifWidth, GifHeight, TextureFormat.RGBA32, false);
            float next = Time.unscaledTime;
            while (gifRecording)
            {
                yield return new WaitForEndOfFrame();
                if (Time.unscaledTime < next) continue;
                next += GifFrameSeconds;
                RenderTexture.active = gifTexture;
                tex.ReadPixels(new Rect(0, 0, GifWidth, GifHeight), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                gifFrames.Add(tex.GetRawTextureData());
            }
            Destroy(tex);
        }

        // The canvas draws into a 540×960 texture for the whole recording (not into the window).
        void StartGifCapture() => StartCapture(GifWidth, GifHeight);

        // The canvas draws into a texture of this size (GIFs: 540×960, video: 1080×1920).
        void StartCapture(int width, int height)
        {
            gifTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var camGo = new GameObject("GifCaptureCamera");
            gifCamera = camGo.AddComponent<Camera>();
            gifCamera.clearFlags = CameraClearFlags.SolidColor;
            gifCamera.backgroundColor = OuterColor;
            gifCamera.orthographic = true;
            gifCamera.targetTexture = gifTexture;
            gifCamera.cullingMask = ~0;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = gifCamera;
            canvas.planeDistance = 1f;
        }

        void StopGifCapture()
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = null;
            gifCamera.targetTexture = null;
            Destroy(gifCamera.gameObject);
            gifTexture.Release();
            Destroy(gifTexture);
        }

        void BuildDemoFinger()
        {
            var app = (RectTransform)gameScreen.transform.parent;
            demoFinger = NewRect("DemoFinger", app);
            demoFinger.anchorMin = demoFinger.anchorMax = new Vector2(0.5f, 0.5f);
            demoFinger.sizeDelta = new Vector2(110, 110);
            var img = AddImage(demoFinger, new Color(1f, 1f, 1f, 0.7f), sprites.Dot);
            img.raycastTarget = false;
            demoFinger.gameObject.AddComponent<UnityEngine.UI.Shadow>().effectDistance = new Vector2(4, -4);
            demoFinger.SetAsLastSibling();
            demoFinger.gameObject.SetActive(false);
        }

        // Draws the UI with a camera into a 1080×1920 texture and saves it as PNG. The canvas switches to
        // "Screen Space – Camera" for that moment, so it lays itself out for 1080×1920, then goes back.
        IEnumerator CaptureFullHd(string path)
        {
            var rt = new RenderTexture(ShotWidth, ShotHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var camGo = new GameObject("FullHdCaptureCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = OuterColor;
            cam.orthographic = true;
            cam.targetTexture = rt;
            cam.cullingMask = ~0;

            RenderMode oldMode = canvas.renderMode;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            yield return null; yield return null; yield return null;   // let the layout and the board settle
            UpdateHud();
            Canvas.ForceUpdateCanvases();
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(ShotWidth, ShotHeight, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, ShotWidth, ShotHeight), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());

            Destroy(tex);
            canvas.renderMode = oldMode;
            canvas.worldCamera = null;
            cam.targetTexture = null;
            Destroy(camGo);
            rt.Release();
            Destroy(rt);
            yield return null; yield return null;              // back to the window's layout
        }
    }
}
