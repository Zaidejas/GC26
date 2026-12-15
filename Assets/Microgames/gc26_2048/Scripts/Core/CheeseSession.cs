using System;

namespace GC26._2048
{
    /// <summary>Whether the cat can be called now, and if not, why.</summary>
    public enum CatStatus
    {
        Ready,
        /// <summary>The cat was already called this level.</summary>
        Sleeping,
        /// <summary>Fewer than <see cref="CheeseRules.CatCost"/> points.</summary>
        NeedPoints,
        /// <summary>No mouse hole on the field: nothing to scare.</summary>
        NoMouse,
        /// <summary>This level has no mouse, so it has no cat either (<see cref="CheeseLevels.HasCat"/>).</summary>
        NotOnThisLevel
    }

    public enum EndReason
    {
        None,
        OutOfMoves,
        BoardFull
    }

    /// <summary>One game of one level: the board plus score, moves left, cheese on the field and the mouse. Plain C#.</summary>
    public class CheeseSession
    {
        readonly Random rng;

        public Board Board { get; } = new Board();
        public int Score { get; private set; }
        public int MovesLeft { get; private set; }
        /// <summary>Cheese on the field right now: grows with every cheese made, drops by what the mouse steals.</summary>
        public int Cheeses => Board.Count(CheeseRules.CheeseLevel);
        public bool CheeseShown { get; private set; }
        /// <summary>Most valuable item seen this game (8 = cheese).</summary>
        public int BestLevel { get; private set; }
        public EndReason Ended { get; private set; }
        public bool IsOver => Ended != EndReason.None;
        /// <summary>Level on the map this game is played for (1 to <see cref="CheeseLevels.Count"/>).</summary>
        public int Level { get; private set; } = 1;
        /// <summary>The game is over and the level goal is met (see <see cref="CheeseLevels.IsWon"/>).</summary>
        public bool Won => CheeseLevels.IsWon(Ended, Cheeses);
        /// <summary>Move limit this game started with (a game saved under an older limit keeps it).</summary>
        public int MoveLimit { get; private set; } = CheeseRules.MoveLimit;
        public int MovesMade => MoveLimit - MovesLeft;
        /// <summary>The mouse that comes after the first cheese and eats cheese on its runs.</summary>
        public CheeseMouse Mouse { get; } = new CheeseMouse();
        /// <summary>The cat was called this level (once per level: after that it sleeps).</summary>
        public bool CatUsed { get; private set; }
        /// <summary>Moves left while the cat keeps the mouse away; 0 when the cat is not here.</summary>
        public int CatMovesLeft { get; private set; }
        public bool CatHere => CatMovesLeft > 0;

        /// <summary>
        /// The cat bar: 0 to 1 as the score grows to <see cref="CheeseRules.CatCost"/>; empty for good once the cat
        /// was called.
        /// </summary>
        public float CatProgress => CatUsed ? 0f : Math.Min(1f, Score / (float)CheeseRules.CatCost);

        public CatStatus CatStatus =>
            !CheeseLevels.HasCat(Level) ? CatStatus.NotOnThisLevel
            : CatUsed ? CatStatus.Sleeping
            : Score < CheeseRules.CatCost ? CatStatus.NeedPoints
            : Mouse.State != MouseState.Here ? CatStatus.NoMouse
            : CatStatus.Ready;

        public CheeseSession(int seed)
        {
            rng = new Random(seed);
        }

        public void StartNew(int level = 1)
        {
            Board.Clear();
            Level = CheeseLevels.Clamp(level);
            Score = 0;
            MoveLimit = CheeseLevels.Moves(Level);
            MovesLeft = MoveLimit;
            CheeseShown = false;
            BestLevel = 0;
            Ended = EndReason.None;
            Mouse.Reset();
            CatUsed = false;
            CatMovesLeft = 0;
            if (CheeseLevels.HasStone(Level)) Board.PlaceStoneRandom(rng); // before the items, so it gets a free cell
            Spawn(1);
            Spawn(1);
        }

        public void Restore(int[] cells, int score, int movesLeft, bool cheeseShown, int bestLevel,
            int moveLimit = CheeseRules.MoveLimit, int level = 1, int stone = -1)
        {
            Board.Load(cells);
            Level = CheeseLevels.Clamp(level);
            // a saved stone only on a level with a stone; a save made before stones has none, so one is placed
            if (CheeseLevels.HasStone(Level) && (stone < 0 || !Board.PlaceStone(stone))) Board.PlaceStoneRandom(rng);
            MoveLimit = Math.Max(moveLimit, movesLeft);
            Score = score;
            MovesLeft = movesLeft;
            CheeseShown = cheeseShown;
            BestLevel = bestLevel;
            Ended = EndReason.None;
            Mouse.Reset();
            CatUsed = false;
            CatMovesLeft = 0;
        }

        /// <summary>Puts back the cat of a saved game (call after <see cref="Restore"/>).</summary>
        public void RestoreCat(bool used, int movesLeft)
        {
            CatUsed = used;
            CatMovesLeft = used ? Math.Max(0, Math.Min(movesLeft, CheeseRules.CatMoves)) : 0;
        }

        /// <summary>
        /// Calls the cat: takes <see cref="CheeseRules.CatCost"/> points, scares the mouse away (its hole is gone) and
        /// keeps it away for <see cref="CheeseRules.CatMoves"/> moves. Once per level, only while there is a hole.
        /// Returns why not when it cannot.
        /// </summary>
        public CatStatus CallCat()
        {
            var status = IsOver && CheeseLevels.HasCat(Level) ? CatStatus.Sleeping : CatStatus;
            if (status != CatStatus.Ready) return status;
            Score -= CheeseRules.CatCost;
            CatUsed = true;
            CatMovesLeft = CheeseRules.CatMoves;
            Mouse.Reset();
            return CatStatus.Ready;
        }

        /// <summary>Plays one move. A move that changes nothing costs nothing and spawns nothing.</summary>
        public MoveResult Move(Direction dir)
        {
            if (IsOver) return new MoveResult();
            var result = Board.Move(dir);
            if (!result.Changed) return result;

            MovesLeft--;
            Score += result.Points;
            Note(result.TopLevel);
            if (result.Cheeses > 0 && !CheeseShown)
            {
                CheeseShown = true;
                result.FirstCheese = true;
            }

            result.Spawned = Spawn(0);
            if (CatHere) CatMove(result);
            else if (CheeseLevels.HasMouse(Level)) Mouse.AfterMove(Board, rng, result); // may eat cheese, so before the end check
            if (MovesLeft <= 0) Ended = EndReason.OutOfMoves;
            else if (!Board.HasMoves()) Ended = EndReason.BoardFull;
            return result;
        }

        /// <summary>
        /// Debug cheat: puts one cheese into a random empty cell (null when the field is full). Not a move: score,
        /// moves and records stay as they are; the mouse treats it like any new cheese. If it takes the last free
        /// cell and no moves are left, the game ends.
        /// </summary>
        public TileEvent? CheatAddCheese()
        {
            if (IsOver) return null;
            var e = Board.SpawnRandom(rng, CheeseRules.CheeseLevel);
            if (!e.HasValue) return null;
            if (!CatHere && CheeseLevels.HasMouse(Level)) Mouse.CheeseAppeared(); // while the cat is here the mouse stays away
            if (!Board.HasMoves()) Ended = EndReason.BoardFull;
            return e;
        }

        /// <summary>
        /// One move while the cat is here: the mouse stays away. When the cat's moves run out, the mouse comes back
        /// <see cref="CheeseRules.MouseDelayMoves"/> moves later if there is cheese on the field (or after the next
        /// cheese, as usual).
        /// </summary>
        void CatMove(MoveResult result)
        {
            if (--CatMovesLeft > 0) return;
            result.CatLeft = true;
            if (Cheeses > 0) Mouse.CheeseAppeared();
        }

        /// <summary>Debug cheat: only one move is left, so the end of the level can be checked quickly.</summary>
        public bool CheatLastMove()
        {
            if (IsOver) return false;
            MovesLeft = 1;
            return true;
        }

        /// <summary>
        /// Debug cheat: fills the cat bar: the score goes up to <see cref="CheeseRules.CatCost"/> if it is lower, and a
        /// cat that already came and left this level is awake again. Not while the cat is guarding.
        /// </summary>
        public bool CheatFillCat()
        {
            if (IsOver || CatHere) return false;
            if (Score < CheeseRules.CatCost) Score = CheeseRules.CatCost;
            CatUsed = false;
            return true;
        }

        /// <summary>
        /// Debug cheat: empties the cat bar. The bar shows the score, so the score goes to 0 (records are not changed);
        /// it fills again as new points come. The cat itself stays as it was (guarding or asleep).
        /// </summary>
        public bool CheatEmptyCat()
        {
            if (IsOver) return false;
            Score = 0;
            return true;
        }

        /// <summary>Debug cheat: adds points (enough for the cat). Records are not changed.</summary>
        public bool CheatAddPoints(int points)
        {
            if (IsOver) return false;
            Score += points;
            return true;
        }

        TileEvent? Spawn(int level)
        {
            var e = Board.SpawnRandom(rng, level);
            if (e.HasValue) Note(e.Value.Level);
            return e;
        }

        void Note(int level)
        {
            if (level > BestLevel) BestLevel = level;
        }
    }
}
