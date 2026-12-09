using NUnit.Framework;

namespace GC26.Bomber.Tests
{
    public class BomberCodexTests
    {
        [Test]
        public void EveryEnemyAndBoss_HasAGlossaryEntry()
        {
            foreach (var kind in BomberData.Enemies.Keys) Assert.NotNull(BomberCodex.Get(kind), $"no glossary entry for enemy '{kind}'");
            foreach (var b in BomberData.Bosses) Assert.NotNull(BomberCodex.Get("boss:" + b.Key), $"no glossary entry for boss '{b.Key}'");
            foreach (var e in BomberCodex.Entries)
            {
                Assert.That(BomberCodex.Name(e), Is.Not.EqualTo(e.Id), $"entry '{e.Id}' has no name in the enemy tables");
                Assert.That(e.Sector, Is.InRange(1, 3));
                Assert.IsNotEmpty(e.Attack); Assert.IsNotEmpty(e.About); Assert.IsNotEmpty(e.Tip);
            }
        }

        [Test]
        public void Discover_OpensEntryOnce_AndIgnoresUnknownIds()
        {
            var w = new BomberWorld(); w.StartRun(4242);
            int toasts = 0; w.Toast += (s, t) => toasts++;
            Assert.IsFalse(w.Meta.InCodex("beetle"));
            w.Discover("beetle"); w.Discover("beetle"); w.Discover("no_such_enemy");
            Assert.IsTrue(w.Meta.InCodex("beetle"));
            Assert.AreEqual(1, w.Meta.Codex.FindAll(x => x == "beetle").Count);
            Assert.IsFalse(w.Meta.InCodex("no_such_enemy"));
            Assert.AreEqual(1, toasts);
        }
    }
}
