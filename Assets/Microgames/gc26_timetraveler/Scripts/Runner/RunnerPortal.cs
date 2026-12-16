using UnityEngine;

namespace GC26.Timetraveler
{
    /// <summary>
    /// A time portal (trigger): running into it moves the traveler straight to <see cref="exit"/> (her feet),
    /// keeping her speed. Used to skip a stretch nobody could cross on foot (a giant wall and a pit behind it).
    /// </summary>
    public class RunnerPortal : MonoBehaviour
    {
        /// <summary>Where her feet come out (world position).</summary>
        public Vector2 exit;
    }
}
