using UnityEngine;

namespace GC26.Towerdefence
{
    /// <summary>
    /// Small arrows over a slowed enemy (TowerData.slowSheet): they fall, sway a little and melt. A fully upgraded
    /// tower adds snowflakes (slowExtraSheet).
    /// When the slow is over no new ones come and the last ones melt. A child of the enemy, reused with it.
    /// </summary>
    public class SlowEffect : MonoBehaviour
    {
        const int Arrows = 3, Count = 5;  // the rest are the snowflakes
        const int Order = 22;             // over the enemies, under shots and bars
        const float Pixel = 1f / 32f;
        const float Seconds = 0.9f;       // from appearing to nothing
        const float WholeShare = 0.55f;   // of that time it is whole, then it melts
        const float Fall = 0.45f;         // tiles
        const float Sway = 1.5f * Pixel;

        EnemyUnit _unit;
        SpriteRenderer _body;
        PlaceholderArt _art;
        int _life;
        readonly SpriteRenderer[] _bits = new SpriteRenderer[Count];
        readonly float[] _age = new float[Count]; // < 0: waits for its turn; >= Seconds: gone
        readonly Vector2[] _from = new Vector2[Count];
        Sprite[] _frames, _extra;

        public static void On(EnemyUnit unit, SpriteRenderer body, PlaceholderArt art)
        {
            var effect = unit.GetComponent<SlowEffect>();
            if (effect == null)
            {
                effect = unit.gameObject.AddComponent<SlowEffect>();
                effect._unit = unit;
                effect._body = body;
                effect._art = art;
                effect._life = unit.Life - 1;
                for (int i = 0; i < Count; i++)
                    effect._bits[i] = art.NewShape("Slow", null, unit.transform, unit.transform.position, 1f, Color.white, Order);
            }
            if (effect._life != unit.Life || !effect.enabled)
                for (int i = 0; i < Count; i++) effect.Begin(i, i < Arrows ? -Seconds * i / Arrows : -Seconds * (i - Arrows + 0.3f) / (Count - Arrows));
            effect._life = unit.Life;
            var sheet = unit.SlowedBy.slowSheet;
            effect._frames = art.Frames(sheet, sheet.height, sheet.height, new Vector2(0.5f, 0.5f), 32);
            var extra = unit.SlowLevel >= TowerUnit.MaxLevel ? unit.SlowedBy.slowExtraSheet : null;
            effect._extra = extra != null ? art.Frames(extra, extra.height, extra.height, new Vector2(0.5f, 0.5f), 32) : null;
            effect.enabled = true;
        }

        void Begin(int i, float age)
        {
            _age[i] = age;
            // Each keeps to its own part of the body, so they do not lie on each other.
            int parts = i < Arrows ? Arrows : Count - Arrows, part = i < Arrows ? i * 2 % Arrows : i - Arrows;
            float wide = Mathf.Clamp(_body.bounds.size.x * 0.8f, 0.7f, 1.4f);
            _from[i] = new Vector2(((part + Random.Range(0.35f, 0.65f)) / parts - 0.5f) * wide, Random.Range(0.15f, 0.4f));
        }

        void LateUpdate()
        {
            bool any = false;
            bool here = _life == _unit.Life && _unit.IsAlive;
            for (int i = 0; i < Count; i++)
            {
                _age[i] += Time.deltaTime;
                if (_age[i] >= Seconds && here && _unit.IsSlowed) Begin(i, 0f);
                bool waits = _age[i] < 0f;
                var frames = i < Arrows ? _frames : _extra;
                bool shown = here && !waits && _age[i] < Seconds && frames != null;
                if (waits && !_unit.IsSlowed) _age[i] = Seconds;
                _bits[i].enabled = shown;
                any |= here && _age[i] < Seconds;
                if (!shown) continue;
                float k = _age[i] / Seconds;
                int melting = frames.Length - 1;
                int frame = k < WholeShare ? 0 : 1 + Mathf.Min(melting - 1, (int)((k - WholeShare) / (1f - WholeShare) * melting));
                _bits[i].sprite = frames[frame];
                var at = _from[i] + new Vector2(Mathf.Sin(_age[i] * 9f + i * 2f) * Sway, -Fall * k);
                at = new Vector2(Mathf.Round(at.x / Pixel), Mathf.Round(at.y / Pixel)) * Pixel; // steps of whole pixels
                var t = _bits[i].transform;
                t.position = _unit.transform.position + (Vector3)at;
                t.rotation = Quaternion.identity;
                t.localScale = Vector3.one / Mathf.Max(0.0001f, _unit.transform.localScale.x);
            }
            if (!any) enabled = false;
        }
    }
}
