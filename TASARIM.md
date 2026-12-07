# Revenant: Soulbound — Oyun Tasarımı

İzometrik kameralı, karanlık fantezi temalı bir **aksiyon roguelite**. Unity 6 (URP).
Mezar Lordu'nun laneti seni öldürdü ama ruhun baltana bağlandı. 8 odalık mahzeni geç, Lord'u yık.
Her ölüm bir ilerlemedir: kemik tozu kalır, kalıcı olarak güçlenirsin.

## Oyun döngüsü

```
Ana Menü ──► Koşu: 8 oda ──► Ölüm / Zafer ──► kemik tozu ──► Ataların Sunağı (kalıcı yükseltme) ──► yeni koşu
               │
               └─ Oda: dalgalar ─► temizle ─► ödül ─► iki kapıdan birini seç (bir sonraki ödülü sen belirlersin)
```

| Oda | Biyom | Not |
|---|---|---|
| 1–3 | Kemik Mahzeni | Sütunlar Salonu, Çapraz Koridorlar, Diken Salonu (rastgele) |
| 4 | Kemik Mahzeni | **Elit**: lanetli düşmanlar, ek lütuf |
| 5–6 | Lanetli Mezarlık | Mezar Sıraları, Kripta Avlusu (rastgele) |
| 7 | Lanetli Mezarlık | **Elit** |
| 8 | Lordun Tahtı | **Mezar Lordu** (boss) |

Kapı ödülleri: **Lütuf** (3 güçten birini seç) · **Şifa Pınarı** (%40 can) · **Kemik Tozu**.
Düşman bütçesi oda derinliğiyle artar. Dalga sayısı 2'den 3'e çıkar ve yeni düşman türleri açılır.

## Kontroller ve yetenekler

| Tuş | Yetenek | Açıklama |
|---|---|---|
| Sol tık | **Fırlat** | Balta `Rigidbody.AddForce` ile fırlar. Duvarlardan sekip (`PhysicsMaterial`) her sekmede **şarj** olur (+hasar, renk). Düşmanları deler. |
| Sağ tık | **Geri çağır** | Balta kinematik ötelemeyle (translation) kavis çizerek döner. Yolundakileri keser, ruhları toplar, şarjını korur. |
| Sol tık (yakalarken) | **Kusursuz yakalayış** | Dönüş anında tıklarsan balta anında şarjlı olarak yeniden fırlar. |
| Space / Shift | **Atılma** | Dokunulmaz kaçış. Hak sistemi var (lütufla 3 hakka çıkar). |
| E | **Ruh Sıçraması** | Baltanın yanına ışınlan, şok dalgası çıkar (35 ruh). |
| Q | **Ruh Fırtınası** | Vuruşlar öfke barını doldurur. Bar dolunca balta 4 sn boyunca etrafında döner. |

Elde balta varken **nişan çizgisi** ilk sekmeleri gösterir. Bank atışları planlanabilir.

## Lütuflar (18 tane, `Assets/Data/Boons`)

Nadirlik ağırlıklı rastgele teklif edilir (Sıradan / Nadir / Destansı). Çoğu birden fazla seviye alabilir.
**Kor Ağzı** (yanma), **Ayaz Zinciri** (yavaşlatma), **Fırtına Çeliği** (zincir şimşek), **Ruh Kıymığı** (sekmede güdümlü mermi),
**Ağır Lanet**, **Sonsuz Yankı** (+1 şarj), **Girdap Dönüşü** (dönüş düşmanları sürükler), **Kan Bağı** (can çalma),
**Gölge Adımı** (atılma hasarı), **Dönüş Patlaması** (yakalayınca nova), **Çevik El**, **Ruh Hasatçısı**, **Kusursuz Ritim**,
**İkinci Nefes**, **Kemik Zırh**, **Mezar Dalgası** (sersemleten sıçrama), **Öfke Tohumu**, **Ölüm Dansı**.

## Düşmanlar (NavMesh)

| Düşman | Davranış | Karşı strateji |
|---|---|---|
| İskelet Er | Hızlı, kalabalık | Tek atışta delmek |
| Kalkanlı Muhafız | Önden gelen baltayı sektirir | Duvardan sektirip arkadan vurmak, geri çağırma ya da 3 şarjla kalkanı kırmak |
| İskelet Büyücü | Mesafe korur, güdümlü küre atar | Küreleri baltayla parçalamak |
| Suikastçı | Kırmızı parlayıp ileri atılır, geri çekilir | Doğru anda atılmak |
| Mezar Bombacısı | Yaklaşıp patlar, patlama iskeletlere de vurur | Kalabalığın içinde öldürmek |
| Lanetli (elit) | Mor aura, 2,2 kat can, daha çok ödül | Şarjlı atışlar |
| Mezar Lordu | Uyarı halkalı yere vuruş, iskelet çağırma. Faz 2'de öfke ve kemik yağmuru | Halkadan çıkmak, çağrılanları dönüşte biçmek |

Odalarda ayrıca **diken tuzakları** (herkese vurur) ve **kırılabilir fıçılar** (ruh bırakır) var.

## Kalıcı ilerleme: Ataların Sunağı

Kemik tozuyla alınır ve `PlayerPrefs` ile saklanır: **Dayanıklı Ruh** (+can), **Ruh Kabı** (başlangıç ruhu),
**Rüzgâr Adımı** (atılma dolum hızı), **Kader İpliği** (nadir lütuf şansı), **Ataların Armağanı** (koşuya lütufla başla),
**Yeniden Doğuş** (koşu başına bir kez ölümden dönüş).

## Arayüz ve menüler (hepsi sahnede GameObject)

- **Ana Menü** (`MainMenu.unity`): 3B dekor (oturan hortlak, saplı parlayan balta, uyuyan iskeletler), Yolculuğa Başla,
  Eğitim, Nasıl Oynanır (8 sayfa, karakter portreleriyle), Ataların Sunağı, Ayarlar, Emeği Geçenler, Çıkış
- **Eğitim**: Etkileşimli Eğitim Mahzeni. 10 adımda her yetenek kuklalar üzerinde denenir (Tab ile adım geçilir).
- **HUD**: can, ruh, öfke, atılma hakları, balta şarjı, oda bilgisi, skor/kombo, kemik tozu, lütuf ikonları, boss barı
- **Lütuf seçimi**: 3 kart (fare ya da 1/2/3)
- **Duraklatma (ESC)**: devam, nasıl oynanır, ayarlar, ana menü, çıkış + koşu özeti ve lütuf listesi
- **Oyun sonu**: istatistik, kazanılan kemik tozu, tekrar dene / ana menü

## Hissiyat (game feel)

Hit-stop, travma tabanlı kamera sarsıntısı, kıvılcım/ışık patlamaları, bloom ile parlayan balta ve gözler,
saldırı öncesi kırmızı uyarı parlaması, can azalınca kırmızı nabız gibi atan vinyet, odaya göre değişen sis/ışık/müzik,
müziklerde yumuşak geçiş (crossfade).

## Ders gereksinimleri ile eşleşme

| Gereksinim | Uygulama |
|---|---|
| Rigidbody + kuvvetle fırlatma | `SoulBlade.Throw` → `rb.AddForce(..., ForceMode.Impulse)` |
| Çarpışma algılama + Physic Material | `PM_Blade` (bounciness 1, friction 0) + `OnCollisionEnter` ile sekme ve şarj |
| Translation ile geri çağırma | `SoulBlade.UpdateRecall` → kinematik, ivmelenen, kavisli öteleme |
| Raycast ile fare yönelimi + izometrik kamera | `PlayerController` (fare ışını × düzlem), `CameraRig` (takip, bakış payı, sarsıntı) |
| NavMesh yapay zeka + dalga sistemi | 5 düşman sınıfı + boss (`NavMeshAgent`), her odanın kendi `NavMeshSurface`'i, `RunDirector` dalgaları |
| URP post-processing + dinamik ışık | Bloom, Vignette, ACES, Film Grain, Lift/Gamma/Gain; titreyen meşaleler, parlayan balta/ruhlar |

## Kod yapısı

| Klasör | İçerik |
|---|---|
| `Scripts/Core` | GameManager (skor, duraklatma, oyun sonu), GameSession (sahne geçişi), SaveData, MetaUpgrades, AudioManager, GameRefs |
| `Scripts/Rooms` | RunDirector (koşu akışı), Room, RewardPortal, SpikeTrap, Breakable |
| `Scripts/Player` | PlayerController, SoulBlade |
| `Scripts/Boons` | BoonDefinition (ScriptableObject), BoonSystem, BoonEffects |
| `Scripts/Enemies` | Enemy (temel sınıf), MageEnemy, RogueEnemy, BomberEnemy, BossEnemy, DummyEnemy, MageOrb |
| `Scripts/FX` | FxLibrary, FX, CameraRig, efekt prefab scriptleri |
| `Scripts/UI` | HUD, BoonSelectUI, PauseMenu, EndScreen, TutorialPages, SettingsPanel, MainMenu, MetaShopUI, TutorialDirector |
| `Editor` | RevenantBuilder: modelleri içe aktarır, prefab/odaları/sahneleri üretir |

## Varlıklar

- 3B modeller: KayKit (Kay Lousberg, CC0): Adventurers, Skeletons, Dungeon Remastered, Halloween Bits
- Ses efektleri: Kenney "50 RPG Sound Effects" ve "80 CC0 RPG SFX" (CC0)
- Müzik: Iwan Gabovitch "Dark Ambience Loop" (CC-BY 3.0), bojidar-bg "Prepare Your Swords" (CC0),
  Matthew Pablo "Dark Descent" ve "Heroic Demise" (CC-BY 3.0), Juhani Junkala "Epic Boss Battle" (CC0), yd "Dungeon Ambience" (CC0)
- Yazı tipleri: Cinzel, Cinzel Decorative, EB Garamond (SIL OFL)

## Kurulum

Unity'de **Revenant > Her Şeyi Kur** seç. Bu adım modelleri içe aktarır; lütuf verilerini, prefab'ları, portreleri, 7 odayı
(her birinin NavMesh'iyle), `MainMenu` ve `Revenant` sahnelerini üretir. Bitince `MainMenu` sahnesi açık kalır: Play'e bas.
