using NUnit.Framework;

namespace GC26._2048.Tests
{
    /// <summary>Cheats "Reset all progress" and "Reset the last level" (CheeseStorage), on a separate test id.</summary>
    public class CheeseResetTests
    {
        const string Id = "gc26_2048_reset_test";
        CheeseStorage storage;

        [SetUp]
        public void SetUp()
        {
            storage = new CheeseStorage(Id);
            storage.ResetAllProgress();
        }

        [TearDown]
        public void TearDown()
        {
            storage.ResetAllProgress();
            storage.Sound = true;
            storage.Language = CheeseLanguage.English;
        }

        /// <summary>Levels 1–<paramref name="done"/> complete with 100·level points, both hints seen, record set.</summary>
        void Play(int done)
        {
            storage.LevelsDone = done;
            for (int level = 1; level <= done; level++) storage.SetLevelBest(level, 100 * level);
            storage.StoneHintShown = true;
            storage.MouseIntroShown = true;
            storage.Best = 5000;
            storage.BestLevel = 8;
        }

        void Save(int level)
        {
            var s = new CheeseSession(1);
            s.StartNew(level);
            storage.SaveGame(s);
        }

        [Test]
        public void ResetAllLeavesOnlyLevelOneOpen()
        {
            Play(5);
            Save(3);
            storage.Sound = false;
            storage.Language = CheeseLanguage.Russian;

            storage.ResetAllProgress();

            Assert.AreEqual(0, storage.LevelsDone);
            Assert.IsTrue(CheeseLevels.IsUnlocked(1, storage.LevelsDone));
            Assert.IsFalse(CheeseLevels.IsUnlocked(2, storage.LevelsDone));
            for (int level = 1; level <= CheeseLevels.Count; level++) Assert.AreEqual(0, storage.LevelBest(level), $"level {level}");
            Assert.IsFalse(storage.StoneHintShown);
            Assert.IsFalse(storage.MouseIntroShown);
            Assert.AreEqual(0, storage.Best);
            Assert.AreEqual(0, storage.BestLevel);
            Assert.IsFalse(storage.HasGame);
            Assert.IsFalse(storage.Sound, "settings stay");
            Assert.AreEqual(CheeseLanguage.Russian, storage.Language, "settings stay");
        }

        [Test]
        public void ResetLastLevelResetsTheOpenLevelInProgress()
        {
            Play(3); // level 4 is open, its hints were seen, its game is in progress
            Save(4);
            Assert.AreEqual(4, storage.ResetLastLevel());
            Assert.AreEqual(3, storage.LevelsDone, "complete levels stay complete");
            Assert.IsTrue(CheeseLevels.IsUnlocked(4, storage.LevelsDone), "level 4 stays open");
            Assert.IsFalse(storage.MouseIntroShown, "the mouse hints show again at its start");
            Assert.IsTrue(storage.StoneHintShown, "the stone level (2) keeps its mark");
            Assert.IsFalse(storage.HasGame, "the game of level 4 starts anew");
            Assert.AreEqual(300, storage.LevelBest(3), "lower levels keep their results");
            Assert.AreEqual(5000, storage.Best, "the record stays");
        }

        [Test]
        public void ResetLastLevelResetsTheStoneHint()
        {
            Play(1); // level 2 is open
            Assert.AreEqual(2, storage.ResetLastLevel());
            Assert.IsFalse(storage.StoneHintShown);
            Assert.IsTrue(storage.MouseIntroShown, "other levels' hints stay");
            Assert.AreEqual(1, storage.LevelsDone);
            Assert.AreEqual(100, storage.LevelBest(1));
        }

        [Test]
        public void ResetLastLevelWhenAllAreCompleteReopensLevelFive()
        {
            Play(5);
            Assert.AreEqual(5, storage.ResetLastLevel());
            Assert.AreEqual(4, storage.LevelsDone);
            Assert.IsTrue(CheeseLevels.IsUnlocked(5, storage.LevelsDone));
            Assert.IsFalse(CheeseLevels.IsDone(5, storage.LevelsDone));
            Assert.AreEqual(0, storage.LevelBest(5));
            Assert.AreEqual(400, storage.LevelBest(4));
            Assert.IsTrue(storage.StoneHintShown);
            Assert.IsTrue(storage.MouseIntroShown);
        }

        [Test]
        public void ResetLastLevelKeepsAGameOfALowerLevel()
        {
            Play(3);
            Save(2);
            storage.ResetLastLevel();
            Assert.IsTrue(storage.HasGame, "a replay of level 2 goes on");
        }

        [Test]
        public void ResetLastLevelWithNothingCompleteResetsLevelOne()
        {
            Save(1);
            Assert.AreEqual(1, storage.ResetLastLevel());
            Assert.AreEqual(0, storage.LevelsDone);
            Assert.IsFalse(storage.HasGame);
        }

        [Test]
        public void CloseLastLevelLocksItAndReopensThePreviousOne()
        {
            Play(3); // levels 1–3 complete, level 4 open and in progress
            Save(4);
            Assert.AreEqual(4, storage.CloseLastLevel());
            Assert.AreEqual(2, storage.LevelsDone);
            Assert.AreEqual(3, storage.LastOpenLevel);
            Assert.IsFalse(CheeseLevels.IsUnlocked(4, storage.LevelsDone), "level 4 is locked");
            Assert.IsFalse(CheeseLevels.IsDone(3, storage.LevelsDone), "level 3 is just opened");
            Assert.AreEqual(0, storage.LevelBest(3), "its result is gone");
            Assert.AreEqual(200, storage.LevelBest(2), "lower levels keep theirs");
            Assert.IsFalse(storage.MouseIntroShown, "level 4 is new again when it opens");
            Assert.IsTrue(storage.StoneHintShown);
            Assert.IsFalse(storage.HasGame, "the level 4 game is gone");
        }

        [Test]
        public void CloseLastLevelResetsTheStoneHintOfThePreviousLevel()
        {
            Play(2); // level 3 open
            Save(2);
            Assert.AreEqual(3, storage.CloseLastLevel());
            Assert.AreEqual(2, storage.LastOpenLevel);
            Assert.IsFalse(storage.StoneHintShown);
            Assert.IsFalse(storage.HasGame, "the replay of level 2 is gone: level 2 is just opened");
        }

        [Test]
        public void CloseLastLevelWhenAllAreComplete()
        {
            Play(5);
            Assert.AreEqual(5, storage.CloseLastLevel());
            Assert.AreEqual(4, storage.LastOpenLevel);
            Assert.AreEqual(3, storage.LevelsDone);
            Assert.AreEqual(0, storage.LevelBest(4));
            Assert.AreEqual(0, storage.LevelBest(5));
            Assert.IsFalse(storage.MouseIntroShown);
        }

        [Test]
        public void LevelOneCannotBeClosed()
        {
            Save(1);
            Assert.AreEqual(0, storage.CloseLastLevel());
            Assert.AreEqual(0, storage.LevelsDone);
            Assert.IsTrue(storage.HasGame);
        }

        [Test]
        public void OpenNextLevelOpensItAsNew()
        {
            Play(3); // level 4 open
            Save(4);
            Assert.AreEqual(5, storage.OpenNextLevel());
            Assert.AreEqual(4, storage.LevelsDone, "level 4 counts as complete");
            Assert.AreEqual(5, storage.LastOpenLevel);
            Assert.AreEqual(0, storage.LevelBest(4), "no best result is made up");
            Assert.IsTrue(storage.HasGame, "the level 4 game stays (a replay now)");
        }

        [Test]
        public void OpenNextLevelShowsItsHints()
        {
            Play(1); // level 2 open, the stone hint was seen
            Assert.AreEqual(3, storage.OpenNextLevel());
            Assert.AreEqual(4, storage.OpenNextLevel());
            Assert.IsFalse(storage.MouseIntroShown, "level 4 opens new: its hints show");
            Assert.IsTrue(storage.StoneHintShown, "level 2 keeps its mark");
        }

        [Test]
        public void OpenNextLevelWhenAllAreOpen()
        {
            Play(4); // level 5 open
            Assert.AreEqual(0, storage.OpenNextLevel());
            Assert.AreEqual(4, storage.LevelsDone);
        }
    }
}
