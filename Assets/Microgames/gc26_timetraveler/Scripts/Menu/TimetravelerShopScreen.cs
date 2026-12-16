using System;
using UnityEngine;

namespace GC26.Timetraveler
{
    /// <summary>
    /// The shop: coins for upgrades that stay for good (see <see cref="TimetravelerShop"/>).
    /// Opened from a shop on the map or from the main menu. Greybox IMGUI, one card per upgrade.
    /// </summary>
    public class TimetravelerShopScreen : MonoBehaviour
    {
        static readonly Color Background = new Color(0.16f, 0.12f, 0.1f);
        static readonly Color CardColor = new Color(0f, 0f, 0f, 0.45f);
        static readonly Color CoinColor = new Color(1f, 0.85f, 0.25f);

        TimetravelerSave _save;
        Action _back;
        GUIStyle _title, _name, _text, _button;
        readonly TimetravelerUi _ui = new TimetravelerUi();

        public void Init(Camera cam, TimetravelerSave save, Action back)
        {
            _save = save;
            _back = back;
            cam.backgroundColor = Background;
        }

        void Update()
        {
            _ui.Update();
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) _back?.Invoke();
        }

        void OnGUI()
        {
            var unit = Screen.height / 40f;
            if (_title == null)
            {
                _title = new GUIStyle(TimetravelerUi.Label) { alignment = TextAnchor.MiddleCenter };
                _name = new GUIStyle(TimetravelerUi.Label) { alignment = TextAnchor.MiddleLeft };
                _text = new GUIStyle(TimetravelerUi.Label) { alignment = TextAnchor.UpperLeft, wordWrap = true };
                _button = TimetravelerUi.ButtonStyle();
            }
            _title.fontSize = Mathf.RoundToInt(unit * 1.5f);
            _name.fontSize = Mathf.RoundToInt(unit * 1.1f);
            _text.fontSize = Mathf.RoundToInt(unit * 0.8f);
            _button.fontSize = Mathf.RoundToInt(unit * 0.9f);

            var safe = Screen.safeArea;
            var x = safe.x + unit * 0.7f;
            var w = safe.width - unit * 1.4f;
            var y = Screen.height - safe.yMax + unit * 0.5f;

            if (_ui.Button(new Rect(x, y, unit * 5f, unit * 2f), "Back", _button)) _back?.Invoke();
            GUI.Label(new Rect(x, y, w, unit * 2f), "SHOP", _title);
            y += unit * 2.6f;
            GUI.contentColor = CoinColor;
            GUI.Label(new Rect(x, y, w, unit * 1.8f), $"Coins: {_save.Coins}", _title);
            GUI.contentColor = Color.white;
            y += unit * 2.4f;

            foreach (var upgrade in TimetravelerShop.All)
            {
                Card(new Rect(x, y, w, unit * 6.6f), upgrade, unit);
                y += unit * 7.2f;
            }
            GUI.Label(new Rect(x, y, w, unit * 2f), "Coins come from runs and mini-games.", _text);
        }

        void Card(Rect r, TimetravelerUpgrade upgrade, float unit)
        {
            var level = _save.UpgradeLevel(upgrade);
            var full = level >= upgrade.MaxLevel;
            Fill(r, CardColor);
            GUI.Label(new Rect(r.x + unit * 0.6f, r.y + unit * 0.3f, r.width, unit * 1.6f), upgrade.Name, _name);
            // One box per level, filled when bought.
            for (var i = 0; i < upgrade.MaxLevel; i++)
                Fill(new Rect(r.xMax - unit * (0.6f + (upgrade.MaxLevel - i) * 1.4f), r.y + unit * 0.6f, unit, unit),
                    i < level ? CoinColor : new Color(1f, 1f, 1f, 0.2f));

            var textW = r.width - unit * 8.2f;
            GUI.Label(new Rect(r.x + unit * 0.6f, r.y + unit * 2f, textW, unit * 2.2f), upgrade.About, _text);
            GUI.Label(new Rect(r.x + unit * 0.6f, r.y + unit * 4.2f, textW, unit * 2.2f),
                $"Now: {upgrade.Effects[level]}" + (full ? "" : $"\nNext: {upgrade.Effects[level + 1]}"), _text);

            var button = new Rect(r.xMax - unit * 7.2f, r.y + unit * 2.6f, unit * 6.6f, unit * 3f);
            var label = full ? "MAX" : $"Buy: {upgrade.Prices[level]}";
            if (_ui.Button(button, label, _button, !full && _save.Coins >= upgrade.Prices[level])) _save.TryBuy(upgrade);
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
