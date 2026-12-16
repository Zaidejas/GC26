using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GC26.Timetraveler
{
    /// <summary>
    /// The T-Rex boss at the end of 1-5, in two acts.
    /// CHASE: from the checkpoint on, the T-Rex runs right behind the traveler (its jaws at the left edge of the
    /// screen) while she dodges quick obstacles. FIGHT: the obstacles end, two endless decks begin above the ground
    /// (three tiers in all) and she keeps running with the T-Rex at her heels. It strikes along whole tiers with its
    /// paws; a red outline that runs with her shows where, and fills up until the blow lands. She jumps a tier up or drops a tier down to get out of the way.
    /// Every dodged blow lets her hit back; being caught costs a heart. One tier next to her is always safe.
    /// The more it is hurt, the faster it strikes and the faster the run gets.
    /// Losing restarts only the fight.
    /// Art slots: boss_trex_0..5 (run cycle facing right), boss_trex_open_0..5 (jaws open), boss_paw;
    /// until then a box-built T-Rex.
    /// </summary>
    public class RunnerBoss : MonoBehaviour
    {
        public enum State { Waiting, Chase, Intro, Fight, Won, Lost }
        enum Blow { Rest, Warn, Strike, Retract }

        public const int MaxHealth = 18;       // dodged blows to win
        public const int MaxHearts = 4;        // without the shop's extra hearts
        public const int Tiers = RunnerTrack.ArenaTiers;
        const float DangerHeight = 4f;         // fits between two tiers
        const float ArenaLeft = -4.5f, ArenaRight = 3.5f;   // the part of the tiers a paw reaches, relative to her
        const float IntroTime = 2.6f;
        const float StrikeTime = 0.2f, RetractTime = 0.25f;
        const float PawReach = 0.06f;          // seconds for the paw to shoot out
        const float FightScale = 1.6f;         // the T-Rex looms as high as the top tier
        const float ChaseDistance = 5.8f, FightDistance = 12f;

        // From the first blow (rage 0) to the last one (rage 1).
        float Rage => 1f - Health / (float)MaxHealth;
        float WarnTime => Mathf.Lerp(1.3f, 0.65f, Rage);
        float RestTime => Mathf.Lerp(0.7f, 0.15f, Rage);
        float DoubleChance => Mathf.Lerp(-0.25f, 0.9f, Rage);   // two tiers at once: not at the start
        /// <summary>How fast she runs while the boss is in control.</summary>
        public float RunSpeed => CurrentState == State.Lost ? 0f : Mathf.Lerp(13f, 17f, Rage);

        static readonly Color BossColor = new Color(0.27f, 0.47f, 0.27f);
        static readonly Color BossDark = new Color(0.18f, 0.33f, 0.19f);
        static readonly Color TapColor = new Color(1f, 0.82f, 0.25f);
        static readonly Color DangerColor = new Color(1f, 0.12f, 0.1f);

        public State CurrentState { get; private set; } = State.Waiting;
        public int Health { get; private set; } = MaxHealth;
        public int Hearts { get; private set; } = MaxHearts;
        /// <summary>From the shop. Counts from the next (re)start of the fight.</summary>
        internal int ExtraHearts;
        int StartHearts => MaxHearts + ExtraHearts;
        /// <summary>The fight has taken over the run (its own speed; only jump and drop work).</summary>
        public bool InControl => CurrentState >= State.Intro;
        /// <summary>Where the camera should frame the traveler (0 left .. 1 right), or null for the normal framing.</summary>
        public float? CameraAnchor => CurrentState == State.Chase ? 0.34f : CurrentState == State.Won && _stateTime > 0.9f ? 0.35f   // the T-Rex is down: look ahead, at the portal
            : InControl ? 0.74f : (float?)null;
        /// <summary>The T-Rex is down and she has left through the portal.</summary>
        public event Action Defeated;
        /// <summary>She has just gone into the exit portal. For effects only.</summary>
        public event Action WentThroughPortal;

        RunnerShapes _shapes;
        RunnerFx _fx;
        RunnerCamera _follow;
        TravelerController _traveler;
        TravelerAnimator _anim;
        TravelerInput _input;
        RunnerTrack _track;
        TimetravelerSettings _settings;

        Transform _root;
        readonly List<SpriteRenderer> _parts = new List<SpriteRenderer>();
        readonly List<Color> _partColors = new List<Color>();
        Transform _jaw, _legA, _legB;
        const int RunFrames = 6;
        static readonly Vector2 FeetInFrame = new Vector2(118f, 4f) / 16f;   // from the picture's bottom left corner
        Sprite[] _frames, _openFrames;    // null = box-built
        SpriteRenderer _body;
        float _jawRestY;
        float _x, _y;                 // boss feet position
        float _behind;                // how far its feet are behind her
        float _stateTime;
        float _recoil;                // pushed back when hit (units)
        float _lunge;                 // lunges forward when it bites
        float _flash;
        float _stompTimer;
        float _roar;

        // The three tiers: a red outline that fills up, and a paw, for each.
        readonly GameObject[] _danger = new GameObject[Tiers];
        readonly Transform[] _dangerFill = new Transform[Tiers];
        readonly Transform[] _paw = new Transform[Tiers];
        readonly bool[] _struck = new bool[Tiers];
        Blow _blow;
        float _blowTime;
        bool _caught;

        const float PortalAhead = 36f;   // about 2 s of running after the last blow
        float _portalX;
        bool _jumpedAtPortal;
        float _goneTime = -1f;           // seconds since she went through (-1 = not yet)

        string _judgement = "";
        Color _judgementColor;
        float _judgementTime;

        AudioSource _music;
        AudioSource _sfx;
        AudioClip _song, _hitClip, _missClip;

        // The music follows the game clock: pause (time scale 0) stops it, the tests' speed-up speeds it up.
        void Update()
        {
            if (_music != null)
            {
                _music.pitch = Time.timeScale * (1f + 0.35f * Rage);   // the music gets faster with the blows
                _music.volume = _settings != null ? _settings.MusicVolume : 0.8f;
            }
        }

        // ---------- set-up ----------

        public void Init(RunnerShapes shapes, RunnerFx fx, RunnerCamera follow, TravelerController traveler,
            TravelerAnimator anim, TravelerInput input, RunnerTrack track, TimetravelerSettings settings = null)
        {
            _settings = settings ?? TimetravelerSettings.Defaults();
            _shapes = shapes;
            _fx = fx;
            _follow = follow;
            _traveler = traveler;
            _anim = anim;
            _input = input;
            _track = track;
            BuildBody();
            BuildBlows();
            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.spatialBlend = 0f;
            _music.volume = _settings.MusicVolume;
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _sfx.spatialBlend = 0f;
            _song = BuildSong();

            _hitClip = Blip(1320f, 0.07f, 0.35f);
            _music.loop = true;
            _missClip = Blip(140f, 0.18f, 0.5f);
            ResetForRun();
        }

        /// <summary>A new attempt of the level (start or checkpoint): the boss waits for the chase again.</summary>
        public void ResetForRun()
        {
            CurrentState = State.Waiting;
            _stateTime = 0f;
            HideBlows();
            _traveler.gameObject.SetActive(true);   // she is hidden after the portal
            Health = MaxHealth;
            Hearts = StartHearts;
            if (_music != null) _music.Stop();
            if (_root != null)
            {
                _root.gameObject.SetActive(false);
                _root.localRotation = Quaternion.identity;
                _root.localScale = Vector3.one;
            }
        }

        void BuildBody()
        {
            _root = new GameObject("BossTRex").transform;
            _root.SetParent(transform, false);
            _body = _shapes.Picture(_root, TimetravelerArt.Boss + "0", 0f, 0f, 4);
            if (_body != null)
            {
                _frames = new Sprite[RunFrames];
                _openFrames = new Sprite[RunFrames];
                for (var i = 0; i < RunFrames; i++)
                {
                    _frames[i] = TimetravelerArt.Sprite(TimetravelerArt.Boss + i);
                    _openFrames[i] = TimetravelerArt.Sprite(TimetravelerArt.Boss + "open_" + i);
                }
                _body.transform.localPosition = -(Vector3)(FeetInFrame + (Vector2)_body.sprite.bounds.min);
                AddPart(_body);
                return;
            }
            // Box-built T-Rex facing right, feet at (0, 0): tail, body, neck, head, jaw, teeth, eye, arm, legs.
            Part("Tail", new Vector2(4.2f, 1.3f), new Vector2(-4.4f, 4f), BossDark);
            _legA = Part("LegBack", new Vector2(1.2f, 2.6f), new Vector2(-1.9f, 1.3f), BossDark).transform;
            Part("Body", new Vector2(5f, 3.4f), new Vector2(-0.8f, 4f), BossColor);
            _legB = Part("LegFront", new Vector2(1.2f, 2.6f), new Vector2(0.3f, 1.3f), BossColor).transform;
            Part("Neck", new Vector2(1.8f, 2.2f), new Vector2(1.5f, 5.8f), BossColor);
            Part("Head", new Vector2(3.4f, 1.9f), new Vector2(2.8f, 7.3f), BossColor);
            Part("Teeth", new Vector2(2.4f, 0.3f), new Vector2(3.1f, 6.25f), new Color(0.95f, 0.95f, 0.88f));
            _jaw = Part("Jaw", new Vector2(2.8f, 0.7f), new Vector2(2.9f, 5.95f), BossDark).transform;
            _jawRestY = _jaw.localPosition.y;
            Part("Eye", new Vector2(0.45f, 0.45f), new Vector2(3.7f, 7.7f), new Color(1f, 0.85f, 0.2f));
            Part("Arm", new Vector2(1f, 0.45f), new Vector2(2.1f, 4.5f), BossDark);
        }

        SpriteRenderer Part(string name, Vector2 size, Vector2 at, Color color)
        {
            var sr = _shapes.Visual(_root, name, size, color, 4);
            sr.transform.localPosition = at;
            AddPart(sr);
            return sr;
        }

        void AddPart(SpriteRenderer sr)
        {
            _parts.Add(sr);
            _partColors.Add(sr.color);
        }

        /// <summary>One warning outline and one paw per tier, hidden until needed.</summary>
        void BuildBlows()
        {
            const float w = ArenaRight - ArenaLeft, h = DangerHeight, line = 0.3f;
            for (var i = 0; i < Tiers; i++)
            {
                // Origin: the left end of the tier, at its floor.
                var danger = new GameObject("BossDanger" + i);
                danger.transform.SetParent(transform, false);
                _danger[i] = danger;
                var fill = DangerColor;
                fill.a = 0.35f;
                _dangerFill[i] = _shapes.Visual(danger.transform, "Fill", new Vector2(w, h), fill, 1).transform;
                Edge(danger.transform, new Vector2(w, line), new Vector2(w / 2f, line / 2f));
                Edge(danger.transform, new Vector2(w, line), new Vector2(w / 2f, h - line / 2f));
                Edge(danger.transform, new Vector2(line, h), new Vector2(line / 2f, h / 2f));
                Edge(danger.transform, new Vector2(line, h), new Vector2(w - line / 2f, h / 2f));

                // Origin: the tips of the claws. The arm goes back behind the T-Rex's body.
                var paw = new GameObject("BossPaw" + i).transform;
                paw.SetParent(transform, false);
                _paw[i] = paw;
                var art = _shapes.Picture(paw, TimetravelerArt.BossPaw, 0f, 0f, 5);
                if (art != null)
                {
                    art.transform.localPosition = new Vector3(-art.sprite.bounds.max.x, -art.sprite.bounds.min.y, 0f);
                    continue;
                }
                Box(paw, "Arm", new Vector2(13f, 1.5f), new Vector2(-8.5f, 1.9f), BossDark, 3);
                Box(paw, "Palm", new Vector2(2.2f, 2.8f), new Vector2(-1.9f, 1.9f), BossColor, 5);
                for (var c = 0; c < 3; c++)
                    Box(paw, "Claw", new Vector2(0.9f, 0.45f), new Vector2(-0.45f, 0.9f + c), new Color(0.95f, 0.95f, 0.88f), 5);
            }
        }

        void Edge(Transform parent, Vector2 size, Vector2 at) => Box(parent, "Edge", size, at, DangerColor, 6);

        void Box(Transform parent, string name, Vector2 size, Vector2 at, Color color, int order) =>
            _shapes.Visual(parent, name, size, color, order).transform.localPosition = at;

        void HideBlows()
        {
            _blow = Blow.Rest;
            _blowTime = 0f;
            for (var i = 0; i < Tiers; i++)
            {
                _struck[i] = false;
                _danger[i].SetActive(false);
                _paw[i].gameObject.SetActive(false);
            }
        }

        // ---------- per frame (called by the session) ----------

        public void Tick()
        {
            if (_traveler == null) return;
            var dt = Time.deltaTime;
            _stateTime += dt;
            _recoil = Mathf.MoveTowards(_recoil, 0f, dt * 4f);
            _lunge = Mathf.MoveTowards(_lunge, 0f, dt * 6f);
            _flash -= dt;
            _judgementTime -= dt;
            _roar -= dt;

            var tx = _traveler.transform.position.x;
            switch (CurrentState)
            {
                case State.Waiting:
                    if (tx >= _track.ChaseStartX && !_traveler.IsDead) StartChase();
                    break;
                case State.Chase:
                    if (_traveler.IsDead) break;
                    // Right behind her: the jaws (front of the head, 4.4 units from the feet) about 1.4 units behind.
                    // (It charges in from off screen first.)
                    Follow(tx, ChaseDistance + Mathf.Sin(_stateTime * 2.6f) * 0.7f, dt);
                    if (_traveler.IsGrounded) _y = Mathf.Lerp(_y, Feet.y, 1f - Mathf.Exp(-8f * dt));
                    Stomp(dt);
                    if (tx >= _track.ArenaX) StartIntro();
                    break;
                case State.Intro:
                    // The T-Rex drops back a little, rears up and roars. She can try the tiers already.
                    Follow(tx, FightDistance, dt);
                    _y = Mathf.Lerp(_y, _track.ArenaGroundY, 1f - Mathf.Exp(-8f * dt));
                    _root.localScale = Vector3.one * Mathf.Lerp(1f, FightScale, _stateTime / 1.2f);
                    Stomp(dt);
                    if (_stateTime >= IntroTime) StartFight();
                    break;
                case State.Fight:
                    Follow(tx, FightDistance + Mathf.Sin(_stateTime * 1.7f) * 0.5f, dt);
                    Stomp(dt);
                    TickBlow(dt);
                    if (Health <= 0) Win();
                    else if (Hearts <= 0) Lose();
                    break;
                case State.Won:
                    // It falls forwards, at her heels, and only then drops back out of view.
                    _behind += RunSpeed * Mathf.Clamp01(_stateTime / 1.2f) * 0.8f * dt;
                    _x = tx - _behind;
                    _root.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -80f, Mathf.Clamp01(_stateTime / 0.8f)));
                    if (_stateTime > 0.4f && _stateTime - dt <= 0.4f)
                        _fx.Burst(new Vector2(_x, _y + 1f), 30, new Color(0.8f, 0.7f, 0.5f), new Vector2(0f, 5f), 10f, 0.5f, 0.9f);
                    TickExit(tx, dt);
                    break;
                case State.Lost:
                    if (_stateTime > 1f && _input.AnyPressed) StartFight();
                    break;
            }
            Animate();
        }

        /// <summary>The traveler died during the chase: the T-Rex closes its jaws on the spot.</summary>
        public void OnTravelerDied()
        {
            if (CurrentState != State.Chase) return;
            _lunge = 2f;
            _roar = 1.2f;
        }

        Vector2 Feet => (Vector2)_traveler.transform.position - new Vector2(0f, _traveler.ColliderHeight / 2f);

        /// <summary>Keeps pace with her, easing to the given distance.</summary>
        void Follow(float travelerX, float distance, float dt)
        {
            _behind = Mathf.Lerp(_behind, distance, 1f - Mathf.Exp(-3f * dt));
            _x = travelerX - _behind;
        }

        void StartChase()
        {
            CurrentState = State.Chase;
            _stateTime = 0f;
            _behind = 12f;
            _x = _traveler.transform.position.x - _behind;
            _y = Feet.y;
            _roar = 1.6f;
            _root.gameObject.SetActive(true);
            _root.localRotation = Quaternion.identity;
            _follow.Shake(0.35f, 0.4f);
            TimetravelerLog.Info("Boss chase started.", this);
        }

        void StartIntro()
        {
            CurrentState = State.Intro;
            _stateTime = 0f;
            _roar = IntroTime;
            _follow.Shake(0.4f, 0.5f);
            TimetravelerLog.Info("Boss fight: the tiers begin.", this);
        }

        void StartFight()
        {
            CurrentState = State.Fight;
            _stateTime = 0f;
            Health = MaxHealth;
            Hearts = StartHearts;
            _judgement = "";
            HideBlows();
            _root.localRotation = Quaternion.identity;
            if (_anim != null) _anim.PlayPose(TravelerAnimator.Pose.Attack, 0f);   // ends the beaten pose
            if (_music != null && _song != null)
            {
                _music.clip = _song;
                _music.time = 0f;
                _music.Play();
            }
            TimetravelerLog.Info("Boss fight started.", this);
        }

        void Win()
        {
            CurrentState = State.Won;
            _stateTime = 0f;
            _roar = 0f;
            HideBlows();
            if (_music != null) _music.Stop();
            _follow.Shake(1f, 0.7f);
            Say("T-REX DEFEATED!", TapColor, 3f);
            _portalX = _traveler.transform.position.x + PortalAhead;
            _jumpedAtPortal = false;
            _goneTime = -1f;
            _track.BuildExitPortal(_portalX);
            TimetravelerLog.Info($"Boss defeated ({Hearts} hearts left).", this);
        }

        /// <summary>After the win: she runs to the portal, leaps into it and is gone; then the level is done.</summary>
        void TickExit(float travelerX, float dt)
        {
            if (_goneTime >= 0f)
            {
                _goneTime += dt;
                if (_goneTime >= 0.7f && _goneTime - dt < 0.7f) Defeated?.Invoke();
                return;
            }
            if (!_jumpedAtPortal && travelerX >= _portalX - 5f)
            {
                _jumpedAtPortal = true;
                _traveler.JumpNow();
            }
            if (travelerX < _portalX + 1.5f) return;
            _goneTime = 0f;
            var purple = new Color(0.7f, 0.4f, 1f);
            _fx.Burst(_traveler.transform.position, 40, purple, Vector2.zero, 12f, 0.5f, 0.7f, falls: false);
            _fx.Burst(_traveler.transform.position, 12, Color.white, Vector2.zero, 7f, 0.35f, 0.5f, falls: false);
            _follow.Shake(0.8f, 0.4f);
            _traveler.gameObject.SetActive(false);
            WentThroughPortal?.Invoke();
        }

        void Lose()
        {
            CurrentState = State.Lost;
            _stateTime = 0f;
            HideBlows();
            if (_music != null) _music.Stop();
            if (_anim != null) _anim.PlayPose(TravelerAnimator.Pose.Hurt, 999f);
            TimetravelerLog.Info($"Boss fight lost (boss health {Health}).", this);
        }

        // ---------- the blows ----------

        /// <summary>Floor height of a tier: 0 = the ground, 1 and 2 = the decks.</summary>
        float TierY(int tier) => _track.ArenaGroundY + tier * RunnerTrack.ArenaTierHeight;

        /// <summary>The tier she is on (in the air: the one below her).</summary>
        internal int TravelerTier =>
            Mathf.Clamp(Mathf.FloorToInt((Feet.y - _track.ArenaGroundY + 0.5f) / RunnerTrack.ArenaTierHeight), 0, Tiers - 1);

        /// <summary>A blow is announced or landing on this tier.</summary>
        internal bool Threatens(int tier) => CurrentState == State.Fight && _struck[tier] && _blow != Blow.Retract;

        void TickBlow(float dt)
        {
            _blowTime += dt;
            switch (_blow)
            {
                case Blow.Rest:
                    if (_blowTime >= RestTime && _traveler.IsGrounded) Aim();   // never while she is between two tiers
                    break;
                case Blow.Warn:
                    if (_blowTime >= WarnTime)
                    {
                        SetBlow(Blow.Strike);
                        _lunge = 1f;
                        _follow.Shake(0.55f, 0.25f);
                    }
                    break;
                case Blow.Strike:
                    if (!_caught && Catches()) { _caught = true; Hurt(); }
                    if (_blowTime >= StrikeTime)
                    {
                        SetBlow(Blow.Retract);
                        if (!_caught) HitBack();
                    }
                    break;
                case Blow.Retract:
                    if (_blowTime >= RetractTime) HideBlows();
                    break;
            }
            DrawBlow();
        }

        void SetBlow(Blow blow)
        {
            _blow = blow;
            _blowTime = 0f;
        }

        /// <summary>Always her own tier, so standing still never works; later a second one, leaving a safe tier next to her.</summary>
        void Aim()
        {
            var hers = TravelerTier;
            for (var i = 0; i < Tiers; i++) _struck[i] = i == hers;
            if (UnityEngine.Random.value < DoubleChance)
            {
                var safe = hers == 1 ? (UnityEngine.Random.value < 0.5f ? 0 : 2) : 1;
                for (var i = 0; i < Tiers; i++) _struck[i] = i != safe;
            }
            _caught = false;
            SetBlow(Blow.Warn);
        }

        bool Catches()
        {
            var body = _traveler.BodyBounds;
            for (var i = 0; i < Tiers; i++)
                // A little smaller than the outline: a near miss is a miss.
                if (_struck[i] && body.min.y < TierY(i) + DangerHeight - 0.4f && body.max.y > TierY(i) + 0.4f) return true;
            return false;
        }

        void DrawBlow()
        {
            for (var i = 0; i < Tiers; i++)
            {
                var on = _struck[i];
                _danger[i].SetActive(on && (_blow == Blow.Warn || _blow == Blow.Strike));
                _paw[i].gameObject.SetActive(on);
                if (!on) continue;
                const float w = ArenaRight - ArenaLeft;
                var left = _traveler.transform.position.x + ArenaLeft;
                _danger[i].transform.position = new Vector3(left, TierY(i), 0f);
                // The fill grows from the T-Rex's side; full = the blow lands.
                var full = _blow == Blow.Warn ? Mathf.Clamp01(_blowTime / WarnTime) : 1f;
                _dangerFill[i].localScale = new Vector3(w * full, DangerHeight, 1f);
                _dangerFill[i].localPosition = new Vector3(w * full / 2f, DangerHeight / 2f, 0f);

                float reach;                   // 0 = drawn back at the tier's end, 1 = all the way across
                if (_blow == Blow.Warn) reach = -0.08f * full + Mathf.Sin(Time.time * 40f) * 0.015f * full;
                else if (_blow == Blow.Strike) reach = Mathf.Clamp01(_blowTime / PawReach);
                else reach = 1f - Mathf.Clamp01(_blowTime / RetractTime);
                _paw[i].position = new Vector3(left + w * reach, TierY(i), 0f);
            }
        }

        /// <summary>The blow missed her: she strikes back with a burst of time energy.</summary>
        void HitBack()
        {
            Health = Mathf.Max(0, Health - 1);
            _recoil = 0.8f;
            _flash = 0.12f;
            Say("DODGED!", TapColor, 0.5f);
            if (_anim != null) _anim.PlayPose(TravelerAnimator.Pose.Attack, 0.22f);
            var from = (Vector2)_traveler.transform.position;
            var head = HeadPosition;
            _fx.Burst(from, 8, TapColor, (head - from).normalized * 14f, 2f, 0.3f, 0.3f, falls: false);
            _fx.Burst(head, 14, TapColor, Vector2.zero, 7f, 0.35f, 0.4f, falls: false);
            if (_sfx != null && _hitClip != null) _sfx.PlayOneShot(_hitClip, 0.8f * _settings.SoundVolume);
        }

        void Hurt()
        {
            if (!_traveler.Invulnerable) Hearts = Mathf.Max(0, Hearts - 1);
            _roar = 0.5f;
            Say("OUCH!", new Color(1f, 0.4f, 0.35f), 0.6f);
            if (_anim != null) _anim.PlayPose(TravelerAnimator.Pose.Hurt, 0.3f);
            _fx.Burst(_traveler.transform.position, 12, RunnerShapes.HazardColor, new Vector2(3f, 3f), 5f, 0.3f, 0.4f);
            _follow.Shake(0.95f, 0.4f);
            if (_sfx != null && _missClip != null) _sfx.PlayOneShot(_missClip, 0.8f * _settings.SoundVolume);
        }

        void Say(string text, Color color, float seconds)
        {
            _judgement = text;
            _judgementColor = color;
            _judgementTime = seconds;
        }

        /// <summary>Dev hotkey (F12): the T-Rex falls now (in the fight).</summary>
        internal void DevWin()
        {
            if (CurrentState == State.Fight || CurrentState == State.Intro) Win();
        }

        // ---------- look ----------

        Vector2 HeadPosition => _root.TransformPoint(new Vector3(3f, 7f, 0f));

        void Stomp(float dt)
        {
            _stompTimer -= dt;
            if (_stompTimer > 0f) return;
            // Every step shakes the ground; heavier and quicker in the fight.
            var fight = InControl;
            _stompTimer = fight ? Mathf.Lerp(0.45f, 0.28f, Rage) : 0.5f;
            _follow.Shake(fight ? 0.14f : 0.07f, 0.1f);
            _fx.Burst(new Vector2(_x + 2f, _y + 0.1f), fight ? 6 : 3, new Color(0.78f, 0.68f, 0.52f, 0.9f), new Vector2(2f, 4f), 2.5f, 0.45f, 0.5f);
        }

        void Animate()
        {
            if (_root == null || !_root.gameObject.activeSelf) return;
            // Running legs and a bouncing body, jaw chomping when it roars or bites.
            var running = CurrentState >= State.Chase && CurrentState <= State.Fight && !_traveler.IsDead;
            var t = Time.time * (9f + 5f * Rage);
            var open = _roar > 0f || _lunge > 0.2f;
            if (_frames != null)
            {
                var frame = running ? (int)Mathf.Repeat(Time.time * (13f + 7f * Rage), RunFrames) : 0;
                _body.sprite = (open || CurrentState == State.Won ? _openFrames : _frames)[frame];
            }
            var bounce = running && _frames == null ? Mathf.Abs(Mathf.Sin(t)) * 0.35f : 0f;
            // Fallen over, it lies on the ground instead of sinking into it (it turns round its feet).
            var lying = CurrentState == State.Won ? Mathf.Clamp01(_stateTime / 0.8f) * 4.2f * _root.localScale.y : 0f;
            _root.position = new Vector3(_x - _recoil + _lunge, _y + bounce + lying, 0f);
            if (_legA != null) _legA.localPosition = new Vector3(-1.9f + (running ? Mathf.Sin(t) * 0.5f : 0f), 1.3f + (running ? Mathf.Max(0f, Mathf.Sin(t)) * 0.4f : 0f), 0f);
            if (_legB != null) _legB.localPosition = new Vector3(0.3f - (running ? Mathf.Sin(t) * 0.5f : 0f), 1.3f + (running ? Mathf.Max(0f, -Mathf.Sin(t)) * 0.4f : 0f), 0f);
            if (_jaw != null)
            {
                var drop = open ? 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(Time.time * 14f)) : 0f;
                _jaw.localPosition = new Vector3(_jaw.localPosition.x, _jawRestY - drop * 0.9f, 0f);
            }
            for (var i = 0; i < _parts.Count; i++)
                _parts[i].color = _flash > 0f ? (_frames != null ? new Color(1f, 0.5f, 0.45f) : Color.white) : _partColors[i];   // a picture cannot get whiter
        }

        // ---------- screen ----------

        GUIStyle _style, _small;

        void OnGUI()
        {
            if (_traveler == null || CurrentState == State.Waiting) return;
            var unit = Screen.height / 40f;
            var safe = Screen.safeArea;
            var top = Screen.height - safe.yMax;
            if (_style == null)
            {
                _style = new GUIStyle(TimetravelerUi.Label) { alignment = TextAnchor.MiddleCenter };
                _small = new GUIStyle(_style);
            }
            _style.fontSize = Mathf.RoundToInt(unit * 1.4f);
            _small.fontSize = Mathf.RoundToInt(unit * 0.75f);
            var style = _style;
            var small = _small;

            if (_roar > 0f && CurrentState <= State.Intro)
                Label(new Rect(0, Screen.height * 0.2f, Screen.width, unit * 2.5f), "ROAAAR!", style, new Color(1f, 0.5f, 0.3f));
            if (CurrentState == State.Chase) return;

            // Boss health and the traveler's hearts, under the top bar.
            var y = top + unit * 5.2f;
            var barRect = new Rect(safe.x + unit * 4.5f, y, safe.width - unit * 5.5f, unit * 1.1f);
            Label(new Rect(safe.x + unit * 0.5f, y - unit * 0.2f, unit * 4f, unit * 1.5f), "T-REX", small, Color.white);
            Fill(barRect, new Color(0f, 0f, 0f, 0.55f));
            Fill(new Rect(barRect.x, barRect.y, barRect.width * Health / MaxHealth, barRect.height), new Color(0.85f, 0.25f, 0.2f));
            for (var i = 0; i < StartHearts; i++)
                TimetravelerUi.Icon(new Rect(safe.x + unit * (0.5f + i * 1.4f), y + unit * 1.5f, unit * 1.3f, unit * 1.3f),
                    TimetravelerArt.UiHeart, new Color(1f, 0.35f, 0.45f), lit: i < Hearts);
            if (CurrentState == State.Intro)
            {
                Fill(new Rect(safe.x, Screen.height * 0.3f, safe.width, unit * 6.2f), new Color(0f, 0f, 0f, 0.65f));
                Label(new Rect(0, Screen.height * 0.3f, Screen.width, unit * 2.5f), "FIGHT!", style, TapColor);
                var touch = Touchscreen.current != null || Application.isMobilePlatform;
                Label(new Rect(safe.x, Screen.height * 0.3f + unit * 2.5f, safe.width, unit * 3.5f),
                    "Avoid red boxes!\n" + (touch ? "Tap: up   Swipe: down" : "Space: up   S: down"), style, Color.white);
            }

            if (_judgementTime > 0f && !string.IsNullOrEmpty(_judgement))
                Label(new Rect(0, Screen.height * 0.36f, Screen.width, unit * 2.5f), _judgement, style,
                    new Color(_judgementColor.r, _judgementColor.g, _judgementColor.b, Mathf.Clamp01(_judgementTime * 3f)));

            if (CurrentState == State.Lost)
            {
                Label(new Rect(0, Screen.height * 0.3f, Screen.width, unit * 2.5f), "The T-Rex won...", style, new Color(1f, 0.4f, 0.35f));
                if (_stateTime > 1f)
                    Label(new Rect(0, Screen.height * 0.3f + unit * 2.6f, Screen.width, unit * 2f), "Tap to fight again", style, Color.white);
            }
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static void Label(Rect r, string text, GUIStyle style, Color color)
        {
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.8f * color.a);
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), text, style);
            GUI.color = color;
            GUI.Label(r, text, style);
            GUI.color = old;
        }

        // ---------- generated music (no audio files needed) ----------

        const int Rate = 22050;

        /// <summary>Eight bars of drums and a bass line at 120 BPM, looped: just background music.</summary>
        static AudioClip BuildSong()
        {
            const float step = 0.25f;      // an eighth note
            const int steps = 64;
            var data = new float[(int)(steps * step * Rate)];
            var rng = new System.Random(5);
            float[] roots = { 110f, 87.31f, 130.81f, 98f };   // A, F, C, G
            for (var s = 0; s < steps; s++)
            {
                var t = s * step;
                if (s % 2 == 0) Kick(data, t);
                if (s % 4 == 2) Noise(data, t, 0.12f, 0.35f, rng);   // snare on 2 and 4
                Noise(data, t, 0.03f, 0.12f, rng);                   // hi-hat
                if (s % 2 == 0) Square(data, t, roots[(s / 8) % roots.Length], step * 1.6f, 0.16f);
            }
            for (var i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);
            var clip = AudioClip.Create("gc26_timetraveler_boss_song", data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static void Kick(float[] d, float at)
        {
            var start = (int)(at * Rate);
            var n = (int)(0.16f * Rate);
            var phase = 0f;
            for (var i = 0; i < n && start + i < d.Length; i++)
            {
                var t = i / (float)Rate;
                var f = Mathf.Lerp(130f, 45f, t / 0.16f);
                phase += f / Rate;
                d[start + i] += Mathf.Sin(phase * Mathf.PI * 2f) * 0.7f * (1f - t / 0.16f);
            }
        }

        static void Noise(float[] d, float at, float len, float vol, System.Random rng)
        {
            var start = (int)(at * Rate);
            var n = (int)(len * Rate);
            for (var i = 0; i < n && start + i < d.Length; i++)
                d[start + i] += ((float)rng.NextDouble() * 2f - 1f) * vol * (1f - i / (float)n);
        }

        static void Square(float[] d, float at, float freq, float len, float vol)
        {
            var start = (int)(at * Rate);
            var n = (int)(len * Rate);
            for (var i = 0; i < n && start + i < d.Length; i++)
            {
                var wave = Mathf.Repeat(i * freq / Rate, 1f) < 0.5f ? 1f : -1f;
                d[start + i] += wave * vol * Mathf.Exp(-3f * i / (float)n);
            }
        }

        static void Click(float[] d, float at, float freq, float len, float vol)
        {
            var start = (int)(at * Rate);
            var n = (int)(len * Rate);
            for (var i = 0; i < n && start + i < d.Length; i++)
                d[start + i] += Mathf.Sin(i * freq / Rate * Mathf.PI * 2f) * vol * Mathf.Exp(-8f * i / (float)n);
        }

        static AudioClip Blip(float freq, float len, float vol)
        {
            var data = new float[(int)(len * Rate)];
            Click(data, 0f, freq, len, vol);
            var clip = AudioClip.Create("gc26_timetraveler_boss_blip", data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void OnDestroy()
        {
            if (_song != null) Destroy(_song);
            if (_hitClip != null) Destroy(_hitClip);
            if (_missClip != null) Destroy(_missClip);

        }
    }
}
