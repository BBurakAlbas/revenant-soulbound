using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Revenant.EditorTools
{
    public static partial class RevenantBuilder
    {
        static readonly Color TorchColor = new Color(1f, 0.55f, 0.2f);
        static readonly Color LanternColor = new Color(1f, 0.72f, 0.38f);

        /// <summary>Bir odayı kurarken kullanılan bağlam: parçaları yerel koordinatlarla yerleştirir.</summary>
        class Arena
        {
            public Kit kit;
            public Room room;
            public Transform root, visuals, colliders, lights, points, exits;
            public float hx, hz;
            public Random rng;
            public readonly List<Transform> spawns = new List<Transform>();
            public readonly List<DummyEnemy> dummies = new List<DummyEnemy>();
            public DummyEnemy shieldDummy;

            public GameObject Place(string path, Vector3 local, float yaw, float scale = 1f, Transform parent = null)
            {
                var go = InstantiateModel(path, parent != null ? parent : visuals);
                go.transform.localPosition = local;
                go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                go.transform.localScale = Vector3.one * scale;
                foreach (var t in go.GetComponentsInChildren<Transform>())
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
                return go;
            }

            public GameObject D(string piece, Vector3 local, float yaw = 0f, float scale = 1f) => Place($"{Dun}/{piece}.fbx", local, yaw, scale);
            public GameObject G(string piece, Vector3 local, float yaw = 0f, float scale = 1f) => Place($"{Grave}/{piece}.fbx", local, yaw, scale);

            /// <summary>Yönlü kutu çarpıştırıcı (Environment katmanı, NavMesh'te yürünemez).</summary>
            public void Box(string name, Vector3 center, Vector3 size, float yaw = 0f)
            {
                var go = new GameObject(name) { layer = Layers.Environment };
                go.transform.SetParent(colliders, false);
                go.transform.localPosition = center;
                go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                go.AddComponent<BoxCollider>().size = size;
            }

            /// <summary>Görselin kapladığı alana 3 m yüksek çarpıştırıcı koyar (kılıç her yükseklikte seker).</summary>
            public GameObject Solid(GameObject visual, bool round = false, float shrink = 0f)
            {
                var b = RendererBounds(visual);
                var go = new GameObject(visual.name + "_Col") { layer = Layers.Environment };
                go.transform.SetParent(colliders, true);
                go.transform.position = new Vector3(b.center.x, root.position.y + 1.5f, b.center.z);
                if (round)
                {
                    var c = go.AddComponent<CapsuleCollider>();
                    c.radius = Mathf.Max(0.2f, Mathf.Min(b.extents.x, b.extents.z) - shrink);
                    c.height = 3f;
                }
                else go.AddComponent<BoxCollider>().size = new Vector3(Mathf.Max(0.3f, b.size.x - shrink), 3f, Mathf.Max(0.3f, b.size.z - shrink));
                return visual;
            }

            public Light PointLight(string name, Vector3 local, Color color, float intensity, float range, bool flicker, float flame = 0f)
            {
                var go = Child(lights, name, local);
                var l = AddPointLight(go, color, intensity, range);
                if (flicker) go.AddComponent<TorchFlicker>();
                if (flame > 0f)
                {
                    var ps = Particles(go.transform, "Flame", kit.additive, color, 22f, flame, 0.45f, 0.4f, -1.2f, ParticleSystemShapeType.Sphere, flame * 0.25f);
                    ps.transform.localPosition = new Vector3(0f, -0.25f, 0f);
                }
                return l;
            }

            /// <summary>Kuzey duvarına (iç yüze bakan) meşale.</summary>
            public void TorchNorth(float x)
            {
                D("torch_mounted", new Vector3(x, 2.2f, hz), 180f);
                PointLight("Torch", new Vector3(x, 2.85f, hz - 0.55f), TorchColor, 5f, 10f, true, 0.35f);
            }

            public void TorchEast(float z)
            {
                D("torch_mounted", new Vector3(hx, 2.2f, z), -90f);
                PointLight("Torch", new Vector3(hx - 0.55f, 2.85f, z), TorchColor, 5f, 10f, true, 0.35f);
            }

            public void Lantern(Vector3 local, float yaw)
            {
                G("post_lantern", local, yaw);
                Vector3 lampLocal = local + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 2.2f, 1f);
                PointLight("Lantern", lampLocal, LanternColor, 4f, 9f, true, 0.2f);
                Box("LanternPost", local + Vector3.up * 1.5f, new Vector3(0.6f, 3f, 0.6f));
            }

            public Transform Spawn(Vector3 local)
            {
                var t = Child(points, "Spawn_" + spawns.Count, local).transform;
                spawns.Add(t);
                return t;
            }

            public Breakable Breakable(string piece, Vector3 local, float yaw)
            {
                var go = Child(visuals, "Kirilabilir_" + piece, local);
                go.layer = Layers.Enemy;
                var vis = Place($"{Dun}/{piece}.fbx", Vector3.zero, yaw, 1f, go.transform);
                foreach (var t in vis.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                var b = go.AddComponent<Breakable>();
                b.visual = vis;
                var bc = go.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.center = new Vector3(0f, 0.6f, 0f);
                bc.size = new Vector3(1f, 1.2f, 1f);
                return b;
            }

            public SpikeTrap Spikes(Vector3 local, float offset)
            {
                var tile = D("floor_tile_big_spikes", local, 0f);
                foreach (var t in tile.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                var trap = tile.AddComponent<SpikeTrap>();
                trap.spikes = Find(tile.transform, "spikes");
                trap.offset = offset;
                if (trap.spikes == null) Debug.LogWarning("[Revenant] diken objesi bulunamadı");
                return trap;
            }

            public DummyEnemy Dummy(DummyEnemy prefab, Vector3 local, float yaw)
            {
                var d = ((GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, root)).GetComponent<DummyEnemy>();
                d.transform.localPosition = local;
                d.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                dummies.Add(d);
                return d;
            }
        }

        // ================================================================ oda iskeleti

        static Room BuildArena(Kit kit, Transform parent, string id, string displayName, Biome biome, Vector3 origin, int halfX, int halfZ,
            Vector2[] spawnTiles, Vector2 portalOffset, Action<Arena> layout)
        {
            var rootGo = new GameObject("Oda_" + id);
            rootGo.transform.SetParent(parent, false);
            rootGo.transform.position = origin;
            var a = new Arena
            {
                kit = kit,
                root = rootGo.transform,
                hx = halfX * 4f + 2f,
                hz = halfZ * 4f + 2f,
                rng = new Random(id.GetHashCode())
            };
            a.visuals = Child(a.root, "Gorseller").transform;
            a.colliders = Child(a.root, "Carpistiricilar").transform;
            a.lights = Child(a.root, "Isiklar").transform;
            a.points = Child(a.root, "Noktalar").transform;
            a.exits = Child(a.root, "Cikislar").transform;
            var room = rootGo.AddComponent<Room>();
            a.room = room;
            room.displayName = displayName;
            room.biome = biome;
            bool grave = biome == Biome.Graveyard;

            // --- zemin (iç alan + kameranın gördüğü dış halka)
            var spawnSet = new HashSet<Vector2>(spawnTiles);
            for (int xi = -halfX - 2; xi <= halfX + 2; xi++)
                for (int zi = -halfZ - 2; zi <= halfZ + 2; zi++)
                {
                    var p = new Vector3(xi * 4f, 0f, zi * 4f);
                    bool inside = Mathf.Abs(xi) <= halfX && Mathf.Abs(zi) <= halfZ;
                    float yaw = a.rng.Next(4) * 90f;
                    bool spawnTile = inside && spawnSet.Contains(new Vector2(p.x, p.z));
                    if (grave)
                    {
                        if (spawnTile) a.G("floor_dirt_grave", p, 0f);
                        else a.G("floor_dirt", p, yaw);
                    }
                    else if (inside)
                    {
                        if (spawnTile) a.D("floor_tile_big_grate", p, 0f);
                        else if (biome != Biome.Throne && a.rng.NextDouble() < 0.14) a.D("floor_dirt_large", p, yaw);
                        else a.D("floor_tile_large", p, yaw);
                    }
                    else a.D(a.rng.NextDouble() < 0.3 ? "floor_dirt_large_rocky" : "floor_dirt_large", p, yaw);
                }
            var floor = new GameObject("Zemin") { layer = Layers.Floor };
            floor.transform.SetParent(a.root, false);
            floor.transform.localPosition = new Vector3(0f, -0.5f, 0f);
            floor.AddComponent<BoxCollider>().size = new Vector3(a.hx * 2f, 1f, a.hz * 2f);

            // --- çevre duvarları
            if (grave)
            {
                for (int xi = -halfX; xi <= halfX; xi++)
                {
                    float x = xi * 4f;
                    if (xi == 0) a.G("arch_gate", new Vector3(0f, 0f, a.hz + 0.25f), 0f);
                    else a.G(a.rng.NextDouble() < 0.2 ? "fence_broken" : "fence", new Vector3(x, 0f, a.hz + 0.25f), 0f);
                    a.G(a.rng.NextDouble() < 0.25 ? "fence_broken" : "fence", new Vector3(x, 0f, -a.hz - 0.25f), 0f);
                }
                for (int zi = -halfZ; zi <= halfZ; zi++)
                {
                    float z = zi * 4f;
                    a.G("fence", new Vector3(a.hx + 0.25f, 0f, z), 90f);
                    a.G(a.rng.NextDouble() < 0.25 ? "fence_broken" : "fence", new Vector3(-a.hx - 0.25f, 0f, z), 90f);
                }
                foreach (var c in new[] { new Vector3(a.hx, 0f, a.hz), new Vector3(-a.hx, 0f, a.hz), new Vector3(a.hx, 0f, -a.hz), new Vector3(-a.hx, 0f, -a.hz) })
                    a.G("fence_pillar", c + new Vector3(Mathf.Sign(c.x) * 0.25f, 0f, Mathf.Sign(c.z) * 0.25f), 0f);
            }
            else
            {
                string[] walls = { "wall", "wall", "wall_cracked", "wall", "wall_broken", "wall" };
                for (int xi = -halfX; xi <= halfX; xi++)
                {
                    float x = xi * 4f;
                    a.D(xi == 0 ? "wall_doorway" : walls[a.rng.Next(walls.Length)], new Vector3(x, 0f, a.hz + 0.5f), 0f);
                    a.D("barrier", new Vector3(x, 0f, -a.hz - 0.25f), 0f);
                }
                for (int zi = -halfZ; zi <= halfZ; zi++)
                {
                    float z = zi * 4f;
                    a.D(walls[a.rng.Next(walls.Length)], new Vector3(a.hx + 0.5f, 0f, z), 90f);
                    a.D("barrier", new Vector3(-a.hx - 0.25f, 0f, z), 90f);
                }
                a.D("pillar_decorated", new Vector3(a.hx + 0.5f, 0f, a.hz + 0.5f));
                a.D("pillar", new Vector3(-a.hx - 0.5f, 0f, a.hz + 0.5f));
                a.D("pillar", new Vector3(a.hx + 0.5f, 0f, -a.hz - 0.5f));
                a.D("barrier_column", new Vector3(-a.hx - 0.25f, 0f, -a.hz - 0.25f));

                for (int xi = -halfX; xi <= halfX; xi++)
                {
                    float x = xi * 4f;
                    if (xi == 0) continue;
                    if (Mathf.Abs(xi) % 2 == 0) a.TorchNorth(x);
                    else a.D("banner_patternA_red", new Vector3(x, 0f, a.hz + 0.5f), 180f);
                }
                for (int zi = -halfZ; zi <= halfZ; zi++)
                {
                    if (zi == 0) a.D("banner_thin_red", new Vector3(a.hx + 0.5f, 0f, 0f), -90f);
                    else if (Mathf.Abs(zi) == 1) a.TorchEast(zi * 4f);
                }
            }
            a.Box("Duvar_K", new Vector3(0f, 1.5f, a.hz + 0.5f), new Vector3(a.hx * 2f + 2f, 3f, 1f));
            a.Box("Duvar_D", new Vector3(a.hx + 0.5f, 1.5f, 0f), new Vector3(1f, 3f, a.hz * 2f + 2f));
            a.Box("Duvar_G", new Vector3(0f, 1.5f, -a.hz - 0.25f), new Vector3(a.hx * 2f + 2f, 3f, 0.5f));
            a.Box("Duvar_B", new Vector3(-a.hx - 0.25f, 1.5f, 0f), new Vector3(0.5f, 3f, a.hz * 2f + 2f));

            // --- doğma noktaları
            foreach (var t in spawnTiles)
            {
                var p = new Vector3(t.x, 0f, t.y);
                a.Spawn(p);
                a.PointLight("MezarIsigi", p + Vector3.up * 0.4f, grave ? new Color(0.4f, 1f, 0.6f) : new Color(0.5f, 0.25f, 1f), 3f, 4.5f, false);
            }

            // --- başlangıç ve çıkış
            var start = Child(a.points, "OyuncuBaslangic", new Vector3(0f, 0f, -a.hz + 3f)).transform;
            room.playerStart = start;
            if (biome != Biome.Throne)
            {
                var portals = new List<RewardPortal>();
                foreach (float side in new[] { -1f, 1f })
                {
                    var p = (GameObject)PrefabUtility.InstantiatePrefab(kit.portal, a.exits);
                    p.name = side < 0 ? "Kapi_Sol" : "Kapi_Sag";
                    p.transform.localPosition = new Vector3(side * portalOffset.x, 0f, a.hz - portalOffset.y);
                    portals.Add(p.GetComponent<RewardPortal>());
                }
                room.portals = portals.ToArray();
            }
            else room.portals = new RewardPortal[0];

            layout(a);

            room.spawnPoints = a.spawns.ToArray();
            var modifier = a.colliders.gameObject.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = 1; // Not Walkable: engel tepelerinde NavMesh adası oluşmasın
            foreach (var t in a.colliders.GetComponentsInChildren<Transform>()) t.gameObject.layer = Layers.Environment;

            var surface = rootGo.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << Layers.Floor) | (1 << Layers.Environment);
            surface.BuildNavMesh();
            string navPath = $"Assets/Scenes/NavMesh_{id}.asset";
            AssetDatabase.DeleteAsset(navPath);
            AssetDatabase.CreateAsset(surface.navMeshData, navPath);

            return room;
        }

        static void Atmosphere(Room r, Biome biome)
        {
            switch (biome)
            {
                case Biome.Graveyard:
                    r.ambientSky = new Color(0.2f, 0.25f, 0.32f);
                    r.ambientEquator = new Color(0.1f, 0.12f, 0.12f);
                    r.ambientGround = new Color(0.04f, 0.05f, 0.04f);
                    r.fogColor = new Color(0.045f, 0.065f, 0.07f);
                    r.fogDensity = 0.024f;
                    r.moonColor = new Color(0.62f, 0.75f, 1f);
                    r.moonIntensity = 0.95f;
                    break;
                case Biome.Throne:
                    r.ambientSky = new Color(0.2f, 0.11f, 0.12f);
                    r.ambientEquator = new Color(0.1f, 0.05f, 0.06f);
                    r.ambientGround = new Color(0.05f, 0.02f, 0.02f);
                    r.fogColor = new Color(0.06f, 0.02f, 0.025f);
                    r.fogDensity = 0.02f;
                    r.moonColor = new Color(0.95f, 0.45f, 0.4f);
                    r.moonIntensity = 0.4f;
                    break;
                case Biome.Tutorial:
                    r.ambientSky = new Color(0.2f, 0.19f, 0.26f);
                    r.moonIntensity = 0.6f;
                    break;
            }
        }

        // ================================================================ odalar

        static void BuildRooms(Kit kit, Transform parent, out Room tutorial, out Room[] crypts, out Room[] graves, out Room boss)
        {
            var mainGrates = new[] { new Vector2(-12f, 8f), new Vector2(12f, 8f), new Vector2(12f, 0f), new Vector2(8f, -8f), new Vector2(-8f, -8f), new Vector2(-12f, 0f) };

            // 1) Sütunlar Salonu: dört büyük engel, klasik bank atışları
            var cryptA = BuildArena(kit, parent, "Sutunlar", "Sütunlar Salonu", Biome.Crypt, new Vector3(0f, 0f, 0f), 3, 2, mainGrates, new Vector2(4f, 2.4f), a =>
            {
                a.Solid(a.D("pillar_decorated", new Vector3(-6f, 0f, 4.5f)));
                a.Solid(a.D("pillar_decorated", new Vector3(6f, 0f, 4.5f)));
                a.Solid(a.D("crates_stacked", new Vector3(-6f, 0f, -4.5f), 20f));
                a.Solid(a.D("barrel_large", new Vector3(6f, 0f, -4.5f)), true);
                a.Solid(a.D("barrel_small_stack", new Vector3(-12.6f, 0f, -8.6f), 30f));
                a.Solid(a.D("keg", new Vector3(12.6f, 0f, 4.4f), -40f));
                a.Solid(a.D("trunk_large_A", new Vector3(12.8f, 0f, -8.8f), -90f));
                a.D("sword_shield_broken", new Vector3(-9.5f, 0f, 9.4f), 180f);
                a.D("candle_triple", new Vector3(9.5f, 0f, 9.3f));
                a.PointLight("Mum", new Vector3(9.5f, 1f, 9.2f), new Color(1f, 0.65f, 0.3f), 2f, 4f, true, 0.12f);
                a.Breakable("barrel_small", new Vector3(-10.8f, 0f, -4.2f), 0f);
                a.Breakable("barrel_small", new Vector3(-10.4f, 0f, -3.1f), 40f);
                a.Breakable("box_small", new Vector3(10.6f, 0f, -1.8f), 15f);
                a.Breakable("box_small", new Vector3(2.5f, 0f, -8.6f), 0f);
                OutsideCrypt(a);
            });
            Atmosphere(cryptA, Biome.Crypt);

            // 2) Çapraz Koridorlar: ortada 45° bariyerlerden elmas, açılı sekmeler
            var cryptB = BuildArena(kit, parent, "Capraz", "Çapraz Koridorlar", Biome.Crypt, new Vector3(150f, 0f, 0f), 3, 2,
                new[] { new Vector2(-12f, 8f), new Vector2(12f, 8f), new Vector2(12f, 0f), new Vector2(12f, -8f), new Vector2(-12f, -8f), new Vector2(-12f, 0f) },
                new Vector2(4f, 2.4f), a =>
                {
                    const float r = 2.6f;
                    foreach (var (pos, yaw) in new[] { (new Vector3(r, 0f, r), 45f), (new Vector3(-r, 0f, r), 135f), (new Vector3(-r, 0f, -r), 45f), (new Vector3(r, 0f, -r), 135f) })
                    {
                        a.D("barrier", pos, yaw);
                        a.Box("Capraz", pos + Vector3.up * 1.5f, new Vector3(4f, 3f, 0.5f), yaw);
                    }
                    foreach (var v in new[] { new Vector3(0f, 0f, 5.2f), new Vector3(0f, 0f, -5.2f), new Vector3(5.2f, 0f, 0f), new Vector3(-5.2f, 0f, 0f) })
                        a.Solid(a.D("barrier_column", v));
                    a.D("floor_tile_small_decorated", new Vector3(0f, 0.02f, 0f));
                    a.Solid(a.D("chest_gold", new Vector3(0f, 0f, 0f), 180f));
                    a.PointLight("Hazine", new Vector3(0f, 1.6f, 0f), new Color(1f, 0.8f, 0.4f), 2.5f, 5f, false);
                    a.Solid(a.D("pillar", new Vector3(-9f, 0f, 4f)));
                    a.Solid(a.D("pillar", new Vector3(9f, 0f, -4f)));
                    a.Breakable("box_small", new Vector3(-10.5f, 0f, -3.5f), 10f);
                    a.Breakable("box_small", new Vector3(-9.6f, 0f, -4.4f), 50f);
                    a.Breakable("barrel_small", new Vector3(10.5f, 0f, 3.5f), 0f);
                    a.Breakable("barrel_small", new Vector3(9.5f, 0f, 4.4f), 0f);
                    OutsideCrypt(a);
                });
            Atmosphere(cryptB, Biome.Crypt);

            // 3) Diken Salonu: dört diken tuzağı, düşmanları üstüne çek
            var cryptC = BuildArena(kit, parent, "Diken", "Diken Salonu", Biome.Crypt, new Vector3(300f, 0f, 0f), 3, 2,
                new[] { new Vector2(-12f, 8f), new Vector2(12f, 8f), new Vector2(12f, -4f), new Vector2(8f, -8f), new Vector2(-8f, -8f), new Vector2(-12f, 0f) },
                new Vector2(4f, 2.4f), a =>
                {
                    int i = 0;
                    foreach (var p in new[] { new Vector3(-4f, 0f, -4f), new Vector3(4f, 0f, -4f), new Vector3(-4f, 0f, 4f), new Vector3(4f, 0f, 4f) })
                        a.Spikes(p, 0.7f * i++);
                    a.Solid(a.D("column", new Vector3(0f, 0f, 0f)));
                    a.Solid(a.D("pillar", new Vector3(-10f, 0f, 4f)));
                    a.Solid(a.D("pillar", new Vector3(10f, 0f, 4f)));
                    a.Solid(a.D("crates_stacked", new Vector3(9.5f, 0f, -2.5f), -15f));
                    a.D("rubble_half", new Vector3(-8f, 0f, 9f), 0f);
                    a.Breakable("barrel_small", new Vector3(-8f, 0f, -3.5f), 0f);
                    a.Breakable("barrel_small", new Vector3(8f, 0f, 3.5f), 0f);
                    a.Breakable("box_small", new Vector3(0f, 0f, 3.5f), 20f);
                    OutsideCrypt(a);
                });
            Atmosphere(cryptC, Biome.Crypt);

            // 4) Mezar Sıraları: mezar taşı sıraları, ortada koridor
            var graveA = BuildArena(kit, parent, "MezarSiralari", "Mezar Sıraları", Biome.Graveyard, new Vector3(0f, 0f, 150f), 3, 2,
                new[] { new Vector2(-12f, 4f), new Vector2(12f, 4f), new Vector2(12f, -4f), new Vector2(-12f, -4f), new Vector2(-8f, 8f), new Vector2(8f, 8f) },
                new Vector2(4f, 2.4f), a =>
                {
                    string[] graves = { "grave_A", "grave_B", "gravestone", "grave_A_destroyed" };
                    int g = 0;
                    foreach (float x in new[] { -8f, -4.5f, 4.5f, 8f })
                        foreach (float z in new[] { -2.5f, 3f })
                            a.Solid(a.G(graves[g++ % graves.Length], new Vector3(x, 0f, z), 180f));
                    a.Solid(a.G("tree_dead_medium", new Vector3(-12f, 0f, -7.5f), 40f), true, 0.3f);
                    a.Solid(a.G("tree_dead_large", new Vector3(12f, 0f, 7.6f), -20f), true, 0.6f);
                    a.Lantern(new Vector3(-12.6f, 0f, 8.8f), 135f);
                    a.Lantern(new Vector3(12.6f, 0f, -8.8f), -45f);
                    a.Lantern(new Vector3(-12.6f, 0f, -8.8f), 45f);
                    a.G("pumpkin_orange_jackolantern", new Vector3(-2.6f, 0f, -8.8f), 20f);
                    a.G("pumpkin_orange_jackolantern", new Vector3(2.4f, 0f, 9f), 200f);
                    a.PointLight("Balkabagi", new Vector3(-2.6f, 0.8f, -8.8f), new Color(1f, 0.55f, 0.15f), 2f, 4f, true);
                    a.PointLight("Balkabagi", new Vector3(2.4f, 0.8f, 9f), new Color(1f, 0.55f, 0.15f), 2f, 4f, true);
                    a.G("skull", new Vector3(1.5f, 0f, -3f), 30f);
                    a.G("bone_A", new Vector3(-1.2f, 0f, 1.5f), 70f);
                    a.G("ribcage", new Vector3(6f, 0f, 0.3f), 10f);
                    OutsideGrave(a);
                });
            Atmosphere(graveA, Biome.Graveyard);

            // 5) Kripta Avlusu: ortada dev kripta, tabutlar, mumlu sunaklar
            var graveB = BuildArena(kit, parent, "Kripta", "Kripta Avlusu", Biome.Graveyard, new Vector3(150f, 0f, 150f), 3, 2,
                new[] { new Vector2(-12f, 8f), new Vector2(12f, 8f), new Vector2(-12f, -4f), new Vector2(12f, -4f), new Vector2(-8f, -8f), new Vector2(8f, -8f) },
                new Vector2(7.5f, 2.4f), a =>
                {
                    var crypt = a.G("crypt", new Vector3(0f, 0f, 5.2f), 180f);
                    a.Box("Kripta", new Vector3(0f, 1.5f, 5.2f), new Vector3(6f, 3f, 8f));
                    _ = crypt;
                    a.Solid(a.G("coffin", new Vector3(-7f, 0f, -1.5f), 90f));
                    a.Solid(a.G("coffin_decorated", new Vector3(7f, 0f, -1.5f), 90f));
                    a.Solid(a.G("shrine_candles", new Vector3(-11.5f, 0f, 3f), 90f));
                    a.Solid(a.G("shrine_candles", new Vector3(11.5f, 0f, 3f), -90f));
                    a.PointLight("Sunak", new Vector3(-11.5f, 1.6f, 3f), new Color(1f, 0.7f, 0.35f), 2.5f, 5f, true, 0.12f);
                    a.PointLight("Sunak", new Vector3(11.5f, 1.6f, 3f), new Color(1f, 0.7f, 0.35f), 2.5f, 5f, true, 0.12f);
                    a.Solid(a.G("gravestone", new Vector3(-3.5f, 0f, -5f), 170f));
                    a.Solid(a.G("gravestone", new Vector3(3.5f, 0f, -5f), 190f));
                    a.Lantern(new Vector3(-4.2f, 0f, 1.5f), 180f);
                    a.Lantern(new Vector3(4.2f, 0f, 1.5f), 180f);
                    a.G("pumpkin_yellow_jackolantern", new Vector3(-12.5f, 0f, -8.6f), 30f);
                    a.PointLight("Balkabagi", new Vector3(-12.5f, 0.8f, -8.6f), new Color(1f, 0.7f, 0.2f), 2f, 4f, true);
                    a.G("plaque_candles", new Vector3(0f, 0f, -8.6f));
                    a.PointLight("Plaket", new Vector3(0f, 1.2f, -8.6f), new Color(1f, 0.7f, 0.35f), 2f, 4f, true, 0.1f);
                    OutsideGrave(a);
                });
            Atmosphere(graveB, Biome.Graveyard);

            // 6) Lordun Tahtı: boss arenası
            boss = BuildArena(kit, parent, "Taht", "Lordun Tahtı", Biome.Throne, new Vector3(300f, 0f, 150f), 3, 3,
                new[] { new Vector2(-12f, 8f), new Vector2(12f, 8f), new Vector2(-12f, -8f), new Vector2(12f, -8f), new Vector2(-12f, 0f), new Vector2(12f, 0f) },
                Vector2.zero, a =>
                {
                    foreach (var p in new[] { new Vector3(-8f, 0f, 6f), new Vector3(8f, 0f, 6f), new Vector3(-8f, 0f, -6f), new Vector3(8f, 0f, -6f) })
                        a.Solid(a.D("pillar_decorated", p));
                    a.Solid(a.D("chair", new Vector3(0f, 0f, 12.2f), 180f, 3f));
                    a.PointLight("TahtIsigi", new Vector3(0f, 3f, 11f), new Color(1f, 0.25f, 0.15f), 6f, 12f, true);
                    foreach (float x in new[] { -4f, 4f })
                    {
                        a.D("candle_triple", new Vector3(x, 0f, 12f), 0f, 1.6f);
                        a.PointLight("TahtMumu", new Vector3(x, 1.5f, 12f), new Color(1f, 0.6f, 0.3f), 3f, 5f, true, 0.18f);
                    }
                    a.room.bossSpawn = Child(a.points, "BossBaslangic", new Vector3(0f, 0f, 6f)).transform;
                    OutsideCrypt(a);
                });
            Atmosphere(boss, Biome.Throne);

            // 7) Eğitim Mahzeni
            tutorial = BuildArena(kit, parent, "Egitim", "Eğitim Mahzeni", Biome.Tutorial, new Vector3(-150f, 0f, 0f), 2, 2,
                new Vector2[0], new Vector2(4f, 2.4f), a =>
                {
                    a.Dummy(kit.dummy, new Vector3(-5f, 0f, 3f), 160f);
                    a.Dummy(kit.dummy, new Vector3(0f, 0f, 4.5f), 180f);
                    a.Dummy(kit.dummy, new Vector3(5f, 0f, 3f), 200f);
                    a.shieldDummy = a.Dummy(kit.shieldDummy, new Vector3(5.5f, 0f, -2.5f), -129f);
                    a.Solid(a.D("pillar", new Vector3(-6f, 0f, -3f)));
                    a.Breakable("barrel_small", new Vector3(-8f, 0f, 1f), 0f);
                    a.Breakable("box_small", new Vector3(-8.2f, 0f, 2.2f), 20f);
                    OutsideCrypt(a);
                });
            Atmosphere(tutorial, Biome.Tutorial);

            crypts = new[] { cryptA, cryptB, cryptC };
            graves = new[] { graveA, graveB };
        }

        static void OutsideCrypt(Arena a)
        {
            a.D("rubble_large", new Vector3(-a.hx - 4f, 0f, -2f), 90f);
            a.D("box_stacked", new Vector3(-a.hx - 4.5f, 0f, 5f), 15f);
            a.D("barrel_large", new Vector3(-a.hx - 3f, 0f, -a.hz + 1f));
            a.D("column", new Vector3(-a.hx - 2.5f, 0f, 2.5f));
            a.D("crates_stacked", new Vector3(-6f, 0f, -a.hz - 4f), -10f);
            a.D("rubble_half", new Vector3(6f, 0f, -a.hz - 4.5f));
            a.D("column", new Vector3(1.5f, 0f, -a.hz - 3.5f));
            a.D("candle_lit", new Vector3(-3f, 0f, -a.hz - 2.2f));
            a.PointLight("DisIsik", new Vector3(-3f, 1f, -a.hz - 2.2f), new Color(1f, 0.6f, 0.25f), 2.5f, 6f, true, 0.12f);
            a.PointLight("DisIsik", new Vector3(-a.hx - 2.5f, 1.6f, 2.5f), new Color(1f, 0.6f, 0.25f), 2.5f, 6f, true);
        }

        static void OutsideGrave(Arena a)
        {
            a.G("tree_pine_orange_large", new Vector3(-a.hx - 5f, 0f, -3f), 20f);
            a.G("tree_pine_orange_medium", new Vector3(-a.hx - 4f, 0f, 6f), 60f);
            a.G("tree_dead_large", new Vector3(-a.hx - 4f, 0f, -a.hz - 3f), 120f);
            a.G("tree_pine_orange_large", new Vector3(5f, 0f, -a.hz - 5f), 200f);
            a.G("tree_dead_large_decorated", new Vector3(-7f, 0f, -a.hz - 4f), 80f);
            a.G("gravestone", new Vector3(-a.hx - 2.5f, 0f, 1f), 100f);
            a.G("grave_A", new Vector3(-a.hx - 3f, 0f, -6f), 90f);
            a.G("gravemarker_A", new Vector3(1f, 0f, -a.hz - 2.5f), 10f);
            a.G("crypt", new Vector3(0f, 0f, a.hz + 7f), 180f);
            a.G("tree_dead_large", new Vector3(a.hx + 4f, 0f, a.hz + 3f), -30f);
            a.PointLight("DisFener", new Vector3(-a.hx - 3f, 1.2f, -2f), new Color(0.5f, 1f, 0.7f), 2f, 6f, true);
        }
    }
}
