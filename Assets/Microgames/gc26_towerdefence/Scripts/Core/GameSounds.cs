using System;
using System.Collections.Generic;
using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// All the sounds of the game. The music follows the game by itself and goes over smoothly: menu, tutorial,
    /// building, wave, boss wave. A track that comes back goes on from where it stopped. Short sounds are played
    /// through the static methods, which do nothing when this object is not in the scene.
    /// Sound and Music are switched in the settings.
    /// </summary>
    public class GameSounds : MonoBehaviour
    {
        [Serializable]
        public struct Sound
        {
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
        }

        [SerializeField] LevelFlow level;
        [SerializeField] LevelPerks perks;

        [Header("Music (loops)")]
        [SerializeField] AudioClip menuMusic;
        [SerializeField] AudioClip tutorialMusic;
        [SerializeField] AudioClip buildMusic;
        [SerializeField] AudioClip waveMusic;
        [SerializeField] AudioClip bossMusic;
        [SerializeField, Range(0f, 1f)] float musicVolume = 0.35f;
        [Tooltip("The wave and boss tracks are recorded louder: this share of the volume makes them even with the rest.")]
        [SerializeField, Range(0f, 1f)] float fastShare = 0.62f;
        [Tooltip("Share of the music volume left while the game is paused.")]
        [SerializeField, Range(0f, 1f)] float pausedShare = 0.4f;
        [SerializeField, Min(0.05f)] float fadeSeconds = 0.8f;

        [Header("Short sounds")]
        [SerializeField] Sound click;
        [SerializeField] Sound build;
        [SerializeField] Sound upgrade;
        [SerializeField] Sound sell;
        [SerializeField] Sound enemyKilled;
        [SerializeField] Sound lifeLost;
        [SerializeField] Sound waveStart;
        [SerializeField] Sound waveCleared;
        [SerializeField] Sound cards;
        [SerializeField] Sound danger;
        [SerializeField] Sound explosion;
        [SerializeField] Sound won;
        [SerializeField] Sound lost;
        [SerializeField, Range(0f, 1f)] float soundVolume = 0.6f;
        [Tooltip("The same sound is not played again for this long, so a crowd does not turn into noise.")]
        [SerializeField, Min(0f)] float sameSoundGap = 0.07f;

        const int Voices = 10;

        static GameSounds _current;

        readonly Dictionary<AudioClip, AudioSource> _music = new();
        readonly Dictionary<AudioClip, float> _playedAt = new();
        AudioSource[] _voices;
        int _next;

        public static void Click() => Play(s => s.click, 0f);
        public static void Build() => Play(s => s.build);
        public static void Upgrade() => Play(s => s.upgrade);
        public static void Sell() => Play(s => s.sell);
        public static void Danger() => Play(s => s.danger);
        /// <summary>A mine, a tunnel falling in, a tower broken by the boss.</summary>
        public static void Explosion() => Play(s => s.explosion);

        /// <summary>A tower's own sound (TowerData). Slightly higher or lower every time.</summary>
        public static void Play(AudioClip clip, float volume)
        {
            if (_current != null) _current.PlayOne(clip, volume, 0.06f);
        }

        static void Play(Func<GameSounds, Sound> which, float bend = 0.04f)
        {
            if (_current == null) return;
            var sound = which(_current);
            _current.PlayOne(sound.clip, sound.volume, bend);
        }

        void PlayOne(AudioClip clip, float volume, float bend)
        {
            if (clip == null || _voices == null || !TowerdefenceSettings.Sound) return;
            float now = Time.unscaledTime;
            if (_playedAt.TryGetValue(clip, out float before) && now - before < sameSoundGap) return;
            _playedAt[clip] = now;

            var voice = _voices[_next];
            _next = (_next + 1) % _voices.Length;
            voice.Stop();
            voice.clip = clip;
            voice.pitch = 1f + UnityEngine.Random.Range(-bend, bend);
            voice.volume = volume * soundVolume;
            voice.Play();
        }

        void Awake()
        {
            _voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++) _voices[i] = NewSource(false);
        }

        AudioSource NewSource(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f; // the same everywhere on the field
            return source;
        }

        void OnEnable()
        {
            _current = this;
            if (level != null)
            {
                level.StateChanged += OnStateChanged;
                level.EnemyKilled += OnEnemyKilled;
                level.EnemyLeaked += OnEnemyLeaked;
                level.WaveCleared += OnWaveCleared;
            }
            if (perks != null) perks.Offered += OnCards;
        }

        void OnDisable()
        {
            if (_current == this) _current = null;
            if (level != null)
            {
                level.StateChanged -= OnStateChanged;
                level.EnemyKilled -= OnEnemyKilled;
                level.EnemyLeaked -= OnEnemyLeaked;
                level.WaveCleared -= OnWaveCleared;
            }
            if (perks != null) perks.Offered -= OnCards;
        }

        void OnStateChanged(LevelState state)
        {
            if (state == LevelState.Wave) Play(s => s.waveStart, 0f);
            else if (state == LevelState.Won) Play(s => s.won, 0f);
            else if (state == LevelState.Lost) Play(s => s.lost, 0f);
        }

        void OnEnemyKilled(EnemyUnit enemy) => Play(s => s.enemyKilled, 0.08f);
        void OnEnemyLeaked(EnemyUnit enemy) => Play(s => s.lifeLost);
        void OnCards(IReadOnlyList<PerkData> offer) => Play(s => s.cards, 0f);

        void OnWaveCleared(int wave)
        {
            if (wave < level.TotalWaves) Play(s => s.waveCleared, 0f); // the last one has the victory
        }

        /// <summary>The track for this moment; null = silence (the end of a level, for its own sound).</summary>
        AudioClip Wanted()
        {
            if (level == null || level.State == LevelState.Waiting) return menuMusic;
            if (level.IsOver) return null;
            if (level.Data != null && level.Data.isTutorial) return tutorialMusic;
            if (level.State != LevelState.Wave) return buildMusic;
            return level.WaveHasBoss ? bossMusic : waveMusic;
        }

        void Update()
        {
            var wanted = TowerdefenceSettings.Music ? Wanted() : null;
            if (wanted != null && !_music.ContainsKey(wanted))
            {
                var source = NewSource(true);
                source.clip = wanted;
                source.volume = 0f;
                _music.Add(wanted, source);
            }
            bool fast = wanted == waveMusic || wanted == bossMusic;
            float full = musicVolume * (fast ? fastShare : 1f) * (Time.timeScale == 0f ? pausedShare : 1f);
            // Not one big jump after a slow frame (a level being loaded).
            float step = musicVolume / fadeSeconds * Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            foreach (var pair in _music)
            {
                var source = pair.Value;
                bool on = pair.Key == wanted;
                source.volume = Mathf.MoveTowards(source.volume, on ? full : 0f, step);
                if (on && !source.isPlaying)
                {
                    source.UnPause();
                    if (!source.isPlaying) source.Play();
                }
                else if (!on && source.volume <= 0f && source.isPlaying) source.Pause();
            }
        }
    }
}
