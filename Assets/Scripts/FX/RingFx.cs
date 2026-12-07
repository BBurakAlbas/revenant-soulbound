using UnityEngine;

namespace Revenant
{
    /// <summary>Yerde genişleyip sönen halka (prefab: FX_Ring).</summary>
    public class RingFx : MonoBehaviour
    {
        public LineRenderer line;

        Color color;
        float radius, duration, width, born;

        public void Init(Color c, float r, float d, float w)
        {
            color = c; radius = r; duration = d; width = w;
            born = Time.time;
            Tick();
        }

        void Update() => Tick();

        void Tick()
        {
            float t = Mathf.Clamp01((Time.time - born) / Mathf.Max(0.01f, duration));
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            FX.SetCircle(line, transform.position, Mathf.Lerp(0.3f, radius, ease));
            var c = color;
            c.a = 1f - t;
            line.startColor = c;
            line.endColor = c;
            line.widthMultiplier = width * (1f - t * 0.6f);
            if (t >= 1f) Destroy(gameObject);
        }
    }
}
