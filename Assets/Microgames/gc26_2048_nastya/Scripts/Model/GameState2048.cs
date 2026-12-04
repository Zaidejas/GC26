namespace GC26._2048Nastya
{
    /// <summary>The board, score, moves and rune before the last valid move (one-step undo, GDD 8.2).</summary>
    public sealed class UndoSnapshot2048
    {
        public readonly Board2048 Board;
        public readonly int Score;
        public readonly int Moves;
        public readonly int RuneParts, RuneTimer;
        public readonly bool RuneDone;

        public UndoSnapshot2048(GameState2048 s, Board2048 board)
        {
            Board = board;
            Score = s.Score;
            Moves = s.Moves;
            RuneParts = s.RuneParts;
            RuneTimer = s.RuneTimer;
            RuneDone = s.RuneDone;
        }
    }

    /// <summary>One game: board, score, best score and flags (TDD 4.5). Pure C#.</summary>
    public sealed class GameState2048
    {
        /// <summary>The classic goal (4×4). Bigger boards ask for more: see <see cref="Goal"/>.</summary>
        public const int WinValue = 2048;
        public const int StartTiles = 2;

        public Board2048 Board;
        public int Score;
        public int Best;
        public int Moves;

        /// <summary>The win overlay was already shown in this game; never show it again.</summary>
        public bool WonShown;

        /// <summary>Undos used in this game: the first one is free, every later one costs a gem.</summary>
        public int Undos;

        /// <summary>This game beat the best score it started with (earns a gem once, at that move).</summary>
        public bool NewBest;

        /// <summary>No move is possible: game over.</summary>
        public bool IsOver;

        /// <summary>Rune parts that have appeared in this game, 0..3 (<see cref="Rune2048"/>, level 1 only).</summary>
        public int RuneParts;

        /// <summary>Moves since part 2 appeared while parts 1 and 2 are still apart.</summary>
        public int RuneTimer;

        /// <summary>The rune was assembled: it plays the game by itself up to the goal.</summary>
        public bool RuneDone;

        /// <summary>Null when there is nothing to undo (new game, after a resume, right after an undo).</summary>
        public UndoSnapshot2048 Undo;

        public bool CanUndo => Undo != null;

        public GameState2048(Board2048 board, int score = 0, int best = 0, int moves = 0, bool wonShown = false)
        {
            Board = board;
            Score = score;
            Best = best > score ? best : score;
            Moves = moves;
            WonShown = wonShown;
            IsOver = !board.HasMoves();
        }

        /// <summary>A fresh game with <see cref="StartTiles"/> random tiles.</summary>
        public static GameState2048 NewGame(TileSpawner2048 spawner, int best = 0, int size = Board2048.DefaultSize)
        {
            var board = new Board2048(size);
            for (int i = 0; i < StartTiles; i++)
                spawner.Spawn(board);
            return new GameState2048(board, 0, best);
        }

        /// <summary>The level has a rune that is not assembled yet, so the goal tile alone does not win.</summary>
        public bool RuneMissing => Rune2048.On(Board.Size) && !RuneDone;

        /// <summary>The assembled rune plays the moves until the goal tile appears; the player only watches.</summary>
        public bool AutoplayDue => Rune2048.On(Board.Size) && RuneDone && !Board.Contains(Rune2048.Full) && Board.MaxValue() < Goal;

        /// <summary>
        /// Plays one move (TDD 5.2, steps 1-4): move, score, spawn, game-over check.
        /// Returns false for an invalid move; then nothing changes and <paramref name="spawned"/> is null.
        /// </summary>
        public bool TryMove(Direction2048 dir, TileSpawner2048 spawner, MoveResult2048 result, out TileSpawn2048? spawned)
        {
            spawned = null;
            if (IsOver)
            {
                result.Clear();
                return false;
            }

            bool auto = AutoplayDue;
            var before = Board.Clone();
            Board.Move(dir, result);
            if (!result.Moved) return false;

            Undo = new UndoSnapshot2048(this, before);
            Score += result.ScoreGained;
            if (Score > Best) { Best = Score; NewBest = true; }
            Moves++;
            if (Rune2048.Assembled(result)) RuneDone = true;
            if (RuneParts == 2) RuneTimer++;

            int part = DueRunePart();
            if (part != 0) { spawned = spawner.SpawnValue(Board, part); RuneParts++; }
            else spawned = auto ? spawner.SpawnBlessed(Board) : spawner.Spawn(Board, result.Merges.Count > 0);
            IsOver = !Board.HasMoves();
            return true;
        }

        /// <summary>The rune part that appears with this move's spawn, or 0 (<see cref="Rune2048"/>).</summary>
        int DueRunePart()
        {
            if (!RuneMissing) return 0;
            int max = Board.MaxValue();
            switch (RuneParts)
            {
                case 0: return max >= Rune2048.Part1Tile || Score > Rune2048.Part1Score ? Rune2048.Part1 : 0;
                case 1: return max >= Rune2048.Part2Tile || Score > Rune2048.Part2Score ? Rune2048.Part2 : 0;
                case 2: return RuneTimer >= Rune2048.Part3AfterMoves || Board.Contains(Rune2048.Part12) ? Rune2048.Part3 : 0;
                default: return 0;
            }
        }

        /// <summary>The used rune leaves the board (its big animation plays instead).</summary>
        public void RemoveFullRune()
        {
            for (int y = 0; y < Board.Size; y++)
                for (int x = 0; x < Board.Size; x++)
                    if (Board.Get(x, y) is Tile2048 t && t.Value == Rune2048.Full) Board.Remove(x, y);
            IsOver = !Board.HasMoves();
        }

        /// <summary>The tile that wins this game: depends on the board size (<see cref="Levels2048"/>).</summary>
        public int Goal => Levels2048.GoalFor(Board.Size);

        /// <summary>True the first time the level is passed: the <see cref="Goal"/> tile is there, and on level 1 the rune too.</summary>
        public bool ShouldShowWin(MoveResult2048 result) =>
            !WonShown && result.Moved && result.MaxValue >= Goal && !RuneMissing;

        /// <summary>Restores the state before the last valid move. The best score is kept.</summary>
        public bool TryUndo()
        {
            if (Undo == null) return false;
            Board = Undo.Board;
            Score = Undo.Score;
            Moves = Undo.Moves;
            RuneParts = Undo.RuneParts;
            RuneTimer = Undo.RuneTimer;
            RuneDone = Undo.RuneDone;
            Undo = null;
            IsOver = !Board.HasMoves();
            return true;
        }
    }
}
