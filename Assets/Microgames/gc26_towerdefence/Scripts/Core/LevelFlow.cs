using System;
using GC26.Core;
using UnityEngine;

namespace GC26.Towerdefence
{
    public enum LevelState
    {
        /// <summary>Before the game has begun.</summary>
        Waiting,
        /// <summary>Between waves: build towers. The countdown only measures the early-call bonus; the wave never starts by itself.</summary>
        Build,
        /// <summary>A wave is running.</summary>
        Wave,
        Won,
        Lost,
    }

    /// <summary>
    /// Runs one level: Build -> Wave -> Build ... -> Won / Lost.
    /// Lives start at 20; reaching 0 loses, clearing the last wave wins.
    /// Every spawned enemy is passed to RegisterEnemy: kills give gold, enemies at the castle take lives.
    /// The spawner calls FinishSpawning when a wave has no more enemies to send;
    /// the wave is cleared once that happened and no registered enemy is left alive.
    /// The main menu picks a level with StartLevel and goes back with CloseLevel.
    /// The best stars per level are saved in PlayerPrefs under MicrogameSave.Key (rule 4).
    /// </summary>
    public class LevelFlow : MonoBehaviour
    {
        [SerializeField] TowerdefenceGame game;
        [SerializeField] EconomyManager economy;
        [Tooltip("The level to play: road, slots, towers, waves, starting gold and lives. The main menu replaces it.")]
        [SerializeField] LevelData levelData;
        [Tooltip("Start this level right away, without the main menu (handy for testing).")]
        [SerializeField] bool startWithoutMenu;
        [Tooltip("Seconds on the build timer. Calling the wave early pays the seconds left as gold.")]
        [SerializeField, Min(0f)] float buildCountdown = 20f;
        [Tooltip("Wave-clear bonus = base + per wave x wave number (prototype: 20 + 5 x wave).")]
        [SerializeField, Min(0)] int waveClearBase = 20;
        [SerializeField, Min(0)] int waveClearPerWave = 5;
        [Tooltip("Lives left needed for 3 and for 2 stars.")]
        [SerializeField, Min(0)] int threeStarLives = 18;
        [SerializeField, Min(0)] int twoStarLives = 10;

        /// <summary>Raised when bonus gold is paid: a short reason ("Early", "Wave 3 cleared") and the amount.</summary>
        public event Action<string, int> BonusPaid;

        /// <summary>Gold the player gets for starting the next wave right now.</summary>
        public int EarlyCallBonus => State == LevelState.Build && !FirstTutorialWave
            ? Mathf.CeilToInt(Countdown * buildCountdown / Mathf.Max(0.01f, BonusSeconds)) : 0;

        /// <summary>How long the early start bonus lasts: the level's own time, or the build countdown.</summary>
        float BonusSeconds => levelData != null && levelData.bonusSeconds > 0f ? levelData.bonusSeconds : buildCountdown;

        /// <summary>The tutorial's first wave waits for the player to read: nothing to earn by being quick.</summary>
        bool FirstTutorialWave => levelData != null && levelData.isTutorial && CurrentWave == 0;

        /// <summary>Raised at the start of every attempt (first start and restarts): clear towers, effects, etc.</summary>
        public event Action LevelBegun;
        /// <summary>Raised when the player leaves the level for the main menu: clear the field.</summary>
        public event Action LevelClosed;
        public event Action<LevelState> StateChanged;
        /// <summary>An enemy was killed by towers (its gold is already paid). For effects.</summary>
        public event Action<EnemyUnit> EnemyKilled;
        /// <summary>An enemy reached the castle (lives are already taken). For effects.</summary>
        public event Action<EnemyUnit> EnemyLeaked;
        public event Action<int> LivesChanged;
        /// <summary>Raised with the 1-based wave number. The spawner starts sending enemies on it.</summary>
        public event Action<int> WaveStarted;
        /// <summary>Raised with the 1-based number of the wave just cleared.</summary>
        public event Action<int> WaveCleared;

        public LevelState State { get; private set; } = LevelState.Waiting;
        public int Lives { get; private set; }
        /// <summary>The level being played. Path, BuildManager and WaveSpawner read it through here.</summary>
        public LevelData Data => levelData;
        public int StartLives => levelData != null ? levelData.startLives : 0;
        /// <summary>Last started wave, 1-based; 0 before the first wave.</summary>
        public int CurrentWave { get; private set; }
        public int TotalWaves => levelData != null && levelData.waves != null ? levelData.waves.Length : 0;
        /// <summary>Seconds left on the build timer (stops at 0).</summary>
        public float Countdown { get; private set; }

        public bool IsOver => State == LevelState.Won || State == LevelState.Lost;

        /// <summary>
        /// Stars for a win (GDD section 3): 3 with 18+ lives left, 2 with 10+, 1 for any win; 0 if not won.
        /// </summary>
        public int Stars => State != LevelState.Won ? 0 : Lives >= threeStarLives ? 3 : Lives >= twoStarLives ? 2 : 1;
        /// <summary>Debug: enemies at the castle take no lives.</summary>
        public bool GodMode { get; set; }

        /// <summary>Debug: ends the running level right away as a win (lives kept) or a loss.</summary>
        public void DebugFinish(bool won)
        {
            if (State != LevelState.Build && State != LevelState.Wave) return;
            if (won)
            {
                CurrentWave = TotalWaves;
                SetState(LevelState.Won);
                SaveBestStars();
            }
            else
            {
                Lives = 0;
                LivesChanged?.Invoke(Lives);
                SetState(LevelState.Lost);
            }
            Debug.Log($"[{TowerdefenceGame.Id}] debug: level {(won ? "won" : "lost")}");
        }

        /// <summary>Debug: forgets the saved best stars of these levels.</summary>
        public static void ResetBestStars(System.Collections.Generic.IEnumerable<LevelData> levels)
        {
            foreach (var level in levels)
                if (level != null) PlayerPrefs.DeleteKey(StarsKey(level));
            PlayerPrefs.Save();
        }

        public bool CanStartWave => State == LevelState.Build && CurrentWave < TotalWaves && !HoldWaves;

        /// <summary>The tutorial keeps the next wave back until the player has been shown the field.</summary>
        public bool HoldWaves { get; set; }

        int _aliveEnemies;
        bool _spawningFinished;

        void OnEnable()
        {
            if (game == null) return;
            game.Started += OnGameStarted;
            if (game.IsStarted && State == LevelState.Waiting) OnGameStarted();
        }

        void OnDisable()
        {
            if (game != null) game.Started -= OnGameStarted;
        }

        // Normally the main menu starts a level; this skips it for testing.
        void OnGameStarted()
        {
            if (startWithoutMenu) BeginLevel();
        }

        /// <summary>Plays the given level from the start (main menu "Level N" button).</summary>
        public void StartLevel(LevelData level)
        {
            if (level == null) return;
            levelData = level;
            BeginLevel();
        }

        /// <summary>Leaves the level for the main menu. The field is cleared through LevelClosed.</summary>
        public void CloseLevel()
        {
            CurrentWave = 0;
            _aliveEnemies = 0;
            _spawningFinished = false;
            SetState(LevelState.Waiting);
            LevelClosed?.Invoke();
        }

        /// <summary>Best stars ever earned on this level (0 = never won).</summary>
        public static int BestStars(LevelData level) =>
            level == null ? 0 : PlayerPrefs.GetInt(StarsKey(level), 0);

        static string StarsKey(LevelData level) => MicrogameSave.Key(TowerdefenceGame.Id, "stars_" + level.name);

        void SaveBestStars()
        {
            if (levelData == null || levelData.isTutorial || Stars <= BestStars(levelData)) return;
            PlayerPrefs.SetInt(StarsKey(levelData), Stars);
            PlayerPrefs.Save();
        }

        /// <summary>Starts (or restarts) the level from the first build phase.</summary>
        public void BeginLevel()
        {
            if (levelData == null)
            {
                Debug.LogError($"[{TowerdefenceGame.Id}] LevelFlow: assign Level Data", this);
                return;
            }
            Debug.Log($"[{TowerdefenceGame.Id}] level '{levelData.displayName}' ({levelData.name}): " +
                      $"{levelData.startGold} gold, {StartLives} lives, {TotalWaves} waves");
            Lives = StartLives;
            CurrentWave = 0;
            _aliveEnemies = 0;
            _spawningFinished = false;
            if (economy != null) economy.ResetGold(levelData.startGold);
            LevelBegun?.Invoke();
            LivesChanged?.Invoke(Lives);
            EnterBuild();
        }

        /// <summary>"Start wave" button. Does nothing outside the build phase.</summary>
        public void StartNextWave()
        {
            if (!CanStartWave) return;

            // Early call: the seconds left on the build timer are paid as gold.
            int early = EarlyCallBonus;
            if (early > 0) PayBonus("Early", early);

            CurrentWave++;
            _aliveEnemies = 0;
            _spawningFinished = false;
            SetState(LevelState.Wave);
            Debug.Log($"[{TowerdefenceGame.Id}] wave {CurrentWave}/{TotalWaves} started");
            WaveStarted?.Invoke(CurrentWave);
        }

        /// <summary>Call for every enemy the spawner creates during a wave.</summary>
        public void RegisterEnemy(EnemyUnit enemy)
        {
            if (enemy == null || IsOver || State == LevelState.Waiting) return;
            _aliveEnemies++;
            enemy.Died += OnEnemyDied;
            enemy.ReachedCastle += OnEnemyReachedCastle;
        }

        /// <summary>Call when the current wave has no more enemies to send.</summary>
        public void FinishSpawning()
        {
            if (State != LevelState.Wave) return;
            _spawningFinished = true;
            CheckWaveCleared();
        }

        void Update()
        {
            if (State == LevelState.Build && Countdown > 0f && !HoldWaves) // reading in the tutorial costs no bonus
                Countdown = Mathf.Max(0f, Countdown - Time.deltaTime);
        }

        void OnEnemyDied(EnemyUnit enemy)
        {
            Unsubscribe(enemy);
            if (IsOver) return;
            if (economy != null) economy.Add(enemy.Data.gold);
            EnemyKilled?.Invoke(enemy);
            _aliveEnemies--;
            CheckWaveCleared();
        }

        void OnEnemyReachedCastle(EnemyUnit enemy)
        {
            Unsubscribe(enemy);
            if (IsOver) return;
            if (!GodMode) Lives = Mathf.Max(0, Lives - enemy.Data.livesLost);
            LivesChanged?.Invoke(Lives);
            EnemyLeaked?.Invoke(enemy);
            _aliveEnemies--;

            if (Lives <= 0)
            {
                SetState(LevelState.Lost);
                Debug.Log($"[{TowerdefenceGame.Id}] LOST on wave {CurrentWave}");
                return;
            }
            CheckWaveCleared();
        }

        void Unsubscribe(EnemyUnit enemy)
        {
            enemy.Died -= OnEnemyDied;
            enemy.ReachedCastle -= OnEnemyReachedCastle;
        }

        void CheckWaveCleared()
        {
            if (State != LevelState.Wave || !_spawningFinished || _aliveEnemies > 0) return;

            Debug.Log($"[{TowerdefenceGame.Id}] wave {CurrentWave} cleared, lives {Lives}");
            WaveCleared?.Invoke(CurrentWave);
            PayBonus($"Wave {CurrentWave} cleared", waveClearBase + waveClearPerWave * CurrentWave);

            if (CurrentWave >= TotalWaves)
            {
                SetState(LevelState.Won);
                SaveBestStars();
                Debug.Log($"[{TowerdefenceGame.Id}] WON with {Lives} lives");
            }
            else
            {
                EnterBuild();
            }
        }

        void PayBonus(string reason, int gold)
        {
            if (gold <= 0) return;
            if (economy != null) economy.Add(gold);
            BonusPaid?.Invoke(reason, gold);
        }

        void EnterBuild()
        {
            Countdown = BonusSeconds;
            SetState(LevelState.Build);
        }

        void SetState(LevelState state)
        {
            if (State == state) return;
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
