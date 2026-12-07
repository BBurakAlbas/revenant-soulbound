using System.Collections;
using UnityEngine;

namespace Revenant
{
    /// <summary>
    /// Mezar Bombacısı: yaklaşınca fitili yakar ve patlar. Patlama diğer iskeletlere de vurur:
    /// kalabalığın ortasında öldürmek akıllıca bir hamledir.
    /// </summary>
    public class BomberEnemy : Enemy
    {
        public static readonly Color BlastColor = new Color(0.45f, 1f, 0.25f);

        [Header("Bombacı")]
        public float fuseRange = 2.3f;
        public float fuseTime = 0.9f;
        public float blastRadius = 3.3f;
        public float blastDamage = 20f;
        public int enemyBlastDamage = 3;
        public string animFuse = "Cheer";
        public Light fuseLight;

        bool exploded;

        protected override void Think(float dist)
        {
            if (dist <= fuseRange)
            {
                actionRoutine = StartCoroutine(Fuse());
                return;
            }
            Chase(dist);
        }

        IEnumerator Fuse()
        {
            busy = true;
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            Play(animFuse, 0.05f, true);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.burnClips, 0.6f, 1.4f);
            float t = 0f;
            while (t < fuseTime)
            {
                float blink = Mathf.PingPong(t * (6f + t * 14f), 1f);
                SetEmission(BlastColor * blink * 0.8f);
                if (fuseLight != null) fuseLight.intensity = 1f + blink * 6f;
                t += Time.deltaTime;
                yield return null;
            }
            Explode();
            if (!dead) Die(new BladeHit { damage = 999, source = HitSource.Explosion, unblockable = true, point = transform.position });
        }

        /// <summary>Kılıçla öldürülürse de yarım saniye içinde patlar.</summary>
        protected override void OnHurt(BladeHit hit)
        {
            // Fitil yanarken sendelemez.
            if (!busy) base.OnHurt(hit);
        }

        protected override void Die(BladeHit hit)
        {
            base.Die(hit);
            if (!exploded) StartCoroutine(DelayedExplode());
        }

        IEnumerator DelayedExplode()
        {
            SetEmission(BlastColor);
            yield return new WaitForSeconds(0.2f);
            Explode();
        }

        void Explode()
        {
            if (exploded) return;
            exploded = true;
            Vector3 c = transform.position;
            if (fuseLight != null) fuseLight.enabled = false;
            FX.Ring(c, BlastColor, blastRadius, 0.35f, 0.5f);
            FX.Glow(c + Vector3.up, BlastColor, 45, 8f, 0.6f, 0.5f, 0.3f);
            FX.Debris(c, new Color(0.4f, 0.45f, 0.3f), 24, 7f);
            FX.Flash(c + Vector3.up, BlastColor, 9f, 8f, 0.35f);
            CameraRig.Shake(0.5f);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.explosionClips, 1f, 0.9f);

            if (player != null && !player.IsDead)
            {
                Vector3 d = player.transform.position - c;
                d.y = 0f;
                if (d.magnitude <= blastRadius) player.TakeDamage(blastDamage, c);
            }
            int kills = BoonEffects.Area(c, blastRadius, enemyBlastDamage, HitSource.Explosion, 0.5f);
            if (kills >= 2 && GameManager.I != null) GameManager.I.OnBladeMultiKill(kills, c);
        }
    }
}
