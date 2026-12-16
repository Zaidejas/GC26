using System;
using GC26.Core;
using UnityEngine;

namespace GC26.Soaringplane
{
    /// <summary>The link to the GC26 shell. SoaringBoot on the same object runs the game; Lobby calls SoaringBoot.Leave.</summary>
    public class SoaringplaneMicrogame : MonoBehaviour, IMicrogame
    {
        public const string Id = "gc26_soaringplane";
        bool started;

        public void Begin(Action<int> exit)
        {
            started = true;
            SoaringBoot.Exit = exit;
        }

        void Start()
        {
            // the scene opened on its own (no shell): Lobby only logs
            if (!started && !MicrogameRunner.IsRunning)
                Begin(score => Debug.Log($"[{Id}] exit, score = {score}"));
        }

        void OnDestroy() => SoaringBoot.Exit = null;
    }
}
