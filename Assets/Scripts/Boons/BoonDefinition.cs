using UnityEngine;

namespace Revenant
{
    public enum BoonRarity { Common, Rare, Epic }

    public enum BoonId
    {
        EmberEdge,       // Kor Ağzı: şarjlı vuruşlar yakar
        FrostChain,      // Ayaz Zinciri: dönüş vuruşları yavaşlatır
        StormSteel,      // Fırtına Çeliği: vuruşlar şimşek sıçratır
        SoulShard,       // Ruh Kıymığı: her sekmede güdümlü kıymık
        HeavyCurse,      // Ağır Lanet: +hasar, büyük vuruş alanı, biraz yavaş
        EndlessEcho,     // Sonsuz Yankı: +1 maksimum şarj
        VortexRecall,    // Girdap Dönüşü: geri dönüş düşmanları sürükler
        BloodPact,       // Kan Bağı: öldürmeler can verir
        ShadowStep,      // Gölge Adımı: atılma hasar verir
        HomecomingNova,  // Dönüş Patlaması: yakalayınca ruh patlaması
        QuickHand,       // Çevik El: kılıç hızı ve menzili
        SoulHarvester,   // Ruh Hasatçısı: daha çok ruh, ucuz sıçrama
        PerfectRhythm,   // Kusursuz Ritim: geniş yakalama penceresi, +2 şarj
        SecondWind,      // İkinci Nefes: +1 atılma hakkı
        BoneArmor,       // Kemik Zırh: +maks. can
        GraveWave,       // Mezar Dalgası: geniş ve sersemleten sıçrama
        SeedOfWrath,     // Öfke Tohumu: Ruh Fırtınası güçlenir
        DeathDance       // Ölüm Dansı: çoklu öldürme atılma ve öfke yeniler
    }

    /// <summary>Bir lütfun verisi. Her lütuf Assets/Data/Boons altında ayrı bir asset'tir.</summary>
    [CreateAssetMenu(menuName = "Revenant/Lütuf", fileName = "Boon")]
    public class BoonDefinition : ScriptableObject
    {
        public BoonId id;
        public string displayName;
        [TextArea(2, 4)] public string description;
        public BoonRarity rarity;
        public int maxStacks = 1;
        public Color color = Color.white;
        [Tooltip("İkonda yazan kısa simge")] public string glyph = "?";

        public static Color RarityColor(BoonRarity r) => r switch
        {
            BoonRarity.Rare => new Color(0.35f, 0.65f, 1f),
            BoonRarity.Epic => new Color(0.8f, 0.4f, 1f),
            _ => new Color(0.85f, 0.82f, 0.75f)
        };

        public static string RarityName(BoonRarity r) => r switch
        {
            BoonRarity.Rare => "NADİR",
            BoonRarity.Epic => "DESTANSI",
            _ => "SIRADAN"
        };
    }
}
