using UnityEngine;

namespace Revenant
{
    /// <summary>İskelet büyücünün yavaş, hafif güdümlü büyü küresi (prefab: FX_MageOrb). Kılıç onu parçalar.</summary>
    public class MageOrb : MonoBehaviour, IBladeTarget
    {
        public static readonly Color OrbColor = new Color(0.75f, 0.25f, 1f);

        public ParticleSystem trail;
        public Light glow;

        Vector3 velocity;
        float damage, born, homingUntil;
        bool alive = true;
        PlayerController player;
        int envMask;

        public bool IsAlive => alive;
        public Vector3 BlockNormal => Vector3.zero;

        public static MageOrb Spawn(Vector3 pos, Vector3 dir, float speed, float damage)
        {
            var lib = FxLibrary.I;
            if (lib == null || lib.orbPrefab == null) return null;
            pos.y = 1.2f;
            var orb = Instantiate(lib.orbPrefab, pos, Quaternion.identity);
            dir.y = 0f;
            orb.velocity = dir.normalized * speed;
            orb.damage = damage;
            return orb;
        }

        void Awake()
        {
            born = Time.time;
            homingUntil = born + 0.9f;
            envMask = Layers.EnvironmentMask;
        }

        void Start() => player = GameManager.I != null ? GameManager.I.player : null;

        void Update()
        {
            if (!alive) return;
            float dt = Time.deltaTime;
            if (player != null && Time.time < homingUntil)
            {
                Vector3 to = player.transform.position - transform.position;
                to.y = 0f;
                velocity = Vector3.RotateTowards(velocity, to.normalized * velocity.magnitude, 1.2f * dt, 0f);
            }
            transform.position += velocity * dt;

            if (Physics.CheckSphere(transform.position, 0.2f, envMask, QueryTriggerInteraction.Ignore))
            {
                Pop();
                return;
            }
            if (player != null && !player.IsDead)
            {
                Vector3 d = player.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude < 0.75f)
                {
                    player.TakeDamage(damage, transform.position);
                    Pop();
                    return;
                }
            }
            if (Time.time - born > 5f) Pop();
        }

        public BladeHitResult OnBladeHit(BladeHit hit)
        {
            if (!alive) return BladeHitResult.Ignored;
            Pop();
            return BladeHitResult.Hit;
        }

        void Pop()
        {
            alive = false;
            FX.Glow(transform.position, OrbColor, 18, 4f, 0.4f, 0.4f);
            FX.Flash(transform.position, OrbColor, 5f, 4f, 0.2f);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.castClips, 0.35f, 1.4f);
            if (trail != null) trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (glow != null) glow.enabled = false;
            var c = GetComponent<Collider>();
            if (c != null) c.enabled = false;
            Destroy(gameObject, 0.6f);
        }
    }
}
