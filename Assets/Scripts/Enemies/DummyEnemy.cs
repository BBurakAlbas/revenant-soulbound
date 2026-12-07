using System;
using System.Collections;
using UnityEngine;

namespace Revenant
{
    /// <summary>Eğitim kuklası: saldırmaz, hareket etmez, ölünce yeniden kalkar. Eğitim adımları vuruşlarını dinler.</summary>
    public class DummyEnemy : Enemy
    {
        public float reviveDelay = 1.6f;
        public event Action<DummyEnemy, BladeHit, BladeHitResult> Hit;

        protected override void Start()
        {
            player = GameManager.I != null ? GameManager.I.player : null;
            agent.enabled = false;
            Play(animIdle, 0f, true);
        }

        protected override void Update()
        {
            // Kukla düşünmez; sadece yanma/yavaşlama gibi durumlar işler.
            if (!dead) UpdateStatuses();
        }

        protected override void Think(float dist) { }

        public override BladeHitResult OnBladeHit(BladeHit hit)
        {
            var result = base.OnBladeHit(hit);
            if (result != BladeHitResult.Ignored) Hit?.Invoke(this, hit, result);
            return result;
        }

        protected override void OnHurt(BladeHit hit) => Play(animHit, 0.05f, true);

        public override void Pull(Vector3 toward, float amount) { }

        protected override IEnumerator AfterDeath()
        {
            yield return new WaitForSeconds(reviveDelay);
            dead = false;
            hp = maxHealth;
            foreach (var c in colliders) if (c != null) c.enabled = true;
            Play(animSpawn, 0.1f, true);
            FX.Glow(transform.position + Vector3.up, SpawnColor, 16, 3f, 0.4f, 0.5f, 0.4f);
            yield return new WaitForSeconds(Mathf.Min(ClipLength(animSpawn, 1.2f), 1.5f));
            Play(animIdle, 0.2f, true);
        }
    }
}
