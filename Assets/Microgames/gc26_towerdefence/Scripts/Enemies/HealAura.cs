using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// The circle around a healer (Shaman), as wide as its healing radius: plays its frames over and over.
    /// A child of the enemy, so it moves, dies and comes back from the pool with it.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class HealAura : MonoBehaviour
    {
        const float Fps = 7f;

        SpriteRenderer _renderer;
        Sprite[] _frames;
        float _time;

        public static void Attach(EnemyUnit unit, PlaceholderArt art)
        {
            var data = unit.Data;
            var sheet = data.healAura;
            // Frames are square; the sheet is 4 of them wide. One frame = 1 unit, scaled to the radius.
            int size = sheet.width / 4;
            var frames = art.Frames(sheet, size, size, new Vector2(0.5f, 0.5f), size);
            var sr = art.NewShape("HealRadius", frames[0], unit.transform, unit.transform.position, 1f, Color.white, 9);
            sr.transform.localScale = Vector3.one * (data.healRadius * 2f / unit.transform.localScale.x);
            var aura = sr.gameObject.AddComponent<HealAura>();
            aura._renderer = sr;
            aura._frames = frames;
        }

        void Update()
        {
            if (_frames == null) return;
            _time += Time.deltaTime;
            _renderer.sprite = _frames[Mathf.FloorToInt(_time * Fps) % _frames.Length];
        }
    }
}
