# CLAUDE.md

Bu klasör bir **Unity projesi**dir: **Revenant: Soulbound** (ürün adı `Revenant Soulbound`, GitHub: `BBurakAlbas/revenant-soulbound`). Kod değişiklikleri Unity kurallarına göre yapılmalı.

## Ortam

- Unity sürümü: **6000.2.2f1** (Unity 6)
- Render pipeline: **URP** 17.2.0 (`Assets/Settings/` altında `PC_RPAsset` ve `Mobile_RPAsset`)
- Input: **yeni Input System** 1.14.2, `activeInputHandler: 1` → eski `Input.GetKey` / `Input.GetAxis` API'si **çalışmaz** (exception atar). Her zaman `UnityEngine.InputSystem` kullan.
- Input aksiyonları: `Assets/InputSystem_Actions.inputactions` (Player map: Move, Look, Attack, Interact, Crouch, Jump, Previous, Next, Sprint)
- Diğer paketler: AI Navigation (NavMesh), Timeline, uGUI, Test Framework, Visual Scripting, AI Inference
- IDE: VS Code (`.vscode/`), Rider ve Visual Studio paketleri yüklü
- Platform: Windows

## Klasör yapısı

- `Assets/` — tüm oyun içeriği. Kendi kodun `Assets/Scripts/` altına girsin.
- `Assets/Scenes/MainMenu.unity` (Build index 0) ve `Assets/Scenes/Revenant.unity` (1). `RevenantProjectSetup.cs` editör açılışında Build Settings ve ürün adını zorlar.
- `Assets/TutorialInfo/` — URP şablon readme'si, oyunla ilgisi yok; silinebilir
- `Packages/manifest.json` — paket bağımlılıkları
- `ProjectSettings/` — proje ayarları
- `Library/`, `Temp/`, `Logs/`, `UserSettings/` — Unity'nin ürettiği klasörler. **Dokunma, okuma, düzenleme.**
- `*.csproj`, `*.sln` — Unity otomatik üretir. Elle düzenleme.

## Kurallar

- **`.meta` dosyaları**: Unity her asset için `.meta` üretir (GUID içerir). Dosya taşırken/yeniden adlandırırken `.meta` dosyasını da birlikte taşı. Yeni dosya için `.meta` elle yazma, Unity açılınca üretir. Silinen `.meta` sahnelerdeki referansları kırar.
- **Sahne/prefab dosyaları** (`.unity`, `.prefab`, `.asset`): YAML formatında ama elle düzenleme riskli. Mümkünse değişikliği C# kodu veya Editor üzerinden yap, kullanıcıya Editor'de ne yapacağını söyle.
- **Script adı = sınıf adı**: `MonoBehaviour` / `ScriptableObject` sınıfı, dosya adıyla birebir aynı olmalı (`PlayerController.cs` → `class PlayerController`).
- Editor-only kod `Editor/` klasörüne girmeli veya `#if UNITY_EDITOR` ile sarılmalı, yoksa build kırılır.
- Shader/material: URP uyumlu olmalı (`Universal Render Pipeline/Lit` vb.). Built-in `Standard` shader pembe görünür.
- Unity 6 API: `Rigidbody.velocity` yerine `Rigidbody.linearVelocity`, `FindObjectOfType` yerine `FindFirstObjectByType` / `FindAnyObjectByType` kullan.

## Revenant (oyun)

Tasarım: `TASARIM.md`. Kod `Revenant` namespace'inde, asmdef'li:

- Roguelite: ana menü → 8 odalık koşu (3 mahzen, elit, 2 mezarlık, elit, boss) → kemik tozu → kalıcı yükseltmeler. Ödev olduğu için **her şey sahnede görünür GameObject olmalı** (UI, efekt sistemleri, ses kaynakları, odalar). Runtime'da kodla GameObject kurma; sadece prefab instantiate et.
- `Assets/Scripts/` (`Revenant.asmdef`): `Core/` (GameManager, GameSession, SaveData, MetaUpgrades, AudioManager+Sfx, GameRefs, Layers), `Rooms/` (RunDirector koşu akışı, Room, RewardPortal, SpikeTrap, Breakable), `Player/` (PlayerController, SoulBlade), `Boons/` (BoonDefinition SO, BoonSystem, BoonEffects), `Enemies/` (Enemy temel + Mage/Rogue/Bomber/Boss/Dummy, MageOrb), `FX/` (FxLibrary sahne efekt kütüphanesi, FX, CameraRig, efekt prefab scriptleri), `UI/` (HUD, BoonSelectUI, PauseMenu, EndScreen, TutorialPages, SettingsPanel, MainMenu, MetaShopUI, TutorialDirector)
- `Assets/Editor/RevenantBuilder*.cs` (partial): **Revenant > Her Şeyi Kur** menüsü. Model import + ölçek düzeltme, materyal/sprite üretimi, lütuf asset'leri (`Assets/Data/Boons`), prefab'lar, portreler, 7 oda (her biri kendi NavMeshSurface'iyle), `MainMenu.unity` ve `Revenant.unity` sahneleri. `Assets/Generated/`, `Assets/Prefabs/`, `Assets/Data/` ve sahneler bu script'in çıktısıdır: elle düzenleme yerine builder'ı değiştirip yeniden çalıştır. Butonlar persistent listener ile bağlanır (Inspector'da görünür).
- Halloween kiti için `fbx(unity)` sürümleri kullanılır (normal `fbx` santimetre birimli).
- `Assets/Tests/PlayMode/`: oyun döngüsü smoke testi (`REVENANT_SHOT_DIR` verilirse ekran görüntüsü kaydeder)
- `Assets/ThirdParty/`: KayKit modelleri (CC0), sesler, Cinzel fontu
- Layer'lar: 6 Environment, 7 Enemy, 8 Blade, 9 Player, 10 Floor. Kılıç sadece Environment ile çarpışır; düşmanları OverlapSphere ile deler.
- Animasyonlar kodla `CrossFade(stateName)` ile oynatılır; state adları KayKit klip adlarıdır (`Throw`, `Death_C_Skeletons` vb.).

## Build / test

- Build ve play mode Unity Editor üzerinden yapılır; CLI'dan derleme beklenmez.
- Derleme hatalarını görmek için kullanıcıdan Unity Console çıktısını iste.
- Testler: Unity Test Framework (Window → General → Test Runner). EditMode/PlayMode testleri için ayrı `.asmdef` gerekir.
- Hızlı derleme kontrolü (Unity'siz): `Library/Bee/artifacts/*/Revenant*.rsp` referanslarıyla `dotnet csc.dll` çalıştır (Unity'nin `Data/NetCoreRuntime` ve `Data/DotNetSdkRoslyn` dizinleri).
- Editör açıkken batchmode aynı projeyi açamaz. Doğrulama için projeyi (Assets, Packages, ProjectSettings) kısa yollu bir kopyaya alıp orada çalıştır (uzun yol 260 karakter sınırına takılır):
  `Unity.exe -batchmode -projectPath <kopya> -executeMethod Revenant.EditorTools.RevenantBuilder.BuildAllBatch -shot <png> -logFile <log>`
  ardından `-runTests -testPlatform PlayMode -testResults <xml>`.
