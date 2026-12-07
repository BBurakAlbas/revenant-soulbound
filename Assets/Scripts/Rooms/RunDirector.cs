using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Revenant
{
    public enum RoomType { Combat, Elite, Boss, Tutorial }

    public struct RoomPlan
    {
        public Room room;
        public RoomType type;
        public RewardType reward;
        public int depth;
    }

    /// <summary>
    /// Roguelite koşu akışı: 8 oda (4 Kemik Mahzeni, 3 Lanetli Mezarlık, 1 Mezar Lordu).
    /// Her oda dalgalarla temizlenir, ödül verilir, oyuncu iki kapıdan birini seçerek bir sonraki ödülü belirler.
    /// </summary>
    public class RunDirector : MonoBehaviour
    {
        public static RunDirector I { get; private set; }

        [Header("Odalar")]
        public Room tutorialRoom;
        public Room[] cryptRooms;
        public Room[] graveRooms;
        public Room bossRoom;

        [Header("Referanslar")]
        public Light moon;
        public ScreenFader fader;
        public BoonSelectUI boonSelect;
        public TutorialDirector tutorial;

        [Header("Ayarlar")]
        public int totalRooms = 8;
        public int[] eliteDepths = { 4, 7 };

        public Room CurrentRoom { get; private set; }
        public RoomPlan Current { get; private set; }
        public int Depth => Current.depth;
        public int RoomsCleared { get; private set; }

        readonly List<Enemy> encounter = new List<Enemy>();
        Room lastRoom;
        bool entering;

        GameManager GM => GameManager.I;

        void Awake() => I = this;

        IEnumerator Start()
        {
            yield return null;
            if (GameSession.Mode == GameMode.Tutorial)
            {
                var plan = new RoomPlan { room = tutorialRoom, type = RoomType.Tutorial, reward = RewardType.Exit, depth = 0 };
                yield return EnterRoom(plan, true);
                yield break;
            }

            if (MetaUpgrades.HasAncestorsGift && BoonSystem.I != null)
            {
                var gift = BoonSystem.I.RollOffers(1, 0);
                if (gift.Count > 0)
                {
                    BoonSystem.I.Add(gift[0]);
                    GM.hud.Popup(GM.player.transform.position + Vector3.up * 3f, "ATALARIN ARMAĞANI: " + gift[0].displayName, gift[0].color, 26, 2.5f);
                }
            }
            yield return EnterRoom(PlanFor(1, RewardType.Boon), true);
        }

        // ---------------------------------------------------------------- plan

        RoomPlan PlanFor(int depth, RewardType reward)
        {
            Room room;
            if (depth >= totalRooms) room = bossRoom;
            else if (depth <= 4) room = Pick(cryptRooms);
            else room = Pick(graveRooms);

            var type = depth >= totalRooms ? RoomType.Boss
                : System.Array.IndexOf(eliteDepths, depth) >= 0 ? RoomType.Elite
                : RoomType.Combat;
            return new RoomPlan { room = room, type = type, reward = reward, depth = depth };
        }

        Room Pick(Room[] rooms)
        {
            var options = new List<Room>(rooms);
            if (options.Count > 1) options.Remove(lastRoom);
            return options[Random.Range(0, options.Count)];
        }

        public static string BiomeName(Biome b) => b switch
        {
            Biome.Crypt => "KEMİK MAHZENİ",
            Biome.Graveyard => "LANETLİ MEZARLIK",
            Biome.Throne => "LORDUN TAHTI",
            _ => "EĞİTİM MAHZENİ"
        };

        // ---------------------------------------------------------------- oda akışı

        IEnumerator EnterRoom(RoomPlan plan, bool first)
        {
            entering = true;
            GM.Transitioning = true;
            if (!first) yield return fader.FadeOut(0.45f);
            else fader.SetBlack();

            if (CurrentRoom != null) CurrentRoom.CloseExits();
            lastRoom = plan.room;
            CurrentRoom = plan.room;
            Current = plan;
            encounter.Clear();
            ClearLeftovers();

            var room = plan.room;
            room.ResetRoom();
            room.ApplyAtmosphere(moon, Camera.main);
            GM.player.PlaceAt(room.playerStart.position, room.playerStart.rotation);
            if (CameraRig.I != null) CameraRig.I.Snap();
            PlayMusicFor(room.biome, plan.type);

            string sub = plan.type switch
            {
                RoomType.Tutorial => "Silahını tanı",
                RoomType.Boss => "Son oda",
                RoomType.Elite => $"Oda {plan.depth} / {totalRooms}  ·  ELİT",
                _ => $"Oda {plan.depth} / {totalRooms}"
            };
            GM.hud.SetRoom(BiomeName(room.biome), plan.type == RoomType.Tutorial ? room.displayName : $"{room.displayName}  ·  {sub}");

            yield return fader.FadeIn(0.6f);
            GM.Transitioning = false;
            entering = false;
            GM.hud.Banner(room.displayName.ToUpperInvariant(), $"{BiomeName(room.biome)}  ·  {sub}", 2.2f);

            if (plan.type == RoomType.Tutorial)
            {
                if (tutorial != null) tutorial.Begin(room);
                yield break;
            }

            yield return new WaitForSeconds(1.4f);
            yield return RunEncounter(plan);
            if (GM.player.IsDead) yield break;

            if (plan.type == RoomType.Boss)
            {
                GM.Victory();
                yield break;
            }

            RoomsCleared++;
            GM.AddDust(5, null);
            GM.hud.Banner("ODA TEMİZLENDİ", RewardPortal.DescriptionFor(plan.reward), 1.8f);
            yield return new WaitForSeconds(0.8f);
            yield return GrantReward(plan);
            OpenExits(plan.depth + 1);
        }

        void ClearLeftovers()
        {
            foreach (var w in new List<SoulWisp>(SoulWisp.All)) if (w != null) Destroy(w.gameObject);
            foreach (var orb in FindObjectsByType<MageOrb>(FindObjectsSortMode.None)) Destroy(orb.gameObject);
        }

        void PlayMusicFor(Biome biome, RoomType type)
        {
            var refs = GameRefs.I;
            if (refs == null || AudioManager.I == null) return;
            AudioClip clip = type == RoomType.Boss ? refs.bossMusic
                : biome == Biome.Graveyard ? refs.graveMusic
                : biome == Biome.Tutorial ? refs.tutorialMusic
                : refs.cryptMusic;
            AudioManager.I.PlayMusic(clip, 2f);
        }

        // ---------------------------------------------------------------- karşılaşma

        public void Register(Enemy e)
        {
            if (!encounter.Contains(e)) encounter.Add(e);
        }

        public void OnEnemyKilled(Enemy e)
        {
            GM.hud.SetEnemies(AliveInEncounter());
        }

        int AliveInEncounter()
        {
            int n = 0;
            foreach (var e in encounter) if (e != null && e.IsAlive) n++;
            return n;
        }

        struct Spawn
        {
            public EnemyKind kind;
            public int cost;
            public int minDepth;
            public float weight;
        }

        static readonly Spawn[] CryptPool =
        {
            new Spawn { kind = EnemyKind.Minion, cost = 1, minDepth = 1, weight = 5f },
            new Spawn { kind = EnemyKind.Warrior, cost = 3, minDepth = 2, weight = 2f },
            new Spawn { kind = EnemyKind.Bomber, cost = 2, minDepth = 2, weight = 1.5f },
            new Spawn { kind = EnemyKind.Mage, cost = 3, minDepth = 3, weight = 1.6f },
        };

        static readonly Spawn[] GravePool =
        {
            new Spawn { kind = EnemyKind.Minion, cost = 1, minDepth = 1, weight = 4f },
            new Spawn { kind = EnemyKind.Rogue, cost = 2, minDepth = 1, weight = 2.5f },
            new Spawn { kind = EnemyKind.Warrior, cost = 3, minDepth = 1, weight = 1.6f },
            new Spawn { kind = EnemyKind.Mage, cost = 3, minDepth = 1, weight = 1.6f },
            new Spawn { kind = EnemyKind.Bomber, cost = 2, minDepth = 1, weight = 1.6f },
        };

        List<List<EnemyKind>> BuildWaves(RoomPlan plan)
        {
            var pool = plan.room.biome == Biome.Graveyard ? GravePool : CryptPool;
            float budget = 5f + plan.depth * 2.4f;
            if (plan.type == RoomType.Elite) budget *= 1.3f;
            int waveCount = plan.depth >= 5 ? 3 : 2;

            var waves = new List<List<EnemyKind>>();
            for (int w = 0; w < waveCount; w++)
            {
                var wave = new List<EnemyKind>();
                float waveBudget = budget * (w == waveCount - 1 ? 0.45f : 0.55f / (waveCount - 1));
                while (waveBudget >= 1f)
                {
                    float total = 0f;
                    foreach (var s in pool) if (s.minDepth <= plan.depth && s.cost <= waveBudget) total += s.weight;
                    if (total <= 0f) break;
                    float r = Random.value * total;
                    foreach (var s in pool)
                    {
                        if (s.minDepth > plan.depth || s.cost > waveBudget) continue;
                        r -= s.weight;
                        if (r > 0f) continue;
                        wave.Add(s.kind);
                        waveBudget -= s.cost;
                        break;
                    }
                }
                if (wave.Count == 0) wave.Add(EnemyKind.Minion);
                waves.Add(wave);
            }
            return waves;
        }

        IEnumerator RunEncounter(RoomPlan plan)
        {
            var room = plan.room;
            room.SetTrapsArmed(true);

            if (plan.type == RoomType.Boss)
            {
                var boss = GM.SpawnEnemy(EnemyKind.Boss, room.bossSpawn != null ? room.bossSpawn.position : room.transform.position);
                yield return new WaitForSeconds(4f);
                for (int i = 0; i < 3; i++)
                {
                    GM.SpawnEnemy(EnemyKind.Minion, room.SpawnPointAwayFrom(GM.player.transform.position, 6f));
                    yield return new WaitForSeconds(0.5f);
                }
                GM.hud.SetEnemies(AliveInEncounter());
                while (boss != null && boss.IsAlive && !GM.player.IsDead) yield return null;
                // Lord düşünce çağırdığı iskeletler de toprağa döner.
                foreach (var e in new List<Enemy>(encounter))
                    if (e != null && e.IsAlive) e.OnBladeHit(new BladeHit { damage = 999, source = HitSource.Explosion, unblockable = true, point = e.transform.position + Vector3.up });
                room.SetTrapsArmed(false);
                yield break;
            }

            var waves = BuildWaves(plan);
            for (int w = 0; w < waves.Count; w++)
            {
                var wave = waves[w];
                int elites = plan.type == RoomType.Elite ? (w == waves.Count - 1 ? 2 : 1) : 0;
                for (int i = 0; i < wave.Count; i++)
                {
                    if (GM.player.IsDead) yield break;
                    Vector3 p = room.SpawnPointAwayFrom(GM.player.transform.position, 7f);
                    p += new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
                    if (UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 2f, UnityEngine.AI.NavMesh.AllAreas)) p = hit.position;
                    GM.SpawnEnemy(wave[i], p, i < elites);
                    GM.hud.SetEnemies(AliveInEncounter());
                    yield return new WaitForSeconds(Random.Range(0.35f, 0.7f));
                }
                int threshold = w == waves.Count - 1 ? 0 : 2;
                while (AliveInEncounter() > threshold && !GM.player.IsDead) yield return null;
                if (w < waves.Count - 1) yield return new WaitForSeconds(0.6f);
            }
            room.SetTrapsArmed(false);
            GM.hud.SetEnemies(0);
        }

        // ---------------------------------------------------------------- ödül ve kapılar

        IEnumerator GrantReward(RoomPlan plan)
        {
            var player = GM.player;
            Vector3 at = player.transform.position + Vector3.up * 3f;
            switch (plan.reward)
            {
                case RewardType.Boon:
                    var offers = BoonSystem.I.RollOffers(3, plan.type == RoomType.Elite ? 2 : 0);
                    if (offers.Count == 0) break;
                    bool done = false;
                    boonSelect.Show(offers, b =>
                    {
                        done = true;
                        BoonSystem.I.Add(b);
                    });
                    while (!done) yield return null;
                    break;
                case RewardType.Heal:
                    float heal = player.MaxHealth * 0.4f;
                    player.Heal(heal);
                    GM.hud.Popup(at, $"+{Mathf.RoundToInt(heal)} CAN", new Color(0.45f, 1f, 0.45f), 34);
                    FX.Glow(player.transform.position + Vector3.up, new Color(0.45f, 1f, 0.45f), 40, 4f, 0.5f, 0.8f, 0.6f);
                    if (GameRefs.I != null) Sfx.Play(GameRefs.I.soulClips, 0.8f, 0.8f);
                    break;
                case RewardType.Dust:
                    int dust = 20 + plan.depth * 4 + (plan.type == RoomType.Elite ? 15 : 0);
                    GM.AddDust(dust, at);
                    FX.Glow(player.transform.position + Vector3.up, new Color(1f, 0.85f, 0.5f), 40, 4f, 0.4f, 0.8f, 0.6f);
                    if (GameRefs.I != null) Sfx.Play(GameRefs.I.coinClips, 0.9f);
                    break;
            }
            // Elit oda her zaman ek bir lütuf verir.
            if (plan.type == RoomType.Elite && plan.reward != RewardType.Boon)
            {
                var offers = BoonSystem.I.RollOffers(3, 2);
                if (offers.Count > 0)
                {
                    bool done = false;
                    boonSelect.Show(offers, b => { done = true; BoonSystem.I.Add(b); });
                    while (!done) yield return null;
                }
            }
            yield return new WaitForSeconds(0.4f);
        }

        void OpenExits(int nextDepth)
        {
            var portals = CurrentRoom.portals;
            if (nextDepth >= totalRooms)
            {
                portals[0].Open(RewardType.Boss, false);
                GM.hud.Banner("LORDUN KAPISI AÇILDI", "Hazır olduğunda gir", 2f);
                return;
            }
            bool elite = System.Array.IndexOf(eliteDepths, nextDepth) >= 0;
            var a = RollReward(RewardType.Exit);
            var b = RollReward(a);
            portals[0].Open(a, elite);
            if (portals.Length > 1) portals[1].Open(b, elite);
            GM.hud.Banner("KAPILAR AÇILDI", "Bir sonraki ödülünü seç", 1.8f);
        }

        RewardType RollReward(RewardType exclude)
        {
            var player = GM.player;
            float healWeight = player.Health < player.MaxHealth * 0.45f ? 3f : 1.2f;
            var options = new List<(RewardType type, float w)>
            {
                (RewardType.Boon, 3f), (RewardType.Heal, healWeight), (RewardType.Dust, 1.4f)
            };
            options.RemoveAll(o => o.type == exclude);
            float total = 0f;
            foreach (var o in options) total += o.w;
            float r = Random.value * total;
            foreach (var o in options)
            {
                r -= o.w;
                if (r <= 0f) return o.type;
            }
            return options[0].type;
        }

        public void OnPortalEntered(RewardPortal portal)
        {
            if (entering) return;
            if (portal.Reward == RewardType.Exit)
            {
                SaveData.TutorialDone = true;
                entering = true;
                StartCoroutine(ExitTutorial());
                return;
            }
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.portalClips, 0.8f, 0.8f);
            StartCoroutine(EnterRoom(PlanFor(Depth + 1, portal.Reward), false));
        }

        IEnumerator ExitTutorial()
        {
            GM.Transitioning = true;
            yield return fader.FadeOut(0.6f);
            GameSession.StartRun();
        }
    }
}
