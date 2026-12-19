using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// Plays a run of sprite-sheet frames once (an enemy's death), then goes back to the pool.
    /// Started by PlaceholderArt.PlayOnce.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteAnimationOnce : MonoBehaviour
    {
        SpriteRenderer _renderer;
        Sprite[] _frames;
        int _start, _count;
        float _fps, _age;
        PoolManager _pool;
        string _key;

        public void Play(Sprite[] frames, int start, int count, float fps, PoolManager pool, string key, float delay = 0f)
        {
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            _frames = frames;
            _start = start;
            _count = Mathf.Max(1, count);
            _fps = Mathf.Max(0.01f, fps);
            _age = -delay;
            _pool = pool;
            _key = key;
            _renderer.sprite = frames[start];
            _renderer.enabled = delay <= 0f;
        }

        void Update()
        {
            if (_frames == null) return;
            _age += Time.deltaTime;
            if (_age < 0f) return; // not yet
            _renderer.enabled = true;
            int i = Mathf.FloorToInt(_age * _fps);
            if (i >= _count)
            {
                _frames = null;
                if (_pool != null) _pool.Release(_key, gameObject);
                else Destroy(gameObject);
                return;
            }
            _renderer.sprite = _frames[_start + i];
        }
    }
}
