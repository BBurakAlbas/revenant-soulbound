using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Revenant
{
    public enum EnemyKind { Minion, Warrior, Mage, Rogue, Bomber, Boss, Dummy }

    /// <summary>
    /// Tüm iskeletlerin temeli: NavMesh ile kovalama, yakın dövüş, kalkan, durum etkileri (yanma, yavaşlama,
    /// sersemleme), elit varyant ve ölüm. Alt sınıflar Think/saldırı davranışını değiştirir.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class Enemy : MonoBehaviour, IBladeTarget
    {
        /// <summary>Sahnedeki tüm düşmanlar (ölüler yok olana kadar listede kalır, IsAlive kontrol edilir).</summary>
        public static readonly List<Enemy> Active = new List<Enemy>();

        [Header("Tür")]
        public EnemyKind kind;
        public string displayName = "İskelet";

        [Header("İstatistik")]
        public int maxHealth = 2;
        public float moveSpeed = 3.5f;
        public int scoreValue = 100;
        public int soulDrops = 1;
        public int dustValue = 1;

        [Header("Saldırı")]
        public float attackRange = 1.7f;
        public float attackDamage = 10f;
        public float attackWindup = 0.45f;
        public float attackRecover = 0.55f;
        public float attackCooldown = 1.2f;

        [Header("Kalkan")]
        public bool hasShield;
        public bool shieldBreakable = true;
        public GameObject shield;
        public float blockAngle = 65f;

        [Header("Animasyon")]
        public Animator animator;
        public string animSpawn = "Spawn_Ground_Skeletons";
        public string animIdle = "Idle_Combat";
        public string animMove = "Walking_D_Skeletons";
        public string animAttack = "1H_Melee_Attack_Chop";
        public string animHit = "Hit_A";
        public string animDeath = "Death_C_Skeletons";
        public string animBlock = "Block_Hit";
        public float maxSpawnTime = 2f;

        [Header("Görsel")]
        public Transform model;
        public Renderer[] bodyRenderers;
        public GameObject burnFx;
        public GameObject frostFx;
        public GameObject eliteAura;

        public bool IsAlive => !dead;
        public bool IsElite { get; private set; }
        public Vector3 BlockNormal => transform.forward;
        public int Health => hp;

        protected static readonly Color BoneColor = new Color(0.85f, 0.8f, 0.7f);
        protected static readonly Color SpawnColor = new Color(0.55f, 0.3f, 1f);
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        protected NavMeshAgent agent;
        protected PlayerController player;
        protected int hp;
        protected bool dead, busy, spawning;
        protected float nextAttackTime, staggerUntil, repathAt, stunUntil;
        protected Coroutine actionRoutine;
        protected Collider[] colliders;

        string currentAnim;
        MaterialPropertyBlock mpb;
        Coroutine flashRoutine;
        float burnUntil, nextBurnTick, slowUntil, slowMultiplier = 1f;
        int burnDamage;
        Color statusEmission = Color.black;
        readonly Dictionary<string, float> clipLengths = new Dictionary<string, float>();

        protected virtual void Awake()
        {
            Active.Add(this);
            agent = GetComponent<NavMeshAgent>();
            colliders = GetComponentsInChildren<Collider>();
            mpb = new MaterialPropertyBlock();
            hp = maxHealth;
            if (animator != null && animator.runtimeAnimatorController != null)
                foreach (var c in animator.runtimeAnimatorController.animationClips)
                    clipLengths[c.name] = c.length;
        }

        protected virtual void OnDestroy() => Active.Remove(this);

        protected virtual void Start()
        {
            player = GameManager.I != null ? GameManager.I.player : FindFirstObjectByType<PlayerController>();
            agent.speed = moveSpeed;
            agent.angularSpeed = 600f;
            agent.acceleration = 30f;
            agent.stoppingDistance = attackRange * 0.75f;
            nextAttackTime = Time.time + Random.Range(0.3f, 1f);
            StartCoroutine(SpawnRoutine());
        }

        /// <summary>Elit (Lanetli) varyant: daha çok can, büyük, mor aura, daha çok ödül.</summary>
        public void MakeElite()
        {
            if (IsElite) return;
            IsElite = true;
            maxHealth = Mathf.CeilToInt(maxHealth * 2.2f);
            hp = maxHealth;
            scoreValue *= 2;
            soulDrops += 2;
            dustValue += 4;
            moveSpeed *= 1.1f;
            displayName = "Lanetli " + displayName;
            if (model != null) model.localScale *= 1.15f;
            if (eliteAura != null) eliteAura.SetActive(true);
            statusEmission = new Color(0.12f, 0.02f, 0.18f);
            SetEmission(statusEmission);
        }

        protected float ClipLength(string clip, float fallback = 1f) =>
            clipLengths.TryGetValue(clip, out var l) ? l : fallback;

        IEnumerator SpawnRoutine()
        {
            spawning = true;
            agent.isStopped = true;
            Play(animSpawn, 0f, true);
            FX.Glow(transform.position + Vector3.up * 0.3f, SpawnColor, 24, 3f, 0.5f, 0.8f, 0.6f);
            FX.Debris(transform.position, new Color(0.35f, 0.3f, 0.28f), 14, 4f);
            FX.Flash(transform.position + Vector3.up, SpawnColor, 5f, 5f, 0.5f);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.spawnClips, 0.3f, 0.9f);
            yield return new WaitForSeconds(Mathf.Min(ClipLength(animSpawn, 1.5f), maxSpawnTime));
            spawning = false;
            if (!dead)
            {
                agent.isStopped = false;
                OnSpawned();
            }
        }

        protected virtual void OnSpawned() { }

        protected virtual void Update()
        {
            if (dead) return;
            UpdateStatuses();
            if (dead || spawning || player == null) return;

            if (Time.time < stunUntil)
            {
                if (agent.enabled) agent.isStopped = true;
                return;
            }
            if (busy || Time.time < staggerUntil) return;

            if (player.IsDead)
            {
                agent.isStopped = true;
                Play(animIdle);
                return;
            }
            Think(FlatDistanceToPlayer());
            if (!busy) Play(agent.velocity.sqrMagnitude > 0.25f ? animMove : animIdle);
        }

        protected virtual void Think(float dist)
        {
            if (dist <= attackRange && Time.time >= nextAttackTime)
            {
                actionRoutine = StartCoroutine(MeleeAttack());
                return;
            }
            Chase(dist);
        }

        protected void Chase(float dist)
        {
            agent.isStopped = false;
            if (Time.time >= repathAt)
            {
                agent.SetDestination(player.transform.position);
                repathAt = Time.time + 0.2f;
            }
            if (dist < attackRange + 1.5f) FacePlayer(10f);
        }

        IEnumerator MeleeAttack()
        {
            busy = true;
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            Play(animAttack, 0.05f, true);
            SetEmission(new Color(0.5f, 0.08f, 0.02f)); // saldırı uyarısı

            float t = 0f;
            while (t < attackWindup)
            {
                FacePlayer(6f);
                t += Time.deltaTime;
                yield return null;
            }
            SetEmission(statusEmission);

            Vector3 to = player.transform.position - transform.position;
            to.y = 0f;
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.swingClips, 0.45f, 0.8f);
            if (to.magnitude <= attackRange + 0.7f && Vector3.Angle(transform.forward, to) < 75f)
                player.TakeDamage(attackDamage, transform.position);

            yield return new WaitForSeconds(attackRecover);
            busy = false;
            nextAttackTime = Time.time + attackCooldown * Random.Range(0.8f, 1.2f);
        }

        // ---------------------------------------------------------------- durum etkileri

        public void ApplyBurn(float duration, int damagePerTick)
        {
            if (dead) return;
            if (Time.time >= burnUntil) nextBurnTick = Time.time + 0.5f;
            burnUntil = Mathf.Max(burnUntil, Time.time + duration);
            burnDamage = Mathf.Max(burnDamage, damagePerTick);
            if (burnFx != null) burnFx.SetActive(true);
        }

        public void ApplySlow(float duration, float multiplier)
        {
            if (dead) return;
            slowUntil = Mathf.Max(slowUntil, Time.time + duration);
            slowMultiplier = Mathf.Min(slowMultiplier, multiplier);
            if (frostFx != null) frostFx.SetActive(true);
        }

        public virtual void Stun(float duration)
        {
            if (dead) return;
            stunUntil = Mathf.Max(stunUntil, Time.time + duration);
            CancelAction();
            Play(animHit, 0.05f, true);
        }

        /// <summary>Girdap Dönüşü: geri dönen kılıç düşmanı sürükler.</summary>
        public virtual void Pull(Vector3 toward, float amount)
        {
            if (dead || !agent.enabled || spawning) return;
            Vector3 d = toward - transform.position;
            d.y = 0f;
            float m = d.magnitude;
            if (m < 0.8f) return;
            agent.Move(d / m * Mathf.Min(amount, m - 0.8f));
        }

        protected void UpdateStatuses()
        {
            bool slowed = Time.time < slowUntil;
            if (!slowed)
            {
                slowMultiplier = 1f;
                if (frostFx != null && frostFx.activeSelf) frostFx.SetActive(false);
            }
            if (agent.enabled) agent.speed = moveSpeed * slowMultiplier;

            if (burnDamage > 0)
            {
                if (Time.time >= burnUntil)
                {
                    burnDamage = 0;
                    if (burnFx != null) burnFx.SetActive(false);
                }
                else if (Time.time >= nextBurnTick)
                {
                    nextBurnTick = Time.time + 0.5f;
                    OnBladeHit(new BladeHit
                    {
                        damage = burnDamage,
                        point = transform.position + Vector3.up * 1.2f,
                        source = HitSource.Burn,
                        unblockable = true
                    });
                }
            }
        }

        // ---------------------------------------------------------------- hasar

        public virtual BladeHitResult OnBladeHit(BladeHit hit)
        {
            if (dead) return BladeHitResult.Ignored;

            if (hasShield && shield != null && !hit.unblockable)
            {
                Vector3 incoming = -hit.direction;
                incoming.y = 0f;
                if (Vector3.Angle(transform.forward, incoming) < blockAngle)
                {
                    if (hit.charge >= 3 && !hit.IsRecall && shieldBreakable)
                    {
                        BreakShield(hit);
                    }
                    else
                    {
                        Play(animBlock, 0.05f, true);
                        if (GameRefs.I != null) Sfx.Play(GameRefs.I.blockClips, 0.7f);
                        FX.Sparks(hit.point, transform.forward, new Color(1f, 0.8f, 0.4f), 16, 9f);
                        HUD.I?.Popup(transform.position + Vector3.up * 2.4f, "BLOK", new Color(0.8f, 0.8f, 0.85f), 26);
                        return BladeHitResult.Blocked;
                    }
                }
            }

            hp -= hit.damage;
            Flash();
            HUD.I?.Popup(transform.position + Vector3.up * 2.2f, hit.damage.ToString(), DamageColor(hit), 24 + Mathf.Min(hit.damage, 6) * 4);

            bool killed = hp <= 0;
            if (killed) Die(hit);
            else if (hit.source != HitSource.Burn) OnHurt(hit);

            if (hit.IsBlade) BoonEffects.OnBladeDamage(this, hit, killed);
            return killed ? BladeHitResult.Killed : BladeHitResult.Hit;
        }

        static Color DamageColor(BladeHit hit) => hit.source switch
        {
            HitSource.Burn => new Color(1f, 0.5f, 0.15f),
            HitSource.Lightning => new Color(0.6f, 0.85f, 1f),
            HitSource.Shard => new Color(0.5f, 1f, 0.95f),
            HitSource.Explosion => new Color(0.5f, 1f, 0.3f),
            _ => hit.charge > 0 ? new Color(1f, 0.85f, 0.4f) : Color.white
        };

        protected virtual void OnHurt(BladeHit hit)
        {
            CancelAction();
            staggerUntil = Time.time + (hasShield ? 0.25f : 0.4f);
            nextAttackTime = Mathf.Max(nextAttackTime, Time.time + 0.6f);
            Play(animHit, 0.05f, true);
            if (agent.enabled && hit.direction.sqrMagnitude > 0.01f)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
                Vector3 push = hit.direction;
                push.y = 0f;
                agent.Move(push.normalized * (0.5f + hit.charge * 0.2f));
            }
        }

        protected void CancelAction()
        {
            if (actionRoutine != null) StopCoroutine(actionRoutine);
            actionRoutine = null;
            busy = false;
            SetEmission(statusEmission);
        }

        void BreakShield(BladeHit hit)
        {
            hasShield = false;
            shield.transform.SetParent(null, true);
            shield.layer = 0;
            var rb = shield.AddComponent<Rigidbody>();
            shield.AddComponent<BoxCollider>();
            rb.AddForce((hit.direction + Vector3.up * 0.8f) * 5f, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * 8f, ForceMode.Impulse);
            Destroy(shield, 4f);
            shield = null;

            if (GameRefs.I != null)
            {
                Sfx.Play(GameRefs.I.blockClips, 1f, 0.7f);
                Sfx.Play(GameRefs.I.boneBreakClips, 0.8f);
            }
            FX.Sparks(hit.point, -hit.direction, new Color(1f, 0.85f, 0.45f), 40, 12f);
            FX.Flash(hit.point, new Color(1f, 0.85f, 0.45f), 8f, 6f, 0.25f);
            CameraRig.Shake(0.35f);
            HUD.I?.Popup(transform.position + Vector3.up * 2.8f, "KALKAN KIRILDI!", new Color(1f, 0.82f, 0.4f), 34);
            GameManager.I?.AddBonus(150);
        }

        protected virtual void Die(BladeHit hit)
        {
            dead = true;
            StopAllCoroutines();
            busy = false;
            SetEmission(Color.black);
            if (burnFx != null) burnFx.SetActive(false);
            if (frostFx != null) frostFx.SetActive(false);
            if (eliteAura != null) eliteAura.SetActive(false);
            if (agent.enabled)
            {
                agent.isStopped = true;
                agent.enabled = false;
            }
            foreach (var c in colliders) if (c != null) c.enabled = false;
            Play(animDeath, 0.05f, true);

            if (GameRefs.I != null) Sfx.Play(GameRefs.I.boneBreakClips, 0.75f);
            FX.Debris(transform.position + Vector3.up * 1f, BoneColor, 18, 5f);
            FX.Glow(transform.position + Vector3.up * 1f, SoulWisp.SoulColor, 10, 2f, 0.4f, 0.5f);
            SoulWisp.Spawn(transform.position + Vector3.up * 1.2f, soulDrops);
            GameManager.I?.OnEnemyKilled(this, hit);
            StartCoroutine(AfterDeath());
        }

        /// <summary>Ölüm sonrası: varsayılan olarak toprağa gömülüp yok olur.</summary>
        protected virtual IEnumerator AfterDeath()
        {
            yield return new WaitForSeconds(2.2f);
            float t = 0f;
            Vector3 start = transform.position;
            while (t < 1.2f)
            {
                t += Time.deltaTime;
                transform.position = start + Vector3.down * (t * 1.4f);
                yield return null;
            }
            Destroy(gameObject);
        }

        // ---------------------------------------------------------------- yardımcılar

        protected float FlatDistanceToPlayer()
        {
            Vector3 d = player.transform.position - transform.position;
            d.y = 0f;
            return d.magnitude;
        }

        protected void FacePlayer(float speed)
        {
            Vector3 to = player.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to),
                1f - Mathf.Exp(-speed * Time.deltaTime));
        }

        protected void Play(string state, float fade = 0.15f, bool restart = false)
        {
            if (animator == null || string.IsNullOrEmpty(state)) return;
            if (!restart && currentAnim == state) return;
            currentAnim = state;
            if (restart) animator.CrossFadeInFixedTime(state, fade, 0, 0f);
            else animator.CrossFadeInFixedTime(state, fade, 0);
        }

        protected void SetEmission(Color c)
        {
            if (bodyRenderers == null) return;
            foreach (var r in bodyRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(EmissionId, c);
                r.SetPropertyBlock(mpb);
            }
        }

        protected Color StatusEmission => statusEmission;

        void Flash()
        {
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(FlashRoutine());
        }

        IEnumerator FlashRoutine()
        {
            SetEmission(new Color(1.2f, 1.2f, 1.2f));
            yield return new WaitForSecondsRealtime(0.07f);
            SetEmission(busy ? new Color(0.5f, 0.08f, 0.02f) : statusEmission);
            flashRoutine = null;
        }
    }
}
