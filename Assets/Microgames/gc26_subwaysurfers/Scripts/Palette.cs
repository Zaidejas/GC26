using UnityEngine;

namespace GC26.Subwaysurfers
{
    // Цвета ЕГУ (неофициально, из каталога Brandfetch — сверить с брендбуком)
    // и цвета Старого города Вильнюса для мира.
    public static class Palette
    {
        // Фирменные
        public static readonly Color EhuBlue = Hex(0x00529B);
        public static readonly Color White = Hex(0xFFFFFF);
        public static readonly Color NearBlack = Hex(0x222222);

        // Наши
        public static readonly Color LightBlue = Hex(0x4A90D9);
        public static readonly Color RoofTerra = Hex(0xC1663F);
        public static readonly Color Facade = Hex(0xEADBC4);
        public static readonly Color Cobble = Hex(0x8A8580);
        public static readonly Color Sky = Hex(0xBFD9F2);
        public static readonly Color Skin = Hex(0xF1C9A5);

        // Кодировка препятствий: жёлтое — прыжок, синее — подкат, красное — обойти
        public static readonly Color JumpYellow = Hex(0xE8B830);
        public static readonly Color SlideBlue = Hex(0x4A90D9);
        public static readonly Color BlockRed = Hex(0xB83A2E);

        // Бонусы: у каждого свой цвет — и на трассе, и на полоске времени внизу экрана
        public static readonly Color MagnetGreen = Hex(0x3FA34D);
        public static readonly Color ScooterOrange = Hex(0xF08A24);
        public static readonly Color EnergyPurple = Hex(0x9B4DD9);

        public static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
    }
}
