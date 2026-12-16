using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GC26.Timetraveler
{
    /// <summary>
    /// The match-3 mini-game, one per timeline (fossils, treasure, inventions): 20 moves to score as much as
    /// possible. Drag a tile to a neighbour, or tap one and then the other. A line of 4+ gives a move back;
    /// lines made by falling tiles are worth more. Stars at the end pay coins for the shop.
    /// Opened from its place on the map (that timeline) or from the main menu (choose a timeline).
    /// </summary>
    public class Match3Game : MonoBehaviour
    {
        enum Phase { Idle, Swap, SwapBack, Clear, Fall, Over }

        public const int StartMoves = 20;
        const int TilePoints = 10;
        /// <summary>Score needed for 1, 2 and 3 stars, and the coins for 0..3 stars.</summary>
        public static readonly int[] StarScores = { 1000, 1800, 2600 };
        public static readonly int[] StarCoins = { 0, 5, 12, 25 };
        public static readonly string[] Names = { "Fossil dig", "Treasure hunt", "Workshop" };

        const float SwapTime = 0.14f, ClearTime = 0.2f, FallTime = 0.22f, HintAfter = 5f;

        Camera _camera;
        TimetravelerSave _save;
        Action _back, _lobby;
        int _era;
        Match3Board _board;
        Phase _phase;
        float _time;                    // in this phase
        Vector2Int _a, _b;              // the two tiles being swapped
        readonly bool[,] _marked = new bool[Match3Board.Columns, Match3Board.Rows];
        readonly int[,] _fell = new int[Match3Board.Columns, Match3Board.Rows];
        int _chain;
        Vector2Int? _selected;
        bool _dragging;
        string _message = "";
        float _messageTime;
        int _stars, _coinsWon;
        bool _record;
        Texture2D[] _icons, _art;
        GUIStyle _title, _text, _button;
        readonly TimetravelerUi _ui = new TimetravelerUi();

        public int Score { get; private set; }
        public int Moves { get; private set; }
        public bool IsOver => _phase == Phase.Over;
        internal bool IsIdle => _phase == Phase.Idle;
        internal Match3Board Board => _board;

        public void Init(Camera cam, TimetravelerSave save, int era, Action back, Action lobby)
        {
            _camera = cam;
            _save = save;
            _back = back;
            _lobby = lobby;
            cam.backgroundColor = new Color(0.12f, 0.1f, 0.16f);
            StartGame(era);
        }

        internal void StartGame(int era)
        {
            _era = era;
            _camera.backgroundColor = TimetravelerLevels.Eras[era].Sky;
            DestroyIcons();
            _icons = new Texture2D[Match3Board.Kinds];
            _art = new Texture2D[Match3Board.Kinds];
            for (var k = 0; k < Match3Board.Kinds; k++)
            {
                _art[k] = Match3Icons.Art(era, k);
                if (_art[k] == null) _icons[k] = Match3Icons.Draw(era, k);
            }
            _board = new Match3Board(UnityEngine.Random.Range(1, int.MaxValue));
            Score = 0;
            Moves = StartMoves;
            _selected = null;
            _message = "";
            SetPhase(Phase.Idle);
            TimetravelerLog.Info($"Match-3 started: {Names[era]}.", this);
        }

        void SetPhase(Phase phase)
        {
            _phase = phase;
            _time = 0f;
        }

        // ---------- play ----------

        /// <summary>Tries to swap two neighbours. A swap that makes no line goes back and costs nothing.</summary>
        internal bool TrySwap(Vector2Int a, Vector2Int b)
        {
            if (_phase != Phase.Idle || !Match3Board.Inside(a) || !Match3Board.Inside(b) || !Match3Board.Adjacent(a, b)) return false;
            _a = a;
            _b = b;
            _selected = null;
            _board.Swap(a, b);
            SetPhase(Phase.Swap);
            return true;
        }

        void Update()
        {
            _ui.Update();
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) { _back?.Invoke(); return; }
            _time += Time.deltaTime;
            _messageTime -= Time.deltaTime;

            switch (_phase)
            {
                case Phase.Idle:
                    ReadPointer();
                    break;
                case Phase.Swap:
                    if (_time < SwapTime) break;
                    if (_board.Matches(_marked, out var longest) > 0)
                    {
                        _chain = 0;
                        if (longest >= 4) Say("4 in a row: +1 move!");
                        else Moves--;
                        BeginClear();
                    }
                    else
                    {
                        _board.Swap(_a, _b);
                        SetPhase(Phase.SwapBack);
                    }
                    break;
                case Phase.SwapBack:
                    if (_time >= SwapTime) SetPhase(Phase.Idle);
                    break;
                case Phase.Clear:
                    if (_time < ClearTime) break;
                    _board.ClearAndDrop(_marked, _fell);
                    SetPhase(Phase.Fall);
                    break;
                case Phase.Fall:
                    if (_time < FallTime) break;
                    if (_board.Matches(_marked, out _) > 0) BeginClear();
                    else if (Moves <= 0) Finish();
                    else
                    {
                        if (!_board.FindMove(out _, out _))
                        {
                            _board.Shuffle();
                            Say("No moves left: shuffled!");
                        }
                        SetPhase(Phase.Idle);
                    }
                    break;
            }
        }

        void BeginClear()
        {
            _chain++;
            var count = 0;
            foreach (var m in _marked) if (m) count++;
            Score += count * TilePoints * _chain;
            if (_chain > 1) Say($"Chain x{_chain}!");
            SetPhase(Phase.Clear);
        }

        void Finish()
        {
            _stars = 0;
            foreach (var needed in StarScores) if (Score >= needed) _stars++;
            _coinsWon = StarCoins[_stars];
            _record = _save.ReportMatch3(_era, Score);
            _save.AddCoins(_coinsWon);
            SetPhase(Phase.Over);
            TimetravelerLog.Info($"Match-3 over: {Score} points, {_stars} stars, +{_coinsWon} coins.", this);
        }

        void Say(string text)
        {
            _message = text;
            _messageTime = 1.2f;
        }

        /// <summary>Drag a tile towards a neighbour, or tap one tile and then the one next to it.</summary>
        void ReadPointer()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;
            var gui = TimetravelerUi.ToGui(pointer.position.ReadValue());
            if (pointer.press.wasPressedThisFrame)
            {
                var cell = CellAt(gui);
                _dragging = cell.HasValue;
                if (!cell.HasValue) { _selected = null; return; }
                if (_selected.HasValue && TrySwap(_selected.Value, cell.Value)) { _dragging = false; return; }
                _selected = cell;
            }
            else if (_dragging && _selected.HasValue && pointer.press.isPressed)
            {
                var board = BoardRect();
                var size = board.width / Match3Board.Columns;
                var centre = new Vector2(board.x + (_selected.Value.x + 0.5f) * size, board.y + (_selected.Value.y + 0.5f) * size);
                var d = gui - centre;
                if (Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) < size * 0.6f) return;
                _dragging = false;
                var step = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2Int((int)Mathf.Sign(d.x), 0) : new Vector2Int(0, (int)Mathf.Sign(d.y));
                TrySwap(_selected.Value, _selected.Value + step);
            }
            if (pointer.press.wasReleasedThisFrame) _dragging = false;
        }

        static Rect BoardRect()
        {
            var unit = Screen.height / 40f;
            var safe = Screen.safeArea;
            var size = Mathf.Min((safe.width - unit) / Match3Board.Columns, unit * 3.1f);
            var w = size * Match3Board.Columns;
            return new Rect(safe.x + (safe.width - w) / 2f, Screen.height - safe.yMax + unit * 10f, w, size * Match3Board.Rows);
        }

        static Vector2Int? CellAt(Vector2 gui)
        {
            var r = BoardRect();
            if (!r.Contains(gui)) return null;
            var size = r.width / Match3Board.Columns;
            var cell = new Vector2Int((int)((gui.x - r.x) / size), (int)((gui.y - r.y) / size));
            return Match3Board.Inside(cell) ? cell : (Vector2Int?)null;
        }

        // ---------- screen ----------

        static readonly Color Gold = new Color(1f, 0.85f, 0.25f);
        static readonly Color Ink = new Color(0.1f, 0.08f, 0.12f, 0.85f);

        void OnGUI()
        {
            var unit = Screen.height / 40f;
            if (_title == null)
            {
                _title = new GUIStyle(TimetravelerUi.Label) { alignment = TextAnchor.MiddleCenter };
                _text = new GUIStyle(TimetravelerUi.Label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
                _button = TimetravelerUi.ButtonStyle();
            }
            _title.fontSize = Mathf.RoundToInt(unit * 1.3f);
            _text.fontSize = Mathf.RoundToInt(unit * 0.9f);
            _button.fontSize = Mathf.RoundToInt(unit * 0.9f);

            var safe = Screen.safeArea;
            var top = Screen.height - safe.yMax;
            var x = safe.x + unit * 0.5f;
            var w = safe.width - unit;
            if (_ui.Button(new Rect(x, top + unit * 0.5f, unit * 5f, unit * 2f), "Back", _button)) _back?.Invoke();

            GUI.Label(new Rect(x + unit * 5f, top + unit * 0.5f, w - unit * 5f, unit * 2f), Names[_era], _title);
            GUI.Label(new Rect(x, top + unit * 3f, w / 2f, unit * 2f), $"Moves: {Moves}", _title);
            GUI.Label(new Rect(x + w / 2f, top + unit * 3f, w / 2f, unit * 2f), $"Score: {Score}", _title);
            DrawStarBar(new Rect(x + unit, top + unit * 5.6f, w - unit * 2f, unit * 0.9f));
            DrawBoard(unit);
            if (_messageTime > 0f) GUI.Label(new Rect(x, top + unit * 7.3f, w, unit * 2f), _message, _title);
            GUI.Label(new Rect(x, BoardRect().yMax + unit * 0.5f, w, unit * 2.6f),
                "Match three tiles!", _text);
            if (_phase == Phase.Over) DrawOver(unit, x, w);
        }

        /// <summary>Score progress with a mark at each star.</summary>
        void DrawStarBar(Rect r)
        {
            float full = StarScores[StarScores.Length - 1];
            Fill(r, new Color(0f, 0f, 0f, 0.5f));
            Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(Score / full), r.height), new Color(0.4f, 0.8f, 0.45f));
            foreach (var needed in StarScores)
            {
                var mark = r.x + r.width * needed / full;
                Fill(new Rect(mark - r.height * 0.6f, r.y - r.height * 0.1f, r.height * 0.6f, r.height * 1.2f), Score >= needed ? Gold : Color.gray);
            }
        }

        void DrawBoard(float unit)
        {
            var r = BoardRect();
            var size = r.width / Match3Board.Columns;
            Fill(new Rect(r.x - unit * 0.2f, r.y - unit * 0.2f, r.width + unit * 0.4f, r.height + unit * 0.4f), new Color(0f, 0f, 0f, 0.5f));
            Vector2Int hintA = default, hintB = default;
            var hint = _phase == Phase.Idle && _time > HintAfter && _board.FindMove(out hintA, out hintB);

            GUI.BeginGroup(r);   // falling tiles come in from behind the top edge
            for (var row = 0; row < Match3Board.Rows; row++)
                for (var c = 0; c < Match3Board.Columns; c++)
                {
                    var cell = new Vector2Int(c, row);
                    var at = new Vector2(c, row);
                    var scale = 0.9f;
                    if (_phase == Phase.Swap || _phase == Phase.SwapBack)
                    {
                        // The board is already swapped (or swapped back): draw the two on their way.
                        var t = Mathf.Clamp01(_time / SwapTime);
                        if (cell == _a) at = Vector2.Lerp(_b, _a, t);
                        else if (cell == _b) at = Vector2.Lerp(_a, _b, t);
                    }
                    else if (_phase == Phase.Clear && _marked[c, row]) scale *= 1f - Mathf.Clamp01(_time / ClearTime);
                    else if (_phase == Phase.Fall)
                    {
                        var t = Mathf.Clamp01(_time / FallTime);
                        at.y -= _fell[c, row] * (1f - t * t);
                    }
                    var selected = _selected == cell;
                    if (selected) scale = 1f;
                    if (hint && (cell == hintA || cell == hintB)) scale *= 0.92f + 0.08f * Mathf.Sin(Time.time * 8f);
                    DrawTile(_board[c, row], (at + Vector2.one * 0.5f) * size, size * scale, selected);
                }
            GUI.EndGroup();
        }

        void DrawTile(int kind, Vector2 centre, float size, bool selected)
        {
            if (selected)
            {
                Fill(Square(centre, size), Color.white);
                size *= 0.86f;
            }
            if (_art[kind] != null)
            {
                GUI.DrawTexture(Square(centre, size), _art[kind], ScaleMode.ScaleToFit);
                return;
            }
            Fill(Square(centre, size), Match3Icons.Colors[kind]);
            var old = GUI.color;
            GUI.color = Ink;
            GUI.DrawTexture(Square(centre, size * 0.64f), _icons[kind]);
            GUI.color = old;
        }

        static Rect Square(Vector2 centre, float size) => new Rect(centre.x - size / 2f, centre.y - size / 2f, size, size);

        void DrawOver(float unit, float x, float w)
        {
            var box = new Rect(x + unit, Screen.height * 0.28f, w - unit * 2f, unit * 17f);
            Fill(box, new Color(0f, 0f, 0f, 0.9f));
            GUI.Label(new Rect(box.x, box.y + unit, box.width, unit * 2f), _record ? "NEW BEST!" : "NO MOVES LEFT", _title);
            GUI.Label(new Rect(box.x, box.y + unit * 3f, box.width, unit * 2f), $"{Score} points", _title);
            for (var i = 0; i < 3; i++)
                Fill(new Rect(box.center.x + unit * (i * 3f - 4f), box.y + unit * 5.6f, unit * 2f, unit * 2f),
                    i < _stars ? Gold : new Color(0.35f, 0.35f, 0.35f));
            GUI.Label(new Rect(box.x, box.y + unit * 8.2f, box.width, unit * 1.6f),
                _stars > 0 ? $"+{_coinsWon} coins" : $"{StarScores[0]} points for the first star", _text);
            if (_ui.Button(new Rect(box.x + unit, box.y + unit * 10.2f, box.width - unit * 2f, unit * 2.6f), "Play again", _button)) StartGame(_era);
            var half = (box.width - unit * 3f) / 2f;
            if (_ui.Button(new Rect(box.x + unit, box.y + unit * 13.4f, half, unit * 2.6f), "Done", _button)) _back?.Invoke();
            if (_ui.Button(new Rect(box.x + unit * 2f + half, box.y + unit * 13.4f, half, unit * 2.6f), "Lobby", _button)) _lobby?.Invoke();
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void DestroyIcons()
        {
            if (_icons == null) return;
            foreach (var icon in _icons) if (icon != null) Destroy(icon);
            _icons = null;
        }

        void OnDestroy() => DestroyIcons();
    }
}
