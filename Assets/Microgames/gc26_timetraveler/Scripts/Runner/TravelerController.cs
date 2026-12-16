using System;
using UnityEngine;

namespace GC26.Timetraveler
{
    /// <summary>
    /// The main character in the runner: auto-run, jump (always full height), double jump,
    /// slide, fast fall. Dies on hazards, on running into a wall, or on falling into a pit.
    /// Uses Rigidbody2D.gravityScale, never Physics2D.gravity (rule 6).
    /// Units: 16 px = 1 unit, so the 32x48 px sprite is 2 x 3 units.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class TravelerController : MonoBehaviour
    {
        [Serializable]
        public class Tuning
        {
            [Header("Size (units)")]
            public Vector2 standSize = new Vector2(1.5f, 3f);
            public Vector2 slideSize = new Vector2(2.2f, 1.2f);
            [Tooltip("The hitbox is narrower than the sprite, so near misses count as misses")]
            public float hitboxWidthScale = 0.8f;

            [Header("Jump")]
            [Tooltip("Height of a jump, in units (every jump is full height: no hold needed)")]
            public float jumpHeight = 6.5f;
            [Tooltip("Seconds to reach the top of a full jump")]
            public float jumpTimeToApex = 0.42f;
            public float doubleJumpHeight = 5f;
            [Tooltip("Gravity multiplier while falling, for a snappier landing")]
            public float fallGravityMultiplier = 1.2f;
            public float maxFallSpeed = 35f;
            public float fastFallSpeed = 40f;
            [Tooltip("A jump pressed this long before landing still counts")]
            public float jumpBufferTime = 0.15f;
            [Tooltip("A jump pressed this long after leaving a ledge still counts")]
            public float coyoteTime = 0.12f;

            [Header("Forgiveness")]
            [Tooltip("Hitting a block this close to its top edge steps up onto it instead of dying")]
            public float stepUpAssist = 1.2f;

            [Header("Slide")]
            [Tooltip("Slide time. Holding the button does NOT make it longer (no endless sliding); " +
                     "only being under something keeps her down, until she is out")]
            public float slideDuration = 0.6f;
            [Tooltip("After a slide she stays up at least this long, so tapping slide again and again is not endless either")]
            public float slideCooldown = 0.25f;
            [Tooltip("A slide pressed in the air starts on landing if she lands within this time")]
            public float slideBufferTime = 0.3f;
        }

        public Tuning tuning = new Tuning();

        public event Action<string> Died;
        public event Action<RunnerCoin> CoinTouched;
        /// <summary>Jump started (true = double jump in the air). For effects only.</summary>
        public event Action<bool> Jumped;
        /// <summary>Touched the ground after being in the air, with the downward speed at impact. For effects only.</summary>
        public event Action<float> Landed;

        public float RunSpeed { get; set; }
        public bool IsDead { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool IsSliding => _sliding;
        public event Action<RunnerSpring> Sprung;
        /// <summary>Went through a portal: (from, to) positions of her centre.</summary>
        public event Action<Vector2, Vector2> Teleported;
        public float ColliderHeight => _collider != null ? _collider.size.y : tuning.standSize.y;
        public float VelocityY => _body != null ? _body.linearVelocity.y : 0f;

        Rigidbody2D _body;
        BoxCollider2D _collider;
        Transform _visual;
        TravelerInput _input;
        float _killY;

        float _gravity;      // positive, units/s^2
        float _jumpSpeed;
        float _doubleJumpSpeed;
        bool _canDoubleJump;
        float _jumpBufferTimer;
        float _coyoteTimer;
        float _slideTimer;
        float _slideCooldownTimer;
        Collider2D _droppedThrough;     // a deck she is falling through (swipe down on it)
        float _dropTimer;
        float _slideBufferTimer;
        bool _sliding;
        float _lastAirFallSpeed;
        bool _fastFalling;

        readonly RaycastHit2D[] _hits = new RaycastHit2D[4];

        public void Init(TravelerInput input, Transform visual, float killY)
        {
            _input = input;
            _visual = visual;
            _killY = killY;

            _body = GetComponent<Rigidbody2D>();
            _body.freezeRotation = true;
            _body.gravityScale = 0f; // gravity is applied in FixedUpdate from the jump tuning
            _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _body.interpolation = RigidbodyInterpolation2D.Interpolate;
            _collider = GetComponent<BoxCollider2D>();

            RecalculateJump();
            SetSize(tuning.standSize);
        }

        /// <summary>Derive gravity and jump speeds from height and time (easier to tune).</summary>
        public void RecalculateJump()
        {
            _gravity = 2f * tuning.jumpHeight / (tuning.jumpTimeToApex * tuning.jumpTimeToApex);
            _jumpSpeed = _gravity * tuning.jumpTimeToApex;
            _doubleJumpSpeed = Mathf.Sqrt(2f * _gravity * tuning.doubleJumpHeight);
        }

        public void ResetAt(Vector2 position, float runSpeed)
        {
            IsDead = false;
            RunSpeed = runSpeed;
            _slideTimer = 0f;
            _slideCooldownTimer = 0f;
            _slideBufferTimer = 0f;
            RestoreDropThrough();
            _sliding = false;
            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;
            _canDoubleJump = true;
            IsGrounded = true;   // no landing puff right after a restart
            SetSize(tuning.standSize);
            _body.simulated = true;
            _body.position = position + new Vector2(0f, tuning.standSize.y / 2f);
            transform.position = _body.position;
            _body.linearVelocity = Vector2.zero;
        }

        void Update()
        {
            if (IsDead || _input == null) return;

            if (_input.JumpPressed) _jumpBufferTimer = tuning.jumpBufferTime;
            if (_input.SlidePressed) StartSlideOrFastFall(dropThroughDeck: true);
        }

        void FixedUpdate()
        {
            if (IsDead || _body == null) return;
            var dt = Time.fixedDeltaTime;

            var wasGrounded = IsGrounded;
            IsGrounded = CheckGrounded();
            if (IsGrounded && !wasGrounded) Landed?.Invoke(_lastAirFallSpeed);
            if (!IsGrounded) _lastAirFallSpeed = Mathf.Max(0f, -_body.linearVelocity.y);
            if (IsGrounded)
            {
                _coyoteTimer = tuning.coyoteTime;
                _canDoubleJump = true;
                _fastFalling = false;
            }
            else
            {
                _coyoteTimer -= dt;
            }

            var v = _body.linearVelocity;
            v.x = RunSpeed;

            // Jump (buffered) or double jump.
            if (_jumpBufferTimer > 0f)
            {
                // No jumping up into a log while sliding under it.
                if (_coyoteTimer > 0f && !(IsSliding && BlockedOverhead()))
                {
                    v.y = _jumpSpeed;
                    _coyoteTimer = 0f;
                    _jumpBufferTimer = 0f;
                    EndSlide();
                    Jumped?.Invoke(false);
                }
                // A press just before landing waits for the ground (buffered jump)
                // instead of wasting the double jump.
                else if (_canDoubleJump && !(v.y <= 0f && NearGround()))
                {
                    v.y = _doubleJumpSpeed;
                    _canDoubleJump = false;
                    _jumpBufferTimer = 0f;
                    Jumped?.Invoke(true);
                }
            }
            _jumpBufferTimer -= dt;

            // Custom gravity through the body's own velocity (Physics2D.gravity stays untouched).
            var g = _gravity * (v.y < 0f ? tuning.fallGravityMultiplier : 1f);
            v.y -= g * dt;
            v.y = Mathf.Max(v.y, -(_fastFalling ? tuning.fastFallSpeed : tuning.maxFallSpeed));

            _body.linearVelocity = v;

            // The slide lasts a fixed time (holding does not extend it) and never ends with something above
            // her head: under a log or in a tunnel she stays down until she is out.
            _slideCooldownTimer -= dt;
            _slideBufferTimer -= dt;
            if (_droppedThrough != null && (_dropTimer -= dt) <= 0f) RestoreDropThrough();
            if (_sliding)
            {
                _slideTimer -= dt;
                if (_slideTimer <= 0f && !BlockedOverhead()) EndSlide();
            }
            else if (_slideBufferTimer > 0f && IsGrounded)
            {
                _slideBufferTimer = 0f;
                // A swipe made in the air lands her on a deck; it must not also drop her through it.
                StartSlideOrFastFall(dropThroughDeck: false);
            }

            if (_body.position.y < _killY) Die("fell into a gap");
        }

        void StartSlideOrFastFall(bool dropThroughDeck)
        {
            if (IsGrounded)
            {
                // On a deck (one-way platform): swipe down drops her through it to the floor below.
                var floor = GroundCollider();
                if (dropThroughDeck && floor != null && floor.usedByEffector)
                {
                    DropThrough(floor);
                    return;
                }
                // Pressing again while sliding does not stretch it; right after a slide she must stand a moment.
                if (_sliding || _slideCooldownTimer > 0f) return;
                SetSize(tuning.slideSize);
                _sliding = true;
                _slideTimer = tuning.slideDuration;
            }
            else
            {
                _slideBufferTimer = tuning.slideBufferTime;   // slide on landing
                var v = _body.linearVelocity;
                v.y = -tuning.fastFallSpeed;
                _body.linearVelocity = v;
                _fastFalling = true;
            }
        }

        void DropThrough(Collider2D deck)
        {
            RestoreDropThrough();
            Physics2D.IgnoreCollision(_collider, deck, true);
            _droppedThrough = deck;
            _dropTimer = 0.45f;
            var v = _body.linearVelocity;
            v.y = -6f;
            _body.linearVelocity = v;
        }

        void RestoreDropThrough()
        {
            if (_droppedThrough != null && _collider != null) Physics2D.IgnoreCollision(_collider, _droppedThrough, false);
            _droppedThrough = null;
            _dropTimer = 0f;
        }

        /// <summary>Standing on a deck (one-way platform) she can drop through.</summary>
        public bool OnDeck
        {
            get
            {
                if (!IsGrounded || _collider == null) return false;
                var floor = GroundCollider();
                return floor != null && floor.usedByEffector;
            }
        }

        Collider2D GroundCollider()
        {
            var filter = new ContactFilter2D { useTriggers = false };
            var count = _collider.Cast(Vector2.down, filter, _hits, 0.06f);
            for (var i = 0; i < count; i++)
                if (_hits[i].normal.y > 0.6f) return _hits[i].collider;
            return null;
        }

        void EndSlide()
        {
            if (!_sliding) return;
            _sliding = false;
            _slideTimer = 0f;
            _slideCooldownTimer = tuning.slideCooldown;
            SetSize(tuning.standSize);
        }

        readonly Collider2D[] _overhead = new Collider2D[8];

        /// <summary>True if standing up now would put the traveler's head into a log or block.</summary>
        bool BlockedOverhead()
        {
            var feet = _body.position.y - _collider.size.y / 2f;
            var center = new Vector2(_body.position.x, feet + tuning.standSize.y / 2f + 0.05f);
            var size = new Vector2(_collider.size.x * 0.9f, tuning.standSize.y - 0.1f);
            var filter = new ContactFilter2D { useTriggers = true };
            var count = Physics2D.OverlapBox(center, size, 0f, filter, _overhead);
            for (var i = 0; i < count; i++)
            {
                var c = _overhead[i];
                if (c == _collider) continue;
                // Only real ceilings count: solids and deadly things, not coins, flags, springs.
                if (c.isTrigger && c.GetComponent<RunnerHazard>() == null) continue;
                return true;
            }
            return false;
        }

        /// <summary>Resize the collider and visual, keeping the feet on the ground.</summary>
        void SetSize(Vector2 size)
        {
            var oldHeight = _collider.size.y;
            _collider.size = new Vector2(size.x * tuning.hitboxWidthScale, size.y);
            if (_body != null && oldHeight > 0f)
            {
                var feetY = _body.position.y - oldHeight / 2f;
                _body.position = new Vector2(_body.position.x, feetY + size.y / 2f);
            }
            if (_visual != null) _visual.localScale = new Vector3(size.x, size.y, 1f);
        }

        bool CheckGrounded()
        {
            var filter = new ContactFilter2D { useTriggers = false };
            var count = _collider.Cast(Vector2.down, filter, _hits, 0.06f);
            for (var i = 0; i < count; i++)
                if (_hits[i].normal.y > 0.6f) return true;
            return false;
        }

        /// <summary>Ground within a short distance below (used to buffer a jump instead of double jumping).</summary>
        bool NearGround()
        {
            var filter = new ContactFilter2D { useTriggers = false };
            var count = _collider.Cast(Vector2.down, filter, _hits, 1.2f);
            for (var i = 0; i < count; i++)
                if (_hits[i].normal.y > 0.6f) return true;
            return false;
        }

        void OnCollisionEnter2D(Collision2D collision) => CheckWallHit(collision);
        void OnCollisionStay2D(Collision2D collision) => CheckWallHit(collision);

        /// <summary>
        /// Running face-first into a wall or block ends the run, unless the traveler only clipped
        /// its top edge: then he steps up onto it (much less frustrating).
        /// </summary>
        const float DeckGrabHeight = 1.5f;   // a deck edge this far above her feet is still climbed onto

        void CheckWallHit(Collision2D collision)
        {
            if (IsDead) return;
            for (var i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.x >= -0.7f) continue;

                var otherTop = collision.collider.bounds.max.y;
                var feet = _body.position.y - _collider.size.y / 2f;
                // Decks (one-way platforms) never kill: catching the edge pulls her up onto it, anything else is ignored.
                var deck = collision.collider.usedByEffector;
                if (deck && otherTop - feet > DeckGrabHeight) continue;
                if (otherTop - feet <= (deck ? DeckGrabHeight : tuning.stepUpAssist))
                {
                    _body.position = new Vector2(_body.position.x + 0.1f, otherTop + _collider.size.y / 2f + 0.02f);
                    var v = _body.linearVelocity;
                    v.y = Mathf.Max(0f, v.y);
                    _body.linearVelocity = v;
                    return;
                }
                Die($"ran into the side of '{collision.collider.name}'");
                return;
            }
        }

        /// <summary>World-space box of the traveler's collider (for the world-switch safety check).</summary>
        public Bounds BodyBounds => new Bounds(_body.position, new Vector3(_collider.size.x, _collider.size.y, 1f));

        void OnTriggerEnter2D(Collider2D other)
        {
            if (IsDead) return;
            if (other.TryGetComponent<RunnerCoin>(out var coin)) CoinTouched?.Invoke(coin);
            else if (other.TryGetComponent<RunnerSpring>(out var spring)) Launch(spring);
            else if (other.TryGetComponent<RunnerPortal>(out var portal)) Teleport(portal.exit);
            else if (other.GetComponent<RunnerHazard>() != null && !Invulnerable && !(Shielded != null && Shielded()))
                Die($"hit '{other.name}'");
        }

        /// <summary>A jump the game makes for her (into the portal after the boss).</summary>
        internal void JumpNow() => _jumpBufferTimer = tuning.jumpBufferTime;

        /// <summary>Through a portal: same speed, feet at <paramref name="feet"/>.</summary>
        void Teleport(Vector2 feet)
        {
            var from = _body.position;
            EndSlide();
            RestoreDropThrough();
            var to = feet + new Vector2(0f, _collider.size.y / 2f);
            _body.position = to;
            transform.position = to;
            var v = _body.linearVelocity;
            v.y = 0f;
            _body.linearVelocity = v;
            Teleported?.Invoke(from, to);
        }

        void Launch(RunnerSpring spring)
        {
            EndSlide();
            var v = _body.linearVelocity;
            v.y = Mathf.Sqrt(2f * _gravity * spring.height);
            _body.linearVelocity = v;
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            _canDoubleJump = true;
            spring.Used();
            Sprung?.Invoke(spring);
        }

        /// <summary>Dev hotkey (F2): hazards do not kill (falling into a gap still does).</summary>
        internal bool Invulnerable;

        /// <summary>Asked before an obstacle kills her; true = saved (the shop's shield). Pits and walls do not ask.</summary>
        internal Func<bool> Shielded;

        public void Die(string reason)
        {
            if (IsDead) return;
            if (Invulnerable && !reason.StartsWith("fell")) return;
            IsDead = true;
            _body.linearVelocity = Vector2.zero;
            _body.simulated = false;
            Died?.Invoke(reason);
        }
    }
}
