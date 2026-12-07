using UnityEngine;

namespace Revenant
{
    /// <summary>Saldırı öncesi yerde büyüyen uyarı halkası (prefab: FX_Telegraph).</summary>
    public class TelegraphRing : MonoBehaviour
    {
        public LineRenderer outer;
        public LineRenderer inner;

        float radius, duration, born;
        Color color;

        public static TelegraphRing Create(Vector3 center, float radius, float duration, Color color)
        {
            var lib = FxLibrary.I;
            if (lib == null || lib.telegraphPrefab == null) return null;
            var t = Instantiate(lib.telegraphPrefab, new Vector3(center.x, 0.06f, center.z), Quaternion.identity);
            t.radius = radius;
            t.duration = Mathf.Max(0.05f, duration);
            t.color = color;
            t.born = Time.time;
            FX.SetCircle(t.outer, t.transform.position, radius);
            t.Update();
            return t;
        }

        void Update()
        {
            float t = Mathf.Clamp01((Time.time - born) / duration);
            FX.SetCircle(inner, transform.position, Mathf.Lerp(0.2f, radius, t));
            var c = color;
            c.a = 0.4f + 0.6f * t * (0.75f + 0.25f * Mathf.Sin(Time.time * 30f));
            inner.startColor = inner.endColor = c;
            outer.startColor = outer.endColor = new Color(color.r, color.g, color.b, 0.5f + 0.5f * t);
        }

        public void Release()
        {
            if (this != null) Destroy(gameObject);
        }
    }
}
