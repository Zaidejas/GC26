using System.Collections.Generic;
using UnityEngine;

namespace GC26.Soaringplane
{
    /// <summary>
    /// Sound, replacing the Web Audio synth of the HTML with its baked recordings: one music loop per region
    /// (and the menu), one-shot effects, and a band-passed wind loop that follows the storm.
    /// </summary>
    public sealed class Snd : MonoBehaviour
    {
        static Snd I;
        AudioSource music, wind; readonly List<AudioSource> fx = new();
        readonly Dictionary<string, AudioClip> clips = new();
        string track, windKind; float windTarget, windVol;
        public static bool On = true; public static float MusicVol = .8f, FxVol = .9f;

        public static void Create(GameObject host)
        {
            I = host.AddComponent<Snd>();
            I.music = host.AddComponent<AudioSource>(); I.music.loop = true; I.music.playOnAwake = false;
            I.wind = host.AddComponent<AudioSource>(); I.wind.loop = true; I.wind.playOnAwake = false; I.wind.volume = 0;
            for (int i = 0; i < 8; i++) { var s = host.AddComponent<AudioSource>(); s.playOnAwake = false; I.fx.Add(s); }
            Apply();
        }

        AudioClip Clip(string path)
        {
            if (clips.TryGetValue(path, out var c)) return c;
            c = Resources.Load<AudioClip>("gc26_soaringplane/Baked/" + path); return clips[path] = c;
        }

        /// <summary>Sound.setOn and Sound.setVolumes.</summary>
        public static void Apply()
        {
            AudioListener.volume = On ? 1 : 0;   // the bake already carries the master gain
            if (I) I.music.volume = MusicVol;
        }

        public static void Play(string id)
        {
            if (!I || id == I.track) return;
            var c = I.Clip("music/" + id) ?? I.Clip("music/menu"); I.track = id;
            if (I.music.clip == c && I.music.isPlaying) return;
            I.music.clip = c; I.music.Play();
        }

        static void Fx(string name, float delay = 0)
        {
            if (!I) return; var c = I.Clip("sfx/" + name); if (!c) return;
            AudioSource free = I.fx.Find(s => !s.isPlaying) ?? I.fx[0];
            free.clip = c; free.volume = FxVol; if (delay > 0) free.PlayDelayed(delay); else free.Play();
        }

        public static void Flap() => Fx("flap");
        public static void Coin() => Fx("coin");
        public static void Gold() => Fx("gold");
        public static void Thunder() => Fx("thunder");
        public static void Boom(string id)
        {
            Fx("boom_" + id);
            if (id == "silver") for (int k = 0; k < 6; k++) Fx("coin", .12f + k * .11f);   // the HTML adds these with setTimeout
        }

        /// <summary>Sound.wind(v, kind): v is the loudness the storm asks for.</summary>
        public static void Wind(float v, string kind)
        {
            if (!I) return;
            if (kind != I.windKind)
            {
                I.windKind = kind; var c = I.Clip("sfx/wind_" + (string.IsNullOrEmpty(kind) ? "none" : kind)) ?? I.Clip("sfx/wind_none");
                if (I.wind.clip != c) { I.wind.clip = c; if (c) I.wind.Play(); }
            }
            I.windTarget = v;
        }

        void Update()
        {
            // setTargetAtTime(v, t, .4) is an exponential approach with a 0.4 s time constant
            windVol += (windTarget - windVol) * (1 - Mathf.Exp(-Time.unscaledDeltaTime / .4f));
            wind.volume = windVol * FxVol;
        }

        void OnApplicationPause(bool paused) { AudioListener.pause = paused; }
    }
}
