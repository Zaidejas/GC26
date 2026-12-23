using GC26.Core;
using UnityEngine;

namespace GC26.Subwaysurfers
{
    public enum Upgrade { Magnet, Scooter, Energy }

    // Всё, что сохраняется между забегами: кошелёк кредитов, купленные скины, запас самокатов,
    // уровни улучшений бонусов и подсказки, которые уже показывали.
    public static class Progress
    {
        public const int MaxLevel = 5;
        public const int ScooterPrice = 250;
        static readonly int[] UpgradeCosts = { 200, 400, 800, 1500, 2500 };

        public static int Wallet
        {
            get => PlayerPrefs.GetInt(PrefsKey("wallet"), 0);
            set => Save("wallet", value);
        }

        public static int EquippedSkin
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(PrefsKey("skin_equipped"), 0), 0, SkinCatalog.All.Length - 1);
            set => Save("skin_equipped", value);
        }

        // Самокаты — расходник: каждый куплен за кредиты и тратится одной поездкой
        public static int Scooters
        {
            get => PlayerPrefs.GetInt(PrefsKey("scooters"), 0);
            set => Save("scooters", Mathf.Max(0, value));
        }

        public static bool BuyScooter()
        {
            if (!TrySpend(ScooterPrice)) return false;
            Scooters++;
            return true;
        }

        // Скин 0 бесплатный, остальные — биты в маске купленных
        public static bool OwnsSkin(int index) =>
            index == 0 || (PlayerPrefs.GetInt(PrefsKey("skins_owned"), 0) & (1 << index)) != 0;

        public static bool BuySkin(int index)
        {
            if (OwnsSkin(index)) return true;
            if (!TrySpend(SkinCatalog.All[index].Price)) return false;
            Save("skins_owned", PlayerPrefs.GetInt(PrefsKey("skins_owned"), 0) | (1 << index));
            return true;
        }

        public static int Level(Upgrade upgrade) => PlayerPrefs.GetInt(PrefsKey(Key(upgrade)), 0);

        // 0 — уже максимум
        public static int NextCost(Upgrade upgrade)
        {
            int level = Level(upgrade);
            return level < MaxLevel ? UpgradeCosts[level] : 0;
        }

        public static bool BuyUpgrade(Upgrade upgrade)
        {
            int cost = NextCost(upgrade);
            if (cost == 0 || !TrySpend(cost)) return false;
            Save(Key(upgrade), Level(upgrade) + 1);
            return true;
        }

        // Конспект: 10 с + 2 с за уровень (до 20 с). Самокат и энергетик: 8 с + 2 с за уровень (до 18 с)
        public static float Duration(Upgrade upgrade, int level) =>
            upgrade == Upgrade.Magnet ? 10f + 2f * level : 8f + 2f * level;

        public static float Duration(Upgrade upgrade) => Duration(upgrade, Level(upgrade));

        // true, если подсказку с этим ключом ещё не показывали (и теперь она отмечена как показанная)
        public static bool TakeHint(string key)
        {
            if (PlayerPrefs.GetInt(PrefsKey("hint_" + key), 0) != 0) return false;
            Save("hint_" + key, 1);
            return true;
        }

        static bool TrySpend(int amount)
        {
            if (Wallet < amount) return false;
            Wallet -= amount;
            return true;
        }

        static string Key(Upgrade upgrade) => upgrade switch
        {
            Upgrade.Magnet => "up_magnet",
            Upgrade.Energy => "up_energy",
            _ => "up_scooter",
        };

        // PlayerPrefs общие для всех игр GC26, поэтому у каждого ключа префикс игры
        public static string PrefsKey(string key) => MicrogameSave.Key(SubwaysurfersGame.Id, key);

        static void Save(string key, int value)
        {
            PlayerPrefs.SetInt(PrefsKey(key), value);
            PlayerPrefs.Save();
        }
    }
}
