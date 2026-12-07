using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Revenant.EditorTools
{
    public static partial class RevenantBuilder
    {
        // ================================================================ parçacık ve çizgi yardımcıları

        static ParticleSystem Particles(Transform parent, string name, Material mat, Color color, float rate, float size, float life,
            float speed, float gravity = 0f, ParticleSystemShapeType shape = ParticleSystemShapeType.Sphere, float radius = 0.1f,
            bool world = true, int max = 200, ParticleSystemRenderMode mode = ParticleSystemRenderMode.Billboard)
        {
            var go = Child(parent, name);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.3f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = color;
            main.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            main.maxParticles = max;
            main.gravityModifier = gravity;

            var emission = ps.emission;
            emission.rateOverTime = rate;

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = shape;
            sh.radius = radius;
            if (shape == ParticleSystemShapeType.Circle) sh.rotation = new Vector3(90f, 0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = mode;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        /// <summary>Emit ile beslenen paylaşımlı sistem (sahnede Effects altında).</summary>
        static ParticleSystem SharedParticles(Transform parent, string name, Material mat, ParticleSystemRenderMode mode, float gravity, float drag)
        {
            var ps = Particles(parent, name, mat, Color.white, 0f, 1f, 1f, 0f, gravity, ParticleSystemShapeType.Sphere, 0.1f, true, 4000, mode);
            var main = ps.main;
            main.startSpeed = 0f;
            var sh = ps.shape;
            sh.enabled = false;
            var col = ps.colorOverLifetime;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 100f;
            limit.drag = drag;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (mode == ParticleSystemRenderMode.Stretch)
            {
                r.velocityScale = 0.05f;
                r.lengthScale = 1.5f;
            }
            return ps;
        }

        static LineRenderer Line(Transform parent, string name, Material mat, Color c, float width, int points, bool loop, bool flat, bool world = true)
        {
            var go = Child(parent, name);
            if (flat) go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat;
            lr.useWorldSpace = world;
            lr.loop = loop;
            lr.positionCount = points;
            lr.widthMultiplier = width;
            lr.startColor = lr.endColor = c;
            lr.numCapVertices = 2;
            lr.alignment = flat ? LineAlignment.TransformZ : LineAlignment.View;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        // ================================================================ efekt prefabları

        static void CreateFxPrefabs(Kit kit)
        {
            string dir = PrefabDir + "/FX";

            var ring = new GameObject("FX_Ring");
            var ringFx = ring.AddComponent<RingFx>();
            ringFx.line = Line(ring.transform, "Line", kit.line, Color.white, 0.35f, 48, true, true);
            kit.ring = SavePrefab(ring, dir + "/FX_Ring.prefab").GetComponent<RingFx>();

            var flash = new GameObject("FX_Flash");
            AddPointLight(flash, Color.white, 4f, 4f);
            flash.AddComponent<LightFlash>();
            kit.flash = SavePrefab(flash, dir + "/FX_Flash.prefab").GetComponent<LightFlash>();

            var tele = new GameObject("FX_Telegraph");
            var tr = tele.AddComponent<TelegraphRing>();
            tr.outer = Line(tele.transform, "Outer", kit.line, Color.red, 0.12f, 64, true, true);
            tr.inner = Line(tele.transform, "Inner", kit.line, Color.red, 0.3f, 64, true, true);
            kit.telegraph = SavePrefab(tele, dir + "/FX_Telegraph.prefab").GetComponent<TelegraphRing>();

            var bolt = new GameObject("FX_Lightning");
            var lfx = bolt.AddComponent<LightningFx>();
            lfx.line = Line(bolt.transform, "Bolt", kit.line, Color.white, 0.14f, 10, false, false);
            lfx.glow = AddPointLight(Child(bolt.transform, "Glow"), new Color(0.6f, 0.85f, 1f), 4f, 5f);
            kit.lightning = SavePrefab(bolt, dir + "/FX_Lightning.prefab").GetComponent<LightningFx>();

            var shard = new GameObject("FX_SoulShard");
            var sh = shard.AddComponent<SoulShard>();
            sh.trail = Particles(shard.transform, "Trail", kit.additive, new Color(0.5f, 1f, 0.95f), 80f, 0.35f, 0.3f, 0.2f);
            AddPointLight(Child(shard.transform, "Glow"), new Color(0.5f, 1f, 0.95f), 2f, 2.5f);
            kit.shard = SavePrefab(shard, dir + "/FX_SoulShard.prefab").GetComponent<SoulShard>();

            var wisp = new GameObject("FX_SoulWisp");
            var w = wisp.AddComponent<SoulWisp>();
            w.glow = AddPointLight(wisp, SoulWisp.SoulColor, 1.5f, 2.5f);
            w.trail = Particles(wisp.transform, "Trail", kit.additive, SoulWisp.SoulColor, 45f, 0.35f, 0.4f, 0.2f);
            kit.wisp = SavePrefab(wisp, dir + "/FX_SoulWisp.prefab").GetComponent<SoulWisp>();

            var orb = new GameObject("FX_MageOrb") { layer = Layers.Enemy };
            var sc = orb.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 0.4f;
            var o = orb.AddComponent<MageOrb>();
            o.glow = AddPointLight(orb, MageOrb.OrbColor, 3f, 3.5f);
            o.trail = Particles(orb.transform, "Trail", kit.additive, MageOrb.OrbColor, 70f, 0.7f, 0.35f, 0.3f);
            SetLayer(orb, Layers.Enemy);
            kit.orb = SavePrefab(orb, dir + "/FX_MageOrb.prefab").GetComponent<MageOrb>();
        }

        // ================================================================ animator

        static Dictionary<string, AnimationClip> Clips(string fbx)
        {
            var dict = new Dictionary<string, AnimationClip>();
            foreach (var c in AssetDatabase.LoadAllAssetRepresentationsAtPath(fbx).OfType<AnimationClip>())
                if (!c.name.StartsWith("__preview__") && !dict.ContainsKey(c.name)) dict[c.name] = c;
            return dict;
        }

        static AnimatorState AddState(AnimatorStateMachine sm, Dictionary<string, AnimationClip> clips, string name)
        {
            if (!clips.TryGetValue(name, out var clip))
            {
                Debug.LogWarning("[Revenant] klip yok: " + name);
                return null;
            }
            var st = sm.AddState(name);
            st.motion = clip;
            return st;
        }

        static AnimatorController BuildPlayerController(Transform modelRoot)
        {
            string path = Gen + "/Animators/Player.controller";
            AssetDatabase.DeleteAsset(path);
            var clips = Clips(Adv + "/RogueHooded.fbx");
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("MoveZ", AnimatorControllerParameterType.Float);

            var sm = ctrl.layers[0].stateMachine;
            var loco = ctrl.CreateBlendTreeInController("Locomotion", out var tree, 0);
            tree.blendType = BlendTreeType.SimpleDirectional2D;
            tree.blendParameter = "MoveX";
            tree.blendParameterY = "MoveZ";
            tree.AddChild(clips["Idle"], Vector2.zero);
            tree.AddChild(clips["Running_A"], new Vector2(0f, 1f));
            tree.AddChild(clips["Walking_Backwards"], new Vector2(0f, -1f));
            tree.AddChild(clips["Running_Strafe_Left"], new Vector2(-1f, 0f));
            tree.AddChild(clips["Running_Strafe_Right"], new Vector2(1f, 0f));
            var children = tree.children;
            children[2].timeScale = 1.5f;
            tree.children = children;
            sm.defaultState = loco;
            AddState(sm, clips, "Dodge_Forward");
            AddState(sm, clips, "Death_A");
            AddState(sm, clips, "Cheer");

            string maskPath = Gen + "/Animators/UpperBody.mask";
            AssetDatabase.DeleteAsset(maskPath);
            var mask = new AvatarMask();
            mask.AddTransformPath(modelRoot, true);
            for (int i = 0; i < mask.transformCount; i++)
                mask.SetTransformActive(i, mask.GetTransformPath(i).Contains("spine"));
            AssetDatabase.CreateAsset(mask, maskPath);

            ctrl.AddLayer("Upper");
            var layers = ctrl.layers;
            layers[1].avatarMask = mask;
            layers[1].defaultWeight = 0f;
            layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
            ctrl.layers = layers;
            var upper = ctrl.layers[1].stateMachine;
            upper.defaultState = upper.AddState("Empty");
            foreach (var s in new[] { "Throw", "1H_Ranged_Aiming", "Hit_A", "1H_Melee_Attack_Chop" }) AddState(upper, clips, s);

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        static AnimatorController BuildEnemyController(string name, string fbx)
        {
            string path = $"{Gen}/Animators/{name}.controller";
            AssetDatabase.DeleteAsset(path);
            var clips = Clips(fbx);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            var sm = ctrl.layers[0].stateMachine;
            foreach (var s in SkeletonClips)
            {
                var st = AddState(sm, clips, s);
                if (s == "Idle_Combat" && st != null) sm.defaultState = st;
            }
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        /// <summary>Tek pozluk animator (menü dekoru ve portreler için).</summary>
        static AnimatorController PoseController(string name, string fbx, string clip)
        {
            string path = $"{Gen}/Animators/{name}.controller";
            AssetDatabase.DeleteAsset(path);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            var st = AddState(ctrl.layers[0].stateMachine, Clips(fbx), clip);
            if (st != null) ctrl.layers[0].stateMachine.defaultState = st;
            return ctrl;
        }

        static Animator SetupAnimator(GameObject model, RuntimeAnimatorController ctrl)
        {
            var anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return anim;
        }

        // ================================================================ karakterler

        static void CreateCharacterPrefabs(Kit kit)
        {
            kit.player = CreatePlayer(kit);
            kit.blade = CreateBlade(kit);

            kit.minion = CreateEnemy<Enemy>(kit, "Enemy_Minion", Skel + "/Skeleton_Minion.fbx", 1f, kit.eyesOrange,
                new[] { (Skel + "/Skeleton_Axe.fbx", "handslot.r") }, (e, model) =>
                {
                    e.kind = EnemyKind.Minion;
                    e.displayName = "İskelet Er";
                    e.maxHealth = 2;
                    e.moveSpeed = 3.8f;
                    e.scoreValue = 100;
                    e.attackDamage = 10f;
                    e.animMove = "Running_C";
                });

            kit.warrior = CreateEnemy<Enemy>(kit, "Enemy_Warrior", Skel + "/Skeleton_Warrior.fbx", 1.08f, kit.eyesOrange,
                new[] { (Skel + "/Skeleton_Blade.fbx", "handslot.r"), (Skel + "/Skeleton_Shield_Large_A.fbx", "handslot.l") }, (e, model) =>
                {
                    e.kind = EnemyKind.Warrior;
                    e.displayName = "Kalkanlı Muhafız";
                    e.maxHealth = 5;
                    e.moveSpeed = 2.5f;
                    e.scoreValue = 250;
                    e.soulDrops = 2;
                    e.dustValue = 2;
                    e.attackDamage = 18f;
                    e.attackWindup = 0.6f;
                    e.attackCooldown = 1.6f;
                    e.attackRange = 1.9f;
                    e.hasShield = true;
                    e.shield = Find(model.transform, "handslot.l").GetChild(0).gameObject;
                    e.animAttack = "1H_Melee_Attack_Slice_Diagonal";
                    e.animIdle = "Blocking";
                });

            kit.mage = CreateEnemy<MageEnemy>(kit, "Enemy_Mage", Skel + "/Skeleton_Mage.fbx", 1f, kit.eyesPurple,
                new[] { (Skel + "/Skeleton_Staff.fbx", "handslot.r") }, (e, model) =>
                {
                    e.kind = EnemyKind.Mage;
                    e.displayName = "İskelet Büyücü";
                    e.maxHealth = 3;
                    e.moveSpeed = 3f;
                    e.scoreValue = 200;
                    e.soulDrops = 2;
                    e.dustValue = 2;
                    e.animMove = "Walking_B";
                    e.castPoint = Find(model.transform, "handslot.r");
                });

            kit.rogue = CreateEnemy<RogueEnemy>(kit, "Enemy_Rogue", Skel + "/Skeleton_Rogue.fbx", 1f, kit.eyesRed,
                new[] { (Skel + "/Skeleton_Blade.fbx", "handslot.r") }, (e, model) =>
                {
                    e.kind = EnemyKind.Rogue;
                    e.displayName = "Suikastçı";
                    e.maxHealth = 2;
                    e.moveSpeed = 4.2f;
                    e.scoreValue = 200;
                    e.dustValue = 2;
                    e.attackDamage = 14f;
                    e.attackCooldown = 2.2f;
                    e.attackRange = 1.4f;
                    e.animMove = "Running_A";
                });

            kit.bomber = CreateEnemy<BomberEnemy>(kit, "Enemy_Bomber", Skel + "/Skeleton_Minion.fbx", 0.95f, kit.eyesGreen,
                new[] { (Dun + "/bottle_A_green.fbx", "handslot.r") }, (e, model) =>
                {
                    e.kind = EnemyKind.Bomber;
                    e.displayName = "Mezar Bombacısı";
                    e.maxHealth = 1;
                    e.moveSpeed = 3.4f;
                    e.scoreValue = 150;
                    e.dustValue = 2;
                    e.animMove = "Running_C";
                    var fuse = Child(e.transform, "FuseLight", new Vector3(0f, 1.3f, 0.3f));
                    e.fuseLight = AddPointLight(fuse, BomberEnemy.BlastColor, 1.2f, 3f);
                    Particles(fuse.transform, "Fumes", kit.additive, BomberEnemy.BlastColor * 0.8f, 10f, 0.3f, 0.8f, 0.4f, -0.3f);
                });

            kit.boss = CreateEnemy<BossEnemy>(kit, "Enemy_Boss", Skel + "/Skeleton_Warrior.fbx", 2.2f, kit.eyesRed,
                new[] { (Skel + "/Skeleton_Axe.fbx", "handslot.r"), (Skel + "/Skeleton_Shield_Large_A.fbx", "handslot.l") }, (e, model) =>
                {
                    e.kind = EnemyKind.Boss;
                    e.displayName = "MEZAR LORDU";
                    e.maxHealth = 60;
                    e.moveSpeed = 2.6f;
                    e.scoreValue = 3000;
                    e.soulDrops = 8;
                    e.dustValue = 40;
                    e.attackRange = 3.6f;
                    e.attackCooldown = 2.2f;
                    e.animMove = "Walking_D_Skeletons";
                    e.maxSpawnTime = 2.5f;
                });

            kit.dummy = CreateEnemy<DummyEnemy>(kit, "Dummy", Skel + "/Skeleton_Minion.fbx", 1f, kit.eyesOrange,
                Array.Empty<(string, string)>(), (e, model) =>
                {
                    e.kind = EnemyKind.Dummy;
                    e.displayName = "Eğitim Kuklası";
                    e.maxHealth = 3;
                    e.scoreValue = 0;
                    e.dustValue = 0;
                    e.animIdle = "Skeleton_Inactive_Standing_Pose";
                });

            kit.shieldDummy = CreateEnemy<DummyEnemy>(kit, "Dummy_Shield", Skel + "/Skeleton_Warrior.fbx", 1.08f, kit.eyesOrange,
                new[] { (Skel + "/Skeleton_Shield_Large_A.fbx", "handslot.l") }, (e, model) =>
                {
                    e.kind = EnemyKind.Dummy;
                    e.displayName = "Kalkanlı Kukla";
                    e.maxHealth = 3;
                    e.scoreValue = 0;
                    e.dustValue = 0;
                    e.hasShield = true;
                    e.shieldBreakable = false;
                    e.shield = Find(model.transform, "handslot.l").GetChild(0).gameObject;
                    e.animIdle = "Blocking";
                });

            AssetDatabase.SaveAssets();
        }

        static GameObject CreatePlayer(Kit kit)
        {
            var root = new GameObject("Player");
            var model = InstantiateModel(Adv + "/RogueHooded.fbx", root.transform);
            model.name = "Model";
            foreach (var n in new[] { "Knife_Offhand", "1H_Crossbow", "2H_Crossbow", "Knife", "Throwable" })
            {
                var t = Find(model.transform, n);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }
            var anim = SetupAnimator(model, BuildPlayerController(model.transform));

            var b = RendererBounds(model);
            var cc = root.AddComponent<CharacterController>();
            cc.height = Mathf.Max(1.6f, b.size.y * 0.95f);
            cc.center = new Vector3(0f, cc.height * 0.5f, 0f);
            cc.radius = 0.45f;
            cc.skinWidth = 0.04f;
            cc.stepOffset = 0.3f;
            cc.minMoveDistance = 0f;

            var pc = root.AddComponent<PlayerController>();
            pc.animator = anim;
            pc.hand = Find(model.transform, "handslot.r");

            var lr = Line(root.transform, "AimLine", kit.line, Color.white, 0.09f, 2, false, false);
            lr.numCornerVertices = 2;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.4f, 0.95f, 1f), 0f), new GradientColorKey(new Color(0.6f, 0.5f, 1f), 1f) },
                new[] { new GradientAlphaKey(0.55f, 0f), new GradientAlphaKey(0.3f, 0.6f), new GradientAlphaKey(0f, 1f) });
            lr.colorGradient = grad;
            pc.aimLine = lr;

            AddPointLight(Child(root.transform, "SoulLight", new Vector3(0f, 3.4f, 0f)), new Color(0.6f, 0.82f, 1f), 3.5f, 8f);

            var aura = Child(root.transform, "StormAura", new Vector3(0f, 0.15f, 0f));
            Particles(aura.transform, "Embers", kit.additive, new Color(1f, 0.85f, 0.5f), 70f, 0.35f, 0.8f, 1.2f, -0.4f, ParticleSystemShapeType.Circle, 2.4f);
            AddPointLight(Child(aura.transform, "Glow", new Vector3(0f, 1.5f, 0f)), new Color(1f, 0.85f, 0.5f), 4f, 7f);
            aura.SetActive(false);
            pc.stormAura = aura;

            SetLayer(root, Layers.Player);
            return SavePrefab(root, PrefabDir + "/Player.prefab");
        }

        static GameObject CreateBlade(Kit kit)
        {
            var root = new GameObject("SoulBlade");
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 1f;
            rb.useGravity = false;
            rb.linearDamping = 0f;
            rb.angularDamping = 0f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.isKinematic = true;
            rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            var sc = root.AddComponent<SphereCollider>();
            sc.radius = 0.3f;
            sc.sharedMaterial = kit.bladePhysics;

            var spinner = Child(root.transform, "Spinner");
            var model = InstantiateModel(Adv + "/axe_1handed.fbx", spinner.transform);
            model.name = "Model";

            var trail = root.AddComponent<TrailRenderer>();
            trail.sharedMaterial = kit.line;
            trail.time = 0.2f;
            trail.widthMultiplier = 0.35f;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.minVertexDistance = 0.05f;
            trail.numCapVertices = 2;
            trail.emitting = false;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;

            var blade = root.AddComponent<SoulBlade>();
            blade.spinner = spinner.transform;
            blade.model = model.transform;
            blade.glow = AddPointLight(Child(root.transform, "Glow"), new Color(0.35f, 0.95f, 1f), 2.5f, 3.5f);
            blade.trail = trail;
            blade.glowRenderers = model.GetComponentsInChildren<Renderer>();

            SetLayer(root, Layers.Blade);
            return SavePrefab(root, PrefabDir + "/SoulBlade.prefab");
        }

        static T CreateEnemy<T>(Kit kit, string name, string fbx, float scale, Material eyes, (string fbx, string bone)[] attachments,
            Action<T, GameObject> configure) where T : Enemy
        {
            var root = new GameObject(name);
            var model = InstantiateModel(fbx, root.transform);
            model.name = "Model";
            model.transform.localScale = Vector3.one * scale;
            var anim = SetupAnimator(model, BuildEnemyController(name, fbx));

            foreach (var (weapon, bone) in attachments)
            {
                var socket = Find(model.transform, bone);
                if (socket == null)
                {
                    Debug.LogWarning($"[Revenant] {name}: kemik yok {bone}");
                    continue;
                }
                var w = InstantiateModel(weapon, socket);
                w.transform.localPosition = Vector3.zero;
                w.transform.localRotation = Quaternion.identity;
                w.transform.localScale = Vector3.one;
            }

            var body = new List<Renderer>();
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                if (r.name.Contains("Eyes")) r.sharedMaterial = eyes;
                else body.Add(r);
            }

            var b = RendererBounds(model);
            float h = Mathf.Max(1.5f, b.size.y);

            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.45f * Mathf.Min(scale, 1.6f);
            agent.height = h;
            agent.baseOffset = 0f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;

            var cap = root.AddComponent<CapsuleCollider>();
            cap.radius = 0.5f * scale;
            cap.height = h;
            cap.center = new Vector3(0f, h * 0.5f, 0f);

            var e = root.AddComponent<T>();
            e.animator = anim;
            e.model = model.transform;
            e.bodyRenderers = body.ToArray();

            var burn = Child(root.transform, "BurnFx", new Vector3(0f, h * 0.45f, 0f));
            Particles(burn.transform, "Flames", kit.additive, new Color(1f, 0.45f, 0.1f), 35f, 0.45f * scale, 0.6f, 0.8f, -0.8f, ParticleSystemShapeType.Sphere, 0.35f * scale);
            AddPointLight(burn, new Color(1f, 0.5f, 0.15f), 2f, 3f);
            burn.SetActive(false);
            e.burnFx = burn;

            var frost = Child(root.transform, "FrostFx", new Vector3(0f, h * 0.5f, 0f));
            Particles(frost.transform, "Frost", kit.additive, new Color(0.55f, 0.85f, 1f), 18f, 0.25f * scale, 0.9f, 0.3f, 0.3f, ParticleSystemShapeType.Sphere, 0.5f * scale);
            frost.SetActive(false);
            e.frostFx = frost;

            var aura = Child(root.transform, "EliteAura", new Vector3(0f, 0.1f, 0f));
            Particles(aura.transform, "Aura", kit.additive, new Color(0.7f, 0.25f, 1f), 30f, 0.4f * scale, 1f, 0.6f, -0.6f, ParticleSystemShapeType.Circle, 0.8f * scale);
            AddPointLight(Child(aura.transform, "Glow", new Vector3(0f, 1.2f, 0f)), new Color(0.7f, 0.25f, 1f), 2.5f, 4f);
            aura.SetActive(false);
            e.eliteAura = aura;

            configure(e, model);
            SetLayer(root, Layers.Enemy);
            return SavePrefab(root, $"{PrefabDir}/{name}.prefab").GetComponent<T>();
        }

        // ================================================================ ödül portalı

        static void CreatePortalPrefab(Kit kit)
        {
            var root = new GameObject("RewardPortal");
            var portal = root.AddComponent<RewardPortal>();
            var visual = Child(root.transform, "Visual");
            portal.visualRoot = visual;

            var ring = Line(visual.transform, "Ring", kit.line, Color.white, 0.25f, 48, true, true, false);
            for (int i = 0; i < 48; i++)
            {
                float a = i / 48f * Mathf.PI * 2f;
                ring.SetPosition(i, new Vector3(Mathf.Cos(a) * 1.4f, Mathf.Sin(a) * 1.4f, -0.05f));
            }
            portal.swirl = Particles(visual.transform, "Swirl", kit.additive, Color.white, 45f, 0.35f, 1.4f, 2f, -0.6f, ParticleSystemShapeType.Circle, 1.3f);
            portal.glow = AddPointLight(Child(visual.transform, "Glow", new Vector3(0f, 1.5f, 0f)), Color.white, 3f, 6f);

            var pivot = Child(visual.transform, "IconPivot", new Vector3(0f, 2.1f, 0f));
            GameObject Icon(string name, string fbx, float scale)
            {
                var go = InstantiateModel(fbx, pivot.transform);
                go.name = name;
                go.transform.localScale = Vector3.one * scale;
                var bounds = RendererBounds(go);
                go.transform.localPosition = new Vector3(-bounds.center.x, -bounds.size.y * 0.5f, -bounds.center.z);
                return go;
            }
            portal.iconBoon = Icon("Icon_Boon", Adv + "/spellbook_open.fbx", 1.8f);
            portal.iconHeal = Icon("Icon_Heal", Dun + "/bottle_A_labeled_green.fbx", 1.8f);
            portal.iconDust = Icon("Icon_Dust", Dun + "/coin_stack_large.fbx", 1.4f);
            portal.iconBoss = Icon("Icon_Boss", Grave + "/skull_candle.fbx", 2.2f);
            portal.iconExit = Icon("Icon_Exit", Dun + "/chest.fbx", 0.8f);

            var canvasGo = Child(visual.transform, "Label", new Vector3(0f, 3.7f, 0f));
            canvasGo.transform.rotation = Quaternion.Euler(52f, 45f, 0f);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var crt = (RectTransform)canvasGo.transform;
            crt.sizeDelta = new Vector2(800f, 200f);
            crt.localScale = Vector3.one * 0.01f;
            portal.label = WorldText(canvasGo.transform, "Title", kit.headerFont, 72, new Vector2(0f, 30f), new Vector2(800f, 100f));
            portal.subLabel = WorldText(canvasGo.transform, "Sub", kit.bodyFont, 34, new Vector2(0f, -40f), new Vector2(800f, 60f));

            kit.portal = SavePrefab(root, PrefabDir + "/RewardPortal.prefab");
        }

        static Text WorldText(Transform parent, string name, Font font, int size, Vector2 pos, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.color = Color.white;
            go.AddComponent<Shadow>().effectDistance = new Vector2(3f, -3f);
            return t;
        }
    }
}
