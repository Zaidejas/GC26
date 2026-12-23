namespace GC26._2048Classic
{
    /// <summary>
    /// The tutorial (GDD 4.0.1) is the start of a real game with comments: the player plays a normal game and
    /// the line under the board explains what just happened. Nothing is prepared or restricted: every move counts,
    /// new tiles spawn as usual. After the last comment the game shows "Make 2048!" and the player is on their own.
    /// Pure C#, like the rest of the model.
    /// </summary>
    public sealed class Tutorial2048
    {
        public enum Step { Move, NewTile, Merge, Score, Goal }

        public Step Current { get; private set; } = Step.Move;

        /// <summary>All comments are given; the game shows the "Make 2048!" window.</summary>
        public bool ReachedGoal => Current == Step.Goal;

        public string Text => TextFor(Current);

        public static string TextFor(Step step) => step switch
        {
            Step.Move => "Swipe or press the arrow keys: all tiles slide to that side.",
            Step.NewTile => "After every move a new 2 or 4 appears. Move again.",
            Step.Merge => "Two equal tiles merge into one. Push two equal tiles together.",
            Step.Score => "Each merge adds the new tile to your score. Keep going!",
            _ => "Make 2048!",
        };

        /// <summary>
        /// Call after every valid move of the real game. Returns true when the comment changes.
        /// A merge made before it is explained skips the "merge" comment.
        /// </summary>
        public bool OnValidMove(MoveResult2048 result)
        {
            bool merged = result.Merges.Count > 0;
            var next = Current switch
            {
                Step.Move => Step.NewTile,
                Step.NewTile => merged ? Step.Score : Step.Merge,
                Step.Merge => merged ? Step.Score : Step.Merge,
                Step.Score => Step.Goal,
                _ => Step.Goal,
            };
            if (next == Current) return false;
            Current = next;
            return true;
        }
    }
}
