using System;
using GC26.Core;
using UnityEngine;

namespace GC26.Towerdefence
{
    public enum LevelState
    {
        /// <summary>Before the game has begun.</summary>
        Waiting,
        /// <summary>Between waves: build towers. No time limit: the player starts the next wave.</summary>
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
    /// Which levels were won is saved in PlayerPrefs under MicrogameSave.Key (rule 4).
    /// </summary>
    public class LevelFlow : MonoBehaviour
    {
        [SerializeField] TowerdefenceGame game;
        [SerializeField] EconomyManager economy;
        [Tooltip("The level to play: road, slots, towers, waves, starting gold and lives. The main menu replaces it.")]
        [SerializeField] LevelData levelData;
        [Tooltip("Start this level right away, without the main menu (handy for testing).")]
        [SerializeField] bool startWithoutMenu;
        [Tooltip("Wave-clear bonus = base + per wave x wave number (prototype: 20 + 5 x wave, plus up to 20 for an " +
                 "early start; players forgot about that one, so it is part of the base here).")]
        [SerializeField, Min(0)] int waveClearBase = 40;
        [SerializeField, Min(0)] int waveClearPerWave = 5;

        /// <summary>Raised when bonus gold is paid: a short reason ("Wave 3 cleared") and the amount.</summary>
        public event Action<string, int> BonusPaid;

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

        public bool IsOver => State == LevelState.Won || State == LevelState.Lost;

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
                SaveWon();
            }
            else
            {
                Lives = 0;
                LivesChanged?.Invoke(Lives);
                SetState(LevelState.Lost);
            }
            Debug.Log($"[{TowerdefenceGame.Id}] debug: level {(won ? "won" : "lost")}");
        }

        public bool CanStartWave => State == LevelState.Build && CurrentWave < TotalWaves && !HoldWaves && !Choosing && !Introducing;

        /// <summary>The next wave brings a Driller (EnemyData.digSpeed), for the warning in the HUD.</summary>
        public bool NextWaveDigs => NextWaveHas(e => e.digSpeed > 0f);

        /// <summary>Some wave that has not started yet brings a Driller.</summary>
        public bool DiggersAhead
        {
            get
            {
                for (int i = CurrentWave; i < TotalWaves; i++)
                    if (WaveHas(i, e => e.digSpeed > 0f)) return true;
                return false;
            }
        }

        /// <summary>The next wave brings a boss who breaks slots on this level (BossSmash).</summary>
        public bool NextWaveSmashes => levelData != null && levelData.bossSmashes && NextWaveHas(e => e.smashEvery > 0f);

        /// <summary>The wave that is running has a boss in it (on any level).</summary>
        public bool WaveHasBoss => WaveHas(CurrentWave - 1, e => e.IsBoss);

        bool NextWaveHas(Predicate<EnemyData> what) => WaveHas(CurrentWave, what);

        /// <summary>The first enemy of the next wave that matches, or null (for the forecast above GO).</summary>
        public EnemyData NextWaveFind(Predicate<EnemyData> what)
        {
            var wave = levelData != null && CurrentWave >= 0 && CurrentWave < TotalWaves ? levelData.waves[CurrentWave] : null;
            if (wave == null || wave.groups == null) return null;
            foreach (var g in wave.groups)
                if (g.enemy != null && g.count > 0 && what(g.enemy)) return g.enemy;
            return null;
        }

        bool WaveHas(int index, Predicate<EnemyData> what)
        {
            var wave = levelData != null && index >= 0 && index < TotalWaves ? levelData.waves[index] : null;
            if (wave == null || wave.groups == null) return false;
            foreach (var g in wave.groups)
                if (g.enemy != null && g.count > 0 && what(g.enemy)) return true;
            return false;
        }

        /// <summary>Debug: the next wave is the last one.</summary>
        public void DebugLastWave()
        {
            if (State == LevelState.Build && !Choosing && !Introducing && TotalWaves > 0) CurrentWave = TotalWaves - 1;
        }

        /// <summary>The tutorial keeps the next wave back until the player has been shown the field.</summary>
        public bool HoldWaves { get; set; }

        /// <summary>The player has a bonus card to pick first (LevelPerks).</summary>
        public bool Choosing { get; set; }

        /// <summary>A card about a new enemy is coming or open (EnemyIntroView).</summary>
        public bool Introducing { get; set; }

        /// <summary>Gives back lost lives, never more than the level starts with (bonus card).</summary>
        public void RestoreLives(int count)
        {
            if (IsOver || count <= 0) return;
            Lives = Mathf.Max(Lives, Mathf.Min(StartLives, Lives + count));
            LivesChanged?.Invoke(Lives);
        }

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

        /// <summary>This level has been won at least once.</summary>
        public static bool WasWon(LevelData level) => level != null && PlayerPrefs.GetInt(WonKey(level), 0) == 1;

        static string WonKey(LevelData level) => MicrogameSave.Key(TowerdefenceGame.Id, "won_" + level.name);

        static string TaskKey(LevelData special) => MicrogameSave.Key(TowerdefenceGame.Id, "task_" + special.name);

        /// <summary>A special level: so many enemies have been destroyed with mines for its lock.</summary>
        public static int TaskDone(LevelData special) => Mathf.Clamp(PlayerPrefs.GetInt(TaskKey(special), 0), 0, special.lockKills);

        /// <summary>Its task is done (or it has no lock).</summary>
        public static bool IsOpen(LevelData special) => special.lockSheet == null || TaskDone(special) >= special.lockKills;

        /// <summary>The player has not seen its lock open yet.</summary>
        public static bool OpensNow(LevelData special) => special.lockSheet != null && IsOpen(special)
            && PlayerPrefs.GetInt(TaskKey(special), 0) == special.lockKills;

        public static void SeenOpen(LevelData special) => SetTask(special, special.lockKills + 1);

        /// <summary>Debug: open without its task; the lock falls off when the level list is seen next.</summary>
        public static void Open(LevelData special) { if (!IsOpen(special)) SetTask(special, special.lockKills); }

        /// <summary>Debug: locked again.</summary>
        public static void Lock(LevelData special) => SetTask(special, 0);

        static void SetTask(LevelData special, int done)
        {
            PlayerPrefs.SetInt(TaskKey(special), done);
            PlayerPrefs.Save();
        }

        /// <summary>An enemy counted for the lock of this level's special one: so many done, and how many it takes.</summary>
        public event Action<EnemyUnit, int, int> TaskCounted;

        void CountForTask(EnemyUnit enemy)
        {
            var special = levelData != null ? levelData.special : null;
            if (special == null || !enemy.KilledByMine || IsOpen(special)) return;
            SetTask(special, TaskDone(special) + 1);
            TaskCounted?.Invoke(enemy, TaskDone(special), special.lockKills);
        }

        void SaveWon()
        {
            if (levelData == null || levelData.isTutorial || WasWon(levelData)) return;
            PlayerPrefs.SetInt(WonKey(levelData), 1);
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
            if (economy != null) economy.ResetGold(levelData.CountsMines ? levelData.mineLimit : levelData.startGold);
            _combos.Clear();
            _luckyBlasts.Clear();
            LevelBegun?.Invoke();
            LivesChanged?.Invoke(Lives);
            SetState(LevelState.Build);
        }

        /// <summary>"Start wave" button. Does nothing outside the build phase.</summary>
        public void StartNextWave()
        {
            if (!CanStartWave) return;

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

        /// <summary>Crystals paid for this enemy on this level.</summary>
        public int GoldFor(EnemyUnit enemy) => levelData != null && levelData.CountsMines ? 0 : levelData != null && levelData.killGold > 0 ? levelData.killGold : enemy.Data.gold;

        // How many each mine has destroyed, with the Blast Cubes it set off. By its number: another may go off in between.
        readonly System.Collections.Generic.Dictionary<int, int> _combos = new();

        // Mines that destroyed an enemy which runs about as it likes (a Blast Cube).
        readonly System.Collections.Generic.HashSet<int> _luckyBlasts = new();

        /// <summary>
        /// This mine (MineUnit.Blast) leaves its place open: it destroyed enough enemies, or a Blast Cube, whose way
        /// nobody can foresee.
        /// </summary>
        public bool LeavesPlaceOpen(int blast) => _luckyBlasts.Contains(blast)
            || (levelData.freeFromKills > 0 && _combos.TryGetValue(blast, out int kills) && kills >= levelData.freeFromKills);

        void OnEnemyDied(EnemyUnit enemy)
        {
            Unsubscribe(enemy);
            if (IsOver) return;
            enemy.Paid = GoldFor(enemy);
            if (levelData != null && levelData.mineCombo && enemy.KilledByMine)
            {
                // Two by one mine: twice as much for each, three: three times. The earlier ones get the rest now.
                if (enemy.Data.restless) _luckyBlasts.Add(enemy.BlastBy);
                _combos.TryGetValue(enemy.BlastBy, out int kills);
                _combos[enemy.BlastBy] = enemy.Combo = ++kills;
                enemy.Paid *= 2 * kills - 1;
            }
            if (economy != null) economy.Add(enemy.Paid);
            EnemyKilled?.Invoke(enemy);
            CountForTask(enemy);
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
            PayBonus($"Wave {CurrentWave} cleared",
                Mathf.CeilToInt((waveClearBase + waveClearPerWave * CurrentWave) * levelData.waveBonusShare));

            if (CurrentWave >= TotalWaves)
            {
                SetState(LevelState.Won);
                SaveWon();
                Debug.Log($"[{TowerdefenceGame.Id}] WON with {Lives} lives");
            }
            else
            {
                SetState(LevelState.Build);
            }
        }

        void PayBonus(string reason, int gold)
        {
            if (gold <= 0 || levelData.CountsMines) return;
            if (economy != null) economy.Add(gold);
            BonusPaid?.Invoke(reason, gold);
        }

        void SetState(LevelState state)
        {
            if (State == state) return;
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
