using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace Revenant
{
    /// <summary>Suikastçı: mesafeden kırmızı parlayıp ileri atılır, vurup geri çekilir.</summary>
    public class RogueEnemy : Enemy
    {
        [Header("Suikastçı")]
        public float lungeRange = 6.5f;
        public float lungeSpeed = 20f;
        public float lungeDuration = 0.32f;
        public float lungeWindup = 0.5f;
        public float retreatTime = 0.8f;
        public string animLunge = "1H_Melee_Attack_Stab";

        protected override void Think(float dist)
        {
            if (dist <= lungeRange && dist > 1.4f && Time.time >= nextAttackTime && LineOfSight())
            {
                actionRoutine = StartCoroutine(Lunge());
                return;
            }
            if (dist <= 1.4f && Time.time >= nextAttackTime)
            {
                actionRoutine = StartCoroutine(Lunge());
                return;
            }
            Chase(dist);
        }

        bool LineOfSight()
        {
            Vector3 a = transform.position + Vector3.up;
            Vector3 b = player.transform.position + Vector3.up;
            return !Physics.Linecast(a, b, Layers.EnvironmentMask, QueryTriggerInteraction.Ignore);
        }

        IEnumerator Lunge()
        {
            busy = true;
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            Play(animIdle, 0.05f);
            SetEmission(new Color(0.6f, 0.05f, 0.05f));
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.dashClips, 0.5f, 0.7f);

            float t = 0f;
            while (t < lungeWindup)
            {
                FacePlayer(14f);
                t += Time.deltaTime;
                yield return null;
            }
            SetEmission(StatusEmission);

            Vector3 dir = player.transform.position - transform.position;
            dir.y = 0f;
            dir.Normalize();
            transform.rotation = Quaternion.LookRotation(dir);
            Play(animLunge, 0.03f, true);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.swingClips, 0.6f, 1.2f);

            bool hit = false;
            t = 0f;
            while (t < lungeDuration)
            {
                agent.Move(dir * lungeSpeed * Time.deltaTime);
                FX.Glow(transform.position + Vector3.up, new Color(0.6f, 0.1f, 0.15f), 1, 0.5f, 0.5f, 0.3f);
                if (!hit && FlatDistanceToPlayer() < 1.3f)
                {
                    hit = true;
                    player.TakeDamage(attackDamage, transform.position);
                }
                t += Time.deltaTime;
                yield return null;
            }

            Vector3 back = transform.position - dir * 4f;
            if (NavMesh.SamplePosition(back, out var navHit, 2f, NavMesh.AllAreas))
            {
                agent.isStopped = false;
                agent.SetDestination(navHit.position);
            }
            yield return new WaitForSeconds(retreatTime);
            busy = false;
            nextAttackTime = Time.time + attackCooldown * Random.Range(0.8f, 1.3f);
        }
    }
}
