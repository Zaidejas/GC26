using UnityEngine;
using UnityEngine.InputSystem;

namespace GC26.Subwaysurfers
{
    // Общие стили интерфейса (IMGUI). Макет рассчитан на 540×960 «виртуальных» пикселей.
    public static class RunUi
    {
        public static GUIStyle Title, Heading, Text, TextLeft, Small, Hud, Banner, BannerBad, Bar, Button, ButtonOff, ButtonSelected;
        public static Texture2D Blue, LightBlue, Dark, Panel, Red, Gray;
        public static Texture2D ScooterIcon, NotebookIcon, EnergyIcon, CoinIcon, RampIcon;

        // Шрифт Tektur Condensed Bold (github.com/hyvyys/Tektur, лицензия SIL OFL 1.1 — рядом в Tektur-OFL.txt).
        // С кириллицей; если какого-то знака в нём нет, он берётся из запасных шрифтов (Editor/FontImport.cs)
        static Font font;

        // Множитель размеров текста под ширину шрифта. Поддельный жирный не нужен: начертание уже Bold
        const float FontScale = 1f;
        public static int Size(int size) => Mathf.RoundToInt(size * FontScale);

        public static void Ensure()
        {
            if (Title != null) return;
            font = Resources.Load<Font>(SubwaysurfersGame.Id + "/Fonts/Tektur");

            Blue = Solid(Palette.EhuBlue);
            LightBlue = Solid(Palette.LightBlue);
            Dark = Solid(new Color(Palette.NearBlack.r, Palette.NearBlack.g, Palette.NearBlack.b, 0.7f));
            Panel = Solid(new Color(0.08f, 0.1f, 0.14f, 0.88f));
            Red = Solid(new Color(0.85f, 0.15f, 0.1f, 0.55f));
            Gray = Solid(new Color(0.35f, 0.37f, 0.4f, 0.95f));

            // Самокат сбоку: руль, наклонная стойка к переднему колесу, дека между колёсами, крыло над задним
            ScooterIcon = Icon(new[]
            {
                "....................",
                "....................",
                "..........WWSSSSW...",
                ".............OO.....",
                ".............OO.....",
                "..............OO....",
                "..............OO....",
                "..............OO....",
                "..............OO....",
                "...............OO...",
                "...............OO...",
                "...............OO...",
                "...............OO...",
                ".OOOOO..........OO..",
                ".SSSS..........SSSS.",
                "SSSSSSOOOOOOOOSSSSSS",
                "SSKKSSOOOOOOOOSSKKSS",
                "SSKKSS........SSKKSS",
                "SSSSSS........SSSSSS",
                ".SSSS..........SSSS.",
            });
            CoinIcon = Icon(new[]
            {
                "............",
                "....BBBB....",
                "..BBBBBBBB..",
                "..BBLLLLBB..",
                ".BBLLWWLLBB.",
                ".BBLWWWWLBB.",
                ".BBLWWWWLBB.",
                ".BBLLWWLLBB.",
                "..BBLLLLBB..",
                "..BBBBBBBB..",
                "....BBBB....",
                "............",
            });
            RampIcon = Icon(new[]
            {
                "............",
                "............",
                "............",
                ".........YY.",
                "........AYY.",
                ".......YAYY.",
                "......AYAYY.",
                ".....YAYAYY.",
                "....AYAYAYY.",
                "...YAYAYAYY.",
                "..AYAYAYAYY.",
                "............",
            });
            NotebookIcon = Icon(new[]
            {
                "............",
                "..GGGGGGGCC.",
                "..GGGGGGGCC.",
                "..GWWWWWGCC.",
                "..GWWWWWGCC.",
                "..GGGGGGGCC.",
                "..GGGGGGGCC.",
                "..GGGGGGGCC.",
                "..GGGGGGGCC.",
                "..GGGGGGGCC.",
                "..GGGGGGGCC.",
                "............",
            });
            EnergyIcon = Icon(new[]
            {
                "...SSSSSS...",
                "...PPPPPP...",
                "...PPPPYP...",
                "...PPPYYP...",
                "...PPYYPP...",
                "...PYYYYP...",
                "...PPYYPP...",
                "...PPYPPP...",
                "...PYPPPP...",
                "...PPPPPP...",
                "...PPPPPP...",
                "...SSSSSS...",
            });

            Title = Label(56, FontStyle.Bold, TextAnchor.MiddleCenter);
            Heading = Label(26, FontStyle.Bold, TextAnchor.MiddleLeft);
            Text = Label(24, FontStyle.Normal, TextAnchor.MiddleCenter);
            TextLeft = Label(20, FontStyle.Normal, TextAnchor.UpperLeft);
            Small = Label(18, FontStyle.Normal, TextAnchor.MiddleCenter);
            Small.normal.textColor = new Color(0.85f, 0.88f, 0.92f);
            Hud = Label(30, FontStyle.Bold, TextAnchor.MiddleLeft);
            Bar = Label(20, FontStyle.Bold, TextAnchor.MiddleLeft);
            Bar.wordWrap = false;

            Banner = Label(26, FontStyle.Bold, TextAnchor.MiddleCenter);
            Banner.normal.background = Blue;
            Banner.padding = new RectOffset(12, 12, 6, 6);
            BannerBad = new GUIStyle(Banner);
            BannerBad.normal.background = Solid(new Color(0.75f, 0.2f, 0.15f, 0.95f));

            Button = new GUIStyle(GUI.skin.button) { font = font, fontSize = Size(24), fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            Button.normal.background = Blue;
            Button.hover.background = LightBlue;
            Button.active.background = LightBlue;
            Button.normal.textColor = Button.hover.textColor = Button.active.textColor = Palette.White;

            ButtonSelected = new GUIStyle(Button);
            ButtonSelected.normal.background = ButtonSelected.hover.background = LightBlue;

            ButtonOff = new GUIStyle(Button);
            ButtonOff.normal.background = ButtonOff.hover.background = ButtonOff.active.background = Gray;
            ButtonOff.normal.textColor = ButtonOff.hover.textColor = new Color(0.8f, 0.8f, 0.8f);
        }

        static Vector2 pointer, pressedAt;
        static Vector2 screenPointer, screenPress;
        static bool released, clicked;

        // В проекте GC26 включён только Input System, и IMGUI не получает нажатий: читаем указатель сами.
        // Вызывать в Update: кадр может пройти без отрисовки, и клик, прочитанный в OnGUI, потерялся бы
        public static void PollPointer()
        {
            Pointer p = Pointer.current;
            if (p == null) return;
            screenPointer = p.position.ReadValue();
            if (p.press.wasPressedThisFrame) screenPress = screenPointer;
            if (p.press.wasReleasedThisFrame) released = true;
        }

        // Вызывать в начале OnGUI, когда GUI.matrix уже задана: отдаёт накопленный клик кнопкам этого кадра
        public static void ReadPointer()
        {
            clicked = false;
            if (Event.current.type != EventType.Repaint) return;
            pointer = ToGui(screenPointer);
            pressedAt = ToGui(screenPress);
            clicked = released;
            released = false;
        }

        static Vector2 ToGui(Vector2 screen) =>
            GUI.matrix.inverse.MultiplyPoint3x4(new Vector3(screen.x, Screen.height - screen.y, 0f));

        // Неактивная кнопка рисуется серой и не нажимается
        public static bool ButtonAt(Rect rect, string text, bool enabled = true, bool selected = false)
        {
            if (!enabled)
            {
                GUI.Label(rect, text, ButtonOff);
                return false;
            }
            bool hover = rect.Contains(pointer);
            GUI.Label(rect, text, selected || hover ? ButtonSelected : Button);
            // Кнопка срабатывает, если палец нажали и отпустили на ней же
            if (!clicked || !hover || !rect.Contains(pressedAt)) return false;
            clicked = false;
            return true;
        }

        public static void Swatch(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static GUIStyle Label(int size, FontStyle style, TextAnchor anchor)
        {
            var s = new GUIStyle(GUI.skin.label) { font = font, fontSize = Size(size), fontStyle = FontStyle.Normal, alignment = anchor, wordWrap = true };
            s.normal.textColor = Palette.White;
            return s;
        }

        // Квадратная пиксельная иконка из строк: каждая буква — цвет, точка — прозрачно
        static Texture2D Icon(string[] rows)
        {
            int size = rows.Length;
            var tex = new Texture2D(size, size) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int r = 0; r < size; r++)
                for (int x = 0; x < size; x++)
                {
                    Color c = rows[r][x] switch
                    {
                        'K' => Palette.NearBlack,
                        'W' => Palette.White,
                        'O' => Palette.ScooterOrange,
                        'G' => Palette.MagnetGreen,
                        'C' => Palette.Hex(0xF4ECD8),
                        'P' => Palette.EnergyPurple,
                        'Y' => Palette.JumpYellow,
                        'S' => Palette.Hex(0xC8CCD2),
                        'B' => Palette.EhuBlue,
                        'L' => Palette.LightBlue,
                        'A' => Palette.Hex(0xE8A830),
                        _ => Color.clear,
                    };
                    tex.SetPixel(x, size - 1 - r, c);
                }
            tex.Apply();
            return tex;
        }

        // Иконка в рамке цвета бонуса на тёмной подложке — так она видна на любом фоне
        public static void IconBox(Rect rect, Texture2D icon, Color color)
        {
            Swatch(rect, color);
            GUI.DrawTexture(new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, rect.height - 6f), Panel);
            GUI.DrawTexture(new Rect(rect.x + 5f, rect.y + 5f, rect.width - 10f, rect.height - 10f), icon);
        }

        static Texture2D Solid(Color color)
        {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            return tex;
        }
    }
}
