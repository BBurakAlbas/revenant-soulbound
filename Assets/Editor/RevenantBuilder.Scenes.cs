using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Revenant.EditorTools
{
    public static partial class RevenantBuilder
    {
        // ================================================================ portreler

        /// <summary>Öğretici sayfalar için karakterlerin stüdyo görüntülerini render alır.</summary>
        static void RenderPortraits(Kit kit)
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                kit.Refresh();
                RenderSettings.skybox = null;
                RenderSettings.fog = false;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.32f, 0.3f, 0.36f);

                var camGo = new GameObject("PortraitCamera");
                var cam = camGo.AddComponent<Camera>();
                cam.fieldOfView = 26f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.075f, 0.06f, 0.09f, 1f);
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 60f;
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = false;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

                var key = new GameObject("Key").AddComponent<Light>();
                key.type = LightType.Directional;
                key.transform.rotation = Quaternion.Euler(35f, 200f, 0f);
                key.color = new Color(1f, 0.9f, 0.8f);
                key.intensity = 1.4f;
                var rim = new GameObject("Rim").AddComponent<Light>();
                rim.type = LightType.Directional;
                rim.transform.rotation = Quaternion.Euler(20f, 20f, 0f);
                rim.color = new Color(0.45f, 0.75f, 1f);
                rim.intensity = 1.8f;

                var entries = new (string key, GameObject prefab, string fbx, string clip, float t)[]
                {
                    ("Player", kit.player, Adv + "/RogueHooded.fbx", "Idle", 0.3f),
                    ("Minion", kit.minion.gameObject, Skel + "/Skeleton_Minion.fbx", "Idle_Combat", 0.2f),
                    ("Warrior", kit.warrior.gameObject, Skel + "/Skeleton_Warrior.fbx", "Blocking", 0.3f),
                    ("Mage", kit.mage.gameObject, Skel + "/Skeleton_Mage.fbx", "Spellcast_Shoot", 0.45f),
                    ("Rogue", kit.rogue.gameObject, Skel + "/Skeleton_Rogue.fbx", "1H_Melee_Attack_Stab", 0.35f),
                    ("Bomber", kit.bomber.gameObject, Skel + "/Skeleton_Minion.fbx", "Cheer", 0.4f),
                    ("Boss", kit.boss.gameObject, Skel + "/Skeleton_Warrior.fbx", "Taunt", 0.6f),
                    ("Blade", kit.blade, null, null, 0f),
                };

                foreach (var e in entries)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(e.prefab);
                    go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    foreach (var l in go.GetComponentsInChildren<Light>(true)) l.enabled = false;
                    foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true)) ps.gameObject.SetActive(false);
                    foreach (var lr in go.GetComponentsInChildren<LineRenderer>(true)) lr.enabled = false;

                    if (e.clip != null)
                    {
                        var anim = go.GetComponentInChildren<Animator>();
                        if (Clips(e.fbx).TryGetValue(e.clip, out var clip)) clip.SampleAnimation(anim.gameObject, e.t);
                    }
                    else
                    {
                        go.transform.rotation = Quaternion.Euler(0f, 30f, -35f);
                        var mpb = new MaterialPropertyBlock();
                        foreach (var r in go.GetComponentsInChildren<Renderer>())
                        {
                            r.GetPropertyBlock(mpb);
                            mpb.SetColor("_EmissionColor", new Color(0.35f, 0.95f, 1f) * 1.4f);
                            r.SetPropertyBlock(mpb);
                        }
                    }

                    var b = RendererBounds(go);
                    float size = Mathf.Max(b.size.y, b.size.x) * 1.15f;
                    float dist = size * 0.5f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                    Vector3 dir = new Vector3(0.35f, 0.22f, 1f).normalized;
                    cam.transform.position = b.center + dir * dist;
                    cam.transform.LookAt(b.center);

                    string path = $"{Gen}/Portraits/P_{e.key}.png";
                    RenderToPng(cam, path, 512, 512);
                    AssetDatabase.ImportAsset(path);
                    var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                    ti.textureType = TextureImporterType.Sprite;
                    ti.mipmapEnabled = false;
                    ti.SaveAndReimport();
                    kit.portraits[e.key] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    Object.DestroyImmediate(go);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Revenant] Portreler üretilemedi, sayfalar resimsiz kalacak: " + ex.Message);
            }
        }

        public static void RenderToPng(Camera cam, string path, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = prev;
            RenderTexture.active = null;
            Object.DestroyImmediate(tex);
            rt.Release();
        }

        // ================================================================ ortak sahne parçaları

        static Light MakeMoon()
        {
            var go = new GameObject("AyIsigi");
            go.transform.rotation = Quaternion.Euler(52f, 135f, 0f);
            var sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.5f, 0.58f, 0.95f);
            sun.intensity = 0.55f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            RenderSettings.sun = sun;
            return sun;
        }

        static void MakeVolume(Kit kit)
        {
            var go = new GameObject("PostFX");
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = kit.profile;
        }

        static void DefaultAtmosphere()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.16f, 0.17f, 0.26f);
            RenderSettings.ambientEquatorColor = new Color(0.09f, 0.08f, 0.12f);
            RenderSettings.ambientGroundColor = new Color(0.04f, 0.035f, 0.05f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.025f, 0.022f, 0.04f);
            RenderSettings.fogDensity = 0.018f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 0.25f;
        }

        static AudioManager MakeAudio(AudioClip startMusic)
        {
            var go = new GameObject("Ses");
            var am = go.AddComponent<AudioManager>();
            var sources = new AudioSource[20];
            var sfxRoot = Child(go.transform, "Efektler");
            for (int i = 0; i < sources.Length; i++)
            {
                var s = sfxRoot.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                sources[i] = s;
            }
            am.sfxSources = sources;
            am.musicA = Child(go.transform, "MuzikA").AddComponent<AudioSource>();
            am.musicB = Child(go.transform, "MuzikB").AddComponent<AudioSource>();
            foreach (var m in new[] { am.musicA, am.musicB })
            {
                m.playOnAwake = false;
                m.loop = true;
                m.spatialBlend = 0f;
            }
            am.startMusic = startMusic;
            return am;
        }

        static GameRefs MakeRefs(Kit kit, GameObject host)
        {
            var refs = host.AddComponent<GameRefs>();
            refs.minionPrefab = kit.minion;
            refs.warriorPrefab = kit.warrior;
            refs.magePrefab = kit.mage;
            refs.roguePrefab = kit.rogue;
            refs.bomberPrefab = kit.bomber;
            refs.bossPrefab = kit.boss;
            refs.titleFont = kit.titleFont;
            refs.bodyFont = kit.bodyFont;

            refs.throwClips = Sounds("blade_01", "blade_02", "blade_03");
            refs.bounceClips = Sounds("metal_01", "metal_02", "metal_03");
            refs.hitClips = Sounds("chop", "knifeSlice", "knifeSlice2");
            refs.recallClips = Sounds("chain_01", "chain_02");
            refs.catchClips = Sounds("drawKnife1", "drawKnife2");
            refs.boneBreakClips = Sounds("stones_01", "stones_02", "stones_03");
            refs.playerHurtClips = Sounds("creature_hurt_01", "creature_hurt_02");
            refs.soulClips = Sounds("item_gem_01", "item_gem_02", "item_gem_03");
            refs.teleportClips = Sounds("spell_01", "spell_02");
            refs.castClips = Sounds("spell_fire_01", "spell_fire_03");
            refs.blockClips = Sounds("metalPot1", "metal_02");
            refs.roarClips = Sounds("creature_roar_01", "creature_roar_02");
            refs.dashClips = Sounds("cloth1", "cloth2");
            refs.spawnClips = Sounds("creature_misc_03", "stones_03");
            refs.stickClips = Sounds("chop");
            refs.swingClips = Sounds("blade_02", "blade_03");
            refs.explosionClips = Sounds("spell_fire_05", "stones_04");
            refs.lightningClips = Sounds("misc_01", "misc_02");
            refs.burnClips = Sounds("spell_fire_06", "creature_monster_01");
            refs.stormClips = Sounds("spell_02", "chain_01");
            refs.reviveClips = Sounds("spell_01", "creature_roar_02");
            refs.trapClips = Sounds("metalLatch", "metalPot2");
            refs.breakClips = Sounds("wood_01", "wood_02", "item_misc_01");

            refs.uiClickClips = Sounds("metalClick", "beltHandle1");
            refs.uiHoverClips = Sounds("cloth1");
            refs.pageClips = Sounds("bookFlip1", "bookFlip2", "bookOpen");
            refs.coinClips = Sounds("handleCoins", "handleCoins2", "item_coins_01");
            refs.boonClips = Sounds("item_gem_03", "spell_01");
            refs.portalClips = Sounds("doorOpen_1", "creak1");

            refs.menuMusic = Music("Menu_DarkAmbience.ogg");
            refs.tutorialMusic = Music("Tutorial_DungeonAmbience.ogg");
            refs.cryptMusic = Music("Crypt_PrepareYourSwords.ogg");
            refs.graveMusic = Music("Grave_DarkDescent.mp3");
            refs.bossMusic = Music("Boss_EpicBossBattle.wav");
            refs.endMusic = Music("End_HeroicDemise.mp3");
            return refs;
        }

        // ================================================================ oyun sahnesi

        static void BuildGameScene(Kit kit)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            kit.Refresh();
            DefaultAtmosphere();
            AssetDatabase.DeleteAsset("Assets/Scenes/Revenant_NavMesh.asset");

            var roomsRoot = new GameObject("Odalar").transform;
            BuildRooms(kit, roomsRoot, out var tutorialRoom, out var crypts, out var graves, out var bossRoom);
            var moon = MakeMoon();
            MakeVolume(kit);

            // --- oyuncu ve balta
            var player = (GameObject)PrefabUtility.InstantiatePrefab(kit.player);
            player.transform.SetPositionAndRotation(crypts[0].playerStart.position, Quaternion.identity);
            var pc = player.GetComponent<PlayerController>();
            var bladeGo = (GameObject)PrefabUtility.InstantiatePrefab(kit.blade);
            var blade = bladeGo.GetComponent<SoulBlade>();
            pc.blade = blade;
            EditorUtility.SetDirty(pc);

            // --- kamera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            camGo.AddComponent<AudioListener>();
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var rig = camGo.AddComponent<CameraRig>();
            rig.target = player.transform;
            rig.player = pc;
            var rot = Quaternion.Euler(rig.pitch, rig.yaw, 0f);
            camGo.transform.SetPositionAndRotation(player.transform.position - rot * Vector3.forward * rig.distance, rot);

            // --- efektler
            var fxGo = new GameObject("Efektler");
            var lib = fxGo.AddComponent<FxLibrary>();
            lib.glow = SharedParticles(fxGo.transform, "FX_Glow", kit.additive, ParticleSystemRenderMode.Billboard, 0f, 2.5f);
            lib.spark = SharedParticles(fxGo.transform, "FX_Spark", kit.additive, ParticleSystemRenderMode.Stretch, 1.2f, 1.5f);
            lib.debris = SharedParticles(fxGo.transform, "FX_Debris", kit.additive, ParticleSystemRenderMode.Billboard, 2.5f, 1f);
            lib.ringPrefab = kit.ring;
            lib.flashPrefab = kit.flash;
            lib.telegraphPrefab = kit.telegraph;
            lib.lightningPrefab = kit.lightning;
            lib.shardPrefab = kit.shard;
            lib.wispPrefab = kit.wisp;
            lib.orbPrefab = kit.orb;

            // --- sistemler
            var systems = new GameObject("Sistemler");
            var refs = MakeRefs(kit, systems);
            var gm = systems.AddComponent<GameManager>();
            var boonSystem = systems.AddComponent<BoonSystem>();
            boonSystem.pool = kit.boons;
            var run = systems.AddComponent<RunDirector>();
            var tutorial = systems.AddComponent<TutorialDirector>();
            MakeAudio(null);
            _ = refs;

            // --- arayüz
            var uiRoot = new GameObject("Arayuz").transform;
            var hud = BuildHud(kit, uiRoot, out var tutPanel, out var tutTitle, out var tutBody, out var tutProgress);
            var menus = MakeCanvas("Menus Canvas", 20);
            menus.transform.SetParent(uiRoot, false);
            var boonSelect = BuildBoonSelect(kit, menus.transform);
            var pages = BuildTutorialPages(kit, menus.transform);
            var settings = BuildSettings(kit, menus.transform);
            var pause = BuildPauseMenu(kit, menus.transform, pages, settings);
            var end = BuildEndScreen(kit, menus.transform, gm);
            pages.transform.SetAsLastSibling();
            settings.transform.SetAsLastSibling();
            var fader = BuildFader(kit, uiRoot);
            MakeEventSystem();

            // --- bağlantılar
            gm.player = pc;
            gm.blade = blade;
            gm.hud = hud;
            gm.run = run;
            gm.pauseMenu = pause;
            gm.endScreen = end;

            run.tutorialRoom = tutorialRoom;
            run.cryptRooms = crypts;
            run.graveRooms = graves;
            run.bossRoom = bossRoom;
            run.moon = moon;
            run.fader = fader;
            run.boonSelect = boonSelect;
            run.tutorial = tutorial;

            tutorial.panel = tutPanel;
            tutorial.stepTitle = tutTitle;
            tutorial.stepBody = tutBody;
            tutorial.progressText = tutProgress;
            var dummies = tutorialRoom.GetComponentsInChildren<DummyEnemy>();
            tutorial.dummies = dummies;
            tutorial.shieldDummy = dummies.FirstOrDefault(d => d.hasShield);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, GameScenePath))
                throw new Exception("Sahne kaydedilemedi: " + GameScenePath);
        }

        // ================================================================ ana menü sahnesi

        static void BuildMenuScene(Kit kit)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            kit.Refresh();
            DefaultAtmosphere();
            RenderSettings.fogDensity = 0.035f;
            RenderSettings.fogColor = new Color(0.03f, 0.02f, 0.05f);

            var root = new GameObject("Dekor").transform;
            var rng = new System.Random(3);
            GameObject D(string path, Vector3 pos, float yaw, float scale = 1f)
            {
                var go = InstantiateModel(path, root);
                go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
                go.transform.localScale = Vector3.one * scale;
                return go;
            }
            Light L(string name, Vector3 pos, Color c, float intensity, float range, bool flicker, float flame = 0f)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                go.transform.position = pos;
                var l = AddPointLight(go, c, intensity, range);
                if (flicker) go.AddComponent<TorchFlicker>();
                if (flame > 0f)
                {
                    var ps = Particles(go.transform, "Flame", kit.additive, c, 22f, flame, 0.45f, 0.4f, -1.2f, ParticleSystemShapeType.Sphere, flame * 0.25f);
                    ps.transform.localPosition = new Vector3(0f, -0.25f, 0f);
                }
                return l;
            }

            for (int x = -3; x <= 3; x++)
                for (int z = -2; z <= 2; z++)
                    D($"{Dun}/{(rng.NextDouble() < 0.2 ? "floor_dirt_large" : "floor_tile_large")}.fbx", new Vector3(x * 4f, 0f, z * 4f), rng.Next(4) * 90f);
            string[] walls = { "wall", "wall_arched", "wall_cracked", "wall", "wall_broken" };
            for (int i = 0; i < 5; i++) D($"{Dun}/{walls[i]}.fbx", new Vector3(-8f + i * 4f, 0f, 5.5f), 0f);
            D($"{Dun}/wall.fbx", new Vector3(-10.5f, 0f, 3f), 90f);
            D($"{Dun}/wall_cracked.fbx", new Vector3(-10.5f, 0f, -1f), 90f);
            D($"{Dun}/pillar_decorated.fbx", new Vector3(6.5f, 0f, 4.5f), 0f);
            D($"{Dun}/banner_patternA_red.fbx", new Vector3(-4f, 0f, 5.5f), 180f);
            D($"{Dun}/banner_patternA_red.fbx", new Vector3(4f, 0f, 5.5f), 180f);
            D($"{Dun}/torch_mounted.fbx", new Vector3(0f, 2.2f, 5f), 180f);
            L("Mesale", new Vector3(0f, 2.85f, 4.45f), TorchColor, 5f, 10f, true, 0.35f);
            D($"{Dun}/torch_mounted.fbx", new Vector3(-8f, 2.2f, 5f), 180f);
            L("Mesale", new Vector3(-8f, 2.85f, 4.45f), TorchColor, 4f, 9f, true, 0.35f);

            // hortlak ve saplanmış baltası
            var revenant = InstantiateModel(Adv + "/RogueHooded.fbx", root);
            foreach (var n in new[] { "Knife_Offhand", "1H_Crossbow", "2H_Crossbow", "Knife", "Throwable" })
            {
                var t = Find(revenant.transform, n);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }
            revenant.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 195f, 0f));
            SetupAnimator(revenant, PoseController("Menu_Oturan", Adv + "/RogueHooded.fbx", "Sit_Floor_Idle"));

            var axe = InstantiateModel(Adv + "/axe_1handed.fbx", root);
            axe.transform.SetPositionAndRotation(new Vector3(1.3f, 0.95f, -0.7f), Quaternion.Euler(155f, 30f, 0f));
            var axeMpb = new MaterialPropertyBlock();
            foreach (var r in axe.GetComponentsInChildren<Renderer>())
            {
                r.GetPropertyBlock(axeMpb);
                axeMpb.SetColor("_EmissionColor", new Color(0.35f, 0.95f, 1f) * 1.2f);
                r.SetPropertyBlock(axeMpb);
            }
            var axeGlow = L("BaltaIsigi", new Vector3(1.3f, 0.8f, -0.9f), new Color(0.35f, 0.95f, 1f), 4f, 5f, true);
            Particles(axeGlow.transform, "Ruhlar", kit.additive, SoulWisp.SoulColor, 8f, 0.25f, 2.5f, 0.6f, -0.25f, ParticleSystemShapeType.Sphere, 0.4f);

            // uyuyan iskeletler
            var lying = PoseController("Menu_Yatan", Skel + "/Skeleton_Minion.fbx", "Skeletons_Inactive_Floor_Pose");
            var standing = PoseController("Menu_Ayakta", Skel + "/Skeleton_Warrior.fbx", "Skeleton_Inactive_Standing_Pose");
            void Skeleton(string fbx, RuntimeAnimatorController ctrl, Vector3 pos, float yaw)
            {
                var s = InstantiateModel(fbx, root);
                s.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
                SetupAnimator(s, ctrl);
                foreach (var r in s.GetComponentsInChildren<Renderer>()) if (r.name.Contains("Eyes")) r.sharedMaterial = kit.eyesOrange;
            }
            Skeleton(Skel + "/Skeleton_Minion.fbx", lying, new Vector3(-2.6f, 0f, 1.6f), 60f);
            Skeleton(Skel + "/Skeleton_Minion.fbx", lying, new Vector3(3.4f, 0f, 2.4f), -100f);
            Skeleton(Skel + "/Skeleton_Warrior.fbx", standing, new Vector3(-4.8f, 0f, 3.6f), 150f);
            Skeleton(Skel + "/Skeleton_Mage.fbx", standing, new Vector3(5.2f, 0f, 3.4f), 210f);

            D($"{Dun}/candle_triple.fbx", new Vector3(-1.6f, 0f, 2.4f), 0f);
            L("Mum", new Vector3(-1.6f, 1f, 2.4f), new Color(1f, 0.65f, 0.3f), 2.5f, 5f, true, 0.12f);
            D($"{Dun}/candle_triple.fbx", new Vector3(2.4f, 0f, 3.4f), 40f);
            L("Mum", new Vector3(2.4f, 1f, 3.4f), new Color(1f, 0.65f, 0.3f), 2.5f, 5f, true, 0.12f);
            D($"{Grave}/gravestone.fbx", new Vector3(4.6f, 0f, -1.2f), -20f);
            D($"{Grave}/grave_A.fbx", new Vector3(6.8f, 0f, 1f), -30f);
            D($"{Grave}/skull_candle.fbx", new Vector3(-0.9f, 0f, -1.6f), 30f);
            L("Kafatasi", new Vector3(-0.9f, 0.7f, -1.6f), new Color(1f, 0.6f, 0.25f), 1.5f, 3f, true, 0.08f);
            D($"{Grave}/bone_A.fbx", new Vector3(-2f, 0f, -0.4f), 50f);
            D($"{Grave}/ribcage.fbx", new Vector3(2.8f, 0f, 0.6f), 120f);
            D($"{Dun}/sword_shield_broken.fbx", new Vector3(-6.5f, 0f, 4.6f), 160f);
            D($"{Grave}/tree_dead_large.fbx", new Vector3(9f, 0f, -2f), -60f);

            var souls = new GameObject("UcusanRuhlar");
            souls.transform.position = new Vector3(0f, 1.5f, 1f);
            var soulPs = Particles(souls.transform, "Ruhlar", kit.additive, SoulWisp.SoulColor, 6f, 0.35f, 6f, 0.3f, -0.05f, ParticleSystemShapeType.Box, 1f);
            var shape = soulPs.shape;
            shape.scale = new Vector3(12f, 2f, 8f);

            MakeMoon().intensity = 0.35f;
            MakeVolume(kit);

            // kamera
            var focus = new GameObject("KameraOdagi");
            focus.transform.position = new Vector3(-1.8f, 0f, 0.5f);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 80f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            camGo.AddComponent<AudioListener>();
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var mc = camGo.AddComponent<MenuCamera>();
            mc.focus = focus.transform;
            mc.distance = 8.5f;
            mc.height = 2.6f;
            mc.baseYaw = 12f;
            mc.swing = 7f;
            camGo.transform.position = focus.transform.position + Quaternion.Euler(0f, 12f, 0f) * new Vector3(0f, 0f, -8.5f) + Vector3.up * 2.6f;
            camGo.transform.LookAt(focus.transform.position + Vector3.up * 1.2f);

            // sistemler ve arayüz
            var systems = new GameObject("Sistemler");
            var refs = MakeRefs(kit, systems);
            MakeAudio(refs.menuMusic);
            var uiRoot = new GameObject("Arayuz").transform;
            var menu = BuildMainMenuUi(kit, uiRoot);
            menu.fader = BuildFader(kit, uiRoot);
            MakeEventSystem();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, MenuScenePath))
                throw new Exception("Sahne kaydedilemedi: " + MenuScenePath);
        }
    }
}
