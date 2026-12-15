using System;

namespace GC26._2048
{
    /// <summary>
    /// Levels on the map. Level 1 is open from the start; every next level opens when the one before it is complete.
    /// For now all levels share the same rules and the same goal: when the moves run out, at least
    /// <see cref="CheeseGoal"/> cheese must still be on the field. Plain C#, covered by edit-mode tests.
    /// </summary>
    public static class CheeseLevels
    {
        public const int Count = 5;
        /// <summary>Cheese that must be on the field after the last move.</summary>
        public const int CheeseGoal = 1;

        /// <summary>The only level with the mouse (and so with the cat that scares it away) for now.</summary>
        public const int MouseLevel = 4;
        /// <summary>The only level with a stone on the field for now.</summary>
        public const int StoneLevel = 2;

        public static bool IsValid(int level) => level >= 1 && level <= Count;

        /// <summary>A stone lies in an inner cell of the field from the start of the level.</summary>
        public static bool HasStone(int level) => level == StoneLevel;

        /// <summary>
        /// Only level 4 has the mouse. Levels 1, 3 and 5 are only about making cheese; level 2 adds the stone.
        /// </summary>
        public static bool HasMouse(int level) => level == MouseLevel;

        /// <summary>The cat only scares the mouse, so a level without the mouse has no cat (no bar, no button).</summary>
        public static bool HasCat(int level) => HasMouse(level);

        /// <summary>Any number that is not a level becomes level 1 (older saves have no level at all).</summary>
        public static int Clamp(int level) => IsValid(level) ? level : 1;

        /// <summary>Move limit of a level (the same for every level for now).</summary>
        public static int Moves(int level) => CheeseRules.MoveLimit;

        /// <summary>Levels complete in a row from the first one, kept between 0 and <see cref="Count"/>.</summary>
        public static int ClampDone(int done) => Math.Max(0, Math.Min(Count, done));

        public static bool IsDone(int level, int done) => IsValid(level) && level <= ClampDone(done);

        public static bool IsUnlocked(int level, int done) => IsValid(level) && level <= ClampDone(done) + 1;

        /// <summary>Levels complete after <paramref name="level"/> is won: replaying an earlier level changes nothing.</summary>
        public static int AfterWin(int done, int level) =>
            IsUnlocked(level, done) ? Math.Max(ClampDone(done), level) : ClampDone(done);

        /// <summary>The level after <paramref name="level"/>, or 0 after the last one.</summary>
        public static int Next(int level) => IsValid(level + 1) ? level + 1 : 0;

        /// <summary>A won game beats the level's best result (0 = the level was never complete).</summary>
        public static bool IsBetter(bool won, int score, int best) => won && score > best;

        /// <summary>The goal is checked only when the moves run out: a field that fills up first ends the level as lost.</summary>
        public static bool IsWon(EndReason ended, int cheeses) => ended == EndReason.OutOfMoves && cheeses >= CheeseGoal;
    }
}
