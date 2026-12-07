using System.Collections.Generic;
using UnityEngine;

namespace Revenant
{
    /// <summary>
    /// Lütufların oyun olaylarına bağlanan etkileri. Kılıç, düşman ve oyuncu ilgili anda buraya haber verir.
    /// </summary>
    public static class BoonEffects
    {
        static readonly Color FireColor = new Color(1f, 0.45f, 0.1f);
        static readonly Color LightningColor = new Color(0.6f, 0.85f, 1f);
        static readonly List<Enemy> temp = new List<Enemy>();

        static BoonSystem Boons => BoonSystem.I;

        /// <summary>Kılıç (atış, dönüş veya fırtına) bir düşmana hasar verdiğinde.</summary>
        public static void OnBladeDamage(Enemy enemy, BladeHit hit, bool killed)
        {
            var player = GameManager.I != null ? GameManager.I.player : null;
            if (player != null) player.AddWrath(killed ? 9f : 4f + hit.damage);
            if (Boons == null) return;

            if (!killed)
            {
                int ember = Boons.Stacks(BoonId.EmberEdge);
                if (ember > 0 && (hit.charge >= 2 || ember >= 2))
                    enemy.ApplyBurn(3f, ember);
                if (hit.IsRecall && Boons.Has(BoonId.FrostChain))
                    enemy.ApplySlow(2f + Boons.Stacks(BoonId.FrostChain), 0.45f);
            }

            int storm = Boons.Stacks(BoonId.StormSteel);
            if (storm > 0) ChainLightning(enemy.transform.position + Vector3.up, enemy, 1 + storm, 1);

            if (killed)
            {
                int blood = Boons.Stacks(BoonId.BloodPact);
                if (blood > 0 && player != null)
                {
                    player.Heal(2f * blood);
                    FX.Glow(enemy.transform.position + Vector3.up, new Color(1f, 0.15f, 0.2f), 6, 2f, 0.3f, 0.4f);
                }
            }
        }

        public static void ChainLightning(Vector3 from, Enemy origin, int targets, int damage)
        {
            var temp = new List<Enemy>();
            foreach (var e in Enemy.Active)
            {
                if (e == origin || !e.IsAlive) continue;
                if ((e.transform.position - from).sqrMagnitude < 36f) temp.Add(e);
            }
            temp.Sort((a, b) => (a.transform.position - from).sqrMagnitude.CompareTo((b.transform.position - from).sqrMagnitude));
            for (int i = 0; i < temp.Count && i < targets; i++)
            {
                var e = temp[i];
                Vector3 to = e.transform.position + Vector3.up;
                FX.Lightning(from, to, LightningColor);
                e.OnBladeHit(new BladeHit
                {
                    damage = damage,
                    direction = (to - from).normalized,
                    point = to,
                    source = HitSource.Lightning,
                    unblockable = true
                });
            }
            if (temp.Count > 0 && GameRefs.I != null) Sfx.Play(GameRefs.I.lightningClips, 0.35f, 1.5f);
        }

        /// <summary>Kılıç duvardan sektiğinde.</summary>
        public static void OnBounce(Vector3 point, int charge)
        {
            if (Boons == null) return;
            int shards = Boons.Stacks(BoonId.SoulShard);
            if (shards <= 0) return;
            temp.Clear();
            foreach (var e in Enemy.Active)
                if (e.IsAlive && (e.transform.position - point).sqrMagnitude < 144f) temp.Add(e);
            temp.Sort((a, b) => (a.transform.position - point).sqrMagnitude.CompareTo((b.transform.position - point).sqrMagnitude));
            for (int i = 0; i < shards && temp.Count > 0; i++)
                SoulShard.Launch(point, temp[i % temp.Count], 1 + charge / 2);
        }

        /// <summary>Kılıç ele döndüğünde (şarjı sıfırlanmadan önceki değerle).</summary>
        public static void OnCatch(Vector3 at, int charge)
        {
            if (Boons == null || charge <= 0) return;
            int nova = Boons.Stacks(BoonId.HomecomingNova);
            if (nova <= 0) return;
            float radius = 3f + 0.5f * nova;
            int damage = charge + nova - 1;
            Area(at, radius, damage, HitSource.Nova, 0f);
            FX.Ring(at, new Color(0.4f, 0.95f, 1f), radius, 0.3f);
            FX.Glow(at + Vector3.up, new Color(0.4f, 0.95f, 1f), 20, 6f, 0.4f, 0.35f);
            CameraRig.Shake(0.25f);
        }

        /// <summary>Atılma sırasında her kare çağrılır; Gölge Adımı yolundaki düşmanlara vurur.</summary>
        public static void OnDashTick(Vector3 at, HashSet<Enemy> alreadyHit)
        {
            if (Boons == null) return;
            int step = Boons.Stacks(BoonId.ShadowStep);
            if (step <= 0) return;
            foreach (var e in new List<Enemy>(Enemy.Active))
            {
                if (!e.IsAlive || alreadyHit.Contains(e)) continue;
                Vector3 d = e.transform.position - at;
                d.y = 0f;
                if (d.sqrMagnitude > 1.6f * 1.6f) continue;
                alreadyHit.Add(e);
                e.OnBladeHit(new BladeHit { damage = 2 * step, direction = d.normalized, point = e.transform.position + Vector3.up, source = HitSource.Dash, unblockable = true });
                e.Stun(0.6f);
                FX.Glow(e.transform.position + Vector3.up, new Color(0.35f, 0.3f, 0.6f), 8, 3f, 0.35f, 0.35f);
            }
        }

        public static void OnMultiKill(int kills)
        {
            if (Boons == null || kills < 3 || !Boons.Has(BoonId.DeathDance)) return;
            var player = GameManager.I != null ? GameManager.I.player : null;
            if (player == null) return;
            player.RefillDashes();
            player.AddWrath(25f, true);
            HUD.I?.Popup(player.transform.position + Vector3.up * 3f, "ÖLÜM DANSI", new Color(1f, 0.4f, 0.5f), 30);
        }

        /// <summary>Alan hasarı (patlama, şok dalgası, nova).</summary>
        public static int Area(Vector3 center, float radius, int damage, HitSource source, float stun)
        {
            int kills = 0;
            foreach (var e in new List<Enemy>(Enemy.Active))
            {
                if (!e.IsAlive) continue;
                Vector3 d = e.transform.position - center;
                d.y = 0f;
                if (d.magnitude > radius) continue;
                var result = e.OnBladeHit(new BladeHit
                {
                    damage = damage,
                    direction = d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward,
                    point = e.transform.position + Vector3.up,
                    source = source,
                    unblockable = true
                });
                if (result == BladeHitResult.Killed) kills++;
                else if (stun > 0f) e.Stun(stun);
            }
            return kills;
        }
    }
}
