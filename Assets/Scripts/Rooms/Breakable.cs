using UnityEngine;

namespace Revenant
{
    /// <summary>Kılıçla kırılan fıçı/sandık. Bazen ruh bırakır. Oda yeniden kullanıldığında geri gelir.</summary>
    public class Breakable : MonoBehaviour, IBladeTarget
    {
        public GameObject visual;
        [Range(0f, 1f)] public float soulChance = 0.35f;
        public Color debrisColor = new Color(0.55f, 0.4f, 0.25f);

        bool broken;
        Collider col;

        public bool IsAlive => !broken;
        public Vector3 BlockNormal => Vector3.zero;

        void Awake() => col = GetComponent<Collider>();

        public BladeHitResult OnBladeHit(BladeHit hit)
        {
            if (broken) return BladeHitResult.Ignored;
            broken = true;
            visual.SetActive(false);
            if (col != null) col.enabled = false;
            Vector3 p = transform.position + Vector3.up * 0.6f;
            FX.Debris(p, debrisColor, 22, 6f);
            FX.Sparks(p, hit.direction, new Color(1f, 0.8f, 0.5f), 8, 5f);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.breakClips, 0.7f);
            if (Random.value < soulChance) SoulWisp.Spawn(p, 1);
            GameManager.I?.AddBonus(10);
            return BladeHitResult.Hit;
        }

        public void Restore()
        {
            broken = false;
            if (visual != null) visual.SetActive(true);
            if (col != null) col.enabled = true;
        }
    }
}
