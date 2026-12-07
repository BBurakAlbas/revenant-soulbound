using UnityEngine;

namespace Revenant
{
    /// <summary>İki nokta arasında titreyen şimşek çizgisi (prefab: FX_Lightning).</summary>
    public class LightningFx : MonoBehaviour
    {
        public LineRenderer line;
        public Light glow;
        public float life = 0.2f;

        Vector3 from, to;
        Color color;
        float born;

        public void Show(Vector3 a, Vector3 b, Color c)
        {
            from = a; to = b; color = c;
            born = Time.time;
            transform.position = (a + b) * 0.5f;
            if (glow != null) glow.color = c;
            Jitter();
        }

        void Update()
        {
            float t = (Time.time - born) / life;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            Jitter();
            var c = color;
            c.a = 1f - t;
            line.startColor = line.endColor = c;
            if (glow != null) glow.intensity = 4f * (1f - t);
        }

        void Jitter()
        {
            int n = line.positionCount;
            Vector3 side = Vector3.Cross((to - from).normalized, Vector3.up);
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)(n - 1);
                Vector3 p = Vector3.Lerp(from, to, k);
                if (i > 0 && i < n - 1) p += side * Random.Range(-0.35f, 0.35f) + Vector3.up * Random.Range(-0.25f, 0.25f);
                line.SetPosition(i, p);
            }
        }
    }
}
