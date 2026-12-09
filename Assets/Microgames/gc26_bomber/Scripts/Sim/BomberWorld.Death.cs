using UnityEngine;

namespace GC26.Bomber
{
    // Death animation: when the hull hits 0 the drone explodes in slow motion (sparks, rings, a second blast),
    // the world keeps moving slowly for a moment and only then the run ends and the results screen opens.
    public sealed partial class BomberWorld
    {
        /// <summary>Length of the death animation in (slowed) world seconds.</summary>
        public const float DeathLen = 1f;
        /// <summary>World time runs this much slower while the drone is exploding (≈2.5 real seconds in total).</summary>
        const float DeathSlow = 0.4f;

        /// <summary>Time left of the death animation; 0 when the drone is alive.</summary>
        public float DeathT { get; private set; }
        public bool Dying => DeathT > 0f;
        /// <summary>0 → 1 over the death animation (for the view / UI).</summary>
        public float DeathK => Dying ? 1f - DeathT / DeathLen : 0f;

        void StartDeath()
        {
            if (Dying || _ended) return;
            DeathT = DeathLen; Sound("boom"); Sound("hurt"); Shake?.Invoke(2f); Flash = 0.12f;
            Combo = 0; ComboT = 0f; P.Beam.On = false;
            Burst(70, 420f);
            AddRing(P.X, P.Y, 70f, new Color32(255, 179, 71, 255), 0.5f);
            AddRing(P.X, P.Y, 40f, new Color32(255, 255, 255, 255), 0.3f);
        }

        /// <summary>Returns the slowed dt for the rest of the frame.</summary>
        float TickDeath(float dt)
        {
            dt *= DeathSlow;
            float before = DeathT; DeathT -= dt;
            if (before > 0.62f && DeathT <= 0.62f)   // second, bigger blast
            {
                Sound("boom"); Shake?.Invoke(1.6f); Flash = 0.08f; Burst(50, 520f);
                AddRing(P.X, P.Y, 110f, new Color32(255, 89, 110, 255), 0.6f);
            }
            if (Random.value < 0.5f) Particle(P.X + Random.Range(-6f, 6f), P.Y + Random.Range(-6f, 6f), Random.Range(-20f, 20f), Random.Range(-70f, -30f), 0.9f, new Color32(70, 70, 80, 255), 4f);   // smoke
            if (DeathT <= 0f) { DeathT = 0f; EndRun(false); }
            return dt;
        }

        void Burst(int n, float speed)
        {
            Color32[] cols = { new Color32(255, 179, 71, 255), new Color32(255, 89, 110, 255), new Color32(255, 240, 200, 255), new Color32(127, 227, 255, 255) };
            for (int i = 0; i < n; i++) Spark(P.X, P.Y, cols[i % cols.Length], speed);
        }
    }
}
