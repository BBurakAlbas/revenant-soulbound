using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Revenant.EditorTools
{
    public static partial class RevenantBuilder
    {
        // ================================================================ lütuflar

        static BoonDefinition[] CreateBoonAssets()
        {
            var list = new List<BoonDefinition>
            {
                Boon(BoonId.EmberEdge, "Kor Ağzı", BoonRarity.Epic, 2, new Color(1f, 0.45f, 0.1f), "KA",
                    "Şarjı 2 ve üzeri olan balta vuruşları düşmanı 3 saniye tutuşturur. Seviye 2: her balta vuruşu tutuşturur ve yanık daha sert."),
                Boon(BoonId.FrostChain, "Ayaz Zinciri", BoonRarity.Rare, 2, new Color(0.5f, 0.8f, 1f), "AZ",
                    "Geri dönüş vuruşları düşmanları 3 saniye %55 yavaşlatır. Seviye başına +1 saniye."),
                Boon(BoonId.StormSteel, "Fırtına Çeliği", BoonRarity.Epic, 3, new Color(0.6f, 0.85f, 1f), "FÇ",
                    "Her balta vuruşu yakındaki 2 düşmana şimşek sıçratır. Seviye başına +1 hedef."),
                Boon(BoonId.SoulShard, "Ruh Kıymığı", BoonRarity.Rare, 3, new Color(0.4f, 1f, 0.95f), "RK",
                    "Balta her duvar sekmesinde en yakın düşmana güdümlü bir ruh kıymığı fırlatır. Seviye başına +1 kıymık."),
                Boon(BoonId.HeavyCurse, "Ağır Lanet", BoonRarity.Common, 3, new Color(0.75f, 0.7f, 0.65f), "AL",
                    "+1 hasar ve %20 daha geniş vuruş alanı. Balta büyür ama %8 yavaşlar."),
                Boon(BoonId.EndlessEcho, "Sonsuz Yankı", BoonRarity.Epic, 2, new Color(1f, 0.82f, 0.4f), "SY",
                    "Balta bir kez daha sekip şarj olabilir: en fazla şarj +1."),
                Boon(BoonId.VortexRecall, "Girdap Dönüşü", BoonRarity.Rare, 2, new Color(0.55f, 0.5f, 1f), "GD",
                    "Geri dönen balta yakınındaki düşmanları peşinden sürükler. Hepsini bir araya topla."),
                Boon(BoonId.BloodPact, "Kan Bağı", BoonRarity.Common, 3, new Color(1f, 0.2f, 0.25f), "KB",
                    "Her balta öldürmesi 2 can yeniler. Seviye başına +2."),
                Boon(BoonId.ShadowStep, "Gölge Adımı", BoonRarity.Rare, 2, new Color(0.45f, 0.35f, 0.7f), "GA",
                    "Atılırken içinden geçtiğin düşmanlara 2 hasar verir ve onları sersemletirsin."),
                Boon(BoonId.HomecomingNova, "Dönüş Patlaması", BoonRarity.Epic, 2, new Color(0.4f, 0.95f, 1f), "DP",
                    "Şarjlı balta eline döndüğünde etrafa şarjı kadar hasar veren bir ruh patlaması yayılır."),
                Boon(BoonId.QuickHand, "Çevik El", BoonRarity.Common, 3, new Color(0.7f, 1f, 0.7f), "ÇE",
                    "Balta %20 daha hızlı uçar ve döner, uçuş süresi %20 uzar."),
                Boon(BoonId.SoulHarvester, "Ruh Hasatçısı", BoonRarity.Common, 2, new Color(0.35f, 1f, 0.85f), "RH",
                    "Ruhlardan %50 daha fazla enerji. Ruh Sıçraması 10 ruh daha ucuz."),
                Boon(BoonId.PerfectRhythm, "Kusursuz Ritim", BoonRarity.Rare, 1, new Color(1f, 1f, 0.6f), "KR",
                    "Kusursuz yakalayış penceresi iki katına çıkar ve balta 2 şarjla yeniden fırlar."),
                Boon(BoonId.SecondWind, "İkinci Nefes", BoonRarity.Common, 2, new Color(0.5f, 0.85f, 1f), "İN",
                    "+1 atılma hakkı."),
                Boon(BoonId.BoneArmor, "Kemik Zırh", BoonRarity.Common, 3, new Color(0.9f, 0.85f, 0.75f), "KZ",
                    "+25 maksimum can ve anında 25 iyileşme."),
                Boon(BoonId.GraveWave, "Mezar Dalgası", BoonRarity.Rare, 2, new Color(0.7f, 0.45f, 1f), "MD",
                    "Ruh Sıçraması şok dalgası %50 daha geniş ve düşmanları 1,5 saniye sersemletir."),
                Boon(BoonId.SeedOfWrath, "Öfke Tohumu", BoonRarity.Rare, 2, new Color(1f, 0.6f, 0.3f), "ÖT",
                    "Öfke %40 daha hızlı dolar, Ruh Fırtınası 1,5 saniye daha uzun sürer."),
                Boon(BoonId.DeathDance, "Ölüm Dansı", BoonRarity.Epic, 1, new Color(1f, 0.4f, 0.5f), "ÖD",
                    "Tek atışta 3 ya da daha fazla öldürme: atılma hakların dolar ve öfkene +25 eklenir."),
            };
            AssetDatabase.SaveAssets();
            return list.ToArray();
        }

        static BoonDefinition Boon(BoonId id, string name, BoonRarity rarity, int maxStacks, Color color, string glyph, string description)
        {
            string path = $"{DataDir}/Boon_{id}.asset";
            var b = AssetDatabase.LoadAssetAtPath<BoonDefinition>(path);
            if (b == null)
            {
                b = ScriptableObject.CreateInstance<BoonDefinition>();
                AssetDatabase.CreateAsset(b, path);
            }
            b.id = id;
            b.displayName = name;
            b.rarity = rarity;
            b.maxStacks = maxStacks;
            b.color = color;
            b.glyph = glyph;
            b.description = description;
            EditorUtility.SetDirty(b);
            return b;
        }

        // ================================================================ öğretici sayfalar

        static TutorialPage[] TutorialPageData(Kit kit)
        {
            Sprite P(string key) => kit.portraits.TryGetValue(key, out var s) ? s : null;
            return new[]
            {
                new TutorialPage
                {
                    title = "HORTLAK",
                    image = P("Player"),
                    body = "Mezar Lordu'nun laneti seni öldürdü, ama ruhun baltana bağlandı. Balta artık hem silahın hem ruhun.\n\n" +
                           "Mahzenin 8 odasını geç ve Mezar Lordu'nu yık. Her koşu farklıdır: odalar, lütuflar ve düşmanlar değişir.\n\n" +
                           "Ölmek son değildir. Topladığın <b>kemik tozu</b> kalır. Ana menüdeki <b>Ataların Sunağı</b>'nda onunla kalıcı olarak güçlenirsin."
                },
                new TutorialPage
                {
                    title = "KONTROLLER",
                    image = P("Blade"),
                    body = "<b>WASD</b>   Hareket\n<b>FARE</b>   Nişan\n<b>SOL TIK</b>   Baltayı fırlat\n<b>SAĞ TIK</b>   Baltayı geri çağır\n" +
                           "<b>SPACE / SHIFT</b>   Atılma (atılırken hasar almazsın)\n<b>E</b>   Ruh Sıçraması: baltanın yanına ışınlan\n" +
                           "<b>Q</b>   Ruh Fırtınası: öfke barı dolunca\n<b>ESC</b>   Duraklat\n<b>1 / 2 / 3</b>   Lütuf seç"
                },
                new TutorialPage
                {
                    title = "RİKOŞE VE ŞARJ",
                    image = P("Blade"),
                    body = "Balta duvarlardan, sütunlardan ve kalkanlardan seker. Her sekme baltayı bir kademe <b>şarj</b> eder:\n" +
                           "+1 hasar, daha parlak renk (camgöbeği → mavi → mor → altın) ve daha çok skor.\n\n" +
                           "Elde balta varken kesikli <b>nişan çizgisi</b> ilk sekmeleri gösterir. En güçlü vuruş, kalabalığa üçüncü sekmeden giren baltadır.\n\n" +
                           "Balta düşmanları deler, durmaz. Uçuş süresi dolunca yere saplanır ve sen silahsız kalırsın."
                },
                new TutorialPage
                {
                    title = "GERİ ÇAĞIRMA",
                    image = P("Player"),
                    body = "<b>Sağ tıkla</b> balta kavis çizerek eline döner ve dönüş yolundaki her şeyi keser. Şarjını korur.\n\n" +
                           "Baltayı düşmanların <b>arkasına</b> at, sonra geri çağır. Kalkanlılar arkadan savunmasızdır.\n\n" +
                           "Dönen balta yakındaki ruhları da peşine takar.\n\n" +
                           "Balta eline değdiği an <b>sol tık</b>: <b>KUSURSUZ YAKALAYIŞ</b>. Balta anında şarjlı olarak yeniden fırlar."
                },
                new TutorialPage
                {
                    title = "RUH SIÇRAMASI VE FIRTINASI",
                    image = P("Player"),
                    body = "<b>E · Ruh Sıçraması:</b> Baltanın olduğu yere ışınlanırsın. Varışta şok dalgası çıkar ve balta eline geçer. 35 ruh harcar. " +
                           "Ruhlar ölen iskeletlerden düşer, can da verir.\n\n" +
                           "<b>Q · Ruh Fırtınası:</b> Her vuruş <b>öfke</b> barını doldurur. Bar dolunca balta birkaç saniye etrafında döner ve dokunduğu her şeyi biçer."
                },
                new TutorialPage
                {
                    title = "İSKELETLER",
                    image = P("Warrior"),
                    body = "<b>İskelet Er:</b> Hızlı ve kalabalık gelir. Tek atışta birkaçını del.\n\n" +
                           "<b>Kalkanlı Muhafız:</b> Önden gelen baltayı sektirir. Duvardan sektirerek arkadan vur, arkasına atıp geri çağır ya da <b>3 şarjlı</b> bir atışla kalkanını kır.\n\n" +
                           "<b>İskelet Büyücü:</b> Uzakta durur ve büyü küresi atar. Küreleri baltayla parçalayabilirsin."
                },
                new TutorialPage
                {
                    title = "TEHLİKELİ OLANLAR",
                    image = P("Bomber"),
                    body = "<b>Suikastçı:</b> Kırmızı parlayınca üstüne atılır. O an yana atıl.\n\n" +
                           "<b>Mezar Bombacısı:</b> Yaklaşıp patlar. Patlama diğer iskeletlere de vurur, onu kalabalığın içinde öldür.\n\n" +
                           "<b>Diken tuzakları</b> üstündeki herkese vurur. Düşmanları üstüne çek.\n\n" +
                           "<b>Lanetli (elit)</b> iskeletler mor parlar, daha dayanıklıdır, daha çok ödül bırakır."
                },
                new TutorialPage
                {
                    title = "KOŞU",
                    image = P("Boss"),
                    body = "Her oda dalgalar halinde gelir. Oda temizlenince ödülünü alırsın, sonra iki kapıdan birini seçersin:\n\n" +
                           "<b>LÜTUF:</b> Üç güçten birini seç (o koşu boyunca kalır).\n<b>ŞİFA PINARI:</b> Canının %40'ı yenilenir.\n<b>KEMİK TOZU:</b> Kalıcı yükseltmeler için.\n\n" +
                           "<b>Elit odalar</b> zorludur ama ek lütuf verir. 8. odada <b>Mezar Lordu</b> seni bekler: uyarı halkalarından çık, çağırdığı iskeletleri dönüş vuruşuyla biç."
                }
            };
        }

        const string CreditsText =
            "<b>REVENANT: SOULBOUND</b>\nOyun Programlama Dersi Final Projesi\n\n" +
            "<b>Tasarım ve Programlama</b>\nBurak Albaş\n\n" +
            "<b>Motor</b>\nUnity 6 · Universal Render Pipeline · AI Navigation · Input System\n\n" +
            "<b>3B Modeller ve Animasyonlar</b>\nKayKit · Kay Lousberg (CC0)\nAdventurers · Skeletons · Dungeon Remastered · Halloween Bits\n\n" +
            "<b>Ses Efektleri</b>\nKenney · \"50 RPG Sound Effects\" (CC0)\n\"80 CC0 RPG SFX\" · OpenGameArt (CC0)\n\n" +
            "<b>Müzik</b>\n\"Dark Ambience Loop\" · Iwan Gabovitch (CC-BY 3.0)\n\"Prepare Your Swords\" · bojidar-bg (CC0)\n" +
            "\"Dark Descent\" · Matthew Pablo (CC-BY 3.0)\n\"Epic Boss Battle\" · Juhani Junkala / SubspaceAudio (CC0)\n" +
            "\"Dungeon Ambience\" · yd (CC0)\n\"Heroic Demise\" · Matthew Pablo (CC-BY 3.0)\n\n" +
            "<b>Yazı Tipleri</b>\nCinzel, Cinzel Decorative · Natanael Gama · EB Garamond (SIL OFL)";
    }
}
