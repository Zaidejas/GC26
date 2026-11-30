using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace GC26.Minesweeper
{
    // Full HD portrait screenshots: RedFlags.exe -minesweeperShots <folder>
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

            if (hintBefore == 1) PlayerPrefs.SetInt(ZoomHintKey, 1); else PlayerPrefs.DeleteKey(ZoomHintKey);
            PlayerPrefs.Save();
            Application.Quit();
        }

        // ---- Demo for the gameplay video: RedFlags.exe -minesweeperDemo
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

            yield return new WaitForSecondsRealtime(1.3f);       // the level screen in the video
            yield return DemoTapAt((RectTransform)levelLabels[0].transform.parent, () => StartGame(MinesweeperDifficulty.Beginner));
            yield return new WaitForSecondsRealtime(0.5f);

            yield return DemoTapCell(4, 4);                      // first tap: always safe, opens an area
            float end = Time.unscaledTime + 6.2f;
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
            demoFinger.gameObject.SetActive(false);
            yield return new WaitForSecondsRealtime(4f);

            if (bestBefore >= 0) PlayerPrefs.SetInt(bestKey, bestBefore); else PlayerPrefs.DeleteKey(bestKey);
            if (hintBefore == 1) PlayerPrefs.SetInt(ZoomHintKey, 1); else PlayerPrefs.DeleteKey(ZoomHintKey);
            PlayerPrefs.Save();
            Application.Quit();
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

        // The finger glides to "target", presses (a long press holds longer), and "action" happens.
        IEnumerator DemoTapAt(RectTransform target, Action action, bool longPress = false)
        {
            var root = (RectTransform)demoFinger.parent;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, target.TransformPoint(target.rect.center));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 to);
            Vector2 from = demoFinger.gameObject.activeSelf ? demoFinger.anchoredPosition : to + new Vector2(120f, -260f);
            demoFinger.gameObject.SetActive(true);
            for (float t = 0; t < 0.22f; t += Time.unscaledDeltaTime)
            {
                demoFinger.anchoredPosition = Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / 0.22f));
                yield return null;
            }
            demoFinger.anchoredPosition = to;
            float hold = longPress ? longPressSeconds : 0.08f;
            for (float t = 0; t < hold; t += Time.unscaledDeltaTime)
            {
                float s = Mathf.Lerp(1f, 0.75f, Mathf.Clamp01(t / 0.08f));
                demoFinger.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            action();
            demoFinger.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(0.18f);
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
