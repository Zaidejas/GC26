using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GC26.Towerdefence
{
    /// <summary>
    /// Above the GO button, while the player gets ready: running arrows, then what the next wave brings besides
    /// its enemies - bonus cards after it, a Driller, the boss. Hidden when it brings nothing of that.
    /// </summary>
    public class WaveForecast
    {
        const int Scale = 4;          // reference pixels per drawn pixel
        const float Pad = 12f, Gap = 10f, IconSize = 16 * Scale, EnemySize = 84f;
        const int BonusIcon = 2;       // the "Bonuses" picture of the handbook icons

        readonly LevelFlow _level;
        readonly RectTransform _plate;
        readonly Image _arrows;
        readonly Sprite[] _arrowFrames;
        readonly Sprite _bonus;
        readonly float _fps;
        readonly List<Image> _icons = new();
        readonly Dictionary<EnemyData, Sprite> _faces = new();
        int _shownFor = -2; // the wave the icons were made for

        /// <param name="plate">An empty panel to fill (made by the HUD in its own look).</param>
        /// <param name="arrows">Frames side by side (Art/Own/16px/Wave_Arrows); null = no arrows.</param>
        /// <param name="handbookIcons">The 16 px icons of the handbook; null = no bonus icon.</param>
        public WaveForecast(LevelFlow level, RectTransform plate, Texture2D arrows, int arrowWidth, float arrowFps,
            Texture2D handbookIcons)
        {
            _level = level;
            _plate = plate;
            // Only something to look at: a tap on it goes to the slot under it.
            if (_plate.TryGetComponent<Image>(out var back)) back.raycastTarget = false;
            _fps = arrowFps;
            if (arrows != null && arrowWidth > 0)
            {
                int count = arrows.width / arrowWidth;
                _arrowFrames = new Sprite[count];
                for (int i = 0; i < count; i++)
                    _arrowFrames[i] = Sprite.Create(arrows, new Rect(i * arrowWidth, 0, arrowWidth, arrows.height),
                        new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                _arrows = NewImage("Arrows", new Vector2(arrowWidth, arrows.height) * Scale);
            }
            if (handbookIcons != null && handbookIcons.width >= (BonusIcon + 1) * 16)
                _bonus = Sprite.Create(handbookIcons, new Rect(BonusIcon * 16, handbookIcons.height - 16, 16, 16),
                    new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            _plate.gameObject.SetActive(false);
        }

        /// <summary>Call every frame; `show` = the HUD shows the wave panel.</summary>
        public void Update(bool show)
        {
            show &= _level.State == LevelState.Build && !_level.IsOver && !_level.Choosing && !_level.Introducing
                    && _level.CurrentWave < _level.TotalWaves;
            if (show && _shownFor != _level.CurrentWave) Fill();
            show &= _icons.Count > 0 && _icons[0].gameObject.activeSelf;
            if (_plate.gameObject.activeSelf != show) _plate.gameObject.SetActive(show);
            if (!show || _arrows == null) return;
            _arrows.sprite = _arrowFrames[Mathf.FloorToInt(Time.unscaledTime * _fps) % _arrowFrames.Length];
        }

        /// <summary>The icons for the wave about to start, side by side after the arrows.</summary>
        void Fill()
        {
            _shownFor = _level.CurrentWave;
            var pictures = new List<(Sprite sprite, float size)>();
            var perks = LevelPerks.Current;
            int wave = _level.CurrentWave + 1; // 1-based, the one about to start
            // No cards after the last wave: the level is won then.
            if (_bonus != null && perks != null && perks.All != null && perks.All.Count > 0 && wave < _level.TotalWaves
                && wave >= perks.FirstWave && (wave - perks.FirstWave) % perks.EveryWaves == 0)
                pictures.Add((_bonus, IconSize));
            if (Face(_level.NextWaveFind(e => e.digSpeed > 0f)) is { } driller) pictures.Add((driller, EnemySize));
            if (Face(_level.NextWaveFind(e => e.shield > 0f || e.smashEvery > 0f)) is { } boss) pictures.Add((boss, EnemySize));

            while (_icons.Count < pictures.Count) _icons.Add(NewImage("Icon", Vector2.one * IconSize));
            float x = Pad, height = IconSize;
            if (_arrows != null)
            {
                _arrows.rectTransform.anchoredPosition = new Vector2(x + _arrows.rectTransform.sizeDelta.x / 2f, 0f);
                x += _arrows.rectTransform.sizeDelta.x + Gap;
                height = Mathf.Max(height, _arrows.rectTransform.sizeDelta.y);
            }
            for (int i = 0; i < _icons.Count; i++)
            {
                bool used = i < pictures.Count;
                _icons[i].gameObject.SetActive(used);
                if (!used) continue;
                var (sprite, size) = pictures[i];
                _icons[i].sprite = sprite;
                _icons[i].rectTransform.sizeDelta = Vector2.one * size;
                _icons[i].rectTransform.anchoredPosition = new Vector2(x + size / 2f, 0f);
                x += size + Gap;
                height = Mathf.Max(height, size);
            }
            _plate.sizeDelta = new Vector2(x - Gap + Pad, height + 2f * Pad);
        }

        /// <summary>The first walking frame of an enemy (facing the player).</summary>
        Sprite Face(EnemyData enemy)
        {
            if (enemy == null || enemy.sheet == null) return null;
            if (_faces.TryGetValue(enemy, out var face)) return face;
            int size = Mathf.Min(enemy.frameSize, enemy.sheet.width, enemy.sheet.height);
            face = Sprite.Create(enemy.sheet, new Rect(0, enemy.sheet.height - size, size, size), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect);
            _faces[enemy] = face;
            return face;
        }

        Image NewImage(string name, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(_plate, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.sizeDelta = size;
            var image = rect.gameObject.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }
    }
}
