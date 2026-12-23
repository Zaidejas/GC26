using System.Collections;
using UnityEngine;

namespace GC26.Subwaysurfers
{
    // Фоновая музыка без аудиофайлов: лёгкий электронный бит 124 BPM в ля миноре синтезируется на лету.
    // В меню играют только пэд, бас и мягкое арпеджио, в забеге добавляются барабаны,
    // после поимки музыка приглушается. Компонент висит на корне игры, а не на забеге,
    // поэтому трек не обрывается при рестарте. M — выключить/включить музыку.
    //
    // В браузере (WebGL) OnAudioFilterRead не работает, поэтому там тот же синтезатор
    // при запуске записывает два зацикленных клипа — «меню» и «забег» — и звуки подбора,
    // а смена настроения делается плавным переходом громкости между клипами.
    public class Music : MonoBehaviour
    {
        public enum Mood { Menu, Run, Caught }
        public enum Sfx { Coin, Magnet, Energy }

        const string MutedKey = "music_muted";
        const float Bpm = 124f;
        const float MasterVolume = 0.16f;

        public bool Muted { get; private set; }

        // 8 тактов: Am F C G Am F G E. Аккорд — три ноты (MIDI), бас — отдельный корень
        static readonly int[][] Chords =
        {
            new[] { 57, 60, 64 }, new[] { 57, 60, 65 }, new[] { 55, 60, 64 }, new[] { 55, 59, 62 },
            new[] { 57, 60, 64 }, new[] { 57, 60, 65 }, new[] { 55, 59, 62 }, new[] { 56, 59, 64 },
        };
        static readonly int[] BassRoots = { 45, 41, 48, 43, 45, 41, 43, 40 };
        static readonly int[] ArpA = { 0, 1, 2, 3, 4, 3, 2, 1 };
        static readonly int[] ArpB = { 0, 2, 1, 3, 2, 4, 3, 5 };

        // Главный поток задаёт цели, аудиопоток плавно их догоняет
        float targetDrums, targetBright = 0.5f, targetVolume;
        float volume;
        Mood mood = Mood.Menu;

        bool ready;
        float sr, smooth;
        Synth synth;

        // Звуки подбора — очень тихие и не зависят от выключения музыки.
        // Главный поток ставит флаг, аудиопоток запускает голос
        const float SfxVolume = 0.05f;
        volatile bool wantCoin, wantMagnet, wantEnergy;
        float coinT = 9f, magnetT = 9f, energyT = 9f;
        double coinPhase, magnetPhase, energyPhase;
        uint sfxNoise = 0x9E3779B9u;

#if UNITY_WEBGL && !UNITY_EDITOR
        const bool Prerendered = true;
#else
        const bool Prerendered = false;
#endif
        AudioSource menuSource, runSource, sfxSource;
        AudioClip coinClip, magnetClip, energyClip;
        float menuVol, runVol;

        public void SetMood(Mood mood)
        {
            this.mood = mood;
            ApplyTargets();
        }

        public void Play(Sfx sfx)
        {
            if (Prerendered)
            {
                if (sfxSource == null) return;
                AudioClip clip = sfx == Sfx.Coin ? coinClip : sfx == Sfx.Magnet ? magnetClip : energyClip;
                if (clip != null) sfxSource.PlayOneShot(clip);
                return;
            }
            switch (sfx)
            {
                case Sfx.Coin: wantCoin = true; break;
                case Sfx.Magnet: wantMagnet = true; break;
                case Sfx.Energy: wantEnergy = true; break;
            }
        }

        float SfxNoise()
        {
            sfxNoise ^= sfxNoise << 13;
            sfxNoise ^= sfxNoise >> 17;
            sfxNoise ^= sfxNoise << 5;
            return sfxNoise / 2147483648f - 1f;
        }

        // Монета — короткий звонкий «дзынь» из двух нот; конспект — три ноты вверх, как колокольчик;
        // энергетик — шипящий свист вверх
        float SfxSample(float invSr)
        {
            if (wantCoin) { wantCoin = false; coinT = 0f; coinPhase = 0; }
            if (wantMagnet) { wantMagnet = false; magnetT = 0f; magnetPhase = 0; }
            if (wantEnergy) { wantEnergy = false; energyT = 0f; energyPhase = 0; }
            float sum = 0f;

            if (coinT < 0.2f)
            {
                float f = coinT < 0.05f ? 1568f : 2093f;
                coinPhase += f * invSr;
                sum += Mathf.Sin((float)(coinPhase * 2.0 * System.Math.PI)) * Mathf.Exp(-coinT * 22f) * 0.7f;
                coinT += invSr;
            }
            if (magnetT < 0.45f)
            {
                int note = Mathf.Min(2, (int)(magnetT / 0.08f));
                float f = note == 0 ? 1047f : note == 1 ? 1319f : 1568f;
                float local = magnetT - note * 0.08f;
                magnetPhase += f * invSr;
                float tri = 1f - 4f * Mathf.Abs((float)(magnetPhase - System.Math.Floor(magnetPhase)) - 0.5f);
                sum += tri * Mathf.Exp(-local * (note == 2 ? 9f : 25f)) * 0.8f;
                magnetT += invSr;
            }
            if (energyT < 0.35f)
            {
                float f = 300f * Mathf.Pow(2f, energyT * 9f);
                energyPhase += f * invSr;
                float tri = 1f - 4f * Mathf.Abs((float)(energyPhase - System.Math.Floor(energyPhase)) - 0.5f);
                float env = Mathf.Min(1f, energyT * 60f) * Mathf.Exp(-energyT * 7f);
                sum += (tri * 0.7f + SfxNoise() * 0.25f) * env;
                energyT += invSr;
            }
            return sum * SfxVolume;
        }

        public void ToggleMute()
        {
            Muted = !Muted;
            PlayerPrefs.SetInt(Progress.PrefsKey(MutedKey), Muted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyTargets();
        }

        void Awake()
        {
            Muted = PlayerPrefs.GetInt(Progress.PrefsKey(MutedKey), 0) == 1;
            // В браузере клипы пишутся заранее: 22 кГц хватает и вдвое быстрее
            sr = Prerendered ? 22050f : AudioSettings.outputSampleRate;
            smooth = 1f / (sr * 0.6f);
            ApplyTargets();

            var source = gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 0f;
            if (Prerendered)
            {
                menuSource = source;
                runSource = gameObject.AddComponent<AudioSource>();
                sfxSource = gameObject.AddComponent<AudioSource>();
                foreach (var s in new[] { menuSource, runSource, sfxSource })
                {
                    s.spatialBlend = 0f;
                    s.playOnAwake = false;
                }
                menuSource.loop = runSource.loop = true;
                menuSource.volume = runSource.volume = 0f;
                StartCoroutine(RenderClips());
                return;
            }

            synth = new Synth(sr, 0f, 0.5f);
            ready = true;

            // Беззвучный зацикленный клип держит источник активным, звук пишет OnAudioFilterRead
            source.clip = AudioClip.Create("silence", (int)sr, 1, (int)sr, false);
            source.loop = true;
            source.Play();
        }

        void Update()
        {
            if (!Prerendered || menuSource == null) return;

            float menuTarget = Muted ? 0f : mood == Mood.Menu ? 0.75f : mood == Mood.Caught ? 0.5f : 0f;
            float runTarget = Muted || mood != Mood.Run ? 0f : 1f;
            float k = Mathf.Min(1f, Time.unscaledDeltaTime / 0.6f);
            menuVol += (menuTarget - menuVol) * k;
            runVol += (runTarget - runVol) * k;
            menuSource.volume = menuVol * MasterVolume;
            runSource.volume = runVol * MasterVolume;
        }

        // Запись клипов по частям, чтобы не замораживать кадр
        IEnumerator RenderClips()
        {
            coinClip = RenderSfx("coin", () => wantCoin = true, 0.22f);
            magnetClip = RenderSfx("magnet", () => wantMagnet = true, 0.47f);
            energyClip = RenderSfx("energy", () => wantEnergy = true, 0.37f);

            float[] menu = null, run = null;
            yield return RenderLoop(0f, 0.45f, data => menu = data);
            yield return RenderLoop(1f, 1f, data => run = data);

            menuSource.clip = AudioClip.Create("music_menu", menu.Length, 1, (int)sr, false);
            menuSource.clip.SetData(menu, 0);
            runSource.clip = AudioClip.Create("music_run", run.Length, 1, (int)sr, false);
            runSource.clip.SetData(run, 0);
            menuSource.Play();
            runSource.Play();
        }

        AudioClip RenderSfx(string name, System.Action trigger, float seconds)
        {
            int n = (int)(sr * seconds);
            var data = new float[n];
            float invSr = 1f / sr;
            trigger();
            // Громкость сразу в клипе: источник звуков играет с громкостью 1
            for (int i = 0; i < n; i++) data[i] = SfxSample(invSr);
            var clip = AudioClip.Create(name, n, 1, (int)sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Полный круг: 4 части по 8 тактов. Сначала проигрываем один круг вхолостую,
        // чтобы эхо и фазы на стыке совпали и цикл не щёлкал
        IEnumerator RenderLoop(float drums, float bright, System.Action<float[]> done)
        {
            var s = new Synth(sr, drums, bright);
            int length = (int)System.Math.Round(s.SamplesPerStep * 16 * 32);
            var data = new float[length];
            const int Chunk = 32768;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < length; i += Chunk)
                {
                    int end = Mathf.Min(length, i + Chunk);
                    for (int j = i; j < end; j++) data[j] = s.Next();
                    yield return null;
                }
            }
            done(data);
        }

        void ApplyTargets()
        {
            switch (mood)
            {
                case Mood.Menu: targetDrums = 0f; targetBright = 0.45f; targetVolume = 0.75f; break;
                case Mood.Run: targetDrums = 1f; targetBright = 1f; targetVolume = 1f; break;
                case Mood.Caught: targetDrums = 0f; targetBright = 0.1f; targetVolume = 0.5f; break;
            }
            if (Muted) targetVolume = 0f;
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (!ready) return;

            float invSr = 1f / sr;
            synth.UpdateCoefs();
            for (int i = 0; i < data.Length; i += channels)
            {
                synth.drums += (targetDrums - synth.drums) * smooth;
                synth.bright += (targetBright - synth.bright) * smooth;
                volume += (targetVolume - volume) * smooth;

                float output = synth.Next() * MasterVolume * volume + SfxSample(invSr);
                for (int c = 0; c < channels; c++) data[i + c] = output;
            }
        }

        // Сам синтезатор: всё состояние голосов в одном объекте, чтобы его можно было
        // и играть вживую, и записывать в клип с чистого листа
        class Synth
        {
            public float drums, bright;
            public readonly double SamplesPerStep;

            readonly float sr, invSr;
            double stepTimer;
            int step = 15, bar = -1;
            uint noiseState = 0x12345678u;

            readonly float[] padFreq = new float[3];
            readonly double[] padPhase = new double[6];
            float padLp;
            float bassFreq, bassEnv, bassDecay, bassLp;
            double bassPhase;
            float kickEnv, kickPitch;
            readonly float kickDecay, kickPitchDecay;
            double kickPhase;
            float snareEnv, snareLp1, snareLp2;
            readonly float snareDecay;
            float hatEnv, hatAmp, hatLp;
            readonly float hatDecay;
            float arpFreq, arpEnv, arpLp;
            readonly float arpDecay;
            double arpPhase;
            readonly float[] delay;
            int delayPos;

            float padCoef, bassCoef, arpCoef, snareLo, snareHi, hatCoef;
            float coefBright = -1f;

            public Synth(float sampleRate, float drums, float bright)
            {
                sr = sampleRate;
                invSr = 1f / sr;
                this.drums = drums;
                this.bright = bright;
                SamplesPerStep = sr * 60.0 / Bpm / 4.0;
                kickDecay = Decay(9f);
                kickPitchDecay = Decay(32f);
                snareDecay = Decay(18f);
                hatDecay = Decay(70f);
                arpDecay = Decay(11f);
                delay = new float[(int)(SamplesPerStep * 3)];   // эхо арпеджио на 3/16
                SetChord(0);
                UpdateCoefs();
            }

            float Decay(float perSecond) => Mathf.Exp(-perSecond / sr);

            static float MidiToHz(int note) => 440f * Mathf.Pow(2f, (note - 69) / 12f);

            static float Coef(float cutoff, float sampleRate) => 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / sampleRate);

            public void UpdateCoefs()
            {
                if (Mathf.Abs(bright - coefBright) < 0.001f) return;
                coefBright = bright;
                padCoef = Coef(450f + 1300f * bright, sr);
                bassCoef = Coef(280f + 520f * bright, sr);
                arpCoef = Coef(1200f + 2200f * bright, sr);
                snareLo = Coef(500f, sr);
                snareHi = Coef(3500f, sr);
                hatCoef = Coef(6000f, sr);
            }

            float Noise()
            {
                noiseState ^= noiseState << 13;
                noiseState ^= noiseState >> 17;
                noiseState ^= noiseState << 5;
                return noiseState / 2147483648f - 1f;
            }

            void SetChord(int index)
            {
                int[] chord = Chords[index];
                for (int i = 0; i < 3; i++) padFreq[i] = MidiToHz(chord[i]);
            }

            // Шестнадцатая доля: здесь решаем, какие голоса звучат
            void Step()
            {
                step = (step + 1) % 16;
                if (step == 0) bar++;
                int chordIndex = bar % 8;
                int section = (bar / 8) % 4;
                if (step == 0) SetChord(chordIndex);

                bool running = drums > 0.5f;
                if (drums > 0.05f)
                {
                    bool breakdown = section == 3 && chordIndex == 7;   // такт без бочки перед новым кругом
                    if (step % 4 == 0 && !breakdown) { kickEnv = drums; kickPitch = 1f; kickPhase = 0; }
                    if (step == 4 || step == 12) snareEnv = drums;
                    if (step % 4 == 2) { hatEnv = drums; hatAmp = 1f; }
                    else if (section == 2 && step % 2 == 1) { hatEnv = drums; hatAmp = 0.35f; }
                }

                float root = MidiToHz(BassRoots[chordIndex]);
                if (running && step % 2 == 0)
                {
                    bassFreq = step % 4 == 2 ? root * 2f : root;   // ровные восьмые с октавой на слабых долях
                    bassEnv = 1f;
                    bassDecay = Decay(7f);
                }
                else if (!running && (step == 0 || step == 8))
                {
                    bassFreq = root;
                    bassEnv = 1f;
                    bassDecay = Decay(1.2f);
                }

                // В забеге первая часть круга без арпеджио, чтобы музыка «дышала»
                bool arpOn = !running || section != 0;
                if (arpOn && (running || step % 2 == 0))
                {
                    int[] pattern = section == 2 ? ArpB : ArpA;
                    int idx = pattern[step % 8];
                    int[] chord = Chords[chordIndex];
                    int note = chord[idx % 3] + 12 * (idx / 3) + 12;
                    arpFreq = MidiToHz(note);
                    arpEnv = running ? 1f : 0.7f;
                }
            }

            // Один сэмпл микса после мягкого ограничения, без общей громкости
            public float Next()
            {
                stepTimer -= 1.0;
                if (stepTimer <= 0.0)
                {
                    stepTimer += SamplesPerStep;
                    Step();
                }

                // Бочка: синус с падающей высотой
                kickPhase += (45f + 95f * kickPitch) * invSr;
                float kick = Mathf.Sin((float)(kickPhase * 2.0 * System.Math.PI)) * kickEnv;
                kickEnv *= kickDecay;
                kickPitch *= kickPitchDecay;
                float duck = 1f - 0.55f * kickEnv;   // бас и пэд уступают место бочке

                // Малый и хэт: отфильтрованный шум
                float n = Noise();
                snareLp1 += snareHi * (n - snareLp1);
                snareLp2 += snareLo * (n - snareLp2);
                float snare = (snareLp1 - snareLp2) * snareEnv;
                snareEnv *= snareDecay;
                hatLp += hatCoef * (n - hatLp);
                float hat = (n - hatLp) * hatEnv * hatAmp;
                hatEnv *= hatDecay;

                // Бас: пила через фильтр
                bassPhase += bassFreq * invSr;
                if (bassPhase >= 1.0) bassPhase -= 1.0;
                bassLp += bassCoef * ((float)(2.0 * bassPhase - 1.0) * bassEnv - bassLp);
                bassEnv *= bassDecay;

                // Пэд: три ноты по две слегка расстроенные пилы
                float pad = 0f;
                for (int v = 0; v < 6; v++)
                {
                    double f = padFreq[v >> 1] * (v % 2 == 0 ? 1.0 : 1.004);
                    padPhase[v] += f * invSr;
                    if (padPhase[v] >= 1.0) padPhase[v] -= 1.0;
                    pad += (float)(2.0 * padPhase[v] - 1.0);
                }
                padLp += padCoef * (pad / 6f - padLp);

                // Арпеджио: треугольник с короткой атакой и эхом
                arpPhase += arpFreq * invSr;
                if (arpPhase >= 1.0) arpPhase -= 1.0;
                float tri = 1f - 4f * Mathf.Abs((float)arpPhase - 0.5f);
                arpLp += arpCoef * (tri * arpEnv - arpLp);
                arpEnv *= arpDecay;
                float echo = delay[delayPos];
                delay[delayPos] = arpLp + echo * 0.35f;
                delayPos = (delayPos + 1) % delay.Length;
                float arp = arpLp + echo * 0.3f;

                float mix = kick * 0.85f + snare * 0.5f + hat * 0.18f
                          + bassLp * 0.38f * duck + padLp * 0.32f * (0.8f + 0.2f * duck) + arp * 0.13f;
                return mix / (1f + Mathf.Abs(mix));   // мягкое ограничение без щелчков
            }
        }
    }
}
