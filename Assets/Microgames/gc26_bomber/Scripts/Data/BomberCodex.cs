using System.Collections.Generic;

namespace GC26.Bomber
{
    /// <summary>One glossary entry: how an enemy or a boss attacks and how to beat it (texts follow BomberWorld.Enemies / Bosses).</summary>
    public sealed class BomberCodexEntry
    {
        public string Id, Attack, About, Tip; public int Sector;
        public bool IsBoss => Id.StartsWith("boss:");
    }

    /// <summary>Enemy glossary. An entry opens when the player defeats that enemy for the first time (BomberWorld.Discover).</summary>
    public static class BomberCodex
    {
        public static readonly BomberCodexEntry[] Entries =
        {
            // ---- sector 1: Доки ----
            E("beetle", 1, "Ближний удар сваркой.",
                "Бежит прямо к дрону, на миг замирает и бьёт в упор.",
                "Когда замер — отойди: удар идёт туда, где ты стоял."),
            E("turret", 1, "Очередь из 3 пуль (элита — 5).",
                "Стоит на месте и стреляет, только когда видит дрон.",
                "Прячься за укрытиями: без прямой видимости она молчит."),
            E("scout", 1, "Одиночный выстрел (элита — веер из 3).",
                "Кружит вокруг дрона на средней дистанции.",
                "Он хрупкий: сбей его до того, как начнёт кружить."),
            E("kamikaze", 1, "Взрыв рядом с дроном (элита — ещё 8 пуль во все стороны).",
                "Летит на дрон, останавливается и через полсекунды взрывается.",
                "Увидел, что замер — сразу рывок в сторону."),
            E("splitter", 1, "Пара пуль.",
                "Держится на расстоянии. Погибая, распадается на два Осколка.",
                "Стой подальше, когда добиваешь: осколки быстрые."),
            E("mini", 1, "Ближний удар.",
                "Осколок Делителя: маленький и быстрый, бьёт в упор.",
                "Добивай, пока они рядом друг с другом."),
            // ---- sector 2: Реакторный блок ----
            E("shield", 2, "Веер из 3 оранжевых пуль (элита — 5) и удар вплотную.",
                "Спереди закрыт щитом и медленно поворачивается к дрону.",
                "Заходи сбоку или со спины: щит держит урон только спереди."),
            E("sniper", 2, "Очень быстрая пуля (элита — две подряд).",
                "Держится далеко, 1 секунду целится лучом, потом стреляет.",
                "За долю секунды до выстрела прицел замирает — сдвинься."),
            E("mortar", 2, "Снаряд по метке на полу (элита — 3 снаряда).",
                "Держится далеко и бьёт туда, куда ты движешься.",
                "Увидел метку — уходи с неё и не беги по прямой."),
            E("brute", 2, "Таран и веер из 7 пуль.",
                "Тяжёлый. После замаха разгоняется и таранит по прямой.",
                "Во время замаха уходи вбок, после тарана он открыт."),
            // ---- sector 3: Ядро ОРАКУЛА ----
            E("repair", 3, "Не атакует: лечит раненых врагов на 35% (элита — двоих).",
                "Прячется за другими врагами и держится подальше от дрона.",
                "Убивай первым, иначе бой затянется."),
            E("phantom", 3, "Удар клинком.",
                "Исчезает и появляется рядом с дроном, через полсекунды бьёт.",
                "Как только появился рядом — сразу отлетай рывком."),
            E("laser", 3, "Луч, который ведёт по дуге.",
                "Стоит на месте, целится секунду и ведёт лучом почти полторы секунды.",
                "Рывок проходит сквозь луч. Или уходи за укрытие."),
            // ---- bosses ----
            E("boss:loader", 1, "Таран, грузы по меткам; во 2-й фазе — кольцо пуль после тарана.",
                "Босс Доков. Во 2-й фазе вызывает жуков-сварщиков.",
                "Таран идёт по прямой — уходи вбок и стреляй в спину."),
            E("boss:hive", 1, "Веер из 7 пуль, лужи кислоты; во 2-й фазе — кольца пуль.",
                "Выпускает камикадзе и жуков-сварщиков.",
                "Сначала убирай мелочь, потом бей Матку."),
            E("boss:smelter", 2, "Кольца пуль, прицельные залпы, спираль; во 2-й фазе — лава.",
                "Медленно плавает по центру комнаты.",
                "В спирали ищи щель и двигайся вместе с ней."),
            E("boss:warden", 2, "Вращающийся лазер (во 2-й фазе — 3 луча), мины, залпы.",
                "Держится в центре. Во 2-й фазе ставит лазерные турели.",
                "Мины мигают перед взрывом — уходи из круга."),
            E("boss:oracle", 3, "Спираль, тройной снайперский выстрел; дальше — таран, броски, лава и лазеры.",
                "Финальный босс. Телепортируется и с каждой фазой злее, в 3-й вызывает фантомов.",
                "Держи дистанцию и береги рывок для лазеров."),
        };

        static BomberCodexEntry E(string id, int sector, string attack, string about, string tip)
            => new BomberCodexEntry { Id = id, Sector = sector, Attack = attack, About = about, Tip = tip };

        static Dictionary<string, BomberCodexEntry> _byId;
        public static BomberCodexEntry Get(string id)
        {
            if (_byId == null) { _byId = new Dictionary<string, BomberCodexEntry>(); foreach (var e in Entries) _byId[e.Id] = e; }
            return id != null && _byId.TryGetValue(id, out var x) ? x : null;
        }

        /// <summary>Display name: from the enemy / boss table, so the glossary never disagrees with the game.</summary>
        public static string Name(BomberCodexEntry e)
        {
            if (e.IsBoss) { var k = e.Id.Substring(5); foreach (var b in BomberData.Bosses) if (b.Key == k) return b.Name; return k; }
            return BomberData.Enemies.TryGetValue(e.Id, out var d) ? d.Name : e.Id;
        }

        public static UnityEngine.Color32 Color(BomberCodexEntry e)
        {
            if (e.IsBoss) { var k = e.Id.Substring(5); foreach (var b in BomberData.Bosses) if (b.Key == k) return b.Color; }
            return BomberData.Enemies.TryGetValue(e.Id, out var d) ? d.Color : new UnityEngine.Color32(255, 255, 255, 255);
        }

        public static float Hp(BomberCodexEntry e)
        {
            if (e.IsBoss) { var k = e.Id.Substring(5); foreach (var b in BomberData.Bosses) if (b.Key == k) return b.Hp; }
            return BomberData.Enemies.TryGetValue(e.Id, out var d) ? d.Hp : 0f;
        }
    }
}
