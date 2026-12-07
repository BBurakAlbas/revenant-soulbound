using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Revenant
{
    public enum BladeState { Held, Flying, Falling, Stuck, Recalling, Orbiting }

    /// <summary>
    /// Ruh Kılıcı. Fırlatma Rigidbody + kuvvetle, sekme PhysicsMaterial + çarpışma ile,
    /// geri çağırma ise kinematik öteleme (translation) ile yapılır.
    /// Her duvar sekmesi kılıcı bir kademe şarj eder. Ruh Fırtınası'nda oyuncunun etrafında döner.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class SoulBlade : MonoBehaviour
    {
        [Header("Fırlatma (Rigidbody + Force)")]
        public float throwForce = 24f;
        public float flightTime = 1.1f;
        public float bounceExtend = 0.6f;
        public int maxCharge = 3;
        public float flyHeight = 1f;

        [Header("Geri Çağırma (Translation)")]
        public float recallStartSpeed = 8f;
        public float recallMaxSpeed = 40f;
        public float recallAccel = 90f;
        public float recallCurve = 7f;
        public float vortexRadius = 3.5f;
        public float vortexPull = 9f;

        [Header("Ruh Fırtınası")]
        public float stormRadius = 2.6f;
        public float stormAngularSpeed = 600f;
        public float stormHitInterval = 0.35f;

        [Header("Hasar")]
        public float hitRadius = 0.8f;
        public int baseDamage = 1;
        public float soulMagnetRadius = 2.6f;

        [Header("Görsel")]
        public Transform spinner;
        public Transform model;
        public Light glow;
        public TrailRenderer trail;
        public Renderer[] glowRenderers;
        public Color[] chargeColors =
        {
            new Color(0.35f, 0.95f, 1f),
            new Color(0.45f, 0.55f, 1f),
            new Color(0.85f, 0.35f, 1f),
            new Color(1f, 0.82f, 0.4f),
            new Color(1f, 0.45f, 0.35f),
            new Color(1f, 1f, 1f)
        };

        public BladeState State { get; private set; } = BladeState.Held;
        public int Charge { get; private set; }
        public float LastCatchTime { get; private set; } = -10f;
        public bool IsStorming => State == BladeState.Orbiting;
        public Vector3 GroundPoint => new Vector3(transform.position.x, 0f, transform.position.z);
        public Color CurrentColor => chargeColors[Mathf.Clamp(Charge, 0, chargeColors.Length - 1)];
        public int MaxCharge => maxCharge + (Boons != null ? Boons.MaxChargeBonus : 0);

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly Color StormColor = new Color(1f, 0.9f, 0.6f);
        static BoonSystem Boons => BoonSystem.I;

        Rigidbody rb;
        Collider col;
        PlayerController owner;
        Transform hand;
        Vector3 lastVelocity, recallVelocity;
        float flightDeadline, recallSpeed, recallStartTime, spinSpeed, stormEnd, stormAngle;
        int killsThisThrow, recallSide = 1, envMask, hitMask;
        readonly HashSet<IBladeTarget> hitThisPass = new HashSet<IBladeTarget>();
        readonly Dictionary<IBladeTarget, float> stormCooldowns = new Dictionary<IBladeTarget, float>();
        readonly Collider[] buffer = new Collider[32];
        MaterialPropertyBlock mpb;
        Bounds modelBounds;
        Coroutine fallRoutine;
        Vector3 baseModelScale = Vector3.one;

        float Speed => throwForce * (Boons != null ? Boons.SpeedMultiplier : 1f);
        float HitRadius => hitRadius * (Boons != null ? Boons.HitRadiusMultiplier : 1f);
        int Damage => baseDamage + Charge + (Boons != null ? Boons.DamageBonus : 0);

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            col = GetComponent<Collider>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            mpb = new MaterialPropertyBlock();
            var mf = model.GetComponentInChildren<MeshFilter>();
            modelBounds = mf != null ? mf.sharedMesh.bounds : new Bounds(Vector3.up * 0.4f, Vector3.one * 0.8f);
            baseModelScale = model.localScale;
            envMask = Layers.EnvironmentMask;
            hitMask = Layers.EnemyMask;
        }

        public void Bind(PlayerController player, Transform handSocket)
        {
            owner = player;
            hand = handSocket;
            AttachToHand();
        }

        /// <summary>Lütuf değişince görsel boyutu güncelle (Ağır Lanet).</summary>
        public void RefreshStats()
        {
            float s = Boons != null ? Boons.BladeScale : 1f;
            model.localScale = baseModelScale * s;
        }

        // ---------------------------------------------------------------- durumlar

        void MakeKinematic()
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                rb.isKinematic = true;
            }
            rb.interpolation = RigidbodyInterpolation.None;
            col.enabled = false;
        }

        void AttachToHand()
        {
            if (fallRoutine != null) { StopCoroutine(fallRoutine); fallRoutine = null; }
            State = BladeState.Held;
            MakeKinematic();
            transform.SetParent(hand, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            spinner.localRotation = Quaternion.identity;
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;
            trail.emitting = false;
            SetCharge(0);
            glow.intensity = 0.8f;
            glow.range = 2.5f;
        }

        void SetFlightPose()
        {
            spinner.localRotation = Quaternion.identity;
            var rot = Quaternion.Euler(90f, 0f, 0f); // sapı yatay, düz dönen "testere"
            model.localRotation = rot;
            model.localPosition = -(rot * Vector3.Scale(modelBounds.center, model.localScale));
        }

        public void Throw(Vector3 dir, int startCharge)
        {
            if (State != BladeState.Held || owner == null) return;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = owner.transform.forward;
            dir.Normalize();

            transform.SetParent(null, true);
            Vector3 origin = owner.transform.position + Vector3.up * flyHeight;
            Vector3 start = origin + dir * 0.7f;
            if (Physics.SphereCast(origin, 0.3f, dir, out var wallHit, 0.8f, envMask, QueryTriggerInteraction.Ignore))
            {
                start = origin + dir * Mathf.Max(0f, wallHit.distance - 0.05f);
                Vector3 n = Flat(wallHit.normal);
                if (n != Vector3.zero) dir = Vector3.Reflect(dir, n).normalized;
            }
            transform.SetPositionAndRotation(start, Quaternion.LookRotation(dir));
            SetFlightPose();

            State = BladeState.Flying;
            SetCharge(Mathf.Clamp(startCharge, 0, MaxCharge));
            hitThisPass.Clear();
            killsThisThrow = 0;
            flightDeadline = Time.time + flightTime * (Boons != null ? Boons.FlightTimeMultiplier : 1f);

            rb.isKinematic = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            col.enabled = true;
            rb.linearVelocity = Vector3.zero;
            rb.AddForce(dir * Speed * rb.mass, ForceMode.Impulse);
            lastVelocity = dir * Speed;

            trail.Clear();
            trail.emitting = true;
            spinSpeed = 1100f;
        }

        public void Recall()
        {
            if (State == BladeState.Held || State == BladeState.Recalling || State == BladeState.Orbiting || owner == null) return;
            if (fallRoutine != null) { StopCoroutine(fallRoutine); fallRoutine = null; }
            bool fromGround = State == BladeState.Stuck;

            State = BladeState.Recalling;
            MakeKinematic();
            hitThisPass.Clear();
            recallStartTime = Time.time;
            recallSpeed = recallStartSpeed;

            Vector3 to = Flat(owner.HandPosition - transform.position);
            if (to == Vector3.zero) to = transform.forward;
            recallSide = -recallSide;
            Vector3 side = Vector3.Cross(Vector3.up, to) * recallSide;
            recallVelocity = side * recallCurve + to * recallStartSpeed + (fromGround ? Vector3.up * 4f : Vector3.zero);

            SetFlightPose();
            trail.emitting = true;
            spinSpeed = 1500f;
            if (fromGround) FX.Debris(transform.position, new Color(0.5f, 0.45f, 0.4f), 10, 4f);
            FX.Glow(transform.position, CurrentColor, 12, 3f, 0.35f, 0.4f);
        }

        /// <summary>Ruh sıçraması ve oda geçişinde kılıç anında ele geçer.</summary>
        public void CatchInstant()
        {
            AttachToHand();
            LastCatchTime = Time.time;
        }

        void Catch()
        {
            int charge = Charge;
            AttachToHand();
            LastCatchTime = Time.time;
            BoonEffects.OnCatch(owner.transform.position, charge);
            owner.OnBladeCaught();
        }

        /// <summary>Ruh Fırtınası: kılıç belli süre oyuncunun etrafında döner ve her şeyi biçer.</summary>
        public void StartStorm(float duration)
        {
            if (owner == null) return;
            if (State != BladeState.Held) CatchInstant();
            State = BladeState.Orbiting;
            transform.SetParent(null, true);
            MakeKinematic();
            stormEnd = Time.time + duration;
            stormAngle = owner.transform.eulerAngles.y;
            stormCooldowns.Clear();
            SetFlightPose();
            Charge = 2;
            ApplyColor(StormColor, 3.5f);
            glow.intensity = 6f;
            glow.range = 6f;
            trail.Clear();
            trail.emitting = true;
            spinSpeed = 1800f;
        }

        void UpdateStorm()
        {
            if (Time.time >= stormEnd)
            {
                AttachToHand();
                owner.OnStormEnded();
                return;
            }
            stormAngle += stormAngularSpeed * Time.deltaTime;
            float r = stormRadius + Mathf.Sin(Time.time * 6f) * 0.4f;
            float a = stormAngle * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
            transform.position = owner.transform.position + Vector3.up * flyHeight + offset;
            Vector3 tangent = Vector3.Cross(Vector3.up, offset).normalized;
            transform.rotation = Quaternion.LookRotation(tangent);
            FX.Glow(transform.position, StormColor, 1, 0.5f, 0.4f, 0.25f);

            int n = Physics.OverlapSphereNonAlloc(transform.position, HitRadius * 1.25f, buffer, hitMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var target = buffer[i].GetComponentInParent<IBladeTarget>();
                if (target == null || !target.IsAlive) continue;
                if (stormCooldowns.TryGetValue(target, out float until) && Time.time < until) continue;
                stormCooldowns[target] = Time.time + stormHitInterval;
                var hit = new BladeHit
                {
                    damage = 2 + (Boons != null ? Boons.DamageBonus : 0),
                    charge = 2,
                    direction = tangent,
                    point = buffer[i].ClosestPoint(transform.position),
                    source = HitSource.Storm,
                    unblockable = true
                };
                var result = target.OnBladeHit(hit);
                if (result == BladeHitResult.Killed || result == BladeHitResult.Hit) Impact(hit, result == BladeHitResult.Killed);
            }
        }

        void BeginFall()
        {
            if (State != BladeState.Flying) return;
            State = BladeState.Falling;
            MakeKinematic();
            fallRoutine = StartCoroutine(Fall());
        }

        IEnumerator Fall()
        {
            Vector3 start = transform.position;
            Vector3 dir = Flat(lastVelocity);
            if (dir == Vector3.zero) dir = transform.forward;
            float dist = 1.2f;
            if (Physics.SphereCast(start, 0.3f, dir, out var hit, dist, envMask, QueryTriggerInteraction.Ignore))
                dist = Mathf.Max(0f, hit.distance - 0.25f);
            Vector3 end = start + dir * dist;
            end.y = 0.9f * modelBounds.max.y * model.localScale.y - 0.12f; // kafası toprağa gömülü

            float s0 = spinSpeed, t = 0f, dur = 0.3f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                transform.position = Vector3.Lerp(start, end, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.4f;
                spinSpeed = Mathf.Lerp(s0, 200f, k);
                yield return null;
            }

            transform.SetPositionAndRotation(end, Quaternion.LookRotation(dir));
            spinner.localRotation = Quaternion.identity;
            model.localRotation = Quaternion.Euler(155f, 0f, 0f);
            model.localPosition = Vector3.zero;
            State = BladeState.Stuck;
            trail.emitting = false;
            fallRoutine = null;

            if (GameRefs.I != null) Sfx.Play(GameRefs.I.stickClips, 0.6f, 0.8f);
            FX.Debris(new Vector3(end.x, 0.1f, end.z), new Color(0.45f, 0.4f, 0.35f), 12, 3f);
            CameraRig.Shake(0.08f);
        }

        // ---------------------------------------------------------------- döngü

        void FixedUpdate()
        {
            if (State != BladeState.Flying) return;
            Vector3 v = rb.linearVelocity;
            v.y = 0f;
            if (v.sqrMagnitude > 0.01f)
            {
                // sabit hız: sekmelerde enerji kaybı olmasın
                v = v.normalized * Speed;
                rb.linearVelocity = v;
                lastVelocity = v;
            }
            CheckHits(rb.position, lastVelocity);
            if (State == BladeState.Flying && Time.time > flightDeadline) BeginFall();
        }

        void Update()
        {
            switch (State)
            {
                case BladeState.Flying:
                case BladeState.Falling:
                case BladeState.Recalling:
                case BladeState.Orbiting:
                    spinner.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.Self);
                    break;
                case BladeState.Stuck:
                    glow.intensity = 1.6f + Mathf.Sin(Time.time * 4f) * 0.6f;
                    break;
            }
            if (State == BladeState.Recalling) UpdateRecall();
            else if (State == BladeState.Orbiting) UpdateStorm();
        }

        void UpdateRecall()
        {
            float dt = Time.deltaTime;
            Vector3 target = owner.HandPosition;
            Vector3 to = target - transform.position;
            float dist = to.magnitude;
            float elapsed = Time.time - recallStartTime;
            float speedMul = Boons != null ? Boons.SpeedMultiplier : 1f;

            recallSpeed = Mathf.Min(recallMaxSpeed * speedMul, recallSpeed + recallAccel * speedMul * dt);
            float steer = Mathf.Lerp(25f, 260f, elapsed / 0.5f);
            recallVelocity = Vector3.MoveTowards(recallVelocity, to.normalized * recallSpeed, steer * dt);
            Vector3 step = recallVelocity * dt;

            if (dist < 0.7f || step.magnitude >= dist || elapsed > 2.5f)
            {
                Catch();
                return;
            }

            transform.position += step;
            Vector3 flat = Flat(recallVelocity);
            if (flat != Vector3.zero) transform.rotation = Quaternion.LookRotation(flat);
            CheckHits(transform.position, recallVelocity);
            if (State != BladeState.Recalling) return;

            if (Boons != null && Boons.Has(BoonId.VortexRecall))
            {
                float pull = vortexPull * Boons.Stacks(BoonId.VortexRecall) * dt;
                foreach (var e in Enemy.Active)
                    if (e.IsAlive && (e.transform.position - transform.position).sqrMagnitude < vortexRadius * vortexRadius)
                        e.Pull(transform.position, pull);
            }

            for (int i = SoulWisp.All.Count - 1; i >= 0; i--)
            {
                var w = SoulWisp.All[i];
                if ((w.transform.position - transform.position).sqrMagnitude < soulMagnetRadius * soulMagnetRadius)
                    w.Attract(transform);
            }
        }

        void OnCollisionEnter(Collision c)
        {
            if (State != BladeState.Flying) return;
            Vector3 n = Vector3.zero;
            for (int i = 0; i < c.contactCount; i++) n += c.GetContact(i).normal;
            n = Flat(n);
            if (n == Vector3.zero) return;

            Vector3 dir = lastVelocity.sqrMagnitude > 0.01f ? lastVelocity : rb.linearVelocity;
            if (Vector3.Dot(dir, n) < 0f) dir = Vector3.Reflect(dir, n);
            dir = Flat(dir);
            if (dir == Vector3.zero) dir = n;
            rb.linearVelocity = dir * Speed;
            lastVelocity = rb.linearVelocity;
            transform.rotation = Quaternion.LookRotation(dir);
            Bounce(c.GetContact(0).point, n);
        }

        void Bounce(Vector3 point, Vector3 normal)
        {
            var refs = GameRefs.I;
            if (refs != null) Sfx.Play(refs.bounceClips, 0.55f, 1f + Charge * 0.1f);
            CameraRig.Shake(0.12f);

            if (Charge >= MaxCharge)
            {
                FX.Sparks(point, normal, CurrentColor, 10, 6f);
                BeginFall();
                return;
            }
            SetCharge(Charge + 1);
            hitThisPass.Clear();
            flightDeadline = Mathf.Max(flightDeadline, Time.time + bounceExtend);
            FX.Sparks(point, normal, CurrentColor, 14 + Charge * 4, 8f);
            FX.Flash(point, CurrentColor, 4f + Charge, 4f, 0.15f);
            BoonEffects.OnBounce(point, Charge);
            owner.NotifyAction("bounce");
        }

        void CheckHits(Vector3 pos, Vector3 velocity)
        {
            int n = Physics.OverlapSphereNonAlloc(pos, HitRadius, buffer, hitMask, QueryTriggerInteraction.Collide);
            Vector3 dir = velocity.sqrMagnitude > 0.001f ? velocity.normalized : transform.forward;
            for (int i = 0; i < n; i++)
            {
                var target = buffer[i].GetComponentInParent<IBladeTarget>();
                if (target == null || !target.IsAlive || !hitThisPass.Add(target)) continue;

                var hit = new BladeHit
                {
                    damage = Damage,
                    charge = Charge,
                    direction = dir,
                    point = buffer[i].ClosestPoint(pos),
                    source = State == BladeState.Recalling ? HitSource.Recall : HitSource.Blade
                };
                switch (target.OnBladeHit(hit))
                {
                    case BladeHitResult.Blocked:
                        if (State == BladeState.Flying)
                        {
                            Vector3 nrm = Flat(target.BlockNormal);
                            if (nrm == Vector3.zero) nrm = -dir;
                            Vector3 r = Vector3.Reflect(lastVelocity, nrm);
                            if (Vector3.Dot(r, nrm) < 0.2f) r = nrm;
                            rb.linearVelocity = Flat(r) * Speed;
                            lastVelocity = rb.linearVelocity;
                            Bounce(hit.point, nrm);
                            hitThisPass.Add(target); // aynı kalkana arkadan sayılmasın
                        }
                        break;
                    case BladeHitResult.Killed:
                        killsThisThrow++;
                        Impact(hit, true);
                        GameManager.I?.OnBladeMultiKill(killsThisThrow, hit.point);
                        break;
                    case BladeHitResult.Hit:
                        Impact(hit, false);
                        break;
                }
                if (State != BladeState.Flying && State != BladeState.Recalling) break;
            }
        }

        void Impact(BladeHit hit, bool killed)
        {
            var refs = GameRefs.I;
            if (refs != null) Sfx.Play(refs.hitClips, 0.75f, killed ? 0.85f : 1f);
            Color c = State == BladeState.Orbiting ? StormColor : CurrentColor;
            FX.Sparks(hit.point, -hit.direction, c, killed ? 22 : 12, 9f);
            FX.Glow(hit.point, c, killed ? 10 : 5, 3f, 0.4f, 0.3f);
            GameManager.Freeze(killed ? 0.055f + 0.015f * Mathf.Min(Charge, 3) : 0.03f);
            CameraRig.Shake(killed ? 0.22f : 0.12f);
        }

        void SetCharge(int c)
        {
            Charge = c;
            Color color = CurrentColor;
            glow.color = color;
            glow.intensity = 2.5f + c * 1.3f;
            glow.range = 3.5f + c * 0.8f;
            ApplyColor(color, State == BladeState.Held ? 0.5f : 1.2f + c * 0.9f);
        }

        void ApplyColor(Color color, float emission)
        {
            glow.color = color;
            trail.startColor = color;
            trail.endColor = new Color(color.r, color.g, color.b, 0f);
            trail.widthMultiplier = 0.35f + 0.08f * Mathf.Min(Charge, 4);
            foreach (var r in glowRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(EmissionId, color * emission);
                r.SetPropertyBlock(mpb);
            }
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.zero;
        }
    }
}
