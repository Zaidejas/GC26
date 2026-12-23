using UnityEngine;

namespace GC26.Subwaysurfers
{
    // Детали облика поверх блочного тела. Можно сочетать: Cap | Sunglasses и т. п.
    [System.Flags]
    public enum SkinExtra
    {
        None = 0,
        EhuStripe = 1 << 0,    // белая полоса на груди
        Glasses = 1 << 1,
        Sunglasses = 1 << 2,
        Beanie = 1 << 3,       // шапка с помпоном
        Mortarboard = 1 << 4,  // выпускная шапочка
        Cap = 1 << 5,          // кепка козырьком вперёд
        CapBack = 1 << 6,      // кепка козырьком назад
        Beret = 1 << 7,
        Headband = 1 << 8,
        Mohawk = 1 << 9,       // ирокез цвета Accent
        Ponytail = 1 << 10,
        LongHair = 1 << 11,
        Scarf = 1 << 12,
        Bowtie = 1 << 13,
        Apron = 1 << 14,       // фартук художника в пятнах краски
        Stripes = 1 << 15,     // две полосы по корпусу
        Flowers = 1 << 16,     // гавайский узор
        Zipper = 1 << 17,      // молния куртки
        Headphones = 1 << 18,
    }

    public struct Skin
    {
        public Txt Name;
        public int Price;
        public BlockyBody.Look Look;
        public Color Accent;     // цвет головного убора, шарфа, узора
        public SkinExtra Extras;
    }

    // Скины Сёмы для магазина. Цена — в кредитах ECTS из кошелька.
    // Порядок первых шести не менять: купленные скины хранятся по номеру.
    public static class SkinCatalog
    {
        public static readonly Skin[] All =
        {
            new Skin
            {
                Name = new Txt("EHU Classic", "Классика ЕГУ"), Price = 0, Accent = Palette.White,
                Extras = SkinExtra.EhuStripe | SkinExtra.Headphones,
                Look = new BlockyBody.Look { Torso = Palette.EhuBlue, Arms = Palette.EhuBlue, Legs = Palette.Hex(0x3B5B8C), Shoes = Palette.White, Skin = Palette.Skin, Hair = Palette.Hex(0x4A3222) },
            },
            new Skin
            {
                Name = new Txt("Red Hoodie", "Красное худи"), Price = 750, Accent = Palette.Hex(0x1E1E1E),
                Extras = SkinExtra.CapBack | SkinExtra.EhuStripe,
                Look = new BlockyBody.Look { Torso = Palette.Hex(0xC8402F), Arms = Palette.Hex(0xC8402F), Legs = Palette.Hex(0x2E3440), Shoes = Palette.White, Skin = Palette.Hex(0xE8B48C), Hair = Palette.Hex(0x1E1E1E) },
            },
            new Skin
            {
                Name = new Txt("Nerd", "Ботаник"), Price = 1250, Accent = Palette.Hex(0xB83A2E),
                Extras = SkinExtra.Glasses | SkinExtra.Bowtie,
                Look = new BlockyBody.Look { Torso = Palette.Hex(0x5E8C4A), Arms = Palette.Hex(0xF4ECD8), Legs = Palette.Hex(0xC9B48A), Shoes = Palette.Hex(0x6B4A2E), Skin = Palette.Skin, Hair = Palette.Hex(0xB5651D) },
            },
            new Skin
            {
                Name = new Txt("Winter Jacket", "Зимняя куртка"), Price = 1500, Accent = Palette.EhuBlue,
                Extras = SkinExtra.Beanie | SkinExtra.Scarf | SkinExtra.Zipper,
                Look = new BlockyBody.Look { Torso = Palette.Hex(0xE8892B), Arms = Palette.Hex(0xE8892B), Legs = Palette.Hex(0x2E3440), Shoes = Palette.Hex(0x5A3A26), Skin = Palette.Skin, Hair = Palette.Hex(0x4A3222) },
            },
            new Skin
            {
                Name = new Txt("Neon", "Неон"), Price = 2000, Accent = Palette.Hex(0x39FF88),
                Extras = SkinExtra.Mohawk | SkinExtra.Sunglasses | SkinExtra.Stripes,
                Look = new BlockyBody.Look { Torso = Palette.Hex(0x6B2FB5), Arms = Palette.Hex(0x6B2FB5), Legs = Palette.Hex(0x1E1E1E), Shoes = Palette.Hex(0x39FF88), Skin = Palette.Hex(0xD9A07A), Hair = Palette.Hex(0x1E1E1E) },
            },
            new Skin
            {
                Name = new Txt("Graduate", "Выпускник"), Price = 2500, Accent = Palette.Hex(0xFFB020),
                Extras = SkinExtra.Mortarboard,
                Look = new BlockyBody.Look { Torso = Palette.Hex(0x1E1E1E), Arms = Palette.Hex(0x1E1E1E), Legs = Palette.Hex(0x2B2B2B), Shoes = Palette.Hex(0x1E1E1E), Skin = Palette.Skin, Hair = Palette.Hex(0x4A3222) },
            },
            new Skin
            {
                Name = new Txt("Athlete", "Спортсменка"), Price = 1750, Accent = Palette.Hex(0xFF4F8B),
                Extras = SkinExtra.Ponytail | SkinExtra.Headband | SkinExtra.Stripes,
                Look = new BlockyBody.Look { Torso = Palette.Hex(0x2BB3C0), Arms = Palette.Hex(0x2BB3C0), Legs = Palette.Hex(0x1E1E1E), Shoes = Palette.Hex(0xFF4F8B), Skin = Palette.Skin, Hair = Palette.Hex(0xE3C16F) },
            },
            new Skin
            {
                Name = new Txt("Artist", "Художник"), Price = 2250, Accent = Palette.Hex(0xB83A2E),
                Extras = SkinExtra.Beret | SkinExtra.Apron,
                Look = new BlockyBody.Look { Torso = Palette.Hex(0x2E3440), Arms = Palette.Hex(0x2E3440), Legs = Palette.Hex(0x6B5B4A), Shoes = Palette.Hex(0x5A3A26), Skin = Palette.Skin, Hair = Palette.Hex(0x1E1E1E) },
            },
            new Skin
            {
                Name = new Txt("Rocker", "Рокер"), Price = 3000, Accent = Palette.Hex(0xC0C4CA),
                Extras = SkinExtra.LongHair | SkinExtra.Sunglasses | SkinExtra.Zipper,
                Look = new BlockyBody.Look { Torso = Palette.Hex(0x1E1E1E), Arms = Palette.Hex(0x1E1E1E), Legs = Palette.Hex(0x3B5B8C), Shoes = Palette.Hex(0x1E1E1E), Skin = Palette.Skin, Hair = Palette.Hex(0x2B1A10) },
            },
            new Skin
            {
                Name = new Txt("Vilnius Summer", "Лето в Вильнюсе"), Price = 3500, Accent = Palette.Hex(0xFFE14D),
                Extras = SkinExtra.Flowers | SkinExtra.Sunglasses | SkinExtra.Cap,
                Look = new BlockyBody.Look { Torso = Palette.Hex(0x1FA37A), Arms = Palette.Skin, Legs = Palette.Hex(0xE8D3A8), Shoes = Palette.White, Skin = Palette.Skin, Hair = Palette.Hex(0x4A3222) },
            },
        };
    }
}
