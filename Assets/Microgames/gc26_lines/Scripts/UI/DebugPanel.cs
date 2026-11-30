using System;
using System.Collections.Generic;
using GC26.Lines.Game;
using GC26.Lines.View;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GC26.Lines.UI
{
    /// <summary>
    /// The hidden Debug panel (GDD → Debug panel; the prototype's #debug): test tools for our own phones, opened by
    /// 5 quick taps on the version at the bottom of the menu. Its words are its own (only we use it, so they are not
    /// in <see cref="Texts"/>), in English or Russian: a small EN / RU switch in its top-left corner, starting in the
    /// game's language and remembered. The card keeps its size in both languages. A pop-up card a little wider than the others, with two (or three) small buttons
    /// per row in groups. Game tools close it and open the game; the leaderboard and "Forget games" tools keep it
    /// open and say what they did on its last line.
    /// </summary>
    public sealed class DebugPanel : MonoBehaviour
    {
        // Prototype sizes (cqw).
        const float CardWidth = 88f, CardRadius = 5f, PadTop = 7f, PadSide = 5f, PadBottom = 6f, GlowSize = 8f;
        const float TitleSize = 7f, GroupSize = 3f, GroupTop = 3f, GroupGap = 1.4f, ButtonHeight = 10f, ButtonGap = 2f;
        const float ButtonText = 3.2f, NoteSize = 3.2f, NoteTop = 3f, CloseSize = 10f, CloseInset = 3f;
        public const string Hint = "Game tools open the game in the chosen mode.";

        static readonly (string group, (DebugTool tool, string label)[] buttons)[] Groups =
        {
            ("gNext", new[] { (DebugTool.RainbowNext, "rainbow"), (DebugTool.FrozenNext, "ice") }),
            ("gPuff", new[] { (DebugTool.AddPuffball, "super"), (DebugTool.StartAt190, "score190") }),
            ("gOver", new[] { (DebugTool.GameOverTop, "overTop"), (DebugTool.GameOverShort, "overShort"), (DebugTool.GameOverZero, "overZero") }),
            ("gGame", new[] { (DebugTool.ClockTo35, "clock35"), (DebugTool.ForgetGames, "forget") }),
            ("gScores", new[] { (DebugTool.ClearLeaderboards, "clear"), (DebugTool.FillLeaderboards, "fill") }),
        };

        // The panel's words in English and Russian (the prototype's DEBUG_TEXT), and what the tools report.
        static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            ["title"] = "Debug", ["gNext"] = "NEXT MUSHROOM", ["rainbow"] = "Rainbow next", ["ice"] = "Frozen next",
            ["gPuff"] = "PUFFBALL", ["super"] = "+1 Puffball", ["score190"] = "Start at 190",
            ["gOver"] = "GAME OVER NOW", ["overTop"] = "Top 10", ["overShort"] = "Not top 10", ["overZero"] = "0 points",
            ["gGame"] = "GAME", ["clock35"] = "Clock to 0:35", ["forget"] = "Forget games",
            ["gScores"] = "LEADERBOARD", ["clear"] = "Clear both", ["fill"] = "Fill top 10", ["note"] = Hint,
            ["forgot"] = "Saved games forgotten", ["filled"] = "Top 10 filled: 10th place has 130",
            ["cleared"] = "Leaderboards cleared", ["failed"] = "That didn't work",
        };
        static readonly Dictionary<string, string> Ru = new Dictionary<string, string>
        {
            ["title"] = "Отладка", ["gNext"] = "СЛЕДУЮЩИЙ ГРИБ", ["rainbow"] = "Радужный", ["ice"] = "Замёрзший",
            ["gPuff"] = "ДОЖДЕВИК", ["super"] = "+1 дождевик", ["score190"] = "Старт с 190",
            ["gOver"] = "КОНЕЦ ИГРЫ СЕЙЧАС", ["overTop"] = "В топ-10", ["overShort"] = "Не в топ-10", ["overZero"] = "0 очков",
            ["gGame"] = "ИГРА", ["clock35"] = "Часы на 0:35", ["forget"] = "Забыть игры",
            ["gScores"] = "РЕКОРДЫ", ["clear"] = "Очистить оба", ["fill"] = "Заполнить топ-10",
            ["note"] = "Игровые инструменты открывают игру в выбранном режиме.",
            ["forgot"] = "Сохранённые игры забыты", ["filled"] = "Топ-10 заполнен: у 10-го места 130",
            ["cleared"] = "Рекорды очищены", ["failed"] = "Не получилось",
        };
        public const string LanguageKey = "gc26_lines_debug_lang"; // PlayerPrefs: the panel's own language
        bool russian;
        string statusKey;
        readonly List<(DebugTool tool, string key)> buttonKeys = new List<(DebugTool, string)>();
        readonly List<string> groupKeys = new List<string>();
        Image langOutline, langInside;
        readonly Image[] langFill = new Image[2];
        readonly TextMeshProUGUI[] langLabel = new TextMeshProUGUI[2];
        const float LangHeight = 6.4f, LangWidth = 18f, LangInset = 4f, LangText = 2.8f;

        /// <summary>The panel speaks Russian (tests).</summary>
        public bool Russian => russian;
        /// <summary>The panel's word for <paramref name="key"/> in its language; unknown keys come back as they are.</summary>
        public string Word(string key) => key != null && (russian ? Ru : En).TryGetValue(key, out var w) ? w : key;
        public static int WordCount(bool inRussian) => (inRussian ? Ru : En).Count;

        RectTransform root, card;
        Image cardImage, cardGlow;
        TextMeshProUGUI title, note;
        PillButton close;
        readonly List<TextMeshProUGUI> groupLabels = new List<TextMeshProUGUI>();
        readonly List<List<PillButton>> rows = new List<List<PillButton>>();
        readonly Dictionary<DebugTool, PillButton> buttons = new Dictionary<DebugTool, PillButton>();
        PopupMotion motion;
        float unit = 10f;

        /// <summary>A tool was pressed (the panel has closed already for game tools).</summary>
        public event Action<DebugTool> ToolChosen;

        public bool IsOpen => motion != null && motion.IsOpen;
        public string NoteText => note.text;
        public PillButton Button(DebugTool tool) => buttons[tool];
        public float CardWidthPixels => card.sizeDelta.x;
        public float CardHeightPixels => card.sizeDelta.y;

        /// <summary>The tools that stay on the menu (the panel stays open and says what happened).</summary>
        public static bool KeepsPanelOpen(DebugTool tool) =>
            tool == DebugTool.ClearLeaderboards || tool == DebugTool.FillLeaderboards || tool == DebugTool.ForgetGames;

        public static DebugPanel Create(RectTransform canvas)
        {
            var go = new GameObject("Debug panel", typeof(RectTransform));
            var panel = go.AddComponent<DebugPanel>();
            panel.Build(canvas);
            go.SetActive(false);
            return panel;
        }

        void Build(RectTransform canvas)
        {
            root = (RectTransform)transform;
            root.SetParent(canvas, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;

            var dim = gameObject.AddComponent<Image>();
            dim.color = Color.clear; // only catches taps: the dim and blur are PopupBackdrop's
            dim.raycastTarget = true; // nothing behind can be tapped
            var outside = gameObject.AddComponent<Button>(); // a tap outside the card closes it, like Settings
            outside.transition = Selectable.Transition.None;
            outside.targetGraphic = dim;
            outside.onClick.AddListener(Close);

            cardGlow = NewRect("Glow", root).gameObject.AddComponent<Image>();
            cardGlow.rectTransform.anchorMin = cardGlow.rectTransform.anchorMax = cardGlow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            cardGlow.color = Palette.CardGlow;
            cardGlow.raycastTarget = false;
            card = NewRect("Card", root);
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
            cardImage = card.gameObject.AddComponent<Image>();
            cardImage.color = Palette.Card;
            cardImage.raycastTarget = true;
            var inside = card.gameObject.AddComponent<Button>(); // takes taps on the card itself, so only outside closes it
            inside.transition = Selectable.Transition.None;
            inside.targetGraphic = cardImage;

            title = NewText("Title", TextAlignmentOptions.Center);
            UiFonts.UseDisplay(title);
            foreach (var (group, tools) in Groups)
            {
                var label = NewText("Group " + group, TextAlignmentOptions.Left);
                UiFonts.UseBold(label);
                label.color = Palette.SoftText;
                label.characterSpacing = 14f;
                groupLabels.Add(label);
                groupKeys.Add(group);
                var row = new List<PillButton>();
                foreach (var (tool, text) in tools)
                {
                    var b = PillButton.Create(card, text);
                    buttonKeys.Add((tool, text));
                    b.TextUnits = ButtonText;
                    var chosen = tool;
                    b.Clicked += () => Choose(chosen);
                    buttons[tool] = b;
                    row.Add(b);
                }
                rows.Add(row);
            }
            note = NewText("Note", TextAlignmentOptions.Center);
            UiFonts.UseBody(note);
            note.color = Palette.SoftText;
            note.textWrappingMode = TextWrappingModes.Normal; // up to two lines (the Russian note needs them)
            // The EN / RU switch: a thin lilac-grey pill with two small options; the chosen one is filled lilac.
            langOutline = NewImage("Language", card);
            langOutline.color = Palette.ControlLine;
            langInside = NewImage("Language inside", card);
            langInside.color = Palette.Card;
            for (int i = 0; i < 2; i++)
            {
                bool ru = i == 1;
                langFill[i] = NewImage(ru ? "RU" : "EN", card);
                langFill[i].raycastTarget = true;
                var b = langFill[i].gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.targetGraphic = langFill[i];
                b.onClick.AddListener(() => SetLanguage(ru, remember: true));
                langLabel[i] = NewText("Label", TextAlignmentOptions.Center);
                langLabel[i].rectTransform.SetParent(langFill[i].rectTransform, false);
                langLabel[i].rectTransform.anchorMin = Vector2.zero;
                langLabel[i].rectTransform.anchorMax = Vector2.one;
                langLabel[i].rectTransform.offsetMin = langLabel[i].rectTransform.offsetMax = Vector2.zero;
                UiFonts.UseBold(langLabel[i]);
                langLabel[i].text = ru ? "RU" : "EN";
            }
            string saved = PlayerPrefs.GetString(LanguageKey, "");
            SetLanguage(saved == "" ? Texts.Current == Language.Russian : saved == "ru", remember: false);
            close = PillButton.CreateIcon(card, SpriteFactory.CloseIcon(), "Close");
            close.MakePlain();
            close.Clicked += Close;
            motion = new PopupMotion(gameObject, card);
        }

        /// <summary>Lays the card out for a screen where 1 unit is <paramref name="unitPixels"/> pixels.</summary>
        public void ApplyLayout(float unitPixels)
        {
            unit = unitPixels;
            float u = unit;
            float width = CardWidth * u, inner = width - 2f * PadSide * u;
            float titleH = TitleSize * 1.25f * u, groupH = GroupSize * 1.4f * u, noteH = 2f * NoteSize * 1.4f * u; // two lines in either language
            float height = PadTop * u + titleH + Groups.Length * ((GroupTop + GroupGap) * u + groupH + ButtonHeight * u)
                + NoteTop * u + noteH + PadBottom * u;
            card.sizeDelta = new Vector2(width, height);
            cardGlow.rectTransform.sizeDelta = card.sizeDelta + Vector2.one * 2f * GlowSize * u;
            UiShapes.MakeGlow(cardGlow, GlowSize * u);
            UiShapes.MakeRounded(cardImage, CardRadius * u);

            float y = height - PadTop * u - titleH;
            title.fontSize = TitleSize * u;
            Place(title.rectTransform, PadSide * u, y, inner, titleH);
            for (int g = 0; g < rows.Count; g++)
            {
                y -= GroupTop * u + groupH;
                groupLabels[g].fontSize = GroupSize * u;
                Place(groupLabels[g].rectTransform, PadSide * u, y, inner, groupH);
                y -= GroupGap * u + ButtonHeight * u;
                var row = rows[g];
                float w = (inner - (row.Count - 1) * ButtonGap * u) / row.Count;
                for (int i = 0; i < row.Count; i++)
                    row[i].Place(new Rect(PadSide * u + i * (w + ButtonGap * u), y, w, ButtonHeight * u), u);
            }
            y -= NoteTop * u + noteH;
            note.fontSize = NoteSize * u;
            Place(note.rectTransform, PadSide * u, y, inner, noteH);
            close.Place(new Rect(width - (CloseInset + CloseSize) * u, height - (CloseInset + CloseSize) * u, CloseSize * u, CloseSize * u), u);

            // The EN / RU switch in the top-left corner, level with ✕.
            float lw = LangWidth * u, lh = LangHeight * u, lx = LangInset * u, ly = height - (CloseInset + CloseSize / 2f) * u - lh / 2f;
            Place(langOutline.rectTransform, lx, ly, lw, lh);
            UiShapes.MakePill(langOutline, lh);
            float border = 0.3f * u, pad = 0.4f * u;
            Place(langInside.rectTransform, lx + border, ly + border, lw - 2f * border, lh - 2f * border);
            UiShapes.MakePill(langInside, lh - 2f * border);
            float half = (lw - 2f * pad) / 2f, optionH = lh - 2f * pad;
            for (int i = 0; i < 2; i++)
            {
                Place(langFill[i].rectTransform, lx + pad + i * half, ly + pad, half, optionH);
                UiShapes.MakePill(langFill[i], optionH);
                langLabel[i].fontSize = LangText * u;
            }
        }

        /// <summary>Switches the panel's words to Russian or English (<paramref name="remember"/>: for next time).</summary>
        public void SetLanguage(bool toRussian, bool remember)
        {
            russian = toRussian;
            if (remember) { PlayerPrefs.SetString(LanguageKey, russian ? "ru" : "en"); PlayerPrefs.Save(); }
            title.text = Word("title");
            for (int g = 0; g < groupLabels.Count; g++) groupLabels[g].text = Word(groupKeys[g]);
            foreach (var (tool, key) in buttonKeys) buttons[tool].SetText(Word(key));
            note.text = Word(statusKey ?? "note");
            for (int i = 0; i < 2; i++)
            {
                bool on = (i == 1) == russian;
                langFill[i].color = on ? Palette.On : Color.clear;
                langLabel[i].color = on ? Palette.OnText : Palette.SoftText;
            }
        }

        public void Open()
        {
            statusKey = null;
            note.text = Word("note");
            transform.SetAsLastSibling();
            motion.Open();
        }

        public void Close() { if (IsOpen) motion.Close(); }

        /// <summary>The last line says what a tool did ("cleared": "Leaderboards cleared"); null puts the hint back.</summary>
        public void SetStatus(string key)
        {
            statusKey = string.IsNullOrEmpty(key) ? null : key;
            note.text = Word(statusKey ?? "note");
        }

        /// <summary>Presses a tool's button (tests too).</summary>
        public void Choose(DebugTool tool)
        {
            if (!IsOpen) return;
            if (!KeepsPanelOpen(tool)) Close();
            ToolChosen?.Invoke(tool);
        }

        RectTransform NewRect(string name, RectTransform parent)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            return rt;
        }

        Image NewImage(string name, RectTransform parent)
        {
            var image = NewRect(name, parent).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        TextMeshProUGUI NewText(string name, TextAlignmentOptions align)
        {
            var tmp = NewRect(name, card).gameObject.AddComponent<TextMeshProUGUI>();
            tmp.color = Palette.Text;
            tmp.alignment = align;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;
            return tmp;
        }

        static void Place(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, height);
        }
    }
}
