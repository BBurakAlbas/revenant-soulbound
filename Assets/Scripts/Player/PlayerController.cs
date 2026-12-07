using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace Revenant
{
    /// <summary>
    /// Hortlak: WASD kameraya göre hareket, fareyle nişan (Raycast/Plane), Sol tık fırlat, Sağ tık geri çağır,
    /// Space atılma (şarjlı), E ruh sıçraması, Q ruh fırtınası (öfke dolunca).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Hareket")]
        public float moveSpeed = 6.5f;
        public float turnSpeed = 18f;

        [Header("Atılma")]
        public float dashDistance = 5f;
        public float dashDuration = 0.2f;
        public float dashRecharge = 1.1f;

        [Header("Can / Ruh / Öfke")]
        public float maxHealth = 100f;
        public float maxSoul = 100f;
        public float teleportCost = 35f;
        public float teleportRadius = 3.8f;
        public float maxWrath = 100f;
        public float stormDuration = 4f;

        [Header("Kılıç")]
        public float aimHeight = 1f;
        public float perfectCatchWindow = 0.18f;

        [Header("Referanslar")]
        public Animator animator;
        public Transform hand;
        public SoulBlade blade;
        public LineRenderer aimLine;
        public GameObject stormAura;

        public float Health { get; private set; }
        public float Soul { get; private set; }
        public float Wrath { get; private set; }
        public bool IsDead { get; private set; }
        public Vector3 AimPoint { get; private set; }
        public Vector3 AimDirection { get; private set; }
        public int DashCharges { get; private set; }
        public float DashRechargeProgress => DashCharges >= MaxDashCharges ? 1f : 1f - Mathf.Clamp01((dashRechargeAt - Time.time) / DashRechargeTime);
        public bool IsInvulnerable => dashing || Time.time < invulnerableUntil;
        public Vector3 HandPosition => hand != null ? hand.position : transform.position + Vector3.up;

        public float MaxHealth => maxHealth + MetaUpgrades.MaxHealthBonus + (Boons != null ? Boons.MaxHealthBonus : 0f);
        public float TeleportCost => Mathf.Max(10f, teleportCost - (Boons != null ? Boons.TeleportCostReduction : 0f));
        public int MaxDashCharges => 1 + (Boons != null ? Boons.ExtraDashCharges : 0);
        public bool WrathReady => Wrath >= maxWrath;
        float DashRechargeTime => dashRecharge * MetaUpgrades.DashRechargeMultiplier;

        /// <summary>Eğitim adımları için: "move", "throw", "recall", "catch", "perfect", "bounce", "dash", "teleport", "storm".</summary>
        public event Action<string> ActionPerformed;

        static readonly int MoveX = Animator.StringToHash("MoveX");
        static readonly int MoveZ = Animator.StringToHash("MoveZ");
        static readonly Color TeleportColor = new Color(0.6f, 0.35f, 1f);
        static readonly Color StormColor = new Color(1f, 0.9f, 0.6f);
        static BoonSystem Boons => BoonSystem.I;

        CharacterController cc;
        Camera cam;
        Vector3 moveInput;
        bool dashing, recallPose, reviveUsed;
        float dashRechargeAt, invulnerableUntil, upperUntil, upperWeight, lastThrowPress = -10f;
        int enemyMask;
        readonly Vector3[] aimPoints = new Vector3[5];
        readonly Collider[] buffer = new Collider[32];
        readonly HashSet<Enemy> dashHits = new HashSet<Enemy>();

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            AimDirection = transform.forward;
            AimPoint = transform.position + transform.forward * 3f;
        }

        void Start()
        {
            cam = Camera.main;
            enemyMask = Layers.EnemyMask;
            Health = MaxHealth;
            Soul = Mathf.Min(maxSoul, teleportCost + MetaUpgrades.StartSoulBonus);
            DashCharges = MaxDashCharges;
            if (blade != null) blade.Bind(this, hand);
            if (stormAura != null) stormAura.SetActive(false);
        }

        void Update()
        {
            RechargeDashes();
            if (IsDead || GameManager.InputBlocked)
            {
                ShowAimLine(false);
                if (!IsDead) animator.SetFloat(MoveZ, 0f, 0.1f, Time.unscaledDeltaTime);
                return;
            }

            ReadInput(out bool throwPressed, out bool recallPressed, out bool dashPressed, out bool teleportPressed, out bool stormPressed);

            if (!dashing)
            {
                float speed = moveSpeed * (blade != null && blade.IsStorming ? 1.25f : 1f);
                cc.Move((moveInput * speed + Vector3.down * 4f) * Time.deltaTime);
                var look = Quaternion.LookRotation(AimDirection);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
                if (moveInput.sqrMagnitude > 0.1f) NotifyAction("move");
            }

            Vector3 local = transform.InverseTransformDirection(moveInput);
            animator.SetFloat(MoveX, local.x, 0.08f, Time.deltaTime);
            animator.SetFloat(MoveZ, local.z, 0.08f, Time.deltaTime);

            if (throwPressed) PressThrow();
            if (recallPressed) RecallBlade();
            if (dashPressed) TryDash();
            if (teleportPressed) TryTeleport();
            if (stormPressed) TryStorm();

            UpdateUpperBody();
            ShowAimLine(blade != null && blade.State == BladeState.Held);
        }

        void ReadInput(out bool throwPressed, out bool recallPressed, out bool dashPressed, out bool teleportPressed, out bool stormPressed)
        {
            throwPressed = recallPressed = dashPressed = teleportPressed = stormPressed = false;
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            Vector2 mv = Vector2.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) mv.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) mv.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) mv.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) mv.x -= 1f;
                dashPressed = kb.spaceKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame;
                teleportPressed = kb.eKey.wasPressedThisFrame;
                stormPressed = kb.qKey.wasPressedThisFrame;
            }

            Vector3 fwd = Vector3.forward, right = Vector3.right;
            if (cam != null)
            {
                fwd = cam.transform.forward; fwd.y = 0f; fwd.Normalize();
                right = cam.transform.right; right.y = 0f; right.Normalize();
            }
            moveInput = Vector3.ClampMagnitude(fwd * mv.y + right * mv.x, 1f);

            if (mouse != null && cam != null)
            {
                // Fare ışını kılıcın uçuş yüksekliğindeki düzlemle kesişir: kılıç imlecin altından geçer.
                Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
                var plane = new Plane(Vector3.up, new Vector3(0f, aimHeight, 0f));
                if (plane.Raycast(ray, out float enter))
                {
                    Vector3 p = ray.GetPoint(enter);
                    AimPoint = new Vector3(p.x, 0f, p.z);
                }
                throwPressed = mouse.leftButton.wasPressedThisFrame;
                recallPressed = mouse.rightButton.wasPressedThisFrame;
            }

            Vector3 aim = AimPoint - transform.position;
            aim.y = 0f;
            if (aim.sqrMagnitude > 0.04f) AimDirection = aim.normalized;
        }

        public void NotifyAction(string action) => ActionPerformed?.Invoke(action);

        // ---------------------------------------------------------------- kılıç

        float PerfectWindow => perfectCatchWindow * (Boons != null ? Boons.PerfectWindowMultiplier : 1f);

        void PressThrow()
        {
            lastThrowPress = Time.time;
            if (blade == null || blade.State != BladeState.Held) return;
            bool perfect = Time.time - blade.LastCatchTime <= PerfectWindow;
            Throw(perfect);
        }

        void Throw(bool perfect)
        {
            int startCharge = perfect ? (Boons != null ? Boons.PerfectChargeBonus : 1) : 0;
            blade.Throw(AimDirection, startCharge);
            PlayUpper("Throw", 0.45f, 0.15f);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.throwClips, 0.7f);
            NotifyAction("throw");
            if (perfect)
            {
                HUD.I?.Popup(transform.position + Vector3.up * 2.4f, "KUSURSUZ!", blade.CurrentColor, 34);
                FX.Glow(HandPosition, blade.CurrentColor, 14, 3f, 0.35f, 0.4f);
                GameManager.I?.AddBonus(50);
                NotifyAction("perfect");
            }
        }

        /// <summary>Testler ve yapay girdi için: verilen noktaya fırlat.</summary>
        public void ThrowAt(Vector3 worldPoint)
        {
            Vector3 d = worldPoint - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f)
            {
                AimDirection = d.normalized;
                AimPoint = new Vector3(worldPoint.x, 0f, worldPoint.z);
                transform.rotation = Quaternion.LookRotation(AimDirection);
            }
            PressThrow();
        }

        public void RecallBlade()
        {
            if (blade == null) return;
            if (blade.State == BladeState.Flying || blade.State == BladeState.Falling || blade.State == BladeState.Stuck)
            {
                blade.Recall();
                recallPose = false;
                if (GameRefs.I != null) Sfx.Play(GameRefs.I.recallClips, 0.6f);
                NotifyAction("recall");
            }
        }

        /// <summary>Kılıç ele döndüğünde. Dönüşten hemen önce sol tık basıldıysa kusursuz yakalayış.</summary>
        public void OnBladeCaught()
        {
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.catchClips, 0.6f);
            FX.Glow(HandPosition, blade.CurrentColor, 6, 2f, 0.3f, 0.25f);
            NotifyAction("catch");
            if (!IsDead && Time.time - lastThrowPress <= PerfectWindow)
            {
                lastThrowPress = -10f;
                Throw(true);
            }
        }

        // ---------------------------------------------------------------- yetenekler

        void RechargeDashes()
        {
            if (DashCharges >= MaxDashCharges)
            {
                dashRechargeAt = Time.time + DashRechargeTime;
                return;
            }
            if (Time.time >= dashRechargeAt)
            {
                DashCharges++;
                dashRechargeAt = Time.time + DashRechargeTime;
            }
        }

        public void RefillDashes() => DashCharges = MaxDashCharges;

        void TryDash()
        {
            if (dashing || DashCharges <= 0) return;
            DashCharges--;
            if (DashCharges == MaxDashCharges - 1) dashRechargeAt = Time.time + DashRechargeTime;
            Vector3 dir = moveInput.sqrMagnitude > 0.01f ? moveInput.normalized : AimDirection;
            StartCoroutine(Dash(dir));
        }

        IEnumerator Dash(Vector3 dir)
        {
            dashing = true;
            dashHits.Clear();
            transform.rotation = Quaternion.LookRotation(dir);
            animator.speed = 2f;
            animator.CrossFadeInFixedTime("Dodge_Forward", 0.05f, 0, 0.1f);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.dashClips, 0.7f);
            NotifyAction("dash");

            float t = 0f, speed = dashDistance / dashDuration;
            while (t < dashDuration)
            {
                cc.Move((dir * speed + Vector3.down * 4f) * Time.deltaTime);
                FX.Glow(transform.position + Vector3.up, new Color(0.3f, 0.8f, 1f), 2, 0.5f, 0.6f, 0.35f);
                BoonEffects.OnDashTick(transform.position, dashHits);
                t += Time.deltaTime;
                yield return null;
            }
            dashing = false;
            invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + 0.1f);
            yield return new WaitForSeconds(0.12f);
            animator.speed = 1f;
            if (!IsDead) animator.CrossFadeInFixedTime("Locomotion", 0.15f, 0);
        }

        /// <summary>Ruh Sıçraması: kılıcın olduğu yere ışınlan, çevreye şok dalgası vur.</summary>
        public bool TryTeleport()
        {
            if (IsDead || blade == null || blade.State == BladeState.Held || blade.IsStorming) return false;
            if (Soul < TeleportCost)
            {
                HUD.I?.SoulDenied();
                return false;
            }
            Vector3 target = blade.GroundPoint;
            if (!NavMesh.SamplePosition(target, out var navHit, 3f, NavMesh.AllAreas)) return false;
            target = navHit.position;

            Soul -= TeleportCost;
            int charge = blade.Charge;
            Vector3 from = transform.position;
            FX.Glow(from + Vector3.up, TeleportColor, 30, 5f, 0.5f, 0.5f, 0.3f);
            FX.Flash(from + Vector3.up, TeleportColor, 6f, 5f, 0.3f);

            Warp(new Vector3(target.x, from.y, target.z));
            blade.CatchInstant();
            invulnerableUntil = Time.time + 0.45f;

            float radius = teleportRadius * (Boons != null ? Boons.TeleportRadiusMultiplier : 1f);
            float stun = Boons != null ? Boons.TeleportStun : 0f;
            int kills = BoonEffects.Area(target, radius, 2 + charge, HitSource.Shockwave, stun);
            if (kills >= 2) GameManager.I?.OnBladeMultiKill(kills, target);

            // büyü kürelerini de şok dalgası söndürür
            int n = Physics.OverlapSphereNonAlloc(target, radius, buffer, enemyMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var orb = buffer[i].GetComponent<MageOrb>();
                if (orb != null) orb.OnBladeHit(default);
            }

            FX.Ring(target, TeleportColor, radius, 0.35f);
            FX.Glow(target + Vector3.up, TeleportColor, 40, 7f, 0.5f, 0.5f, 0.2f);
            FX.Flash(target + Vector3.up, TeleportColor, 8f, 7f, 0.35f);
            FX.Debris(target, new Color(0.45f, 0.4f, 0.35f), 16, 5f);
            CameraRig.Shake(0.5f);
            GameManager.Freeze(0.06f);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.teleportClips, 0.8f);
            PlayUpper("1H_Melee_Attack_Chop", 0.5f, 0.25f);
            NotifyAction("teleport");
            return true;
        }

        /// <summary>Ruh Fırtınası: öfke dolunca kılıç etrafında döner.</summary>
        public bool TryStorm()
        {
            if (IsDead || blade == null || blade.IsStorming) return false;
            if (!WrathReady)
            {
                HUD.I?.Popup(transform.position + Vector3.up * 2.6f, "ÖFKE DOLMADI", new Color(0.8f, 0.5f, 0.4f), 22, 0.6f);
                return false;
            }
            Wrath = 0f;
            blade.StartStorm(stormDuration + (Boons != null ? Boons.StormDurationBonus : 0f));
            if (stormAura != null) stormAura.SetActive(true);
            FX.Ring(transform.position, StormColor, 4f, 0.4f);
            FX.Glow(transform.position + Vector3.up, StormColor, 40, 6f, 0.5f, 0.6f, 0.4f);
            FX.Flash(transform.position + Vector3.up, StormColor, 8f, 8f, 0.4f);
            CameraRig.Shake(0.5f);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.stormClips, 1f, 0.9f);
            HUD.I?.Popup(transform.position + Vector3.up * 3f, "RUH FIRTINASI", StormColor, 40);
            PlayUpper("1H_Melee_Attack_Chop", 0.4f, 0f);
            NotifyAction("storm");
            return true;
        }

        public void OnStormEnded()
        {
            if (stormAura != null) stormAura.SetActive(false);
        }

        public void AddWrath(float amount, bool raw = false)
        {
            if (IsDead || (blade != null && blade.IsStorming)) return;
            bool wasReady = WrathReady;
            float mul = raw || Boons == null ? 1f : Boons.WrathGainMultiplier;
            Wrath = Mathf.Min(maxWrath, Wrath + amount * mul);
            if (!wasReady && WrathReady)
            {
                HUD.I?.Popup(transform.position + Vector3.up * 3f, "ÖFKE DOLU  ·  Q", StormColor, 30);
                if (GameRefs.I != null) Sfx.Play(GameRefs.I.boonClips, 0.6f, 1.2f);
            }
        }

        // ---------------------------------------------------------------- can

        public void TakeDamage(float amount, Vector3 source)
        {
            if (IsDead || IsInvulnerable) return;
            Health = Mathf.Max(0f, Health - amount);
            invulnerableUntil = Time.time + 0.7f;
            Vector3 k = transform.position - source;
            k.y = 0f;
            if (k.sqrMagnitude > 0.01f) cc.Move(k.normalized * 0.6f);

            CameraRig.Shake(0.45f);
            HUD.I?.DamageFlash();
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.playerHurtClips, 0.8f);
            FX.Sparks(transform.position + Vector3.up, k, new Color(1f, 0.2f, 0.15f), 14, 6f);

            if (Health <= 0f)
            {
                if (GameSession.Mode == GameMode.Tutorial) StartCoroutine(Revive(1f, false));
                else if (MetaUpgrades.HasResurrection && !reviveUsed) StartCoroutine(Revive(0.5f, true));
                else Die();
            }
            else PlayUpper("Hit_A", 0.35f, 0f);
        }

        IEnumerator Revive(float healthFraction, bool consume)
        {
            if (consume) reviveUsed = true;
            invulnerableUntil = Time.time + 3f;
            GameManager.Freeze(0.3f);
            HUD.I?.Banner("YENİDEN DOĞUŞ", "Ruh bedene geri döndü", 1.6f);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.reviveClips, 1f);
            yield return new WaitForSecondsRealtime(0.3f);
            Health = MaxHealth * healthFraction;
            BoonEffects.Area(transform.position, 5f, 3, HitSource.Shockwave, 1.5f);
            FX.Ring(transform.position, SoulWisp.SoulColor, 5f, 0.5f);
            FX.Glow(transform.position + Vector3.up, SoulWisp.SoulColor, 60, 7f, 0.6f, 0.8f, 0.5f);
            FX.Flash(transform.position + Vector3.up, SoulWisp.SoulColor, 10f, 10f, 0.6f);
            CameraRig.Shake(0.6f);
        }

        public void Heal(float amount)
        {
            if (!IsDead) Health = Mathf.Min(MaxHealth, Health + amount);
        }

        public void AddSoul(float amount) => Soul = Mathf.Min(maxSoul, Soul + amount);

        /// <summary>Yeni lütuf alındığında anlık etkiler.</summary>
        public void OnBoonsChanged(BoonId id)
        {
            switch (id)
            {
                case BoonId.BoneArmor: Heal(25f); break;
                case BoonId.SecondWind: DashCharges = Mathf.Min(MaxDashCharges, DashCharges + 1); break;
                case BoonId.HeavyCurse: if (blade != null) blade.RefreshStats(); break;
            }
        }

        void Die()
        {
            IsDead = true;
            StopAllCoroutines();
            dashing = false;
            animator.speed = 1f;
            animator.SetLayerWeight(1, 0f);
            animator.CrossFadeInFixedTime("Death_A", 0.1f, 0);
            ShowAimLine(false);
            if (stormAura != null) stormAura.SetActive(false);
            GameManager.I?.OnPlayerDied();
        }

        public void Celebrate()
        {
            animator.SetLayerWeight(1, 0f);
            animator.CrossFadeInFixedTime("Cheer", 0.2f, 0);
            ShowAimLine(false);
        }

        /// <summary>Oda geçişi: oyuncuyu yeni odanın başlangıç noktasına taşı.</summary>
        public void PlaceAt(Vector3 position, Quaternion rotation)
        {
            Warp(position);
            transform.rotation = rotation;
            AimDirection = rotation * Vector3.forward;
            AimPoint = position + AimDirection * 3f;
            if (blade != null && blade.State != BladeState.Held && !blade.IsStorming) blade.CatchInstant();
            invulnerableUntil = Time.time + 1f;
            RefillDashes();
            animator.CrossFadeInFixedTime("Locomotion", 0.1f, 0);
        }

        void Warp(Vector3 position)
        {
            cc.enabled = false;
            transform.position = position;
            cc.enabled = true;
        }

        // ---------------------------------------------------------------- animasyon / nişan çizgisi

        void PlayUpper(string state, float hold, float offset)
        {
            animator.CrossFadeInFixedTime(state, 0.06f, 1, offset);
            upperUntil = Time.time + hold;
            upperWeight = 1f;
            animator.SetLayerWeight(1, 1f);
        }

        void UpdateUpperBody()
        {
            bool recalling = blade != null && blade.State == BladeState.Recalling;
            if (recalling && !recallPose && Time.time >= upperUntil)
            {
                animator.CrossFadeInFixedTime("1H_Ranged_Aiming", 0.1f, 1);
                recallPose = true;
            }
            if (!recalling) recallPose = false;
            float target = Time.time < upperUntil || recalling ? 1f : 0f;
            upperWeight = Mathf.MoveTowards(upperWeight, target, Time.deltaTime * 5f);
            animator.SetLayerWeight(1, upperWeight);
        }

        /// <summary>Elde kılıç varken ilk sekmeleri gösteren nişan çizgisi.</summary>
        void ShowAimLine(bool show)
        {
            if (aimLine == null) return;
            aimLine.enabled = show;
            if (!show) return;

            Vector3 dir = AimDirection;
            Vector3 p = transform.position + Vector3.up * aimHeight + dir * 0.5f;
            aimPoints[0] = p;
            int n = 1;
            float remain = 14f;
            int envMask = Layers.EnvironmentMask;
            for (int b = 0; b < 3 && remain > 0.01f && n < aimPoints.Length; b++)
            {
                if (Physics.SphereCast(p, 0.25f, dir, out var hit, remain, envMask, QueryTriggerInteraction.Ignore))
                {
                    p += dir * hit.distance;
                    remain -= hit.distance;
                    aimPoints[n++] = p;
                    Vector3 nrm = hit.normal;
                    nrm.y = 0f;
                    if (nrm.sqrMagnitude < 1e-4f) break;
                    dir = Vector3.Reflect(dir, nrm.normalized);
                }
                else
                {
                    p += dir * remain;
                    remain = 0f;
                    aimPoints[n++] = p;
                }
            }
            aimLine.positionCount = n;
            for (int i = 0; i < n; i++) aimLine.SetPosition(i, aimPoints[i]);
        }
    }
}
