using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// What the Blast Cube leaves (EnemyData.blastRadius): its death window (played by EnemyUnit) begins to shine, a red
    /// spot shows how far it will reach, on the last frame, the star, it explodes and hurts every enemy near, and its
    /// pieces fly apart. Made by WaveSpawner, which also takes it away on a restart.
    /// Destroyed by a mine, it goes on with that mine's combo (LevelFlow).
    /// </summary>
    public class CubeBlast : MonoBehaviour
    {
        const int GlowOrder = 9, PieceOrder = 22; // under the ground enemies; over all of them
        const int Pieces = 9;
        const float PieceSeconds = 1.1f, BlinkSeconds = 0.4f, FlySeconds = 0.55f;
        const float PieceFps = 9f, BlinkFps = 16f;
        static readonly Color Glow = new(1f, 0.1f, 0.1f);

        EnemyData _data;
        WaveSpawner _enemies;
        PlaceholderArt _art;
        SpriteRenderer _glow;
        Sprite[] _frames;
        SpriteRenderer[] _pieces;
        Vector3[] _to;
        float[] _high;
        int _byBlast;
        bool _byMine;
        float _age;

        public static void Leave(EnemyUnit cube, WaveSpawner enemies, PlaceholderArt art)
        {
            var go = new GameObject("CubeBlast");
            go.transform.SetParent(enemies.transform, false);
            go.transform.position = cube.transform.position;
            var blast = go.AddComponent<CubeBlast>();
            blast._data = cube.Data;
            blast._enemies = enemies;
            blast._art = art;
            blast._byMine = cube.KilledByMine;
            blast._byBlast = cube.BlastBy;
            blast._glow = art.NewShape("Glow", art.Circle, go.transform, go.transform.position, 0f, Color.clear, GlowOrder);
        }

        float StarAt => _data.deathSeconds * (_data.deathFrames - 1) / _data.deathFrames;
        float ShineAt => _data.deathSeconds * _data.blastShineFrame / _data.deathFrames;

        void Update()
        {
            // Lost when Unity recompiles during Play.
            if (_data == null || _enemies == null) { Destroy(gameObject); return; }
            _age += Time.deltaTime;
            if (_pieces != null) { Fly(); return; }
            if (_age >= StarAt) { Explode(); return; }
            if (_age < ShineAt) return;
            float k = (_age - ShineAt) / Mathf.Max(0.01f, StarAt - ShineAt);
            _glow.transform.localScale = Vector3.one * (_data.blastRadius * 2f * Mathf.Sqrt(k));
            _glow.color = new Color(Glow.r, Glow.g, Glow.b, 0.22f + 0.12f * Mathf.Sin(_age * 40f));
        }

        void Explode()
        {
            GameSounds.Explosion();
            Vector3 at = transform.position;
            var all = _enemies.Alive;
            for (int i = 0; i < all.Count; i++)
            {
                var e = all[i];
                if (e == null || !e.IsAlive || Vector2.Distance(e.transform.position, at) > _data.blastRadius) continue;
                if (_byMine) e.BlastBy = _byBlast;
                e.TakeDamage(_data.blastDamage, mine: _byMine);
            }
            if (Tunnels.Current != null) Tunnels.Current.PlayBurst(at, _data.blastRadius);
            else _art.FlashRing(at, _data.blastRadius, new Color(1f, 0.6f, 0.2f), 0.3f, transform.parent);
            if (TowerdefenceSettings.CameraShake && FieldCameraFit.Current != null) FieldCameraFit.Current.Shake(0.12f, 0.25f);

            _glow.enabled = false;
            _age = 0f;
            _frames = EnemyUnit.PieceFrames(_data, _art);
            _pieces = new SpriteRenderer[_frames.Length > 0 ? Pieces : 0];
            _to = new Vector3[_pieces.Length];
            _high = new float[_pieces.Length];
            for (int i = 0; i < _pieces.Length; i++)
            {
                // All around, not all to one side.
                float angle = (i + Random.Range(0.1f, 0.9f)) * 2f * Mathf.PI / _pieces.Length;
                _to[i] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * (_data.blastRadius * Random.Range(0.45f, 0.95f));
                _high[i] = Random.Range(0.3f, 0.8f);
                _pieces[i] = _art.NewShape("Piece", _frames[i % _frames.Length], transform, at, 1f, Color.white, PieceOrder);
                _pieces[i].flipX = Random.value < 0.5f;
            }
        }

        /// <summary>They fly in arcs, turning over between their frames, lie for a moment, blink and are gone.</summary>
        void Fly()
        {
            if (_age >= PieceSeconds) { Destroy(gameObject); return; }
            float k = Mathf.Clamp01(_age / FlySeconds);
            float far = 1f - (1f - k) * (1f - k);
            bool blinks = _age > PieceSeconds - BlinkSeconds;
            for (int i = 0; i < _pieces.Length; i++)
            {
                _pieces[i].transform.position = transform.position + _to[i] * far + Vector3.up * (_high[i] * 4f * k * (1f - k));
                _pieces[i].sprite = _frames[(Mathf.FloorToInt(_age * PieceFps) + i) % _frames.Length];
                _pieces[i].enabled = !blinks || (Mathf.FloorToInt(_age * BlinkFps) + i) % 2 == 0;
            }
        }
    }
}
