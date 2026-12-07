using UnityEngine;

namespace Revenant
{
    /// <summary>Hızla sönen nokta ışık (prefab: FX_Flash).</summary>
    [RequireComponent(typeof(Light))]
    public class LightFlash : MonoBehaviour
    {
        Light lightSource;
        float startIntensity, duration, born;

        public void Init(Color color, float intensity, float range, float d)
        {
            lightSource = GetComponent<Light>();
            lightSource.color = color;
            lightSource.range = range;
            lightSource.intensity = intensity;
            startIntensity = intensity;
            duration = Mathf.Max(0.01f, d);
            born = Time.time;
        }

        void Update()
        {
            if (lightSource == null) return;
            float t = (Time.time - born) / duration;
            lightSource.intensity = startIntensity * (1f - t) * (1f - t);
            if (t >= 1f) Destroy(gameObject);
        }
    }
}
