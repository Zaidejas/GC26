using UnityEngine;

namespace GC26.Subwaysurfers
{
    // Магазин (скины, самокаты, улучшения бонусов) и экран-подсказка «Бонусы».
    // Панель занимает верх экрана, внизу виден Сёма в надетом скине.
    public class ShopScreen
    {
        public enum Tab { Skins, Scooters, Upgrades }

        public Tab Current = Tab.Skins;

        // Вызывается, когда надели другой скин: модель персонажа надо пересобрать
        public System.Action<int> SkinEquipped;

        const float PanelBottom = 540f;
        static readonly Color ScooterColor = Palette.ScooterOrange;

        // true — нажали «Назад»
        public bool DrawShop(float w, float h)
        {
            GUI.DrawTexture(new Rect(0f, 0f, w, PanelBottom), RunUi.Panel);
            bool back = RunUi.ButtonAt(new Rect(16f, 20f, 100f, 46f), L.T("Back", "Назад"));
            GUI.Label(new Rect(0f, 14f, w, 56f), L.T("SHOP", "МАГАЗИН"), RunUi.Title);
            GUI.Label(new Rect(0f, 70f, w, 36f), L.T($"Wallet: {Progress.Wallet} ECTS", $"Кошелёк: {Progress.Wallet} ECTS"), RunUi.Text);

            float tabW = (w - 80f) / 3f;
            if (RunUi.ButtonAt(new Rect(20f, 116f, tabW, 52f), L.T("Skins", "Скины"), true, Current == Tab.Skins)) Current = Tab.Skins;
            if (RunUi.ButtonAt(new Rect(40f + tabW, 116f, tabW, 52f), L.T("Scooters", "Самокаты"), true, Current == Tab.Scooters)) Current = Tab.Scooters;
            if (RunUi.ButtonAt(new Rect(60f + 2f * tabW, 116f, tabW, 52f), L.T("Upgrades", "Улучшения"), true, Current == Tab.Upgrades)) Current = Tab.Upgrades;

            switch (Current)
            {
                case Tab.Skins: DrawSkins(w); break;
                case Tab.Scooters: DrawScooters(w); break;
                case Tab.Upgrades: DrawUpgrades(w); break;
            }

            GUI.DrawTexture(new Rect(0f, PanelBottom, w, 38f), RunUi.Panel);
            GUI.Label(new Rect(0f, PanelBottom + 4f, w, 30f), L.T("preview ↓   ·   Esc — back", "примерка ↓   ·   Esc — назад"), RunUi.Small);
            return back;
        }

        // Скины по 5 на страницу, от дешёвых к дорогим (в каталоге они по порядку добавления)
        public int SkinPage;
        const int SkinsPerPage = 5;
        static int[] skinOrder;

        static int[] SkinOrder()
        {
            if (skinOrder != null) return skinOrder;
            skinOrder = new int[SkinCatalog.All.Length];
            for (int i = 0; i < skinOrder.Length; i++) skinOrder[i] = i;
            System.Array.Sort(skinOrder, (a, b) => SkinCatalog.All[a].Price.CompareTo(SkinCatalog.All[b].Price));
            return skinOrder;
        }

        void DrawSkins(float w)
        {
            int[] order = SkinOrder();
            int pages = (order.Length + SkinsPerPage - 1) / SkinsPerPage;
            SkinPage = Mathf.Clamp(SkinPage, 0, pages - 1);

            float y = 182f;
            for (int slot = 0; slot < SkinsPerPage; slot++, y += 58f)
            {
                int n = SkinPage * SkinsPerPage + slot;
                if (n >= order.Length) break;
                int i = order[n];
                Skin skin = SkinCatalog.All[i];
                // Образец цвета: верх, штаны и цвет детали (кепки, шарфа, узора)
                RunUi.Swatch(new Rect(24f, y + 6f, 34f, 24f), skin.Look.Torso);
                RunUi.Swatch(new Rect(24f, y + 30f, 34f, 14f), skin.Look.Legs);
                RunUi.Swatch(new Rect(60f, y + 6f, 10f, 10f), skin.Accent);
                GUI.Label(new Rect(78f, y, w - 290f, 50f), skin.Name, RunUi.Heading);

                var button = new Rect(w - 210f, y + 3f, 190f, 46f);
                bool owned = Progress.OwnsSkin(i);
                if (Progress.EquippedSkin == i)
                {
                    RunUi.ButtonAt(button, L.T("Equipped", "Надето"), true, true);
                }
                else if (owned)
                {
                    if (RunUi.ButtonAt(button, L.T("Equip", "Надеть"))) Equip(i);
                }
                else if (RunUi.ButtonAt(button, L.T($"Buy {skin.Price}", $"Купить {skin.Price}"), Progress.Wallet >= skin.Price) && Progress.BuySkin(i))
                {
                    Equip(i);
                }
            }

            float pagerY = 182f + SkinsPerPage * 58f + 2f;
            if (RunUi.ButtonAt(new Rect(24f, pagerY, 80f, 44f), "◀", SkinPage > 0)) SkinPage--;
            GUI.Label(new Rect(104f, pagerY, w - 208f, 44f), L.T($"Page {SkinPage + 1} of {pages}", $"Страница {SkinPage + 1} из {pages}"), RunUi.Text);
            if (RunUi.ButtonAt(new Rect(w - 104f, pagerY, 80f, 44f), "▶", SkinPage < pages - 1)) SkinPage++;
        }

        void Equip(int index)
        {
            Progress.EquippedSkin = index;
            SkinEquipped?.Invoke(index);
        }

        void DrawScooters(float w)
        {
            float y = 182f;
            RunUi.IconBox(new Rect(20f, y + 2f, 40f, 40f), RunUi.ScooterIcon, ScooterColor);
            GUI.Label(new Rect(66f, y, w - 90f, 44f), L.T("E-scooter", "Электросамокат"), RunUi.Heading);
            GUI.Label(new Rect(24f, y + 46f, w - 48f, 110f),
                L.T($"Buy in advance and keep it in stock. During a run press Shift or double-click at any time: ", $"Покупается заранее и ждёт в запасе. В забеге в любой момент жми Shift или двойной клик: ") +
                L.T($"{Progress.Duration(Upgrade.Scooter):0.#} s of ×1.4 speed, and the first hit breaks the scooter instead of you getting caught. ", $"{Progress.Duration(Upgrade.Scooter):0.#} с скорость ×1,4, а первый удар ломает самокат вместо поимки. ") +
                L.T("One purchase — one ride.", "Одна покупка — одна поездка."), RunUi.TextLeft);

            GUI.Label(new Rect(24f, y + 170f, w - 48f, 50f), L.T($"In stock: {Progress.Scooters}", $"В запасе: {Progress.Scooters}"), RunUi.Heading);
            if (RunUi.ButtonAt(new Rect(24f, y + 228f, w - 48f, 60f), L.T($"Buy scooter: {Progress.ScooterPrice} ECTS", $"Купить самокат: {Progress.ScooterPrice} ECTS"), Progress.Wallet >= Progress.ScooterPrice))
                Progress.BuyScooter();
            GUI.DrawTexture(new Rect(36f, y + 236f, 44f, 44f), RunUi.ScooterIcon);   // иконка самоката на кнопке покупки
            GUI.Label(new Rect(24f, y + 300f, w - 48f, 50f), L.T("Ride duration is upgraded in the Upgrades tab.", "Длительность поездки улучшается во вкладке «Улучшения»."), RunUi.TextLeft);
        }

        void DrawUpgrades(float w)
        {
            DrawUpgrade(w, 178f, Upgrade.Magnet, L.T("Lecture notes", "Конспект"), Palette.MagnetGreen, RunUi.NotebookIcon,
                L.T("Green notebook: credits ahead fly to you.", "Зелёная тетрадь: кредиты сами летят к тебе."));
            DrawUpgrade(w, 296f, Upgrade.Energy, L.T("Energy drink", "Энергетик"), Palette.EnergyPurple, RunUi.EnergyIcon,
                L.T("Purple can: double credits, faster running.", "Фиолетовая банка: кредиты ×2, бег быстрее."));
            DrawUpgrade(w, 414f, Upgrade.Scooter, L.T("Scooter", "Самокат"), ScooterColor, RunUi.ScooterIcon,
                L.T("Ride time for every scooter in stock.", "Время поездки для всех самокатов в запасе."));
        }

        void DrawUpgrade(float w, float y, Upgrade upgrade, string title, Color color, Texture2D icon, string description)
        {
            int level = Progress.Level(upgrade);
            RunUi.IconBox(new Rect(20f, y + 2f, 38f, 38f), icon, color);
            GUI.Label(new Rect(66f, y, w - 90f, 44f), L.T($"{title}  ·  level {level}/{Progress.MaxLevel}", $"{title}  ·  уровень {level}/{Progress.MaxLevel}"), RunUi.Heading);
            GUI.Label(new Rect(24f, y + 36f, w - 48f, 46f), description, RunUi.TextLeft);

            string now = L.T($"{Progress.Duration(upgrade):0.#} s", $"{Progress.Duration(upgrade):0.#} с");
            int cost = Progress.NextCost(upgrade);
            var button = new Rect(w - 250f, y + 80f, 230f, 38f);
            if (cost == 0)
            {
                GUI.Label(new Rect(24f, y + 86f, w - 290f, 36f), L.T($"Duration: {now}", $"Длительность: {now}"), RunUi.TextLeft);
                RunUi.ButtonAt(button, L.T("Max", "Максимум"), false);
                return;
            }

            string next = L.T($"{Progress.Duration(upgrade, level + 1):0.#} s", $"{Progress.Duration(upgrade, level + 1):0.#} с");
            GUI.Label(new Rect(24f, y + 86f, w - 290f, 36f), L.T($"Duration: {now} → {next}", $"Длительность: {now} → {next}"), RunUi.TextLeft);
            if (RunUi.ButtonAt(button, L.T($"Upgrade: {cost}", $"Улучшить: {cost}"), Progress.Wallet >= cost))
                Progress.BuyUpgrade(upgrade);
        }

        // true — нажали «Назад»
        public bool DrawHelp(float w, float h)
        {
            GUI.DrawTexture(new Rect(0f, 0f, w, h), RunUi.Panel);
            GUI.Label(new Rect(0f, 30f, w, 64f), L.T("BONUSES", "БОНУСЫ"), RunUi.Title);

            float y = 110f;
            y = HelpEntry(w, y, Palette.EhuBlue, RunUi.CoinIcon, L.T("ECTS credits — blue coins", "Кредиты ECTS — синие монетки"),
                L.T("They stay in your wallet between runs. Spend them in the shop on skins, scooters and upgrades.", "Копятся в кошельке между забегами. На них в магазине покупаются скины, самокаты и улучшения."));
            y = HelpEntry(w, y, Palette.MagnetGreen, RunUi.NotebookIcon, L.T("Lecture notes — green notebook", "Конспект — зелёная тетрадь"),
                L.T($"For {Progress.Duration(Upgrade.Magnet):0.#} s credits ahead fly to you. Upgrade it in the shop up to {Progress.Duration(Upgrade.Magnet, Progress.MaxLevel):0.#} s.", $"{Progress.Duration(Upgrade.Magnet):0.#} с кредиты впереди сами летят к тебе. В магазине улучшается до {Progress.Duration(Upgrade.Magnet, Progress.MaxLevel):0.#} с."));
            y = HelpEntry(w, y, Palette.EnergyPurple, RunUi.EnergyIcon, L.T("Energy drink — purple can", "Энергетик — фиолетовая банка"),
                L.T($"For {Progress.Duration(Upgrade.Energy):0} s every credit counts double, but you run {RunSession.EnergySpeedFactor:0.##}× faster. Upgradable in the shop.", $"{Progress.Duration(Upgrade.Energy):0} с каждый кредит считается за два, но бежишь в {RunSession.EnergySpeedFactor:0.##} раза быстрее. Улучшается в магазине."));
            y = HelpEntry(w, y, ScooterColor, RunUi.ScooterIcon, L.T($"Scooter — {Progress.Scooters} in stock", $"Самокат — в запасе {Progress.Scooters}"),
                L.T($"Bought in the shop. Shift or double-click: {Progress.Duration(Upgrade.Scooter):0.#} s of ×1.4 speed, the first hit breaks the scooter instead of you getting caught.", $"Покупается в магазине. Shift или двойной клик: {Progress.Duration(Upgrade.Scooter):0.#} с скорость ×1,4, первый удар ломает самокат вместо поимки."));
            HelpEntry(w, y, Palette.JumpYellow, RunUi.RampIcon, L.T("Ramps and roofs", "Рампы и крыши"),
                L.T("Yellow stairs lead onto cabinets and trolleybuses. Credit trails wait on top.", "Жёлтая лестница ведёт на шкафы и троллейбусы. Наверху лежат дорожки кредитов."));

            return RunUi.ButtonAt(new Rect(w / 2f - 110f, h - 110f, 220f, 60f), L.T("Back", "Назад"));
        }

        static float HelpEntry(float w, float y, Color color, Texture2D icon, string title, string text)
        {
            RunUi.IconBox(new Rect(18f, y + 5f, 38f, 38f), icon, color);
            GUI.Label(new Rect(64f, y, w - 88f, 48f), title, RunUi.Heading);
            GUI.Label(new Rect(24f, y + 46f, w - 48f, 90f), text, RunUi.TextLeft);
            return y + 142f;
        }
    }
}
