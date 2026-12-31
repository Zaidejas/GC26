using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// Keeps the whole field on screen at any screen shape: sets the orthographic size so the field
    /// fits both in height and in width, and centers the camera on it.
    /// Horizontal screens show the 16x9 field; upright screens show the turned 9x16 field (see EnemyPath),
    /// with extra room above and below for the HUD (gold, lives, wave on top; the play button at the bottom).
    /// The field is fitted into the screen's safe area, so no part of it hides under a notch or a rounded corner.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class FieldCameraFit : MonoBehaviour
    {
        [Tooltip("The field is placed relative to this path object and turns with it.")]
        [SerializeField] EnemyPath path;

        [Tooltip("Empty space around the field, in tiles.")]
        [SerializeField, Min(0f)] float margin = 0.25f;

        [Tooltip("Upright screens only: extra tiles kept free above and below the field for the HUD.")]
        [SerializeField, Min(0f)] float verticalHudRoom = 2.5f;

        Camera _camera;
        /// <summary>The camera that shows the field.</summary>
        public Camera View => _camera;
        float _shakeStrength;
        float _shakeLeft;
        float _shakeTotal;
        Vector2 _kick;
        float _kickLeft;
        float _kickTotal;

        /// <summary>The game camera while playing (explosions kick it).</summary>
        public static FieldCameraFit Current { get; private set; }

        const float HudShare = 0.125f; // the upper panels of LevelHud take this share of a wide screen

        /// <summary>The upper panels cover the field above this world height (upright screens keep free room for them).</summary>
        public float HudBottom { get; private set; } = float.MaxValue;

        /// <summary>Shakes the view for a moment (castle hit). Stronger calls replace weaker ones.</summary>
        public void Shake(float strength, float seconds)
        {
            if (_shakeLeft > 0f && _shakeStrength * (_shakeLeft / _shakeTotal) > strength) return;
            _shakeStrength = strength;
            _shakeLeft = _shakeTotal = Mathf.Max(0.01f, seconds);
        }

        /// <summary>One short push of the view (an explosion): jumps by `offset` tiles and slides back.</summary>
        public void Kick(Vector2 offset, float seconds)
        {
            _kick = offset;
            _kickLeft = _kickTotal = Mathf.Max(0.01f, seconds);
        }

        void OnEnable()
        {
            _camera = GetComponent<Camera>();
            if (!Application.isPlaying) return;
            GameView.Use(_camera);
            Current = this;
        }

        void LateUpdate()
        {
            if (_camera == null) return;

            bool vertical = path != null && path.IsVertical;
            float width = path != null ? path.FieldWidth : EnemyPath.Columns;
            float height = path != null ? path.FieldHeight : EnemyPath.Rows;

            // A field without an edge needs no room around it: the HUD lies on its mountain and on free ground.
            bool fills = Application.isPlaying && path != null && path.FillsScreen;
            float halfWidth = width / 2f + (fills ? 0f : margin);
            float halfHeight = height / 2f + (fills ? 0f : margin + (vertical ? verticalHudRoom : 0f));
            float aspect = _camera.aspect > 0f ? _camera.aspect : 16f / 9f;

            // Only the safe part of the screen counts (0..1 of the width and height).
            Rect safe = Application.isPlaying ? SafeAreaFitter.Normalized : new Rect(0f, 0f, 1f, 1f);
            float safeW = Mathf.Max(0.1f, safe.width), safeH = Mathf.Max(0.1f, safe.height);

            _camera.orthographic = true;
            _camera.orthographicSize = Mathf.Max(halfHeight / safeH, halfWidth / (aspect * safeW));

            // Shift the camera so the field sits in the middle of the safe area, not of the whole screen.
            float viewH = _camera.orthographicSize * 2f, viewW = viewH * aspect;
            Vector3 offset = new Vector3((0.5f - safe.center.x) * viewW, (0.5f - safe.center.y) * viewH, 0f);

            Vector3 origin = path != null ? path.transform.position : Vector3.zero;
            Vector3 center = new Vector3(origin.x + width / 2f, origin.y + height / 2f, origin.z - 10f) + offset;
            // A level may want its field lower on an upright screen: the camera looks a bit higher.
            if (vertical && Application.isPlaying) center.y += path.ViewShiftDown;
            // Its mountain goes up to the ceiling; on a tall screen the free room is all below.
            if (vertical && fills) center.y = origin.y + height - (safe.yMax - 0.5f) * viewH;

            HudBottom = vertical ? float.MaxValue : center.y + viewH * (safe.yMax - 0.5f - HudShare);

            // Shake fades out over its time; only while playing.
            if (Application.isPlaying && _shakeLeft > 0f)
            {
                _shakeLeft -= Time.deltaTime;
                float k = Mathf.Clamp01(_shakeLeft / _shakeTotal);
                center += (Vector3)(Random.insideUnitCircle * _shakeStrength * k);
            }
            if (Application.isPlaying && _kickLeft > 0f)
            {
                _kickLeft -= Time.deltaTime;
                float k = Mathf.Clamp01(_kickLeft / _kickTotal);
                center += (Vector3)(_kick * (k * k));
            }
            transform.position = center;
        }
    }
}
