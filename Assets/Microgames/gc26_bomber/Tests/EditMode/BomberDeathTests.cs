using System.Reflection;
using NUnit.Framework;

namespace GC26.Bomber.Tests
{
    public class BomberDeathTests
    {
        [Test]
        public void LastHit_PlaysDeathAnimation_ThenEndsRun()
        {
            var w = new BomberWorld(); w.StartRun(4242);
            var hurt = typeof(BomberWorld).GetMethod("Hurt", BindingFlags.Instance | BindingFlags.NonPublic);
            for (int i = 0; i < 50 && w.P.Hp > 0; i++) { w.P.ITime = 0f; w.P.Shield = 0f; hurt.Invoke(w, null); }
            Assert.AreEqual(0, w.P.Hp);
            Assert.IsTrue(w.Dying, "the drone should explode first");
            Assert.AreEqual(BomberPhase.Play, w.Phase, "results only after the animation");
            w.P.ITime = 0f; hurt.Invoke(w, null); Assert.AreEqual(0, w.P.Hp, "no more damage while exploding");
            for (int i = 0; i < 400 && w.Phase == BomberPhase.Play; i++) w.Tick(1f / 60f, new BomberIntent());
            Assert.AreEqual(BomberPhase.Dead, w.Phase);
            Assert.IsFalse(w.Dying);
            w.StartRun(7); Assert.IsFalse(w.Dying); Assert.AreEqual(BomberPhase.Play, w.Phase);
        }
    }
}
