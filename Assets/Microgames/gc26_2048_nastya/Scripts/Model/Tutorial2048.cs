using System.Collections.Generic;

namespace GC26._2048Nastya
{
    /// <summary>
    /// Hands-on tutorial (GDD 4.0.1): a few prepared boards, each asking for one move. Only the asked direction
    /// counts, there is no random spawn, and nothing is saved. Pure C#, like the rest of the model.
    /// </summary>
    public sealed class Tutorial2048
    {
        public readonly struct Step
        {
            public readonly string Text;
            /// <summary>Row by row from the top-left; null keeps the board of the previous step.</summary>
            public readonly int[] Board;
            /// <summary>The move this step asks for; null = any direction finishes the tutorial.</summary>
            public readonly Direction2048? Expected;

            public Step(string text, int[] board, Direction2048? expected)
            {
                Text = text;
                Board = board;
                Expected = expected;
            }
        }

        public static readonly IReadOnlyList<Step> Steps = new[]
        {
            new Step("Swipe left or press ← to move all the tiles.", new[]
            {
                0, 0, 0, 2,
                0, 0, 0, 0,
                0, 0, 4, 0,
                0, 0, 0, 0,
            }, Direction2048.Left),
            new Step("Equal tiles merge into one. Swipe right to join the 2s.", new[]
            {
                2, 0, 0, 2,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0,
            }, Direction2048.Right),
            new Step("Every merge adds the new tile to your score. Swipe up to join the 4s.", new[]
            {
                0, 0, 0, 0,
                4, 0, 0, 0,
                0, 0, 0, 0,
                4, 0, 0, 0,
            }, Direction2048.Up),
            new Step("A tile merges only once per move. Swipe left: 2 2 2 2 becomes 4 4.", new[]
            {
                2, 2, 2, 2,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0,
            }, Direction2048.Left),
            new Step("Join two 1024s to make 2048 and win! Swipe right.", new[]
            {
                1024, 1024, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0,
                0, 0, 0, 0,
            }, Direction2048.Right),
            new Step("In a real game a new 2 or 4 appears after every move. Swipe to finish.", null, null),
        };

        public int Index { get; private set; }
        public int Score { get; private set; }
        public Board2048 Board { get; private set; }
        public Step Current => Steps[Index];
        public bool IsLastStep => Current.Expected == null;

        public Tutorial2048() => Board = Board2048.FromValues(Board2048.DefaultSize, Steps[0].Board);

        /// <summary>Plays the asked move on <see cref="Board"/>; false (nothing changes) for any other direction.</summary>
        public bool TryMove(Direction2048 dir, MoveResult2048 result)
        {
            result.Clear();
            if (IsLastStep || dir != Current.Expected) return false;
            Board.Move(dir, result);
            Score += result.ScoreGained;
            return result.Moved;
        }

        /// <summary>Goes to the next step after the move animation.</summary>
        public void Advance()
        {
            if (IsLastStep) return;
            Index++;
            if (Current.Board != null) Board = Board2048.FromValues(Board2048.DefaultSize, Current.Board);
        }
    }
}
