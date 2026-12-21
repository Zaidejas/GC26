using GC26.Core;
using UnityEngine;

namespace GC26.Flpdrgn
{
    public enum Sfx { Flap, Ember, Point, Hit, Dash, Stage, GameOver, Click }

    // Звук игры: 8-битные эффекты и две музыкальные петли (меню и игра).
    // Клипы лежат в Resources/gc26_flpdrgn/Audio/, громкость своя — глобальный AudioListener не трогаем (правило 6).
    public class FlpdrgnAudio : MonoBehaviour
    {
        AudioSource sfxSource, musicSource;
        AudioClip[] clips;
        AudioClip menuMusic, gameMusic;

        static string MusicKey => MicrogameSave.Key(FlpdrgnGame.Id, "music");
        static string SoundKey => MicrogameSave.Key(FlpdrgnGame.Id, "sound");

        public bool MusicOn { get; private set; }
        public bool SoundOn { get; private set; }

        void Awake()
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.volume = 0.5f;
            string folder = FlpdrgnGame.Id + "/Audio/";
            clips = new AudioClip[System.Enum.GetValues(typeof(Sfx)).Length];
            foreach (Sfx s in System.Enum.GetValues(typeof(Sfx)))
                clips[(int)s] = Resources.Load<AudioClip>(folder + s.ToString().ToLowerInvariant());
            menuMusic = Resources.Load<AudioClip>(folder + "music_menu");
            gameMusic = Resources.Load<AudioClip>(folder + "music_game");
            MusicOn = PlayerPrefs.GetInt(MusicKey, 1) == 1;
            SoundOn = PlayerPrefs.GetInt(SoundKey, 1) == 1;
        }

        public void Play(Sfx sfx)
        {
            AudioClip clip = clips[(int)sfx];
            if (SoundOn && clip != null) sfxSource.PlayOneShot(clip);
        }

        // Меню и экран «тапни» — спокойная петля, игра — быстрая. В паузе и после проигрыша музыка тише.
        public void OnState(GameState state)
        {
            AudioClip wanted = state == GameState.Menu || state == GameState.Ready ? menuMusic : gameMusic;
            if (musicSource.clip != wanted)
            {
                musicSource.clip = wanted;
                if (MusicOn) musicSource.Play();
            }
            musicSource.volume = state == GameState.Paused || state == GameState.GameOver ? 0.2f : 0.5f;
        }

        public void ToggleMusic()
        {
            MusicOn = !MusicOn;
            PlayerPrefs.SetInt(MusicKey, MusicOn ? 1 : 0);
            PlayerPrefs.Save();
            if (MusicOn) musicSource.Play(); else musicSource.Stop();
        }

        public void ToggleSound()
        {
            SoundOn = !SoundOn;
            PlayerPrefs.SetInt(SoundKey, SoundOn ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
