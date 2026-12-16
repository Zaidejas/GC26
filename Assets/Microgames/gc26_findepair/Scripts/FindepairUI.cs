using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GC26.Findepair.FindepairUIKit;

namespace GC26.Findepair
{
    public enum FindepairScreen { Splash, Menu, Game, Settings }

    /// <summary>
    /// Runs the screens of Prefabs/FindepairCanvas.prefab (splash, menu, board + HUD, pause, win, settings,
    /// how to play, debug). The layout lives in the prefab and is edited in Unity; this class only finds its
    /// parts by object name, connects the buttons and switches screens. Renaming an object breaks that link
    /// (the console then says which name is missing).
    /// </summary>
    public class FindepairUI : MonoBehaviour
    {
        FindepairGame _game;
        FindepairArt _art;
        FindepairBoard _board;
        FindepairSave _save;
        FindepairAudio _audio;

        RectTransform _canvas;
        readonly Dictionary<FindepairScreen, GameObject> _screens = new Dictionary<FindepairScreen, GameObject>();
        public FindepairScreen Current { get; private set; }

        TextMeshProUGUI _splashLogo, _menuBest, _moves, _time, _result, _bestLine;
        GameObject _pause, _win, _rules, _confirm, _badge, _leave, _exitAsk, _debug;
        TextMeshProUGUI _fps, _fpsButton;
        float _fpsTimer;
        int _fpsFrames;
        TextMeshProUGUI _leaveQuestion;
        System.Action _leaveYes;
        Image[] _stars;
        RectTransform _confettiLayer;
        readonly List<(Image track, Image knob, RectTransform knobRt, Image frame, Image glow, System.Func<bool> get)> _toggles =
            new List<(Image, Image, RectTransform, Image, Image, System.Func<bool>)>();
        Coroutine _splashRoutine;

        public RectTransform Grid { get; private set; }
        public SparkleBurst Sparkles { get; private set; }
        public bool PauseVisible => _pause != null && _pause.activeSelf;
        public bool WinVisible => _win != null && _win.activeSelf;
        public bool LeaveConfirmVisible => _leave != null && _leave.activeSelf;
        public bool ExitConfirmVisible => _exitAsk != null && _exitAsk.activeSelf;
        public bool DebugVisible => _debug != null && _debug.activeSelf;
        public bool FpsVisible => _fps != null && _fps.gameObject.activeSelf;

        /// <summary>Takes over the canvas from the prefab (already in the scene) and connects it to the game.</summary>
        public void Bind(RectTransform canvas, FindepairGame game, FindepairArt art, FindepairBoard board, FindepairSave save, FindepairAudio audio)
        {
            _game = game; _art = art; _board = board; _save = save; _audio = audio;
            _canvas = canvas;
            foreach (var tag in _canvas.GetComponentsInChildren<FindepairScreenTag>(true))
                _screens[tag.screen] = tag.gameObject;
            foreach (FindepairScreen id in System.Enum.GetValues(typeof(FindepairScreen)))
                if (!_screens.ContainsKey(id)) _screens[id] = Find<RectTransform>(_canvas, id.ToString()).gameObject;

            BindSplash();
            BindMenu();
            BindGame();
            BindSettings();
            _fps = Find<TextMeshProUGUI>(_canvas, "FpsCounter");
            _fps.raycastTarget = false;
            _fps.gameObject.SetActive(false);
            RefreshFpsButton();

            _board.PausedChanged += p => { _pause.SetActive(p); if (!p) _leave.SetActive(false); };
        }

        // ---------- Finding parts by name ----------

        /// <summary>The nearest object called <paramref name="name"/> under <paramref name="root"/> (inactive ones too).</summary>
        static T Find<T>(Transform root, string name, bool required = true) where T : Component
        {
            var queue = new Queue<Transform>();
            queue.Enqueue(root);
            while (queue.Count > 0)
            {
                var t = queue.Dequeue();
                if (t != root && t.name == name && t.TryGetComponent(out T c)) return c;
                foreach (Transform child in t) queue.Enqueue(child);
            }
            if (required) Debug.LogError($"[{FindepairGame.Id}] UI prefab: no '{name}' ({typeof(T).Name}) under '{root.name}'", root);
            return null;
        }

        /// <summary>
        /// The "Lobby" button (RULES.md rule 9: start screen, pause, game over; the label is exactly "Lobby").
        /// A prefab baked before the rule has none: then it is made from <paramref name="from"/> (the old menu
        /// "Exit" is renamed, any other button is copied below itself), so hand edits to the prefab are kept.
        /// </summary>
        static Button LobbyButton(Transform root, string from, System.Action action)
        {
            var b = Find<Button>(root, "Lobby", false);
            if (b == null)
            {
                var source = Find<Button>(root, from);
                if (source == null) return null;
                if (from == "Exit") b = source;
                else
                {
                    b = Instantiate(source, source.transform.parent);
                    b.transform.SetSiblingIndex(source.transform.GetSiblingIndex() + 1);
                    b.onClick = new Button.ButtonClickedEvent();
                }
                b.name = "Lobby";
                var label = b.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label != null) label.text = "Lobby";
            }
            b.onClick.AddListener(() => action());
            // On its own there is no GC26 shell to go back to: Menu / Back do the job, Lobby is hidden.
            b.gameObject.SetActive(GC26.Core.MicrogameRunner.IsRunning);
            return b;
        }

        static GameObject FindObject(Transform root, string name) => Find<Transform>(root, name).gameObject;

        static Button OnClick(Transform root, string name, System.Action action)
        {
            var b = Find<Button>(root, name);
            if (b != null) b.onClick.AddListener(() => action());
            return b;
        }

        // ---------- Switching ----------

        public void Show(FindepairScreen screen)
        {
            Current = screen;
            foreach (var kv in _screens) kv.Value.SetActive(kv.Key == screen);
            if (screen == FindepairScreen.Menu) { _menuBest.text = _save.BestText; _exitAsk.SetActive(false); }
            if (screen == FindepairScreen.Settings) { RefreshToggles(); _rules.SetActive(false); _confirm.SetActive(false); _debug.SetActive(false); }
            if (screen == FindepairScreen.Game) { _pause.SetActive(false); _win.SetActive(false); _leave.SetActive(false); ClearConfetti(); }
            if (screen == FindepairScreen.Splash)
            {
                if (_splashRoutine != null) StopCoroutine(_splashRoutine);
                _splashRoutine = StartCoroutine(Splash());
            }
        }

        public void ShowWin(FindepairResult r, bool isRecord)
        {
            for (int i = 0; i < _stars.Length; i++) _stars[i].color = i < r.Stars ? Acid : Dim;
            for (int i = 0; i < _stars.Length; i++)
                if (_stars[i].transform.childCount > 0) _stars[i].transform.GetChild(0).gameObject.SetActive(i < r.Stars);
            _badge.SetActive(isRecord);
            _result.text = $"Moves: <b>{r.Moves}</b>\nTime: <b>{FindepairRules.FormatTime(r.TimeMs / 1000f)}</b>";
            _bestLine.text = _save.BestText;
            _win.SetActive(true);
            StartCoroutine(Confetti());
        }

        void Update()
        {
            if (_canvas == null) return;
            UpdateFps();
            // Android "Back" arrives as Escape (RULES.md, Lobby button): on the menu it works as Lobby
            // (asks "Exit the game?"), during a round it opens / closes the pause, where Lobby is.
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (Current == FindepairScreen.Menu) _exitAsk.SetActive(!_exitAsk.activeSelf);
                else if (Current == FindepairScreen.Game && !_win.activeSelf)
                {
                    if (_leave.activeSelf) _leave.SetActive(false);
                    else _board.SetPaused(!_board.Paused);
                }
            }
            if (Current != FindepairScreen.Game || _moves == null) return;
            _moves.text = _board.Moves.ToString();
            _time.text = TimerText(FindepairRules.FormatTime(_board.Elapsed));
        }

        // ---------- Screens ----------

        void BindSplash()
        {
            var s = _screens[FindepairScreen.Splash].transform;
            _splashLogo = Find<TextMeshProUGUI>(s, "Logo");
            if (s.TryGetComponent(out Button tap))
                tap.onClick.AddListener(() => { if (Current == FindepairScreen.Splash) Show(FindepairScreen.Menu); });
        }

        IEnumerator Splash()
        {
            // Neon flicker like the prototype, then the menu after 1.5 s.
            float[] keys = { 0f, .1f, .18f, .1f, .2f, 1f, .22f, .1f, .4f, .1f, .45f, 1f, 1f, 1f };
            for (float t = 0; t < 1.5f; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / 1.4f), a = 1f;
                for (int i = 0; i + 2 < keys.Length; i += 2)
                    if (k >= keys[i] && k <= keys[i + 2])
                        a = Mathf.Lerp(keys[i + 1], keys[i + 3], (k - keys[i]) / Mathf.Max(0.0001f, keys[i + 2] - keys[i]));
                _splashLogo.alpha = a;
                yield return null;
            }
            _splashLogo.alpha = 1f;
            if (Current == FindepairScreen.Splash) Show(FindepairScreen.Menu);
        }

        void BindMenu()
        {
            var s = _screens[FindepairScreen.Menu].transform;
            _exitAsk = FindObject(s, "ConfirmExit");
            OnClick(s, "Play", () => _game.StartGame());
            OnClick(s, "Settings", () => Show(FindepairScreen.Settings));
            // Lobby (RULES.md rule 9) hands control back to the GC26 shell. When the game runs on its own it is
            // hidden and the Back key (Escape) asks "Exit the game?".
            LobbyButton(s, "Exit", AskExit);
            _menuBest = Find<TextMeshProUGUI>(s, "Record");
            SetVersion(s);

            var ask = _exitAsk.transform;
            OnClick(ask, "Yes", () => { _exitAsk.SetActive(false); _game.QuitGame(); });
            OnClick(ask, "No", () => _exitAsk.SetActive(false));
        }

        /// <summary>Shows "Exit the game?" (Back key on the menu, or the shell's Exit button).</summary>
        public void AskExit() => _exitAsk.SetActive(true);

        void BindGame()
        {
            var s = _screens[FindepairScreen.Game].transform;
            _pause = FindObject(s, "PauseMenu");
            _win = FindObject(s, "Win");
            _leave = FindObject(s, "ConfirmLeave");

            _moves = Find<TextMeshProUGUI>(Find<RectTransform>(s, "Moves"), "Value");
            _time = Find<TextMeshProUGUI>(Find<RectTransform>(s, "Time"), "Value");
            var pause = OnClick(s, "Pause", () => _board.SetPaused(true));
            if (pause != null && pause.TryGetComponent(out FindepairPress press)) press.pulse = false; // calm next to the cards

            Grid = Find<RectTransform>(s, "Board");
            Sparkles = Find<SparkleBurst>(s, "Sparkles");
            Sparkles.Init(_art.sparkle, _art.flash, () => _board.Delta);

            var p = _pause.transform;
            OnClick(p, "Resume", () => _board.SetPaused(false));
            OnClick(p, "Restart", () => AskLeave("Restart the round?", _game.StartGame));
            OnClick(p, "Menu", () => AskLeave("Exit to the menu?", _game.ToMenu));
            LobbyButton(p, "Menu", () => AskLeave("Leave the game?", _game.ExitToShell));

            var l = _leave.transform;
            _leaveQuestion = Find<TextMeshProUGUI>(l, "Question");
            OnClick(l, "Yes", () => { _leave.SetActive(false); _leaveYes?.Invoke(); });
            OnClick(l, "No", () => _leave.SetActive(false));

            var w = _win.transform;
            _confettiLayer = Find<RectTransform>(w, "Confetti");
            var stars = new List<Image>();
            foreach (Transform child in Find<RectTransform>(w, "Stars"))
                if (child.TryGetComponent(out Image img)) stars.Add(img);
            _stars = stars.ToArray();
            _badge = FindObject(w, "Badge");
            _result = Find<TextMeshProUGUI>(w, "Result");
            _bestLine = Find<TextMeshProUGUI>(w, "Best");
            OnClick(w, "PlayAgain", () => _game.StartGame());
            OnClick(w, "Menu", () => _game.ToMenu());
            LobbyButton(w, "Menu", _game.ExitToShell); // the record is already saved: no question
        }

        void AskLeave(string question, System.Action yes)
        {
            _leaveQuestion.text = question;
            _leaveYes = yes;
            _leave.SetActive(true);
        }

        void BindSettings()
        {
            var s = _screens[FindepairScreen.Settings].transform;
            _rules = FindObject(s, "Rules");
            _confirm = FindObject(s, "ConfirmReset");
            _debug = FindObject(s, "Debug");

            OnClick(s, "Back", () => Show(FindepairScreen.Menu));
            Toggle(s, "Sound", () => _save.Sound, v => _save.Sound = v);
            Toggle(s, "Music", () => _save.Music, v => { _save.Music = v; _audio.SetMusic(v); });
            Toggle(s, "Vibration", () => _save.Vibro, v => _save.Vibro = v);
            OnClick(s, "How to play", () => _rules.SetActive(true));
            OnClick(s, "Debug menu", () => _debug.SetActive(true));
            OnClick(s, "ResetRecord", () => _confirm.SetActive(true));
            SetVersion(s);

            OnClick(_rules.transform, "GotIt", () => _rules.SetActive(false));

            var c = _confirm.transform;
            OnClick(c, "Yes", () => { _save.ResetBest(); _confirm.SetActive(false); });
            OnClick(c, "No", () => _confirm.SetActive(false));

            var d = _debug.transform;
            OnClick(d, "AutoWin", () => { _debug.SetActive(false); _game.DebugAutoWin(); });
            var fps = OnClick(d, "Fps", () => { _fps.gameObject.SetActive(!_fps.gameObject.activeSelf); RefreshFpsButton(); });
            _fpsButton = fps != null ? fps.GetComponentInChildren<TextMeshProUGUI>(true) : null;
            OnClick(d, "FakeRecord", () => _game.DebugFakeRecord());
            OnClick(d, "ResetSave", () => _save.ResetBest());
            OnClick(d, "Close", () => _debug.SetActive(false));
        }

        void RefreshFpsButton()
        {
            if (_fpsButton != null) _fpsButton.text = FpsVisible ? "FPS counter: on" : "FPS counter: off";
        }

        void UpdateFps()
        {
            if (!FpsVisible) return;
            _fpsFrames++;
            _fpsTimer += Time.unscaledDeltaTime;
            if (_fpsTimer < 0.5f) return;
            _fps.text = $"FPS {Mathf.RoundToInt(_fpsFrames / _fpsTimer)}";
            _fpsFrames = 0;
            _fpsTimer = 0;
        }

        /// <summary>Game version on a screen ("Version" text), always the code's own number.</summary>
        static void SetVersion(Transform screen)
        {
            var t = Find<TextMeshProUGUI>(screen, "Version");
            if (t != null) t.text = "v" + FindepairGame.Version;
        }

        /// <summary>Monospaced digits, so the timer doesn't wobble as they change.</summary>
        public static string TimerText(string time) => $"<mspace=0.62em>{time}</mspace>";

        void Toggle(Transform screen, string row, System.Func<bool> get, System.Action<bool> set)
        {
            var b = OnClick(screen, row, () => { });
            if (b == null) return;
            var rt = b.transform;
            var track = Find<Image>(rt, "Track");
            var knob = Find<Image>(track.transform, "Knob");
            _toggles.Add((track, knob, knob.rectTransform, Find<Image>(rt, "Frame"), Find<Image>(rt, "Glow"), get));
            b.onClick.AddListener(() => { set(!get()); _save.Save(); RefreshToggles(); });
        }

        void RefreshToggles()
        {
            foreach (var t in _toggles)
            {
                bool on = t.get();
                t.track.color = on ? Pink : Dim;
                t.knob.color = on ? Color.white : Muted;
                t.knobRt.anchoredPosition = new Vector2(on ? 98 : 39, 0);
                t.frame.color = on ? Pink : Dim;
                t.glow.color = Alpha(Pink, on ? 0.45f : 0f);
            }
        }

        // ---------- Confetti (win screen) ----------

        readonly List<Image> _confetti = new List<Image>();

        IEnumerator Confetti()
        {
            ClearConfetti();
            Color[] colors = { Pink, Pink2, Violet, Cyan, Acid };
            var items = new List<(Image img, float delay, float life, float x)>();
            for (int i = 0; i < 36; i++)
            {
                var img = Img("Confetti", _confettiLayer, i % 2 == 1 ? _art.heart : _art.star, colors[i % colors.Length]);
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0, 1);
                img.rectTransform.sizeDelta = new Vector2(56, 56);
                float x = Random.value;
                items.Add((img, Random.value * 0.8f, 2.2f + Random.value * 2f, x));
                _confetti.Add(img);
            }
            float h = _confettiLayer.rect.height, w = _confettiLayer.rect.width;
            for (float t = 0; t < 5f && WinVisible; t += Time.unscaledDeltaTime)
            {
                foreach (var c in items)
                {
                    if (c.img == null) continue;
                    float k = Mathf.Clamp01((t - c.delay) / c.life);
                    c.img.rectTransform.anchoredPosition = new Vector2(c.x * w, 40 - k * (h * 1.1f + 40));
                    c.img.rectTransform.localRotation = Quaternion.Euler(0, 0, -540f * k);
                    c.img.enabled = t >= c.delay && k < 1f;
                }
                yield return null;
            }
            ClearConfetti();
        }

        void ClearConfetti()
        {
            foreach (var c in _confetti) if (c != null) Destroy(c.gameObject);
            _confetti.Clear();
        }
    }
}
