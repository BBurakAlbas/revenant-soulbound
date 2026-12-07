using System.Collections.Generic;
using UnityEngine;

namespace Revenant
{
    /// <summary>Ölen iskeletten çıkan ruh (prefab: FX_SoulWisp). Oyuncuya yaklaşınca ya da geri dönen kılıç değince çekilir.</summary>
    public class SoulWisp : MonoBehaviour
    {
        public static readonly List<SoulWisp> All = new List<SoulWisp>();
        public static readonly Color SoulColor = new Color(0.35f, 1f, 0.85f);

        public float soulAmount = 12f;
        public float healAmount = 4f;
        public float pickupRadius = 3.2f;
        public float lifetime = 14f;
        public ParticleSystem trail;
        public Light glow;

        Vector3 velocity;
        Transform follow;
        PlayerController player;
        float born, seed;
        bool collected;

        public static void Spawn(Vector3 pos, int count)
        {
            var lib = FxLibrary.I;
            if (lib == null || lib.wispPrefab == null) return;
            for (int i = 0; i < count; i++)
            {
                var w = Instantiate(lib.wispPrefab, pos + Random.insideUnitSphere * 0.3f, Quaternion.identity);
                Vector2 r = Random.insideUnitCircle.normalized * Random.Range(2f, 4f);
                w.velocity = new Vector3(r.x, Random.Range(3f, 5f), r.y);
            }
        }

        void Awake()
        {
            All.Add(this);
            born = Time.time;
            seed = Random.value * 10f;
        }

        void Start() => player = GameManager.I != null ? GameManager.I.player : null;

        void OnDestroy() => All.Remove(this);

        public void Attract(Transform t)
        {
            if (!collected && follow == null) follow = t;
        }

        void Update()
        {
            if (collected) return;
            float dt = Time.deltaTime;
            float age = Time.time - born;
            Vector3 pos = transform.position;

            if (follow == null && player != null && !player.IsDead && age > 0.5f)
            {
                Vector3 d = player.transform.position - pos;
                d.y = 0f;
                if (d.magnitude < pickupRadius) follow = player.transform;
            }

            if (follow != null && player != null)
            {
                Vector3 target = follow == player.transform ? player.transform.position + Vector3.up * 1.1f : follow.position;
                velocity = Vector3.MoveTowards(velocity, (target - pos).normalized * 18f, 70f * dt);
                pos += velocity * dt;
                if ((player.transform.position + Vector3.up * 1.1f - pos).magnitude < 0.9f)
                {
                    transform.position = pos;
                    Collect();
                    return;
                }
            }
            else
            {
                velocity = Vector3.Lerp(velocity, Vector3.zero, 3f * dt);
                pos += velocity * dt;
                float hover = 1f + Mathf.Sin((Time.time + seed) * 3f) * 0.15f;
                pos.y = Mathf.Lerp(pos.y, hover, 4f * dt);
                if (age > lifetime)
                {
                    Fade();
                    return;
                }
            }
            transform.position = pos;
        }

        void Collect()
        {
            collected = true;
            float mul = BoonSystem.I != null ? BoonSystem.I.SoulGainMultiplier : 1f;
            player.AddSoul(soulAmount * mul);
            player.Heal(healAmount);
            if (GameRefs.I != null) Sfx.Play(GameRefs.I.soulClips, 0.4f, 1f + Random.Range(0f, 0.3f));
            FX.Glow(transform.position, SoulColor, 10, 2f, 0.3f, 0.35f);
            Fade();
        }

        void Fade()
        {
            collected = true;
            if (trail != null) trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (glow != null) glow.enabled = false;
            Destroy(gameObject, 0.5f);
        }
    }
}
