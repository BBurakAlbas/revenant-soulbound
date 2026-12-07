using UnityEngine;

namespace Revenant
{
    /// <summary>Ruh Kıymığı lütfunun güdümlü mermisi (prefab: FX_SoulShard).</summary>
    public class SoulShard : MonoBehaviour
    {
        public float speed = 16f;
        public float turnRate = 9f;
        public ParticleSystem trail;

        Enemy target;
        int damage;
        Vector3 velocity;
        float born;
        bool done;

        public static void Launch(Vector3 from, Enemy target, int damage)
        {
            var lib = FxLibrary.I;
            if (lib == null || lib.shardPrefab == null || target == null) return;
            var s = Instantiate(lib.shardPrefab, from + Vector3.up * 0.2f, Quaternion.identity);
            s.target = target;
            s.damage = damage;
            s.born = Time.time;
            Vector2 r = Random.insideUnitCircle.normalized;
            s.velocity = new Vector3(r.x, 0.6f, r.y) * s.speed * 0.6f;
        }

        void Update()
        {
            if (done) return;
            if (target == null || !target.IsAlive || Time.time - born > 3f)
            {
                Finish();
                return;
            }
            Vector3 aim = target.transform.position + Vector3.up * 1.1f;
            Vector3 to = aim - transform.position;
            velocity = Vector3.Lerp(velocity, to.normalized * speed, 1f - Mathf.Exp(-turnRate * Time.deltaTime));
            transform.position += velocity * Time.deltaTime;
            if (to.magnitude < 0.6f)
            {
                target.OnBladeHit(new BladeHit
                {
                    damage = damage,
                    direction = velocity.normalized,
                    point = aim,
                    source = HitSource.Shard,
                    unblockable = true
                });
                FX.Glow(aim, new Color(0.5f, 0.95f, 1f), 8, 3f, 0.3f, 0.3f);
                Finish();
            }
        }

        void Finish()
        {
            done = true;
            if (trail != null) trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            var l = GetComponentInChildren<Light>();
            if (l != null) l.enabled = false;
            Destroy(gameObject, 0.5f);
        }
    }
}
