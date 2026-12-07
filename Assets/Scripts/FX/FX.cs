using UnityEngine;

namespace Revenant
{
    /// <summary>Efekt kısayolları. Parçacıklar sahnedeki paylaşımlı sistemlere Emit ile basılır.</summary>
    public static class FX
    {
        static FxLibrary Lib => FxLibrary.I;

        static void Emit(ParticleSystem ps, Vector3 pos, Vector3 velocity, Color color, float size, float life)
        {
            var ep = new ParticleSystem.EmitParams
            {
                position = pos,
                velocity = velocity,
                startColor = color,
                startSize = size,
                startLifetime = life
            };
            ps.Emit(ep, 1);
        }

        /// <summary>Yumuşak parlayan küre patlaması.</summary>
        public static void Glow(Vector3 pos, Color color, int count, float speed, float size, float life, float upward = 0f)
        {
            if (Lib == null || Lib.glow == null) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 d = Random.onUnitSphere;
                d.y = d.y * 0.5f + upward;
                Emit(Lib.glow, pos, d * speed * Random.Range(0.3f, 1f), color,
                    size * Random.Range(0.6f, 1.3f), life * Random.Range(0.6f, 1.2f));
            }
        }

        /// <summary>Normal yönüne saçılan kıvılcımlar.</summary>
        public static void Sparks(Vector3 pos, Vector3 normal, Color color, int count, float speed)
        {
            if (Lib == null || Lib.spark == null) return;
            if (normal.sqrMagnitude < 0.001f) normal = Vector3.up;
            normal.Normalize();
            for (int i = 0; i < count; i++)
            {
                Vector3 d = (normal + Random.insideUnitSphere * 0.9f + Vector3.up * 0.3f).normalized;
                Emit(Lib.spark, pos, d * speed * Random.Range(0.4f, 1.1f), color,
                    Random.Range(0.05f, 0.12f), Random.Range(0.2f, 0.45f));
            }
        }

        /// <summary>Yere düşen toz/kemik kırıntısı.</summary>
        public static void Debris(Vector3 pos, Color color, int count, float speed)
        {
            if (Lib == null || Lib.debris == null) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 d = Random.insideUnitSphere;
                d.y = Mathf.Abs(d.y) + 0.6f;
                Emit(Lib.debris, pos + Random.insideUnitSphere * 0.3f, d * speed * Random.Range(0.4f, 1f), color,
                    Random.Range(0.08f, 0.2f), Random.Range(0.5f, 1f));
            }
        }

        public static void Ring(Vector3 pos, Color color, float radius, float duration, float width = 0.35f)
        {
            if (Lib == null || Lib.ringPrefab == null) return;
            var r = Object.Instantiate(Lib.ringPrefab, new Vector3(pos.x, 0.08f, pos.z), Quaternion.identity);
            r.Init(color, radius, duration, width);
        }

        public static void Flash(Vector3 pos, Color color, float intensity, float range, float duration)
        {
            if (Lib == null || Lib.flashPrefab == null) return;
            var f = Object.Instantiate(Lib.flashPrefab, pos, Quaternion.identity);
            f.Init(color, intensity, range, duration);
        }

        public static void Lightning(Vector3 from, Vector3 to, Color color)
        {
            if (Lib == null || Lib.lightningPrefab == null) return;
            var l = Object.Instantiate(Lib.lightningPrefab);
            l.Show(from, to, color);
        }

        public static void SetCircle(LineRenderer lr, Vector3 center, float radius)
        {
            int n = lr.positionCount;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                lr.SetPosition(i, center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius);
            }
        }
    }
}
