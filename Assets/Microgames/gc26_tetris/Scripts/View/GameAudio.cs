using System;
using System.Collections.Generic;
using UnityEngine;

namespace GC26.Tetris.View
{
    /// <summary>
    /// Sound effects, synthesised at start-up, and the music.
    /// The music is the track in Resources/gc26_tetris/gc26_tetris_music when it is there. Without it a
    /// synthesised two-layer loop plays: the second layer is heavier drums, faded in with the level and
    /// with how full the well is.
    /// </summary>
    public sealed class GameAudio
    {
        const int Rate = 22050;
        const string MutedKey = "gc26_tetris_Muted";
        const string MusicTrackPath = "gc26_tetris/gc26_tetris_music";
        const float MusicVolume = 0.2f;
        // A mastered track is denser than the synthesised loop, so it sits a little lower.
        const float TrackVolume = 0.16f;
        // Leaves headroom: a hard drop, a clear and the music can all sound at once without clipping.
        const float EffectsVolume = 0.45f;

        readonly AudioSource[] voices = new AudioSource[10];
        readonly AudioSource music;
        readonly AudioSource drive;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        int nextVoice;
        bool muted;
        bool persistMute;
        float musicLevel = 1f;
        float driveLevel;
        // True when the music is the recorded track: it keeps its own pitch and has no drum layer.
        readonly bool useTrack;
        readonly float musicVolume;

        public bool Muted { get { return muted; } }

        /// <param name="silent">Forces silence without touching the saved setting (for test runs).</param>
        public GameAudio(GameObject host, bool silent)
        {
            foreach (KeyValuePair<string, float[]> sound in BuildAllSounds())
            {
                AudioClip clip = RuntimeAssets.Keep(AudioClip.Create(sound.Key, sound.Value.Length, 1, Rate, false));
                clip.SetData(sound.Value, 0);
                clips[sound.Key] = clip;
            }

            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = host.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
            }
            AudioClip track = Resources.Load<AudioClip>(MusicTrackPath);
            useTrack = track != null;
            musicVolume = useTrack ? TrackVolume : MusicVolume;

            music = host.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.clip = useTrack ? track : clips["music"];
            drive = host.AddComponent<AudioSource>();
            drive.playOnAwake = false;
            drive.loop = true;
            drive.clip = clips["musicdrive"];

            persistMute = !silent;
            muted = silent || PlayerPrefs.GetInt(MutedKey, 0) == 1;
            music.mute = muted;
            drive.mute = muted;
            music.volume = musicVolume;
            drive.volume = 0f;
            music.Play();
            // Same length, started together and always at the same pitch, so the two layers stay in step.
            if (!useTrack)
                drive.Play();
            Debug.Log("[BlockDrop] Audio ready, clips: " + clips.Count + ", music: " + (useTrack ? track.name : "synth") + ", muted: " + muted);
        }

        public void Play(string name, float volume = 1f, float pitch = 1f)
        {
            if (muted)
                return;
            AudioSource voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            voice.pitch = pitch;
            voice.PlayOneShot(clips[name], volume * EffectsVolume);
        }

        public void ToggleMute()
        {
            muted = !muted;
            music.mute = muted;
            drive.mute = muted;
            if (persistMute)
            {
                PlayerPrefs.SetInt(MutedKey, muted ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <param name="tension">0 to 1: how close the stack is to the top. Speeds the music up.</param>
        public void UpdateMusic(GameStateForAudio state, int level, float tension, float deltaTime)
        {
            float target = state == GameStateForAudio.Playing ? 1f : state == GameStateForAudio.Paused ? 0.3f : 0f;
            musicLevel = Mathf.MoveTowards(musicLevel, target, deltaTime * 1.5f);
            music.volume = musicVolume * musicLevel;
            // Speeding a recorded track up would raise its pitch too, so it only follows the volume.
            if (useTrack)
                return;
            float wantedDrive = Mathf.Clamp01(0.45f + Mathf.Min(level - 1, 8) * 0.07f + tension * 0.5f);
            driveLevel = Mathf.MoveTowards(driveLevel, wantedDrive, deltaTime * 0.5f);
            drive.volume = MusicVolume * musicLevel * driveLevel;
            float levelSpeed = 1f + Mathf.Min(level - 1, 10) * 0.015f;
            float wanted = levelSpeed + tension * 0.12f;
            music.pitch = Mathf.MoveTowards(music.pitch, wanted, deltaTime * 0.15f);
            drive.pitch = music.pitch;
        }

        // --- synthesis: public so the rules tests can check every sound -----------------------

        enum Wave { Sine, Square, Saw, SuperSaw }

        public static Dictionary<string, float[]> BuildAllSounds()
        {
            // The effects and the music each have their own seed, so reworking one never changes the other.
            var random = new System.Random(4242);
            var musicRandom = new System.Random(2424);
            return new Dictionary<string, float[]>
            {
                { "move", BuildMove(random) },
                { "rotate", BuildRotate(random) },
                { "hold", BuildHold(random) },
                { "lock", BuildLock(random) },
                { "harddrop", BuildHardDrop(random) },
                { "clear1", BuildClear(1, random) },
                { "clear2", BuildClear(2, random) },
                { "clear3", BuildClear(3, random) },
                { "clear4", BuildClear(4, random) },
                { "levelup", BuildLevelUp(random) },
                { "gameover", BuildGameOver(random) },
                { "bomb", BuildBomb(random) },
                { "zap", BuildZap(random) },
                { "bothit", BuildBotHit(random) },
                { "botdown", BuildBotDown(random) },
                { "coin", BuildCoin() },
                { "music", BuildMusic(false, musicRandom) },
                { "musicdrive", BuildMusic(true, musicRandom) },
            };
        }

        // --- effects --------------------------------------------------------------------------
        // All in C major, like the music, and with a sub or a short room where a sound should feel big.

        // A soft, woody tick. It plays on every step, so it stays short and quiet.
        static float[] BuildMove(System.Random random)
        {
            float[] data = Envelope(Filter(Noise(0.035f, random), 2400f, 1900f, 6f, Pass.Band), 0.0005f, 0.006f);
            AddTone(data, 0, 0.035f, 1250f, 0.5f, Wave.Sine, 0.008f, false);
            return Done(data, 0.22f);
        }

        // A quick flick: a filtered saw chirping up a fifth over a breath of air.
        static float[] BuildRotate(System.Random random)
        {
            float[] data = Filter(Sweep(0.065f, 520f, 780f, Wave.Saw, 0.028f, 0f, 0.2f, random), 1200f, 4500f, 2.5f, Pass.Low);
            Mix(data, Envelope(Filter(Noise(0.065f, random), 2500f, 6000f, 1.5f, Pass.Band), 0.015f, 0.015f), 0, 0.35f);
            return Done(data, 0.32f);
        }

        // A swap, and the click of every menu: a short rising whoosh into two glassy notes in a small room.
        static float[] BuildHold(System.Random random)
        {
            var data = new float[Samples(0.22f)];
            float[] whoosh = Filter(Noise(0.07f, random), 700f, 5000f, 2f, Pass.Band);
            for (int i = 0; i < whoosh.Length; i++)
            {
                float share = (float)i / whoosh.Length;
                whoosh[i] *= share * share;
            }
            Mix(data, whoosh, 0, 0.45f);
            int at = Samples(0.05f);
            AddBell(data, at, 0.14f, 1319f, 0.5f, 2f, 1.5f, 0.05f);
            AddBell(data, at + Samples(0.045f), 0.12f, 1976f, 0.4f, 2f, 1.2f, 0.05f);
            return Done(Reverb(data, 0.25f, 0.2f), 0.42f);
        }

        // A tight, satisfying thump: a short kick with a woody knock and a click on top.
        static float[] BuildLock(System.Random random)
        {
            float[] data = Sweep(0.11f, 220f, 70f, Wave.Sine, 0.04f, 0f, 0.8f, random);
            Mix(data, Envelope(Filter(Noise(0.05f, random), 900f, 600f, 3f, Pass.Band), 0.0005f, 0.012f), 0, 0.6f);
            Mix(data, Envelope(Filter(Noise(0.01f, random), 4000f, 4000f, 0.7f, Pass.High), 0.0002f, 0.002f), 0, 0.3f);
            return Done(data, 0.55f);
        }

        // A slam: a heavy driven sub under a noise crack, a clap and a metal clank, the top in a short room.
        static float[] BuildHardDrop(System.Random random)
        {
            var top = new float[Samples(0.3f)];
            Mix(top, Envelope(Filter(Noise(0.25f, random), 5500f, 500f, 1.2f, Pass.Low), 0.0005f, 0.045f), 0, 0.9f);
            Clap(top, 0, 0.45f, random);
            AddBell(top, 0, 0.3f, 420f, 0.2f, 2.76f, 2f, 0.05f);
            AddBell(top, 0, 0.25f, 1130f, 0.1f, 1.41f, 1.5f, 0.04f);
            top = Reverb(top, 0.45f, 0.25f);
            Mix(top, Sweep(0.5f, 170f, 38f, Wave.Sine, 0.16f, 0f, 1.4f, random), 0, 1.2f);
            return Done(top, 0.95f);
        }

        /// <summary>
        /// Line clears grow with the lines: a longer run of supersaw plucks with a bell on each, a louder rising
        /// sweep, and from two lines a held chord. Four lines are a short "drop": a wide chord, a sub and a crash.
        /// </summary>
        static float[] BuildClear(int lines, System.Random random)
        {
            float[][] runs =
            {
                new[] { 523f, 784f, 1047f },
                new[] { 523f, 659f, 784f, 1047f },
                new[] { 523f, 659f, 784f, 1047f, 1319f, 1568f },
                new[] { 523f, 659f, 784f, 1047f, 1319f, 1568f, 2093f, 2637f },
            };
            float[] run = runs[lines - 1];
            const float Spacing = 0.038f;
            int end = Samples(Spacing * run.Length);
            float tail = lines == 4 ? 1.25f : lines >= 2 ? 0.35f : 0.2f;
            var top = new float[end + Samples(tail)];

            float[] sweep = Filter(Noise(Spacing * run.Length + 0.05f, random), 900f, 6000f, 1.8f, Pass.Band);
            for (int i = 0; i < sweep.Length; i++)
            {
                float share = (float)i / sweep.Length;
                sweep[i] *= share * share;
            }
            Mix(top, sweep, 0, 0.12f + 0.08f * lines);
            for (int n = 0; n < run.Length; n++)
            {
                int start = Samples(n * Spacing);
                AddTone(top, start, 0.16f, run[n], 0.35f, Wave.SuperSaw, 0.05f, false, 0f, 4200f);
                AddBell(top, start, 0.16f, run[n], 0.14f, 3f, 0.8f, 0.04f);
            }
            if (lines >= 2)
            {
                float[] chord = lines == 4 ? new[] { 523f, 784f, 1047f, 1319f, 1568f } : new[] { 1047f, 1319f, 1568f };
                foreach (float note in chord)
                    AddTone(top, end, tail, note, lines == 4 ? 0.2f : 0.22f, Wave.SuperSaw, Mathf.Min(tail * 0.35f, 0.3f), false, 0.01f, 4500f);
                AddBell(top, end, tail, 2093f, 0.12f, 2f, 1f, Mathf.Min(tail * 0.3f, 0.25f));
            }
            if (lines == 4)
                Crash(top, end, 0.25f, random);

            float[] data = Reverb(top, 0.6f, 0.22f + 0.04f * lines);
            Mix(data, Sweep(0.18f, 160f, 48f, Wave.Sine, 0.06f, 0f, 0.8f, random), 0, 0.7f);
            if (lines == 4)
                Mix(data, Sweep(0.6f, 110f, 40f, Wave.Sine, 0.22f, 0f, 1.2f, random), end, 0.9f);
            return Done(data, new[] { 0.62f, 0.7f, 0.8f, 0.92f }[lines - 1]);
        }

        // A climb: a riser under a fast supersaw arpeggio, landing on a wide chord with a kick.
        static float[] BuildLevelUp(System.Random random)
        {
            float[] run = { 523f, 659f, 784f, 1047f, 1319f, 1568f, 2093f };
            const float Spacing = 0.04f;
            int end = Samples(Spacing * run.Length);
            var top = new float[end + Samples(0.6f)];
            float[] riser = Filter(Noise(Spacing * run.Length, random), 800f, 6000f, 1.5f, Pass.Band);
            for (int i = 0; i < riser.Length; i++)
            {
                float share = (float)i / riser.Length;
                riser[i] *= share * share;
            }
            Mix(top, riser, 0, 0.35f);
            for (int n = 0; n < run.Length; n++)
            {
                int start = Samples(n * Spacing);
                AddTone(top, start, 0.14f, run[n], 0.38f, Wave.SuperSaw, 0.045f, false, 0f, 4000f);
                AddBell(top, start, 0.12f, run[n], 0.12f, 2f, 0.8f, 0.035f);
            }
            foreach (float note in new[] { 1047f, 1319f, 1568f, 2093f })
                AddTone(top, end, 0.6f, note, 0.2f, Wave.SuperSaw, 0.25f, false, 0.012f, 5000f);
            float[] data = Reverb(top, 0.6f, 0.3f);
            Mix(data, Sweep(0.2f, 150f, 45f, Wave.Sine, 0.07f, 0f, 0.8f, random), end, 0.6f);
            return Done(data, 0.75f);
        }

        // A power-down: three falling plucks, then a minor chord slowing to a stop like a tape, over a sub.
        static float[] BuildGameOver(System.Random random)
        {
            float[] plucks = { 659f, 523f, 440f };
            const float Spacing = 0.14f;
            int dive = Samples(Spacing * plucks.Length);
            var top = new float[dive + Samples(1.2f)];
            for (int n = 0; n < plucks.Length; n++)
                AddTone(top, Samples(n * Spacing), 0.2f, plucks[n], 0.45f, Wave.SuperSaw, 0.07f, false, 0f, 3000f);
            var chord = new float[Samples(1.1f)];
            foreach (float note in new[] { 220f, 262f, 330f })
                Mix(chord, Sweep(1.1f, note, note / 6f, Wave.SuperSaw, 0.5f, 0f, 0.3f, random), 0, 0.4f);
            Mix(top, Filter(chord, 4000f, 250f, 1.5f, Pass.Low), dive, 1f);
            float[] data = Reverb(top, 0.7f, 0.3f);
            Mix(data, Sweep(0.8f, 110f, 30f, Wave.Sine, 0.25f, 0f, 1f, random), dive, 0.8f);
            return Done(data, 0.75f);
        }

        // An explosion: a sharp crack, crackling debris and a long rumble that darkens, in a room, over a driven sub.
        static float[] BuildBomb(System.Random random)
        {
            var top = new float[Samples(1.2f)];
            Mix(top, Envelope(Filter(Noise(0.08f, random), 3000f, 1500f, 0.8f, Pass.High), 0.0003f, 0.012f), 0, 1f);
            float[] rumble = Envelope(Filter(Noise(1.2f, random), 2500f, 120f, 0.9f, Pass.Low), 0.004f, 0.3f);
            Mix(top, Saturate(rumble, 3f), 0, 0.9f);
            Mix(top, Filter(Debris(1f, 0.004f, random), 3000f, 1500f, 1.5f, Pass.Band), Samples(0.03f), 0.6f);
            float[] data = Reverb(top, 0.8f, 0.25f);
            Mix(data, Sweep(1f, 110f, 28f, Wave.Sine, 0.3f, 0f, 1.8f, random), 0, 1.3f);
            return Done(data, 1f);
        }

        // Lightning: a gated electric crackle, a falling laser and a short snap of sub.
        static float[] BuildZap(System.Random random)
        {
            float[] crackle = Noise(0.3f, random);
            for (int i = 0, on = 1; i < crackle.Length; on = 1 - on)
            {
                int run = random.Next(Samples(0.002f), Samples(0.015f));
                for (int k = 0; k < run && i < crackle.Length; k++, i++)
                    crackle[i] *= on == 1 ? 1f : 0.05f;
            }
            float[] data = Envelope(Filter(crackle, 2000f, 1200f, 0.8f, Pass.High), 0.001f, 0.08f);
            Mix(data, Sweep(0.28f, 2800f, 140f, Wave.Saw, 0.08f, 0f, 0.6f, random, 1f, 0.2f), 0, 0.5f);
            Mix(data, Sweep(0.15f, 100f, 40f, Wave.Sine, 0.05f, 0f, 1f, random), 0, 0.6f);
            return Done(data, 0.88f);
        }

        // A punch: a kick, a snappy crack and a short metallic ring.
        static float[] BuildBotHit(System.Random random)
        {
            float[] data = Sweep(0.18f, 240f, 60f, Wave.Sine, 0.05f, 0f, 1f, random);
            Mix(data, Envelope(Filter(Noise(0.12f, random), 1800f, 1200f, 0.8f, Pass.High), 0.0005f, 0.03f), 0, 0.7f);
            AddBell(data, 0, 0.18f, 620f, 0.25f, 1.41f, 2f, 0.04f);
            return Done(data, 0.8f);
        }

        // The bot falls: a supersaw chord diving like a tape stop, then the explosion and a crash.
        static float[] BuildBotDown(System.Random random)
        {
            var data = new float[Samples(1.6f)];
            foreach (float note in new[] { 440f, 523f, 659f })
                Mix(data, Sweep(0.5f, note, note / 5f, Wave.SuperSaw, 0.25f, 0f, 0.4f, random), 0, 0.35f);
            Filter(data, 5000f, 400f, 1.5f, Pass.Low);
            int boom = Samples(0.2f);
            Mix(data, BuildBomb(random), boom, 1f);
            Crash(data, boom, 0.18f, random);
            return Done(data, 1f);
        }

        // A coin: two bright notes, a square with a bell on top, in a small room.
        static float[] BuildCoin()
        {
            var data = new float[Samples(0.3f)];
            AddTone(data, 0, 0.06f, 1319f, 0.3f, Wave.Square, 0.04f, false);
            AddBell(data, 0, 0.06f, 1319f, 0.3f, 3f, 1f, 0.03f);
            int second = Samples(0.055f);
            AddTone(data, second, 0.24f, 1976f, 0.3f, Wave.Square, 0.07f, false);
            AddBell(data, second, 0.24f, 1976f, 0.35f, 2f, 1.2f, 0.08f);
            return Done(Reverb(data, 0.3f, 0.2f), 0.42f);
        }

        // --- effect building blocks -----------------------------------------------------------

        enum Pass { Low, Band, High }

        static int Samples(float seconds)
        {
            return (int)(seconds * Rate);
        }

        static float[] Noise(float seconds, System.Random random)
        {
            var data = new float[Samples(seconds)];
            for (int i = 0; i < data.Length; i++)
                data[i] = (float)random.NextDouble() * 2f - 1f;
            return data;
        }

        /// <summary>
        /// A resonant state-variable filter, run twice per sample to stay stable on high cutoffs. The cutoff glides
        /// exponentially from → to over the sound; a q above 1 rings at the cutoff.
        /// </summary>
        static float[] Filter(float[] data, float from, float to, float q, Pass mode)
        {
            float low = 0f, band = 0f, high = 0f, damping = 1f / Mathf.Max(0.5f, q);
            for (int i = 0; i < data.Length; i++)
            {
                float cutoff = Mathf.Min(from * Mathf.Pow(to / from, (float)i / data.Length), Rate * 0.3f);
                float f = 2f * Mathf.Sin(Mathf.PI * cutoff / (2f * Rate));
                for (int pass = 0; pass < 2; pass++)
                {
                    low += f * band;
                    high = data[i] - low - damping * band;
                    band += f * high;
                }
                data[i] = mode == Pass.Low ? low : mode == Pass.Band ? band : high;
            }
            return data;
        }

        /// <summary>A linear rise over attack seconds, then an exponential fall that reaches silence at the end.</summary>
        static float[] Envelope(float[] data, float attack, float decay)
        {
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                data[i] *= Mathf.Clamp01(t / attack) * Mathf.Exp(-Mathf.Max(0f, t - attack) / decay) * (1f - (float)i / data.Length);
            }
            return data;
        }

        static float[] Saturate(float[] data, float drive)
        {
            float norm = (float)Math.Tanh(drive);
            for (int i = 0; i < data.Length; i++)
                data[i] = (float)Math.Tanh(data[i] * drive) / norm;
            return data;
        }

        /// <summary>Sparse tiny bursts of noise, thinning out over time, like debris landing.</summary>
        static float[] Debris(float seconds, float chance, System.Random random)
        {
            var data = new float[Samples(seconds)];
            int burst = Samples(0.003f);
            for (int i = 0; i < data.Length - burst; i++)
            {
                float share = (float)i / data.Length;
                if (random.NextDouble() >= chance * (1f - share) * (1f - share))
                    continue;
                float gain = 0.3f + 0.7f * (float)random.NextDouble();
                for (int k = 0; k < burst; k++)
                    data[i + k] += gain * ((float)random.NextDouble() * 2f - 1f) * (1f - (float)k / burst);
            }
            return data;
        }

        /// <summary>A bell or glassy pluck by frequency modulation: the brightness fades faster than the note.</summary>
        static void AddBell(float[] data, int start, float seconds, float frequency, float gain, float ratio, float index, float decay)
        {
            int length = Samples(seconds);
            for (int i = 0; i < length && start + i < data.Length; i++)
            {
                float t = i / (float)Rate;
                float fade = Mathf.Exp(-t / decay);
                double modulator = index * fade * fade * Math.Sin(2.0 * Math.PI * frequency * ratio * t);
                float envelope = Mathf.Clamp01(i / (0.001f * Rate)) * fade * (1f - (float)i / length);
                data[start + i] += gain * envelope * (float)Math.Sin(2.0 * Math.PI * frequency * t + modulator);
            }
        }

        /// <summary>
        /// A small, slightly dark room (four combs, then two all-passes), mixed under the dry sound. The result is
        /// longer by the tail, which fades to silence.
        /// </summary>
        static float[] Reverb(float[] data, float tail, float mix)
        {
            var result = new float[data.Length + Samples(tail)];
            var wet = new float[result.Length];
            foreach (int delay in new[] { 558, 594, 638, 678 })
            {
                var buffer = new float[delay];
                float feedback = Mathf.Pow(0.001f, delay / (tail * Rate)), store = 0f;
                for (int i = 0; i < result.Length; i++)
                {
                    float output = buffer[i % delay];
                    store = output * 0.7f + store * 0.3f;
                    buffer[i % delay] = (i < data.Length ? data[i] : 0f) + store * feedback;
                    wet[i] += output * 0.25f;
                }
            }
            foreach (int delay in new[] { 278, 220 })
            {
                var buffer = new float[delay];
                for (int i = 0; i < wet.Length; i++)
                {
                    float delayed = buffer[i % delay], input = wet[i];
                    buffer[i % delay] = input + delayed * 0.5f;
                    wet[i] = delayed - input;
                }
            }
            int fade = Samples(0.03f);
            for (int i = 0; i < result.Length; i++)
            {
                float sample = (i < data.Length ? data[i] : 0f) + wet[i] * mix;
                result[i] = sample * Mathf.Clamp01((result.Length - i) / (float)fade);
            }
            return result;
        }

        // --- music ----------------------------------------------------------------------------

        const float Bpm = 126f;
        const float Sixteenth = 60f / Bpm / 4f;

        /// <summary>
        /// An original electronic loop in the EDM style: rolling filtered bass, a sub, off-beat supersaw stabs
        /// and a plucked arpeggio, all pumping against the beat, with light drums.
        /// The "drive" layer is the same length and holds the heavy drums only; it is faded in as the game heats up.
        /// </summary>
        static float[] BuildMusic(bool drive, System.Random random)
        {
            int[] roots = { 45, 41, 48, 43 };                    // A, F, C, G
            int[][] chords =
            {
                new[] { 69, 72, 76 },
                new[] { 65, 69, 72 },
                new[] { 67, 72, 76 },
                new[] { 67, 71, 74 },
            };
            int[] arp = { 0, 1, 2, 3, 2, 1, 0, 1, 0, 1, 2, 3, 2, 1, 2, 3 };
            const int Bars = 8, Steps = 16;
            var data = new float[(int)(Bars * Steps * Sixteenth * Rate)];

            // Synths first, so the pump below shapes them and not the drums.
            if (!drive)
            {
                for (int bar = 0; bar < Bars; bar++)
                {
                    int chordIndex = bar % roots.Length;
                    int[] chord = chords[chordIndex];
                    bool secondHalf = bar >= Bars / 2;
                    for (int step = 0; step < Steps; step++)
                    {
                        int start = (int)((bar * Steps + step) * Sixteenth * Rate);
                        int root = roots[chordIndex];
                        // Rolling bass: every sixteenth except the one the kick takes.
                        if (step % 4 != 0)
                            AddTone(data, start, 0.1f, Midi(root), 0.42f, Wave.Saw, 0.07f, true, 0f, 750f);
                        if (step % 4 == 0)
                            AddTone(data, start, 0.42f, Midi(root - 12), 0.4f, Wave.Sine, 0.3f, true);
                        // Off-beat stabs, the classic lift of the style.
                        if (step % 4 == 2)
                        {
                            foreach (int note in chord)
                                AddTone(data, start, 0.15f, Midi(note - 12), 0.2f, Wave.SuperSaw, 0.08f, true, 0f, 2600f);
                        }
                        // The pluck arpeggio comes in at half speed, then plays every sixteenth the second time round.
                        if (secondHalf || step % 2 == 0)
                        {
                            int tone = arp[step];
                            int note = tone == 3 ? chord[0] + 12 : chord[tone];
                            AddTone(data, start, 0.14f, Midi(note), secondHalf ? 0.16f : 0.12f, Wave.Saw, 0.06f, true, 0f, 3200f);
                        }
                    }
                }
                Pump(data, (int)(4 * Sixteenth * Rate), 0.6f, 0.11f);
            }

            for (int bar = 0; bar < Bars; bar++)
            {
                bool turnaround = bar % roots.Length == roots.Length - 1;
                for (int step = 0; step < Steps; step++)
                {
                    int start = (int)((bar * Steps + step) * Sixteenth * Rate);
                    if (!drive)
                    {
                        if (step == 0 || step == 8)
                            Kick(data, start, 0.65f, random);
                        if (step % 4 == 2)
                            Hat(data, start, 0.14f, 0.012f, random);
                        continue;
                    }
                    if (step % 4 == 0)
                        Kick(data, start, 1f, random);
                    if (step == 4 || step == 12)
                        Clap(data, start, 0.6f, random);
                    Hat(data, start, step % 4 == 2 ? 0.26f : 0.09f, step % 4 == 2 ? 0.05f : 0.01f, random);
                    // A clap roll and a noise rise lead into each new round of the chords; a crash marks its start.
                    if (turnaround && step >= 8)
                        Clap(data, start, 0.15f + (step - 8) * 0.04f, random);
                    if (turnaround && step == 0)
                        Riser(data, start, Steps * Sixteenth, 0.32f, random);
                    if (bar % roots.Length == 0 && step == 0)
                        Crash(data, start, 0.22f, random);
                }
            }
            return Done(data, 0.9f);
        }

        static void Kick(float[] data, int start, float gain, System.Random random)
        {
            int length = (int)(0.25f * Rate);
            double phase = 0;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                phase += 2.0 * Math.PI * (45f + 115f * Mathf.Exp(-t / 0.03f)) / Rate;
                float body = (float)Math.Tanh(Math.Sin(phase) * 2.0) * Mathf.Exp(-t / 0.11f) * (1f - (float)i / length);
                float click = i < 90 ? ((float)random.NextDouble() * 2f - 1f) * (1f - i / 90f) * 0.4f : 0f;
                Add(data, start + i, gain * (body + click));
            }
        }

        static void Snare(float[] data, int start, float gain, System.Random random)
        {
            int length = (int)(0.18f * Rate);
            float smooth = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                smooth += 0.6f * (((float)random.NextDouble() * 2f - 1f) - smooth);
                float tone = Mathf.Sin(2f * Mathf.PI * 190f * t) * Mathf.Exp(-t / 0.04f) * 0.5f;
                float fade = 1f - (float)i / length;
                Add(data, start + i, gain * fade * (smooth * Mathf.Exp(-t / 0.06f) + tone));
            }
        }

        static void Hat(float[] data, int start, float gain, float decay, System.Random random)
        {
            int length = (int)((decay * 4f + 0.01f) * Rate);
            float previous = 0f;
            for (int i = 0; i < length; i++)
            {
                float noise = (float)random.NextDouble() * 2f - 1f;
                float bright = noise - previous;
                previous = noise;
                float t = i / (float)Rate;
                Add(data, start + i, gain * 0.6f * bright * Mathf.Exp(-t / decay) * (1f - (float)i / length));
            }
        }

        // Three quick bursts of noise and a tail, like hands clapping together.
        static void Clap(float[] data, int start, float gain, System.Random random)
        {
            int length = (int)(0.16f * Rate), gap = (int)(0.011f * Rate);
            float low = 0f, previous = 0f;
            for (int i = 0; i < length; i++)
            {
                low += 0.45f * (((float)random.NextDouble() * 2f - 1f) - low);
                float band = low - previous;
                previous = low;
                float t = i / (float)Rate;
                float burst = i < gap * 3 ? Mathf.Exp(-(i % gap) / (float)Rate / 0.004f) : Mathf.Exp(-(t - gap * 3f / Rate) / 0.07f);
                Add(data, start + i, gain * 2.2f * band * burst * (1f - (float)i / length));
            }
        }

        static void Crash(float[] data, int start, float gain, System.Random random)
        {
            int length = (int)(1.2f * Rate);
            float previous = 0f;
            for (int i = 0; i < length; i++)
            {
                float noise = (float)random.NextDouble() * 2f - 1f;
                float bright = noise - previous * 0.5f;
                previous = noise;
                float t = i / (float)Rate;
                Add(data, start + i, gain * bright * Mathf.Exp(-t / 0.35f) * (1f - (float)i / length));
            }
        }

        // Sidechain-style pumping: the level dips on every beat and swells back up.
        static void Pump(float[] data, int beat, float depth, float release)
        {
            for (int i = 0; i < data.Length; i++)
            {
                float since = (i % beat) / (float)Rate;
                data[i] *= 1f - depth * Mathf.Exp(-since / release);
            }
        }

        static void Riser(float[] data, int start, float seconds, float gain, System.Random random)
        {
            int length = (int)(seconds * Rate);
            float smooth = 0f;
            for (int i = 0; i < length; i++)
            {
                float share = (float)i / length;
                smooth += Mathf.Lerp(0.03f, 0.8f, share) * (((float)random.NextDouble() * 2f - 1f) - smooth);
                Add(data, start + i, gain * smooth * share * share);
            }
        }

        // --- building blocks ------------------------------------------------------------------

        static float Midi(int note)
        {
            return 440f * Mathf.Pow(2f, (note - 69) / 12f);
        }

        /// <summary>One sample of a wave. Harmonics stop below the Nyquist limit, so high notes stay clean.</summary>
        static float Shape(Wave wave, double phase, float frequency)
        {
            if (wave == Wave.Sine)
                return (float)Math.Sin(phase);
            if (wave == Wave.SuperSaw)
                return (Shape(Wave.Saw, phase * 0.988, frequency) + Shape(Wave.Saw, phase, frequency) + Shape(Wave.Saw, phase * 1.012, frequency)) * 0.45f;
            int limit = Mathf.Max(1, (int)(Rate * 0.45f / Mathf.Max(1f, frequency)));
            double sum = 0;
            if (wave == Wave.Square)
            {
                for (int k = 1; k <= Mathf.Min(limit, 9); k += 2)
                    sum += Math.Sin(k * phase) / k;
                return (float)(sum * 1.1);
            }
            for (int k = 1; k <= Mathf.Min(limit, 8); k++)
                sum += Math.Sin(k * phase) / k;
            return (float)(sum * 0.6);
        }

        /// <summary>
        /// A pitch glide (exponential, from → to) or filtered noise (noise 1), with a sharp attack and a fast,
        /// exponential fall. drive saturates for punch; jitter makes the pitch crackle; lowpass 1 keeps noise bright.
        /// </summary>
        static float[] Sweep(float seconds, float from, float to, Wave wave, float decay, float noise, float drive,
            System.Random random, float lowpass = 1f, float jitter = 0f)
        {
            int count = (int)(seconds * Rate);
            var data = new float[count];
            double phase = 0;
            float smooth = 0f;
            float driveGain = 1f + drive * 4f, driveNorm = (float)Math.Tanh(driveGain);
            for (int i = 0; i < count; i++)
            {
                float share = (float)i / count, t = i / (float)Rate;
                float frequency = from * Mathf.Pow(to / from, share);
                if (jitter > 0f)
                    frequency *= 1f + jitter * ((float)random.NextDouble() * 2f - 1f);
                phase += 2.0 * Math.PI * frequency / Rate;
                float sample = noise < 1f ? Shape(wave, phase, frequency) : 0f;
                if (noise > 0f)
                {
                    smooth += lowpass * (((float)random.NextDouble() * 2f - 1f) - smooth);
                    sample = Mathf.Lerp(sample, smooth, noise);
                }
                if (drive > 0f)
                    sample = (float)Math.Tanh(sample * driveGain) / driveNorm;
                float envelope = Mathf.Clamp01(i / (0.002f * Rate)) * Mathf.Exp(-t / decay) * (1f - share);
                data[i] = sample * envelope;
            }
            return data;
        }

        /// <param name="cutoff">A low-pass filter in hertz that closes as the note fades, for a pluck; 0 leaves the tone bright.</param>
        static void AddTone(float[] data, int start, float seconds, float frequency, float gain, Wave wave, float decay, bool wrap,
            float vibrato = 0f, float cutoff = 0f)
        {
            int length = (int)(seconds * Rate);
            float filtered = 0f;
            for (int i = 0; i < length; i++)
            {
                int index = start + i;
                if (index >= data.Length)
                {
                    if (!wrap)
                        return;
                    index -= data.Length;
                }
                float t = i / (float)Rate;
                double phase = 2.0 * Math.PI * frequency * t;
                if (vibrato > 0f)
                    phase += vibrato * frequency / 6f * Math.Sin(2.0 * Math.PI * 6.0 * t);
                float envelope = Mathf.Clamp01(i / (0.003f * Rate)) * Mathf.Exp(-t / decay) * (1f - (float)i / length);
                float sample = Shape(wave, phase, frequency);
                if (cutoff > 0f)
                {
                    float open = cutoff * (0.25f + 0.75f * Mathf.Exp(-t / decay));
                    filtered += (1f - Mathf.Exp(-2f * Mathf.PI * open / Rate)) * (sample - filtered);
                    sample = filtered;
                }
                data[index] += gain * envelope * sample;
            }
        }

        // Adds one sample; past the end it wraps, so loops stay seamless.
        static void Add(float[] data, int index, float value)
        {
            data[index % data.Length] += value;
        }

        static void Mix(float[] target, float[] source, int offset, float gain)
        {
            for (int i = 0; i < source.Length && offset + i < target.Length; i++)
                target[offset + i] += source[i] * gain;
        }

        static void LowPass(float[] data, float cutoff)
        {
            float a = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / Rate), state = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                state += a * (data[i] - state);
                data[i] = state;
            }
        }

        static float[] Done(float[] data, float peak)
        {
            float max = 0.0001f;
            foreach (float sample in data)
                max = Mathf.Max(max, Mathf.Abs(sample));
            float scale = peak / max;
            for (int i = 0; i < data.Length; i++)
                data[i] *= scale;
            return data;
        }
    }

    public enum GameStateForAudio { Playing, Paused, Stopped }
}
