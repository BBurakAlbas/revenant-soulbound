namespace Revenant
{
    public enum MetaUpgradeId { Vitality, SoulVessel, SwiftFeet, Fortune, AncestorsGift, Resurrection }

    public class MetaUpgradeInfo
    {
        public MetaUpgradeId id;
        public string name;
        public string description;
        public int[] costs;
        public int MaxLevel => costs.Length;
    }

    /// <summary>
    /// Ataların Sunağı: koşular arasında kemik tozuyla alınan kalıcı yükseltmeler.
    /// Roguelite'ın "her ölüm bir ilerleme" döngüsü.
    /// </summary>
    public static class MetaUpgrades
    {
        public static readonly MetaUpgradeInfo[] All =
        {
            new MetaUpgradeInfo { id = MetaUpgradeId.Vitality, name = "Dayanıklı Ruh", description = "Her seviye +10 maksimum can.", costs = new[] { 20, 35, 55, 80, 110 } },
            new MetaUpgradeInfo { id = MetaUpgradeId.SoulVessel, name = "Ruh Kabı", description = "Koşuya her seviye +15 ruhla başla.", costs = new[] { 25, 45, 70 } },
            new MetaUpgradeInfo { id = MetaUpgradeId.SwiftFeet, name = "Rüzgâr Adımı", description = "Atılma her seviye %12 daha hızlı dolar.", costs = new[] { 30, 55, 85 } },
            new MetaUpgradeInfo { id = MetaUpgradeId.Fortune, name = "Kader İpliği", description = "Nadir ve destansı lütuf ihtimali artar.", costs = new[] { 35, 65, 100 } },
            new MetaUpgradeInfo { id = MetaUpgradeId.AncestorsGift, name = "Ataların Armağanı", description = "Her koşuya rastgele bir lütufla başla.", costs = new[] { 60 } },
            new MetaUpgradeInfo { id = MetaUpgradeId.Resurrection, name = "Yeniden Doğuş", description = "Koşu başına bir kez ölümden yarım canla dön.", costs = new[] { 120 } },
        };

        public static int Level(MetaUpgradeId id) => SaveData.MetaLevel(id);

        public static MetaUpgradeInfo Get(MetaUpgradeId id)
        {
            foreach (var m in All) if (m.id == id) return m;
            return null;
        }

        public static int NextCost(MetaUpgradeId id)
        {
            var info = Get(id);
            int lvl = Level(id);
            return lvl >= info.MaxLevel ? -1 : info.costs[lvl];
        }

        public static bool TryBuy(MetaUpgradeId id)
        {
            int cost = NextCost(id);
            if (cost < 0 || SaveData.BoneDust < cost) return false;
            SaveData.BoneDust -= cost;
            SaveData.SetMetaLevel(id, Level(id) + 1);
            return true;
        }

        public static float MaxHealthBonus => 10f * Level(MetaUpgradeId.Vitality);
        public static float StartSoulBonus => 15f * Level(MetaUpgradeId.SoulVessel);
        public static float DashRechargeMultiplier => 1f - 0.12f * Level(MetaUpgradeId.SwiftFeet);
        public static int FortuneLevel => Level(MetaUpgradeId.Fortune);
        public static bool HasAncestorsGift => Level(MetaUpgradeId.AncestorsGift) > 0;
        public static bool HasResurrection => Level(MetaUpgradeId.Resurrection) > 0;
    }
}
