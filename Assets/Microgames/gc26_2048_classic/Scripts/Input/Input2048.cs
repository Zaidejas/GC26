using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GC26._2048Classic
{
    /// <summary>
    /// Turns the gc26_2048_classic_Gameplay action map into game events (TDD 7).
    /// Keys are separate button actions, so rolling from one arrow to the next never drops a move.
    /// The gamepad stick has a 0.5 deadzone and must return to center before the next move.
    /// Swipe / mouse drag (TDD 7.2): once a drag gets longer than 5% of the short screen side it is a move
    /// along its dominant axis (one move per press). A press that starts on a button or another control is not a swipe.
    /// Drags come from the UI EventSystem through <see cref="SwipeArea2048"/> on the game canvas, the same touch path
    /// the buttons use: the PointerPress / PointerPosition actions gave no swipes at all on the phone.
    /// The map is enabled in OnEnable and disabled in OnDisable, so nothing stays active after the scene unloads.
    /// </summary>
    public sealed class Input2048 : MonoBehaviour
    {
        public const string MapName = "gc26_2048_classic_Gameplay";

        [SerializeField] InputActionAsset actions;
        [SerializeField, Range(0.1f, 0.9f)] float stickDeadzone = 0.5f;
        [SerializeField, Range(0.01f, 0.2f)] float swipeThreshold = 0.05f;

        public event Action<Direction2048> Moved;
        public event Action PausePressed;
        public event Action NewGamePressed;
        public event Action UndoPressed;

        InputActionMap _map;
        InputAction _up, _down, _left, _right, _stick, _pause, _newGame, _undo;
        bool _stickArmed = true;

        /// <summary>False while a menu or dialog is open: moves are ignored, Pause still works.</summary>
        public bool GameplayEnabled { get; set; } = true;

        void Awake()
        {
            _map = actions.FindActionMap(MapName, throwIfNotFound: true);
            _up = _map.FindAction("Up", true);
            _down = _map.FindAction("Down", true);
            _left = _map.FindAction("Left", true);
            _right = _map.FindAction("Right", true);
            _stick = _map.FindAction("Stick", true);
            _pause = _map.FindAction("Pause", true);
            _newGame = _map.FindAction("NewGame", true);
            _undo = _map.FindAction("Undo", true);
            var canvas = GetComponentInChildren<Canvas>(true);
            if (canvas != null)
            {
                var area = canvas.GetComponent<SwipeArea2048>();
                if (area == null) area = canvas.gameObject.AddComponent<SwipeArea2048>();
                area.Owner = this;
            }
        }

        void OnEnable()
        {
            _up.performed += OnUp;
            _down.performed += OnDown;
            _left.performed += OnLeft;
            _right.performed += OnRight;
            _pause.performed += OnPause;
            _newGame.performed += OnNewGame;
            _undo.performed += OnUndo;
            _stickArmed = true;
            _map.Enable();
        }

        void OnDisable()
        {
            _map.Disable();
            _up.performed -= OnUp;
            _down.performed -= OnDown;
            _left.performed -= OnLeft;
            _right.performed -= OnRight;
            _pause.performed -= OnPause;
            _newGame.performed -= OnNewGame;
            _undo.performed -= OnUndo;
        }

        void Update()
        {
            UpdateStick();
        }

        /// <summary>Called by <see cref="SwipeArea2048"/> while dragging; true once the drag made a move.</summary>
        public bool TrySwipe(Vector2 delta)
        {
            if (!TrySwipeDirection(delta, Mathf.Min(Screen.width, Screen.height) * swipeThreshold, out var dir))
                return false;
            Emit(dir);
            return true;
        }

        /// <summary>
        /// A drag of <paramref name="delta"/> pixels is a move when it is at least <paramref name="minLength"/> long;
        /// the direction is its dominant axis (screen y up = Up).
        /// </summary>
        public static bool TrySwipeDirection(Vector2 delta, float minLength, out Direction2048 dir)
        {
            dir = default;
            if (delta.sqrMagnitude < minLength * minLength || delta == Vector2.zero) return false;
            dir = DominantDirection(delta);
            return true;
        }

        void UpdateStick()
        {
            var v = _stick.ReadValue<Vector2>();
            float m = v.magnitude;
            if (m < stickDeadzone * 0.6f) { _stickArmed = true; return; }
            if (!_stickArmed || m < stickDeadzone) return;
            _stickArmed = false;
            Emit(DominantDirection(v));
        }

        /// <summary>Dominant axis of a screen-space vector; positive y is Up.</summary>
        public static Direction2048 DominantDirection(Vector2 v) =>
            Mathf.Abs(v.x) >= Mathf.Abs(v.y)
                ? (v.x >= 0f ? Direction2048.Right : Direction2048.Left)
                : (v.y >= 0f ? Direction2048.Up : Direction2048.Down);

        void Emit(Direction2048 dir)
        {
            if (GameplayEnabled) Moved?.Invoke(dir);
        }

        void OnUp(InputAction.CallbackContext _) => Emit(Direction2048.Up);
        void OnDown(InputAction.CallbackContext _) => Emit(Direction2048.Down);
        void OnLeft(InputAction.CallbackContext _) => Emit(Direction2048.Left);
        void OnRight(InputAction.CallbackContext _) => Emit(Direction2048.Right);
        void OnPause(InputAction.CallbackContext _) => PausePressed?.Invoke();
        void OnNewGame(InputAction.CallbackContext _) { if (GameplayEnabled) NewGamePressed?.Invoke(); }
        void OnUndo(InputAction.CallbackContext _) { if (GameplayEnabled) UndoPressed?.Invoke(); }
    }
}
