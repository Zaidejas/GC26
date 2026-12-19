using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// The drawn shot of a tower that hits instantly (Sniper; every jump of Tesla's lightning, with a ball at the tower instead of a bullet): the bullet rushes from the muzzle to the target with
    /// its trail behind it, then the trail falls apart where it is. Only a picture, the damage is done by TowerUnit.
    /// </summary>
    public class ShotTrail : MonoBehaviour
    {
        const int Order = 30; // like the projectiles

        SpriteRenderer _trail, _bullet;
        TowerData _data;
        Sprite[] _frames;
        PoolManager _pool;
        string _key;
        Vector3 _from;
        float _length;
        bool _first;
        float _age;

        /// <param name="first">False for the later jumps of a chain: no ball where they start.</param>
        public static void Show(TowerData data, Vector3 from, Vector3 to, PlaceholderArt art, Transform effects, PoolManager pool,
            bool first = true)
        {
            string key = "trail:" + data.name;
            var go = pool.Get(key, effects, () =>
            {
                var trail = art.NewShape("ShotTrail", null, null, Vector3.zero, 1f, Color.white, Order);
                var made = trail.gameObject.AddComponent<ShotTrail>();
                made._trail = trail;
                made._bullet = art.NewShape("Bullet", null, trail.transform, Vector3.zero, 1f, Color.white, Order);
                return trail.gameObject;
            });
            var shot = go.GetComponent<ShotTrail>();
            shot._data = data;
            shot._frames = data.TrailFrames(art);
            shot._pool = pool;
            shot._key = key;
            shot._age = 0f;
            shot._first = first;
            Vector2 d = to - from;
            shot._length = d.magnitude;
            shot._from = new Vector3(from.x, from.y, 0f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
            shot.Draw();
        }

        void Update()
        {
            _age += Time.deltaTime;
            Draw();
        }

        void Draw()
        {
            float flown = _data.trailBall ? 1f : Mathf.Clamp01(_age / _data.trailFlight); // lightning is there at once
            int frame = Mathf.Max(0, Mathf.FloorToInt((_age - _data.trailFlight) * _data.trailFps));
            if (frame >= _data.trailFrames)
            {
                _pool.Release(_key, gameObject);
                return;
            }
            // One sprite whose picture repeats along the way; it is held at its middle.
            float length = Mathf.Max(0.01f, _length * flown);
            transform.position = _from + transform.up * (length / 2f);
            _trail.sprite = _frames[1 + frame];
            _trail.drawMode = SpriteDrawMode.Tiled;
            _trail.size = new Vector2((float)_data.trailFrameSize / _data.pixelsPerTile, length);
            if (_data.trailBall)
            {
                _bullet.sprite = _first && frame < _data.trailFrames - 1 ? _frames[0] : null;
                _bullet.transform.localPosition = new Vector3(0f, -length / 2f, -0.01f);
                return;
            }
            _bullet.sprite = flown < 1f ? _frames[0] : null;
            _bullet.transform.localPosition = Vector3.up * (length / 2f);
        }
    }
}
