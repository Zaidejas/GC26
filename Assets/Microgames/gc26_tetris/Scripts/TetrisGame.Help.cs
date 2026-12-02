using GC26.Tetris.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GC26.Tetris
{
    /// <summary>"How to play", opened from the main menu: the goal, the controls for this device, modes and coins.</summary>
    public sealed partial class TetrisGame
    {
        bool inHelp;
        readonly float[] helpGlow = { 1f };

        void OpenHelp()
        {
            Debug.Log("[BlockDrop] Help opened");
            inHelp = true;
            gameAudio.Play("hold");
        }

        void UpdateHelp()
        {
            menuClock += Time.deltaTime;
            int index = 0;
            if (Pressed(Key.Escape) || Pressed(Key.Backspace) ||
                HandleButtons(ref index, 1, HudLayout.AchievementsBackY, 1f, 6f, 1.1f))
            {
                inHelp = false;
                gameAudio.Play("hold", 0.6f);
            }
        }

        string HelpControls()
        {
            if (IsPhone)
                return T("Веди пальцем вбок — фигура идёт за ним\nТап — поворот\nВедёшь вниз — падает быстрее\nСвайп вниз — сброс\nСвайп вверх или тап по «Запасу» — запас",
                         "Drag sideways — the piece follows\nTap — turn\nDrag down — fall faster\nSwipe down — drop\nSwipe up or tap HOLD — hold");
            return T("← → ход   ↑ или X поворот   Z назад\n↓ быстрее   Пробел сброс   C запас\nP пауза   R заново   M звук   L язык\nМышь: ведёшь — ход, ЛКМ — сброс, ПКМ — поворот",
                     "← → move   ↑ or X turn   Z back\n↓ faster   Space drop   C hold\nP pause   R restart   M sound   L language\nMouse: move — steer, left — drop, right — turn");
        }

        void DrawHelp(float unit)
        {
            DrawScreenBackdrop(T("КАК ИГРАТЬ", "HOW TO PLAY"), unit);
            bool tall = HudLayout.Portrait;
            float size = tall ? 0.4f : 0.42f;
            float y = tall ? 10.6f : 7.6f;
            Color gold = new Color(1f, 0.8f, 0.25f);

            HelpSection(T("Цель", "Goal"), T("Собирай полные ряды — они исчезают.\nНе дай фигурам дойти до верха.",
                                              "Fill whole rows to clear them.\nDon't let the pieces reach the top."), ref y, size, unit, gold);
            HelpSection(T("Управление", "Controls"), HelpControls(), ref y, size, unit, gold);
            HelpSection(T("Режимы", "Modes"), T("Марафон — каждые 10 линий быстрее.\nХардкор — сразу быстро, линии дают монеты:\nлинии × комбо, +4 за четыре разом.",
                                                 "Marathon — faster every 10 lines.\nHardcore — fast from the start, lines pay coins:\nlines × combo, +4 for four at once."), ref y, size, unit, gold);
            HelpSection(T("Бонусы и монеты", "Specials and coins"), T("Бомба взрывает 5×5, молния — весь ряд.\nКомбо — очистки подряд, очки растут до ×4.\nМонеты — на скины и бусты в магазине.",
                                                                       "A bomb clears 5×5, lightning a whole row.\nA combo is clears in a row, up to ×4 points.\nSpend coins on skins and boosts in the shop."), ref y, size, unit, gold);

            DrawButton(T("Назад", "Back"), null, HudLayout.AchievementsBackY, 6f, 1.1f, helpGlow[0], 0, unit);
            DrawVersion(unit);
        }

        void HelpSection(string title, string body, ref float y, float size, float unit, Color titleColor)
        {
            Label(title, 0f, y, unit, size * 1.25f, TextAnchor.MiddleCenter, titleColor);
            int lines = body.Split('\n').Length;
            float bodyHeight = lines * size * 1.35f;
            Label(body, 0f, y - 0.55f - bodyHeight / 2f, unit, size, TextAnchor.MiddleCenter, Bright);
            y -= 0.55f + bodyHeight + (HudLayout.Portrait ? 0.95f : 0.6f);
        }
    }
}
