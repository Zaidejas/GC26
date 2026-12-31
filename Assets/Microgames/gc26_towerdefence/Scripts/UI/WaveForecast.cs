using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GC26.Towerdefence
{
    /// <summary>
    /// Above the GO button, while the player gets ready: running arrows, then what the next wave brings besides
    /// its usual enemies - bonus cards after it, an enemy never met before, a Driller, a boss. Hidden when it brings
    /// nothing of that.
    /// </summary>
    public class WaveForecast
    {
        const int Scale = 4;          // reference pixels per drawn pixel
        const float Pad = 12f, Gap = 10f, IconSize = 16 * Scale;
        const int BonusIcon = 2;       // the "Bonuses" picture of the handbook icons
        const int Unknown = 0, Driller = 1, Boss = 2; // frames of the forecast icons

        readonly LevelFlow _level;
        readonly RectTransform _plate;
        readonly Image _arrows;
        readonly Sprite[] _arrowFrames;
        readonly Sprite _bonus;
        readonly Sprite[] _signs;
        readonly float _fps;
        readonly List<Image> _icons = new();
        int _shownFor = -2;  // the wave the icons were made for
        int _lookedAt = -2;  // the wave whose new enemies were noted
        bool _newEnemy;      // it has an enemy the player had not met before (noted before its card is read)

        /// <param name="plate">An empty panel to fill (made by the HUD in its own look); it is turned black.</param>
        /// <param name="arrows">Frames side by side (Art/Own/16px/Wave_Arrows); null = no arrows.</param>
        /// <param name="handbookIcons">The 16 px icons of the handbook; null = no bonus icon.</param>
        /// <param name="signs">16 px frames (Art/Own/16px/Forecast_Icons): unknown enemy, Driller, boss.</param>
        public WaveForecast(LevelFlow level, RectTransform plate, Texture2D arrows, int arrowWidth, float arrowFps,
            Texture2D handbookIcons, Texture2D signs)
        {
            _level = level;
            _plate = plate;
            if (_plate.TryGetComponent<Image>(out var back))
            {
                back.color = Color.black;
                back.raycastTarget = false; // only something to look at: a tap on it goes to the slot under it
            }
            _fps = arrowFps;
            if (arrows != null && arrowWidth > 0)
            {
                int count = arrows.width / arrowWidth;
                _arrowFrames = new Sprite[count];
                for (int i = 0; i < count; i++) _arrowFrames[i] = Cut(arrows, i * arrowWidth, 0, arrowWidth, arrows.height);
                _arrows = NewImage("Arrows", new Vector2(arrowWidth, arrows.height) * Scale);
            }
            if (handbookIcons != null && handbookIcons.width >= (BonusIcon + 1) * 16)
                _bonus = Cut(handbookIcons, BonusIcon * 16, handbookIcons.height - 16, 16, 16);
            if (signs != null && signs.height >= 16)
            {
                _signs = new Sprite[signs.width / 16];
                for (int i = 0; i < _signs.Length; i++) _signs[i] = Cut(signs, i * 16, signs.height - 16, 16, 16);
            }
            _level.LevelBegun += () => _lookedAt = _shownFor = -2;
            _plate.gameObject.SetActive(false);
        }

        /// <summary>Call every frame; `show` = the HUD shows the wave counter.</summary>
        public void Update(bool show)
        {
            // Before the enemy cards of this wave mark its enemies as met.
            if (_lookedAt != _level.CurrentWave)
            {
                _lookedAt = _level.CurrentWave;
                _newEnemy = _level.NextWaveFind(e => !EnemyIntroView.WasMet(e) && !IsDriller(e) && !IsBoss(e)) != null;
            }
            show &= _level.State == LevelState.Build && !_level.IsOver && !_level.Choosing && !_level.Introducing
                    && _level.CurrentWave < _level.TotalWaves;
            if (show && _shownFor != _level.CurrentWave) Fill();
            show &= _icons.Count > 0 && _icons[0].gameObject.activeSelf;
            if (_plate.gameObject.activeSelf != show) _plate.gameObject.SetActive(show);
            if (!show || _arrows == null) return;
            _arrows.sprite = _arrowFrames[Mathf.FloorToInt(Time.unscaledTime * _fps) % _arrowFrames.Length];
        }

        static bool IsDriller(EnemyData e) => e.digSpeed > 0f;
        static bool IsBoss(EnemyData e) => e.IsBoss;

        /// <summary>The icons for the wave about to start, side by side after the arrows.</summary>
        void Fill()
        {
            _shownFor = _level.CurrentWave;
            var pictures = new List<Sprite>();
            var perks = LevelPerks.Current;
            int wave = _level.CurrentWave + 1; // 1-based, the one about to start
            // No cards after the last wave: the level is won then.
            if (_bonus != null && !_level.Data.CountsMines && perks != null && perks.All != null && perks.All.Count > 0 && wave < _level.TotalWaves
                && wave >= perks.FirstWave && (wave - perks.FirstWave) % perks.EveryWaves == 0)
                pictures.Add(_bonus);
            if (_newEnemy) Add(pictures, Unknown);
            if (_level.NextWaveFind(IsDriller) != null) Add(pictures, Driller);
            if (_level.NextWaveFind(IsBoss) != null) Add(pictures, Boss);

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
                _icons[i].sprite = pictures[i];
                _icons[i].rectTransform.anchoredPosition = new Vector2(x + IconSize / 2f, 0f);
                x += IconSize + Gap;
            }
            _plate.sizeDelta = new Vector2(x - Gap + Pad, height + 2f * Pad);
        }

        void Add(List<Sprite> pictures, int sign)
        {
            if (_signs != null && sign < _signs.Length) pictures.Add(_signs[sign]);
        }

        static Sprite Cut(Texture2D sheet, int x, int y, int w, int h) =>
            Sprite.Create(sheet, new Rect(x, y, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);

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
