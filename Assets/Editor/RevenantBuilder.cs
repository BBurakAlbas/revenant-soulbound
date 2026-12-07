using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Revenant.EditorTools
{
    /// <summary>
    /// Revenant > Her Şeyi Kur: KayKit modellerini içe aktarır; materyal, lütuf verisi, prefab, portre,
    /// oda ve sahneleri (MainMenu + Revenant) sıfırdan üretir. Çıktıların hepsi sahnede/Assets altında görünür.
    /// Batch: -executeMethod Revenant.EditorTools.RevenantBuilder.BuildAllBatch
    /// </summary>
    public static partial class RevenantBuilder
    {
        const string KayKit = "Assets/ThirdParty/KayKit";
        const string Adv = KayKit + "/Adventurers";
        const string Skel = KayKit + "/Skeletons";
        const string Dun = KayKit + "/Dungeon";
        const string Grave = KayKit + "/Graveyard";
        const string AudioDir = "Assets/ThirdParty/Audio";
        const string MusicDir = "Assets/ThirdParty/Music";
        const string FontDir = "Assets/ThirdParty/Fonts";
        const string Gen = "Assets/Generated";
        const string PrefabDir = "Assets/Prefabs";
        const string DataDir = "Assets/Data/Boons";
        const string GameScenePath = "Assets/Scenes/Revenant.unity";
        const string MenuScenePath = "Assets/Scenes/MainMenu.unity";

        static readonly string[] PlayerClips =
        {
            "Idle", "Running_A", "Walking_Backwards", "Running_Strafe_Left", "Running_Strafe_Right",
            "Throw", "1H_Ranged_Aiming", "Dodge_Forward", "Hit_A", "Death_A", "1H_Melee_Attack_Chop", "Cheer",
            "Sit_Floor_Idle"
        };

        static readonly string[] SkeletonClips =
        {
            "Spawn_Ground_Skeletons", "Idle_Combat", "Idle", "Walking_D_Skeletons", "Walking_B", "Running_C", "Running_A",
            "1H_Melee_Attack_Chop", "1H_Melee_Attack_Slice_Diagonal", "1H_Melee_Attack_Stab", "2H_Melee_Attack_Chop",
            "Spellcast_Shoot", "Spellcast_Summon", "Hit_A", "Hit_B", "Block_Hit", "Blocking", "Death_C_Skeletons",
            "Death_A", "Taunt", "Cheer", "Skeletons_Inactive_Floor_Pose", "Skeleton_Inactive_Standing_Pose"
        };

        static readonly HashSet<string> LoopClips = new HashSet<string>
        {
            "Idle", "Idle_B", "Idle_Combat", "Running_A", "Running_B", "Running_C", "Walking_A", "Walking_B", "Walking_C",
            "Walking_D_Skeletons", "Walking_Backwards", "Running_Strafe_Left", "Running_Strafe_Right", "Blocking",
            "Spellcasting", "1H_Ranged_Aiming", "2H_Melee_Idle", "Unarmed_Idle", "Cheer", "Sit_Floor_Idle",
            "Skeletons_Inactive_Floor_Pose", "Skeleton_Inactive_Standing_Pose"
        };

        /// <summary>Üretilen ortak varlıklar.</summary>
        class Kit
        {
            public Material additive, line, eyesOrange, eyesPurple, eyesRed, eyesGreen;
            public PhysicsMaterial bladePhysics;
            public VolumeProfile profile;
            public Sprite panel, button, glowSprite, diamond, circle, white;
            public Font titleFont, headerFont, bodyFont;
            public BoonDefinition[] boons;
            public Dictionary<string, Sprite> portraits = new Dictionary<string, Sprite>();

            public GameObject player, blade, portal;
            public Enemy minion, warrior, mage, rogue, bomber, boss;
            public DummyEnemy dummy, shieldDummy;
            public RingFx ring;
            public LightFlash flash;
            public TelegraphRing telegraph;
            public LightningFx lightning;
            public SoulShard shard;
            public SoulWisp wisp;
            public MageOrb orb;

            /// <summary>
            /// NewScene kullanılmayan asset'leri bellekten atar; elde tutulan prefab/bileşen referansları
            /// "destroyed" olur. Her sahne değişiminden sonra hepsini dosya yolundan yeniden yükle.
            /// </summary>
            public void Refresh()
            {
                Material M(string n) => AssetDatabase.LoadAssetAtPath<Material>($"{Gen}/Materials/{n}.mat");
                Sprite S(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Gen}/UI/{n}.png");
                GameObject P(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{n}.prefab");
                T C<T>(string n) where T : Component
                {
                    var go = P(n);
                    return go != null ? go.GetComponent<T>() : null;
                }

                additive = M("M_FX_Additive");
                line = M("M_FX_Line");
                eyesOrange = M("M_Eyes_Orange");
                eyesPurple = M("M_Eyes_Purple");
                eyesRed = M("M_Eyes_Red");
                eyesGreen = M("M_Eyes_Green");
                bladePhysics = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>($"{Gen}/PM_Blade.asset");
                profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>($"{Gen}/PostFX_Revenant.asset");
                panel = S("UI_Panel");
                button = S("UI_Button");
                glowSprite = S("UI_Glow");
                diamond = S("UI_Diamond");
                circle = S("UI_Circle");
                white = S("UI_White");
                titleFont = AssetDatabase.LoadAssetAtPath<Font>(FontDir + "/CinzelDecorative-Bold.ttf");
                headerFont = AssetDatabase.LoadAssetAtPath<Font>(FontDir + "/Cinzel.ttf");
                bodyFont = AssetDatabase.LoadAssetAtPath<Font>(FontDir + "/EBGaramond.ttf") ?? headerFont;
                boons = Enum.GetValues(typeof(BoonId)).Cast<BoonId>()
                    .Select(id => AssetDatabase.LoadAssetAtPath<BoonDefinition>($"{DataDir}/Boon_{id}.asset"))
                    .Where(b => b != null).ToArray();
                foreach (var key in portraits.Keys.ToList())
                    portraits[key] = AssetDatabase.LoadAssetAtPath<Sprite>($"{Gen}/Portraits/P_{key}.png");

                player = P("Player");
                blade = P("SoulBlade");
                portal = P("RewardPortal");
                minion = C<Enemy>("Enemy_Minion");
                warrior = C<Enemy>("Enemy_Warrior");
                mage = C<Enemy>("Enemy_Mage");
                rogue = C<Enemy>("Enemy_Rogue");
                bomber = C<Enemy>("Enemy_Bomber");
                boss = C<Enemy>("Enemy_Boss");
                dummy = C<DummyEnemy>("Dummy");
                shieldDummy = C<DummyEnemy>("Dummy_Shield");
                ring = C<RingFx>("FX/FX_Ring");
                flash = C<LightFlash>("FX/FX_Flash");
                telegraph = C<TelegraphRing>("FX/FX_Telegraph");
                lightning = C<LightningFx>("FX/FX_Lightning");
                shard = C<SoulShard>("FX/FX_SoulShard");
                wisp = C<SoulWisp>("FX/FX_SoulWisp");
                orb = C<MageOrb>("FX/FX_MageOrb");
            }
        }

        // ================================================================ giriş

        [MenuItem("Revenant/Her Şeyi Kur (modeller + prefablar + sahneler)")]
        public static void BuildAll()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureLayers();
            foreach (var f in new[] { Gen, Gen + "/Materials", Gen + "/Animators", Gen + "/UI", Gen + "/Portraits", PrefabDir, PrefabDir + "/FX", DataDir, "Assets/Scenes" })
                EnsureFolder(f);
            ConfigureModels();
            ConfigureAudio();
            ConfigurePipeline();

            var kit = new Kit();
            CreateMaterials(kit);
            CreateUiSprites(kit);
            kit.titleFont = AssetDatabase.LoadAssetAtPath<Font>(FontDir + "/CinzelDecorative-Bold.ttf");
            kit.headerFont = AssetDatabase.LoadAssetAtPath<Font>(FontDir + "/Cinzel.ttf");
            kit.bodyFont = AssetDatabase.LoadAssetAtPath<Font>(FontDir + "/EBGaramond.ttf") ?? kit.headerFont;
            kit.boons = CreateBoonAssets();
            CreateFxPrefabs(kit);
            CreateCharacterPrefabs(kit);
            CreatePortalPrefab(kit);
            RenderPortraits(kit);
            BuildGameScene(kit);
            BuildMenuScene(kit);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[Revenant] Kurulum tamam. Sahneler: " + MenuScenePath + " ve " + GameScenePath);
        }

        public static void BuildAllBatch()
        {
            try
            {
                BuildAll();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        // ================================================================ proje ayarları

        static void EnsureLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            void Set(int index, string name) => layers.GetArrayElementAtIndex(index).stringValue = name;
            Set(6, Layers.EnvironmentName);
            Set(7, Layers.EnemyName);
            Set(8, Layers.BladeName);
            Set(9, Layers.PlayerName);
            Set(10, Layers.FloorName);
            tagManager.ApplyModifiedPropertiesWithoutUndo();
            Layers.ConfigureCollisions();
        }

        static void ConfigurePipeline()
        {
            var assets = new List<UniversalRenderPipelineAsset>();
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset d) assets.Add(d);
            if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset q) assets.Add(q);
            foreach (var a in assets.Distinct())
            {
                a.supportsHDR = true;
                a.shadowDistance = 60f;
                EditorUtility.SetDirty(a);
            }
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        // ================================================================ modeller

        static void ConfigureModels()
        {
            var materials = new Dictionary<string, Material>();
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { KayKit }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is ModelImporter imp)) continue;
                string file = Path.GetFileNameWithoutExtension(path);
                bool isPlayer = file == "RogueHooded";
                bool isSkeleton = file == "Skeleton_Minion" || file == "Skeleton_Warrior" || file == "Skeleton_Mage" || file == "Skeleton_Rogue";

                imp.importCameras = false;
                imp.importLights = false;
                imp.addCollider = false;
                imp.importBlendShapes = false;
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                imp.globalScale = 1f; // önceki kurulumların ölçek düzeltmesini sıfırla, FixUnitScale yeniden ölçer

                if (isPlayer || isSkeleton)
                {
                    imp.animationType = ModelImporterAnimationType.Generic;
                    imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    imp.importAnimation = true;
                    var wanted = isPlayer ? PlayerClips : SkeletonClips;
                    var list = new List<ModelImporterClipAnimation>();
                    foreach (var c in imp.defaultClipAnimations)
                    {
                        string clean = CleanClipName(c.takeName);
                        if (!wanted.Contains(clean) || list.Any(x => x.name == clean)) continue;
                        c.name = clean;
                        c.loopTime = LoopClips.Contains(clean);
                        list.Add(c);
                    }
                    if (list.Count < wanted.Length)
                        Debug.LogWarning($"[Revenant] {file}: {list.Count}/{wanted.Length} klip. Eksik: " +
                                         string.Join(", ", wanted.Where(w => list.All(l => l.name != w))));
                    imp.clipAnimations = list.ToArray();
                }
                else
                {
                    imp.animationType = ModelImporterAnimationType.None;
                    imp.importAnimation = false;
                }

                string tex = TextureNameFor(path);
                if (tex != null)
                {
                    var mat = LitMaterial(tex, materials);
                    if (mat != null)
                        foreach (var m in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
                            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), mat);
                }
                imp.SaveAndReimport();
                FixUnitScale(imp, path);
            }
        }

        /// <summary>
        /// Bazı KayKit FBX'leri santimetre birimli (ölçek transform'da). Modeli sahneye koyup gerçek boyutunu ölç;
        /// 100 kat küçük/büyükse import ölçeğini düzelt.
        /// </summary>
        static void FixUnitScale(ModelImporter imp, string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) return;
            var go = Object.Instantiate(asset);
            float extent = RendererBounds(go).size.magnitude;
            Object.DestroyImmediate(go);
            float fix = extent < 0.03f ? 100f : extent > 400f ? 0.01f : 1f;
            if (Mathf.Approximately(fix, 1f)) return;
            imp.globalScale *= fix;
            imp.SaveAndReimport();
            Debug.Log($"[Revenant] Ölçek düzeltildi x{fix} (ölçülen {extent:0.###}): {path}");
        }

        static void ConfigureAudio()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { MusicDir }))
            {
                var imp = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                var s = imp.defaultSampleSettings;
                if (s.loadType == AudioClipLoadType.Streaming) continue;
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
                imp.defaultSampleSettings = s;
                imp.SaveAndReimport();
            }
        }

        static string CleanClipName(string take)
        {
            int i = take.LastIndexOf('|');
            return i >= 0 ? take.Substring(i + 1) : take;
        }

        static string TextureNameFor(string fbxPath)
        {
            string text = System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(fbxPath));
            var m = Regex.Match(text, @"([A-Za-z0-9_]+_texture)\.png");
            return m.Success ? m.Groups[1].Value : null;
        }

        static Material LitMaterial(string textureName, Dictionary<string, Material> cache)
        {
            if (cache.TryGetValue(textureName, out var cached)) return cached;
            string texGuid = AssetDatabase.FindAssets(textureName + " t:Texture2D", new[] { KayKit }).FirstOrDefault();
            if (texGuid == null)
            {
                Debug.LogWarning("[Revenant] doku bulunamadı: " + textureName);
                return null;
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(texGuid));
            var mat = LoadOrCreateMaterial($"{Gen}/Materials/M_{textureName}.mat", "Universal Render Pipeline/Lit");
            mat.SetTexture("_BaseMap", tex);
            mat.SetTexture("_MainTex", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.12f);
            mat.SetFloat("_Metallic", 0f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            EditorUtility.SetDirty(mat);
            cache[textureName] = mat;
            return mat;
        }

        static Material LoadOrCreateMaterial(string path, string shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader.name != shader) mat.shader = Shader.Find(shader);
            return mat;
        }

        // ================================================================ materyaller ve dokular

        static void CreateMaterials(Kit kit)
        {
            var dot = SaveTexture("FX_SoftDot", 64, 64, (u, v) =>
            {
                float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
                return new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - d), 2f));
            }, false);
            var lineTex = SaveTexture("FX_SoftLine", 16, 64, (u, v) =>
            {
                float d = Mathf.Abs(v - 0.5f) * 2f;
                return new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - d), 1.5f));
            }, false);

            kit.additive = AdditiveMaterial("M_FX_Additive", dot, 2.5f);
            kit.line = AdditiveMaterial("M_FX_Line", lineTex, 2.5f);
            kit.eyesOrange = EmissiveMaterial("M_Eyes_Orange", new Color(1f, 0.4f, 0.1f) * 4f);
            kit.eyesPurple = EmissiveMaterial("M_Eyes_Purple", new Color(0.7f, 0.3f, 1f) * 4f);
            kit.eyesRed = EmissiveMaterial("M_Eyes_Red", new Color(1f, 0.08f, 0.04f) * 7f);
            kit.eyesGreen = EmissiveMaterial("M_Eyes_Green", new Color(0.4f, 1f, 0.2f) * 5f);

            string pmPath = Gen + "/PM_Blade.asset";
            var pm = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(pmPath);
            if (pm == null)
            {
                pm = new PhysicsMaterial("PM_Blade");
                AssetDatabase.CreateAsset(pm, pmPath);
            }
            pm.bounciness = 1f;
            pm.dynamicFriction = 0f;
            pm.staticFriction = 0f;
            pm.bounceCombine = PhysicsMaterialCombine.Maximum;
            pm.frictionCombine = PhysicsMaterialCombine.Minimum;
            EditorUtility.SetDirty(pm);
            kit.bladePhysics = pm;

            kit.profile = CreatePostProfile();
        }

        static Material EmissiveMaterial(string name, Color emission)
        {
            var mat = LoadOrCreateMaterial($"{Gen}/Materials/{name}.mat", "Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor", Color.black);
            mat.SetFloat("_Smoothness", 0.6f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Texture2D SaveTexture(string name, int w, int h, Func<float, float, Color> pixel, bool sprite, Vector4 border = default, string folder = Gen)
        {
            string path = $"{folder}/{name}.png";
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, pixel((x + 0.5f) / w, (y + 0.5f) / h));
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.alphaSource = TextureImporterAlphaSource.FromInput;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.mipmapEnabled = false;
            if (sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spriteBorder = border;
                ti.sRGBTexture = true;
            }
            else ti.sRGBTexture = false;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Sprite SpriteAt(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        static void CreateUiSprites(Kit kit)
        {
            string ui = Gen + "/UI";
            Color edge = new Color(0.62f, 0.52f, 0.38f, 1f);

            // Çerçeveli koyu panel (9-slice)
            SaveTexture("UI_Panel", 64, 64, (u, v) =>
            {
                float px = Mathf.Min(u, 1f - u) * 64f, py = Mathf.Min(v, 1f - v) * 64f;
                float e = Mathf.Min(px, py);
                if (e < 2f) return edge;
                if (e < 3f) return new Color(0f, 0f, 0f, 0.95f);
                if (e < 4f) return new Color(edge.r, edge.g, edge.b, 0.35f);
                float shade = 0.05f + 0.03f * v;
                return new Color(shade, shade * 0.9f, shade * 1.1f, 0.93f);
            }, true, new Vector4(10f, 10f, 10f, 10f), ui);

            // Buton (9-slice, üstten aydınlık)
            SaveTexture("UI_Button", 64, 32, (u, v) =>
            {
                float px = Mathf.Min(u, 1f - u) * 64f, py = Mathf.Min(v, 1f - v) * 32f;
                float e = Mathf.Min(px, py);
                if (e < 1.5f) return edge;
                float shade = 0.09f + 0.07f * v;
                return new Color(shade * 1.05f, shade * 0.95f, shade * 0.9f, 0.95f);
            }, true, new Vector4(8f, 8f, 8f, 8f), ui);

            SaveTexture("UI_Glow", 64, 64, (u, v) =>
            {
                float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
                return new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - d), 1.6f));
            }, true, default, ui);

            SaveTexture("UI_Diamond", 32, 32, (u, v) =>
            {
                float d = Mathf.Abs(u - 0.5f) + Mathf.Abs(v - 0.5f);
                return new Color(1f, 1f, 1f, Mathf.Clamp01((0.48f - d) * 32f));
            }, true, default, ui);

            SaveTexture("UI_Circle", 32, 32, (u, v) =>
            {
                float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                return new Color(1f, 1f, 1f, Mathf.Clamp01((0.48f - d) * 32f));
            }, true, default, ui);

            SaveTexture("UI_White", 8, 8, (u, v) => Color.white, true, new Vector4(2f, 2f, 2f, 2f), ui);

            kit.panel = SpriteAt(ui + "/UI_Panel.png");
            kit.button = SpriteAt(ui + "/UI_Button.png");
            kit.glowSprite = SpriteAt(ui + "/UI_Glow.png");
            kit.diamond = SpriteAt(ui + "/UI_Diamond.png");
            kit.circle = SpriteAt(ui + "/UI_Circle.png");
            kit.white = SpriteAt(ui + "/UI_White.png");
        }

        static Material AdditiveMaterial(string name, Texture tex, float intensity)
        {
            var mat = LoadOrCreateMaterial($"{Gen}/Materials/{name}.mat", "Universal Render Pipeline/Particles/Unlit");
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", new Color(intensity, intensity, intensity, 1f));
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f); // Additive
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.One);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.DisableKeyword("_ALPHAMODULATE_ON");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static VolumeProfile CreatePostProfile()
        {
            string path = Gen + "/PostFX_Revenant.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            T Add<T>() where T : VolumeComponent
            {
                var c = profile.Add<T>(true);
                c.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(c, profile);
                return c;
            }

            var bloom = Add<Bloom>();
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(1.4f);
            bloom.scatter.Override(0.68f);
            bloom.highQualityFiltering.Override(true);

            Add<Tonemapping>().mode.Override(TonemappingMode.ACES);

            var color = Add<ColorAdjustments>();
            color.postExposure.Override(0.6f);
            color.contrast.Override(16f);
            color.saturation.Override(-6f);

            var lgg = Add<LiftGammaGain>();
            lgg.lift.Override(new Vector4(0.96f, 0.98f, 1.06f, 0f));
            lgg.gain.Override(new Vector4(1.04f, 1f, 0.96f, 0f));

            var vignette = Add<Vignette>();
            vignette.intensity.Override(0.38f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(new Color(0.02f, 0f, 0.03f));

            var grain = Add<FilmGrain>();
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.18f);

            Add<ChromaticAberration>().intensity.Override(0.08f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ================================================================ ortak yardımcılar

        static GameObject InstantiateModel(string fbxPath, Transform parent)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (asset == null) throw new Exception("Model yok: " + fbxPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var r = Find(c, name);
                if (r != null) return r;
            }
            return null;
        }

        static Bounds RendererBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer) && !(r is LineRenderer) && !(r is TrailRenderer)).ToArray();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static void SetLayer(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        static GameObject Child(Transform parent, string name, Vector3 localPos = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        static Light AddPointLight(GameObject go, Color color, float intensity, float range)
        {
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        static AudioClip[] Sounds(params string[] names) =>
            names.Select(n => AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioDir}/{n}.ogg")).Where(c => c != null).ToArray();

        static AudioClip Music(string file) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{MusicDir}/{file}");

        static GameObject SavePrefab(GameObject root, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
