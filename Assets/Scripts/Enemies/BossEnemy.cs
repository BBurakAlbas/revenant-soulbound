using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace Revenant
{
    /// <summary>
    /// Mezar Lordu. Faz 1: uyarı halkalı yere vuruş, iskelet çağırma.
    /// Faz 2 (yarı can): öfke, daha hızlı saldırı ve kemik yağmuru.
    /// </summary>
    public class BossEnemy : Enemy
    {
        [Header("Mezar Lordu")]
        public float slamRadius = 3.8f;
        public float slamDamage = 25f;
        public float slamWindup = 1f;
        public float summonInterval = 12f;
        public int summonCount = 3;
        public float boneRainInterval = 7f;
        public int boneRainCount = 5;
        public float boneRainDamage = 15f;
        public string animSlam = "2H_Melee_Attack_Chop";
        public string animSummon = "Spellcast_Summon";
        public string animTaunt = "Taunt";

        static readonly Color SlamColor = new Color(1f, 0.25f, 0.1f);

        float nextSummon, nextRain;
        bool enraged;

        protected override void OnSpawned()
        {
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.roarClips, 1f, 0.7f);
            CameraRig.Shake(0.7f);
            HUD.I?.ShowBoss(this);
            nextSummon = Time.time + 8f;
            nextAttackTime = Time.time + 1.5f;
            actionRoutine = StartCoroutine(Taunt());
        }

        IEnumerator Taunt()
        {
            busy = true;
            agent.isStopped = true;
            Play(animTaunt, 0.1f, true);
            yield return new WaitForSeconds(Mathf.Min(ClipLength(animTaunt, 1.5f), 2f));
            busy = false;
        }

        protected override void Think(float dist)
        {
            if (enraged && Time.time >= nextRain)
            {
                actionRoutine = StartCoroutine(BoneRain());
                return;
            }
            if (Time.time >= nextSummon && GameManager.I != null && GameManager.I.AliveMinions < 6)
            {
                actionRoutine = StartCoroutine(Summon());
                return;
            }
            if (dist <= attackRange && Time.time >= nextAttackTime)
            {
                actionRoutine = StartCoroutine(Slam());
                return;
            }
            Chase(dist);
        }

        IEnumerator Slam()
        {
            busy = true;
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            float t = 0f;
            while (t < 0.25f)
            {
                FacePlayer(10f);
                t += Time.deltaTime;
                yield return null;
            }
            Vector3 center = transform.position + transform.forward * 1.8f;
            var ring = TelegraphRing.Create(center, slamRadius, slamWindup, SlamColor);
            SetEmission(new Color(0.6f, 0.1f, 0.02f));

            const float animLead = 0.5f; // vuruş karesi klibin ~0.5 sn'sinde
            yield return new WaitForSeconds(Mathf.Max(0f, slamWindup - animLead));
            Play(animSlam, 0.05f, true);
            yield return new WaitForSeconds(animLead);

            if (ring != null) ring.Release();
            SetEmission(StatusEmission);
            FX.Ring(center, SlamColor, slamRadius + 0.5f, 0.4f, 0.5f);
            FX.Debris(center, new Color(0.4f, 0.35f, 0.3f), 30, 7f);
            FX.Flash(center + Vector3.up, SlamColor, 8f, 8f, 0.3f);
            CameraRig.Shake(0.7f);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.boneBreakClips, 1f, 0.6f);

            Vector3 d = player.transform.position - center;
            d.y = 0f;
            if (d.magnitude <= slamRadius) player.TakeDamage(slamDamage, center);

            yield return new WaitForSeconds(enraged ? 0.5f : 0.8f);
            busy = false;
            nextAttackTime = Time.time + attackCooldown * (enraged ? 0.6f : 1f);
        }

        IEnumerator Summon()
        {
            busy = true;
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            Play(animSummon, 0.1f, true);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.roarClips, 0.8f, 1.1f);
            HUD.I?.Popup(transform.position + Vector3.up * 5f, "UYANIN!", SpawnColor, 40);
            FX.Glow(transform.position + Vector3.up * 2f, SpawnColor, 40, 5f, 0.6f, 0.8f, 0.5f);
            yield return new WaitForSeconds(0.8f);

            for (int i = 0; i < summonCount; i++)
            {
                Vector2 r = Random.insideUnitCircle.normalized * Random.Range(2.5f, 4.5f);
                Vector3 p = transform.position + new Vector3(r.x, 0f, r.y);
                if (NavMesh.SamplePosition(p, out var hit, 2f, NavMesh.AllAreas))
                {
                    var kind = enraged && i == 0 ? EnemyKind.Bomber : EnemyKind.Minion;
                    GameManager.I?.SpawnEnemy(kind, hit.position);
                }
            }
            yield return new WaitForSeconds(0.8f);
            busy = false;
            nextSummon = Time.time + summonInterval * (enraged ? 0.65f : 1f);
        }

        IEnumerator BoneRain()
        {
            busy = true;
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            Play(animSummon, 0.1f, true);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.roarClips, 0.9f, 0.8f);

            var spots = new Vector3[boneRainCount];
            var rings = new TelegraphRing[boneRainCount];
            for (int i = 0; i < boneRainCount; i++)
            {
                Vector3 p = i == 0 ? player.transform.position : player.transform.position + new Vector3(Random.Range(-6f, 6f), 0f, Random.Range(-5f, 5f));
                spots[i] = p;
                rings[i] = TelegraphRing.Create(p, 1.7f, 1.1f, SlamColor);
            }
            yield return new WaitForSeconds(1.1f);
            for (int i = 0; i < boneRainCount; i++)
            {
                if (rings[i] != null) rings[i].Release();
                FX.Debris(spots[i] + Vector3.up * 2f, BoneColor, 16, 5f);
                FX.Ring(spots[i], SlamColor, 1.9f, 0.25f, 0.3f);
                Vector3 d = player.transform.position - spots[i];
                d.y = 0f;
                if (d.magnitude <= 1.7f) player.TakeDamage(boneRainDamage, spots[i]);
            }
            CameraRig.Shake(0.4f);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.boneBreakClips, 1f, 0.8f);
            yield return new WaitForSeconds(0.4f);
            busy = false;
            nextRain = Time.time + boneRainInterval;
        }

        protected override void OnHurt(BladeHit hit)
        {
            // Mezar Lordu sendelemez; yarı canda öfkelenir.
            if (!enraged && hp <= maxHealth / 2)
            {
                enraged = true;
                moveSpeed *= 1.3f;
                nextRain = Time.time + 2f;
                if (GameRefs.I != null) Sfx.Play(GameRefs.I.roarClips, 1f, 0.6f);
                HUD.I?.Popup(transform.position + Vector3.up * 5f, "ÖFKELENDİ!", SlamColor, 44);
                HUD.I?.Banner("ÖFKE", "Mezar Lordu kemik yağmuru çağırıyor", 1.6f);
                CameraRig.Shake(0.5f);
            }
        }

        public override void Stun(float duration)
        {
            // Boss kısa süre sersemler ama saldırısı bölünmez.
            if (!busy) base.Stun(duration * 0.3f);
        }

        public override void Pull(Vector3 toward, float amount) { }

        protected override void Die(BladeHit hit)
        {
            base.Die(hit);
            HUD.I?.HideBoss();
            FX.Glow(transform.position + Vector3.up * 2f, SoulWisp.SoulColor, 60, 8f, 0.6f, 1f, 0.4f);
            FX.Flash(transform.position + Vector3.up * 2f, SoulWisp.SoulColor, 10f, 12f, 0.8f);
            CameraRig.Shake(1f);
            GameManager.Freeze(0.25f);
        }
    }
}
