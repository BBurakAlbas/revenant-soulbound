using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace Revenant
{
    /// <summary>Mesafesini koruyan, büyü küresi atan iskelet büyücü.</summary>
    public class MageEnemy : Enemy
    {
        [Header("Büyücü")]
        public float preferredMin = 6.5f;
        public float preferredMax = 11f;
        public float castWindup = 0.6f;
        public float orbSpeed = 7.5f;
        public float orbDamage = 12f;
        public string animCast = "Spellcast_Shoot";
        public Transform castPoint;

        protected override void Think(float dist)
        {
            if (Time.time >= nextAttackTime && dist <= preferredMax + 2f && HasLineOfSight())
            {
                actionRoutine = StartCoroutine(Cast());
                return;
            }

            if (Time.time < repathAt) return;
            repathAt = Time.time + 0.35f;

            if (dist < preferredMin)
            {
                Vector3 away = transform.position - player.transform.position;
                away.y = 0f;
                Vector3 side = Vector3.Cross(Vector3.up, away.normalized) * Random.Range(-2f, 2f);
                Vector3 dest = transform.position + away.normalized * 4f + side;
                if (NavMesh.SamplePosition(dest, out var hit, 3f, NavMesh.AllAreas))
                {
                    agent.isStopped = false;
                    agent.SetDestination(hit.position);
                }
            }
            else if (dist > preferredMax)
            {
                agent.isStopped = false;
                agent.SetDestination(player.transform.position);
            }
            else
            {
                agent.isStopped = true;
                FacePlayer(8f);
            }
        }

        bool HasLineOfSight()
        {
            Vector3 from = transform.position + Vector3.up * 1.2f;
            Vector3 to = player.transform.position + Vector3.up * 1.2f;
            return !Physics.Linecast(from, to, Layers.EnvironmentMask, QueryTriggerInteraction.Ignore);
        }

        IEnumerator Cast()
        {
            busy = true;
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            Play(animCast, 0.05f, true);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.castClips, 0.4f, 0.9f);
            SetEmission(new Color(0.3f, 0.08f, 0.5f));

            float t = 0f;
            while (t < castWindup)
            {
                FacePlayer(8f);
                Vector3 p = castPoint != null ? castPoint.position : transform.position + Vector3.up * 1.6f;
                FX.Glow(p, MageOrb.OrbColor, 1, 0.5f, 0.35f, 0.25f);
                t += Time.deltaTime;
                yield return null;
            }
            SetEmission(StatusEmission);

            Vector3 origin = transform.position + transform.forward * 0.8f + Vector3.up * 1.2f;
            int shots = IsElite ? 3 : 1;
            for (int i = 0; i < shots; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, (i - (shots - 1) * 0.5f) * 18f, 0f) * (player.transform.position - origin);
                MageOrb.Spawn(origin, dir, orbSpeed, orbDamage);
            }

            yield return new WaitForSeconds(0.5f);
            busy = false;
            nextAttackTime = Time.time + Random.Range(2.4f, 3.4f);
        }
    }
}
