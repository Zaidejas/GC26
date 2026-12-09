namespace GC26._2048Nastya
{
    /// <summary>The board, score, moves and rune before the last valid move (one-step undo, GDD 8.2).</summary>
    public sealed class UndoSnapshot2048
    {
        public readonly Board2048 Board;
        public readonly int Score;
        public readonly int Moves;
        public readonly int RuneStep, RuneTimer;
        public readonly bool RuneDone, Rune2Done, Rune3Done, RuneApplied;

        public UndoSnapshot2048(GameState2048 s, Board2048 board)
        {
            Board = board;
            Score = s.Score;
            Moves = s.Moves;
            RuneStep = s.RuneStep;
            RuneTimer = s.RuneTimer;
            RuneDone = s.RuneDone;
            Rune2Done = s.Rune2Done;
            Rune3Done = s.Rune3Done;
            RuneApplied = s.RuneApplied;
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

        /// <summary>Steps of the level's rune schedule done so far (<see cref="Rune2048.Due"/>).</summary>
        public int RuneStep;

        /// <summary>Moves since the last rune step brought its parts.</summary>
        public int RuneTimer;

        /// <summary>The rune of completion was assembled.</summary>
        public bool RuneDone;

        /// <summary>The second rune (level 2) was assembled.</summary>
        public bool Rune2Done;

        /// <summary>Rune III, movement (level 3), was assembled.</summary>
        public bool Rune3Done;

        /// <summary>
        /// The rune of completion is used: it plays the game by itself up to the goal. On level 1 at once;
        /// on level 2 when the player says yes, once both runes are whole.
        /// </summary>
        public bool RuneApplied;

        /// <summary>The parts that came together with <c>spawned</c> in the last move (level 2 brings two at once).</summary>
        public TileSpawn2048? ExtraSpawn;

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
        public bool RuneMissing
        {
            get
            {
                int count = Rune2048.Count(Board.Size);
                return (count >= 1 && !RuneDone) || (count >= 2 && !Rune2Done) || (count >= 3 && !Rune3Done);
            }
        }

        /// <summary>The rune of completion plays the moves until the goal tile appears; the player only watches.</summary>
        public bool AutoplayDue => RuneApplied && !Board.Contains(Rune2048.Full) && !Board.Contains(Rune2048.Rune2Full)
                                   && !Board.Contains(Rune2048.Rune3Full) && Board.MaxValue() < Goal;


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
            RuneTimer++;
            if (Rune2048.Made(result, Rune2048.Full))
            {
                RuneDone = true;
                if (Rune2048.Count(Board.Size) == 1) RuneApplied = true; // level 1: the rune works at once
            }
            if (Rune2048.Made(result, Rune2048.Rune2Full)) Rune2Done = true;
            if (Rune2048.Made(result, Rune2048.Rune3Full)) Rune3Done = true;
            ExtraSpawn = null;
            var parts = Rune2048.Due(Board.Size, RuneStep, Board.MaxValue(), Score, RuneTimer, Board);
            if (parts != null && Board.EmptyCount() >= parts.Length) // else the parts wait for a move with room
            {
                spawned = spawner.SpawnValue(Board, parts[0]);
                if (parts.Length > 1) ExtraSpawn = spawner.SpawnValue(Board, parts[1]);
                RuneStep++;
                RuneTimer = 0;
            }
            else spawned = auto ? spawner.SpawnBlessed(Board) : spawner.Spawn(Board, result.Merges.Count > 0);
            IsOver = !Board.HasMoves();
            return true;
        }

        /// <summary>The whole runes leave the board (their big animation plays instead).</summary>
        public void RemoveFullRunes()
        {
            for (int y = 0; y < Board.Size; y++)
                for (int x = 0; x < Board.Size; x++)
                    if (Board.Get(x, y) is Tile2048 t && (t.Value == Rune2048.Full || t.Value == Rune2048.Rune2Full || t.Value == Rune2048.Rune3Full))
                        Board.Remove(x, y);
            IsOver = !Board.HasMoves();
        }

        /// <summary>The tile that wins this game: depends on the board size (<see cref="Levels2048"/>).</summary>
        public int Goal => Levels2048.GoalFor(Board.Size);

        /// <summary>True the first time the level is passed: the <see cref="Goal"/> tile is there, and the level's runes too.</summary>
        public bool ShouldShowWin(MoveResult2048 result) => result.Moved && ShouldShowWin();

        /// <summary>The same check on the board as it is now (after a rune changed it without a move).</summary>
        public bool ShouldShowWin() => !WonShown && Board.MaxValue() >= Goal && !RuneMissing;

        /// <summary>
        /// Rune III, movement (level 3): the tile at (fromX, fromY) goes to the empty cell (toX, toY), whatever the
        /// sliding rules. The undo step is dropped. False (nothing changes) when there is no tile or the cell is taken.
        /// </summary>
        public bool UseMoveRune(int fromX, int fromY, int toX, int toY)
        {
            if (!Board.Relocate(fromX, fromY, toX, toY)) return false;
            Undo = null;
            IsOver = !Board.HasMoves();
            return true;
        }

        /// <summary>
        /// The rune of transformation (levels 2 and 3): the number at (x, y) becomes the next one. No points. The undo step
        /// is dropped, so the used runes cannot come back. Null (nothing changes) for an empty cell or a rune tile.
        /// </summary>
        public Tile2048? UseTransformRune(int x, int y)
        {
            var raised = Board.Upgrade(x, y);
            if (raised == null) return null;
            Undo = null;
            IsOver = !Board.HasMoves();
            return raised;
        }

        /// <summary>
        /// Thaws the frozen tile at (x, y) for <see cref="Rune2048.ThawPrice"/> points: its two parts come back in cells
        /// apart (<see cref="TileSpawner2048.SpawnApart"/>), so the next move cannot freeze them again. The undo step is
        /// dropped. False (nothing changes) without the points, without a frozen tile there, or without room.
        /// </summary>
        public bool Thaw(int x, int y, TileSpawner2048 spawner, out TileSpawn2048 first, out TileSpawn2048 second)
        {
            first = second = default;
            if (Score < Rune2048.ThawPrice || !(Board.Get(x, y) is Tile2048 t) || !Rune2048.IsClash(t.Value)) return false;
            var (a, b) = Rune2048.Unfreeze(t.Value);
            Board.Remove(x, y);
            if (!spawner.SpawnApart(Board, a, b, out first, out second))
            {
                Board.Place(x, y, t.Value);
                return false;
            }
            Score -= Rune2048.ThawPrice;
            Undo = null;
            IsOver = !Board.HasMoves();
            return true;
        }

        /// <summary>Restores the state before the last valid move. The best score is kept.</summary>
        public bool TryUndo()
        {
            if (Undo == null) return false;
            Board = Undo.Board;
            Score = Undo.Score;
            Moves = Undo.Moves;
            RuneStep = Undo.RuneStep;
            RuneTimer = Undo.RuneTimer;
            RuneDone = Undo.RuneDone;
            Rune2Done = Undo.Rune2Done;
            Rune3Done = Undo.Rune3Done;
            RuneApplied = Undo.RuneApplied;
            Undo = null;
            IsOver = !Board.HasMoves();
            return true;
        }
    }
}
