using System.Collections.Generic;
using GC26.Core;
using UnityEngine;
using UnityEngine.UI;

namespace GC26.Bomber
{
    // Pause menu with categories (Settings → Sound & vibration / Controls / Screen / Bug journal / Developer),
    // the enemy glossary and the pixel-art close button that every panel has in its top-right corner.
    public sealed partial class BomberPhoneUI
    {
        Image _closeImg; Rect _closeRect; System.Action _closeAct;
        bool _vibration = true; int _lastHp = -1;

        /// <summary>Panels that keep the game paused while open (hub terminals do not: the hub has no enemies).</summary>
        static bool PausingPanel(string kind) => kind == "pause" || kind == "settings" || kind == "dev" || kind == "journal" || kind == "codex"
                                              || (kind != null && kind.StartsWith("set_"));

        void BuildMenu()
        {
            _vibration = PlayerPrefs.GetInt(Pref("vibration"), 1) == 1;
            _closeImg = Img("Close", _panel, CloseSprite(), Color.white); _closeImg.enabled = false;
            BuildDeath();
            _toastBg.transform.SetAsLastSibling(); _toast.transform.SetAsLastSibling();   // messages ("Не хватает Данных") above open panels
        }

        /// <summary>12×12 pixel-art "X" in a frame, drawn in code like the rest of the game's art.</summary>
        static Sprite CloseSprite()
        {
            const int n = 12; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Color frame = new Color32(255, 89, 110, 255), shade = new Color32(150, 40, 60, 255), bg = new Color32(26, 16, 32, 255), x = new Color32(255, 232, 236, 255);
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    bool edge = i == 0 || j == 0 || i == n - 1 || j == n - 1, corner = (i == 0 || i == n - 1) && (j == 0 || j == n - 1);
                    var c = corner ? Color.clear : edge ? (j == 0 || i == n - 1 ? shade : frame) : bg;   // darker bottom/right edge: a bit of depth
                    int a = i - 3, b = j - 3;                                                             // clean 1-pixel X inside 3..8
                    if (a >= 0 && a <= 5 && b >= 0 && b <= 5 && (a == b || a + b == 5)) c = x;
                    tex.SetPixel(i, j, c);
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        void LayoutClose(float cx, float cy, float cw)
        {
            _closeRect = new Rect(cx + cw - 58f, cy + 12f, 46f, 46f);
            Place(_closeImg.rectTransform, _closeRect.x, _closeRect.y, _closeRect.width, _closeRect.height);
        }

        /// <summary>What the close button (and Esc / Back) does on each panel; null — no close button (a choice is required).</summary>
        System.Action CloseFor(string kind)
        {
            switch (kind)
            {
                case null: case "end": case "reward": return null;
                case "bench": return HidePanelBench;
                case "settings": case "codex": return Pause;
                case "journal": case "dev": return ShowSettings;
                default: return kind.StartsWith("set_") ? (System.Action)ShowSettings : HidePanel;
            }
        }

        bool TryClose(Vector2 p)
        {
            if (_closeAct == null || !_closeImg.enabled) return false;
            var r = _closeRect; r.xMin -= 10f; r.yMin -= 10f; r.xMax += 10f; r.yMax += 10f;   // a bit bigger for a finger
            if (!r.Contains(p)) return false;
            _closeAct(); return true;
        }

        // ================= pause =================
        void Pause()
        {
            var w = _ctx.World; var rows = new List<(string, System.Action)> { ("Продолжить", HidePanel), ("Настройки", ShowSettings), ("Глоссарий врагов", ShowCodex) };
            if (w.Mode == BomberMode.Tutorial) rows.Add(("Пропустить обучение", () => { HidePanel(); w.SkipTutorial(); }));
            if (w.Mode == BomberMode.Hub) rows.Add(("Пройти обучение заново", () => { HidePanel(); w.EnterTutorial(); }));
            if (w.Mode == BomberMode.Run) rows.Add(("Сдаться (в хаб, ½ Данных)", () => { HidePanel(); w.Abandon(); }));
            rows.Add(("Lobby", () => _ctx.ExitToMenu()));
            ShowPanelEx("pause", "Пауза", "", 64f, 0f, false, rows.ToArray());
        }

        void ShowSettings()
        {
            var rows = new List<(string, System.Action)>
            {
                (Lang == BomberLang.Ru ? "Язык: Русский  (Language)" : "Language: English  (Язык)", () => { SetLanguage(Lang == BomberLang.Ru ? BomberLang.En : BomberLang.Ru); ShowSettings(); }),
                ("Звук и вибрация", ShowSoundSettings),
                ("Управление", ShowControlSettings),
                ("Экран", ShowScreenSettings),
                ($"Журнал ошибок{(_ctx.Log.Entries.Count > 0 ? $" ({_ctx.Log.Entries.Count})" : "")}", ShowJournal),
            };
            if (DevTools) rows.Add(("Разработка", ShowDev));
            rows.Add(("Назад", Pause));
            ShowPanelEx("settings", "Настройки", "", 64f, 0f, false, rows.ToArray());
        }

        void ShowSoundSettings()
        {
            var au = _ctx.Audio;
            ShowPanelEx("set_sound", "Звук и вибрация", "", 64f, 0f, false,
                ($"Громкость: {Mathf.RoundToInt(au.Volume * 100)}%", () => { au.SetVolume(au.Volume >= 0.99f ? 0f : au.Volume < 0.39f ? 0.4f : au.Volume < 0.79f ? 0.8f : 1f); ShowSoundSettings(); }),
                ($"Музыка: {(au.Music ? "вкл" : "выкл")}", () => { au.SetMusic(!au.Music); ShowSoundSettings(); }),
                ($"Вибрация: {(_vibration ? "вкл" : "выкл")}", () => { SetVibration(!_vibration); ShowSoundSettings(); }),
                ("Назад", ShowSettings));
        }

        void ShowControlSettings()
        {
            ShowPanelEx("set_ctrl", "Управление", $"Размер кнопок: {Mathf.RoundToInt(_btnScale * 100)}%", 64f, 0f, false,
                ("Кнопки крупнее", () => SetButtonScale(_btnScale + 0.1f)),
                ("Кнопки мельче", () => SetButtonScale(_btnScale - 0.1f)),
                ("Расположение кнопок", EditControls),
                ("Назад", ShowSettings));
        }

        void ShowScreenSettings()
        {
            ShowPanelEx("set_screen", "Экран", "", 64f, 0f, false,
                ($"Тёмная станция: {(_ctx.View.Dark ? "вкл" : "выкл")}", () => { _ctx.View.SetDark(!_ctx.View.Dark); ShowScreenSettings(); }),
                ($"Счётчик FPS: {(_showFps ? "вкл" : "выкл")}", () => { _showFps = !_showFps; ShowScreenSettings(); }),
                ("Назад", ShowSettings));
        }

        // ================= vibration =================
        void SetVibration(bool on)
        {
            _vibration = on; PlayerPrefs.SetInt(Pref("vibration"), on ? 1 : 0); PlayerPrefs.Save();
            if (on) Vibrate();
        }

        static void Vibrate()
        {
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }

        /// <summary>Short vibration when the drone loses a hull cell (phones only).</summary>
        void SyncVibration(BomberWorld w)
        {
            int hp = w.P.Hp;
            if (_vibration && _lastHp >= 0 && hp < _lastHp && w.Mode == BomberMode.Run) Vibrate();
            _lastHp = hp;
        }

        // ================= enemy glossary =================
        void ShowCodex()
        {
            var m = _ctx.World.Meta; var rows = new List<(string, System.Action)>(); int got = 0;
            string[] sectorNames = { "", "Доки", "Реакторный блок", "Ядро ОРАКУЛА" };
            for (int s = 1; s <= 3; s++)
            {
                rows.Add(($"<size=18><b>Сектор {s} · {sectorNames[s]}</b></size>", null));
                foreach (var e in BomberCodex.Entries) if (!e.IsBoss && e.Sector == s) { if (m.InCodex(e.Id)) got++; rows.Add((CodexRow(e, m.InCodex(e.Id)), () => { })); }
            }
            rows.Add(("<size=18><b>Боссы</b></size>", null));
            foreach (var e in BomberCodex.Entries) if (e.IsBoss) { if (m.InCodex(e.Id)) got++; rows.Add((CodexRow(e, m.InCodex(e.Id)), () => { })); }
            rows.Add(("<b>Назад</b>", Pause));
            ShowPanelEx("codex", "Глоссарий врагов", $"Открыто {got} из {BomberCodex.Entries.Length}. Победи врага, чтобы узнать, чем он атакует и как его побеждать.", 70f, 0f, true, rows.ToArray());
        }

        string CodexRow(BomberCodexEntry e, bool open)
        {
            if (!open) return "<size=18><b><color=#5a6680>???</color></b></size>  <size=13><color=#8090b4>ещё не побеждён</color></size>";
            return $"<size=18><b><color={Hex(BomberCodex.Color(e))}>{T(BomberCodex.Name(e))}</color></b></size>  <size=12><color=#8090b4>прочность {Mathf.RoundToInt(BomberCodex.Hp(e))}</color></size>\n" +
                   $"<size=13><color=#ffb347>Атака:</color> {T(e.Attack)}\n<color=#a9b6d6>{T(e.About)}</color>\n<color=#6dffb0>Совет:</color> <color=#dbe6ff>{T(e.Tip)}</color></size>";
        }
    }
}
