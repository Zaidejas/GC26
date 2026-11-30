using GC26.Core;
using UnityEngine;
using UnityEngine.UI;

namespace GC26.Minesweeper
{
    // Settings (GDD 6.9) and sounds (GDD 7). The settings pop-up opens from the level screen and from
    // pause, and has two switches, remembered with PlayerPrefs: Sound and Vibration.
    // Every sound is made in code (short tones), so the game ships no outside audio files.
    public partial class MinesweeperGame
    {
        enum Sfx { Open, Flood, Flag, Win, Lose }

        const int SampleRate = 44100;
        const float SoundVolume = 0.6f;

        GameObject settingsOverlay;
        Text soundLabel, vibrationLabel;
        bool settingsFromPause;                  // closing it goes back to the pause menu
        AudioSource audioSource;
        AudioClip[] clips;

        string SoundKey => MicrogameSave.Key(Id, "sound");
        string VibrationKey => MicrogameSave.Key(Id, "vibration");
        bool SoundOn => PlayerPrefs.GetInt(SoundKey, 1) == 1;
        bool VibrationOn => PlayerPrefs.GetInt(VibrationKey, 1) == 1;

        // ---- sounds

        void PlaySound(Sfx sfx)
        {
            if (!SoundOn) return;
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
                clips = MakeClips();
            }
            audioSource.PlayOneShot(clips[(int)sfx], SoundVolume);
        }

        static AudioClip[] MakeClips() => new[]
        {
            Tone("open", 0.05f, t => Mathf.Sin(2f * Mathf.PI * 880f * t), 60f),                        // soft click
            Tone("flood", 0.16f, t => Mathf.Sin(2f * Mathf.PI * (500f + 4000f * t) * t), 18f),          // short rising sweep
            Tone("flag", 0.04f, t => Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 1400f * t)) * 0.35f, 70f),    // tick
            Notes("win", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, new[] { 0.11f, 0.11f, 0.11f, 0.3f }),
            Tone("lose", 0.45f, t => 0.7f * Mathf.Sign(Mathf.Sin(2f * Mathf.PI * (190f - 160f * t) * t)) * 0.5f
                                     + 0.3f * (Mathf.PerlinNoise(t * 3000f, 0.5f) * 2f - 1f), 5f),       // low buzz
        };

        // A sound "wave(t)" (t in seconds) lasting "seconds", fading out with speed "decay".
        static AudioClip Tone(string name, float seconds, System.Func<float, float> wave, float decay)
        {
            int n = Mathf.CeilToInt(seconds * SampleRate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float attack = Mathf.Clamp01(i / (SampleRate * 0.003f));     // 3 ms fade-in: no click at the start
                data[i] = wave(t) * Mathf.Exp(-decay * t) * attack;
            }
            var clip = AudioClip.Create("gc26_minesweeper_" + name, n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // A little tune: one sine note after another.
        static AudioClip Notes(string name, float[] freqs, float[] lengths)
        {
            int total = 0;
            foreach (float l in lengths) total += Mathf.CeilToInt(l * SampleRate);
            var data = new float[total];
            int pos = 0;
            for (int k = 0; k < freqs.Length; k++)
            {
                int n = Mathf.CeilToInt(lengths[k] * SampleRate);
                for (int i = 0; i < n; i++)
                {
                    float t = (float)i / SampleRate;
                    float env = Mathf.Clamp01(i / (SampleRate * 0.005f)) * Mathf.Exp(-6f * t);
                    data[pos + i] = 0.6f * Mathf.Sin(2f * Mathf.PI * freqs[k] * t) * env;
                }
                pos += n;
            }
            var clip = AudioClip.Create("gc26_minesweeper_" + name, total, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // ---- settings pop-up

        void ShowSettings()
        {
            settingsFromPause = pauseOverlay.activeSelf;
            pauseOverlay.SetActive(false);
            CancelPress();
            HideHint();
            RefreshSettings();
            settingsOverlay.SetActive(true);
        }

        void HideSettings()
        {
            settingsOverlay.SetActive(false);
            if (settingsFromPause && InGame) pauseOverlay.SetActive(true);
            settingsFromPause = false;
        }

        void ToggleSound()
        {
            PlayerPrefs.SetInt(SoundKey, SoundOn ? 0 : 1);
            PlayerPrefs.Save();
            RefreshSettings();
            PlaySound(Sfx.Open);                 // a click to show it's on
        }

        void ToggleVibration()
        {
            PlayerPrefs.SetInt(VibrationKey, VibrationOn ? 0 : 1);
            PlayerPrefs.Save();
            RefreshSettings();
            Vibrate();                            // a buzz to show it's on (phones only)
        }

        void RefreshSettings()
        {
            soundLabel.text = $"Sound: {(SoundOn ? "On" : "Off")}";
            vibrationLabel.text = $"Vibration: {(VibrationOn ? "On" : "Off")}";
        }

        void BuildSettings(RectTransform app)
        {
            RectTransform dialog = MakeOverlay(app, "Settings", out settingsOverlay, closeOnTap: false);
            AddText(NewRect("Title", dialog), "Settings", 64, TextColor, FontStyle.Bold);
            Layout(MakeButton(dialog, "Sound", "", 50, ButtonColor, TextColor, ToggleSound, out soundLabel), h: 130);
            Layout(MakeButton(dialog, "Vibration", "", 50, ButtonColor, TextColor, ToggleVibration, out vibrationLabel), h: 130);
            RectTransform noteRt = NewRect("Note", dialog);
            AddText(noteRt, "Vibration works on phones.", 34, new Color(TextColor.r, TextColor.g, TextColor.b, 0.6f), FontStyle.Normal);
            Layout(noteRt, h: 50);
            Layout(MakeButton(dialog, "Done", "Done", 50, YellowColor, DarkText, HideSettings, out _), h: 130);
            AddCloseButton(dialog, HideSettings);
            settingsOverlay.SetActive(false);
        }
    }
}
