using UnityEngine;

namespace Revenant
{
    /// <summary>
    /// Diken tuzağı: belli aralıkla titrer, sonra dikenler çıkar ve üstündeki herkese (iskeletler dahil) vurur.
    /// Düşmanları tuzağa çekmek bir taktiktir.
    /// </summary>
    public class SpikeTrap : MonoBehaviour
    {
        public Transform spikes;
        public float halfSize = 1.8f;
        public float idleTime = 2.2f;
        public float warnTime = 0.6f;
        public float activeTime = 0.7f;
        public float playerDamage = 15f;
        public int enemyDamage = 2;
        public float offset;

        enum Phase { Down, Warn, Up }

        Phase phase;
        float phaseEnd;
        bool armed;
        Vector3 downPos, upPos;
        bool dealt;

        void Awake()
        {
            if (spikes == null)
            {
                enabled = false;
                return;
            }
            upPos = spikes.localPosition;
            downPos = upPos + Vector3.down * 1.9f;
            spikes.localPosition = downPos;
        }

        public void SetArmed(bool value)
        {
            if (spikes == null) return;
            armed = value;
            phase = Phase.Down;
            phaseEnd = Time.time + idleTime * 0.5f + offset;
            spikes.localPosition = downPos;
        }

        void Update()
        {
            if (!armed) return;
            Vector3 target = downPos;
            switch (phase)
            {
                case Phase.Down:
                    if (Time.time >= phaseEnd) { phase = Phase.Warn; phaseEnd = Time.time + warnTime; }
                    break;
                case Phase.Warn:
                    target = downPos + Vector3.up * (0.45f + Mathf.Sin(Time.time * 60f) * 0.05f);
                    if (Time.time >= phaseEnd)
                    {
                        phase = Phase.Up;
                        phaseEnd = Time.time + activeTime;
                        dealt = false;
                        if (GameRefs.I != null) Sfx.Play(GameRefs.I.trapClips, 0.5f, 1.1f);
                        FX.Debris(transform.position, new Color(0.4f, 0.35f, 0.3f), 8, 3f);
                    }
                    break;
                case Phase.Up:
                    target = upPos;
                    if (!dealt) Strike();
                    if (Time.time >= phaseEnd) { phase = Phase.Down; phaseEnd = Time.time + idleTime; }
                    break;
            }
            spikes.localPosition = Vector3.Lerp(spikes.localPosition, target, 1f - Mathf.Exp(-25f * Time.deltaTime));
        }

        void Strike()
        {
            dealt = true;
            var player = GameManager.I != null ? GameManager.I.player : null;
            if (player != null && Inside(player.transform.position)) player.TakeDamage(playerDamage, transform.position);
            foreach (var e in new System.Collections.Generic.List<Enemy>(Enemy.Active))
            {
                if (!e.IsAlive || e.kind == EnemyKind.Boss || !Inside(e.transform.position)) continue;
                e.OnBladeHit(new BladeHit
                {
                    damage = enemyDamage,
                    direction = Vector3.up,
                    point = e.transform.position + Vector3.up,
                    source = HitSource.Trap,
                    unblockable = true
                });
            }
        }

        bool Inside(Vector3 p)
        {
            Vector3 d = p - transform.position;
            return Mathf.Abs(d.x) < halfSize && Mathf.Abs(d.z) < halfSize;
        }
    }
}
