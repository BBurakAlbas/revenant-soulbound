using UnityEngine;

namespace Revenant
{
    /// <summary>Meşale/mum ışığı titremesi. Alev parçacıkları sahnede bu objenin çocuğudur.</summary>
    [RequireComponent(typeof(Light))]
    public class TorchFlicker : MonoBehaviour
    {
        public float amount = 0.25f;
        public float speed = 8f;

        Light lightSource;
        float baseIntensity, seed;
        Vector3 basePos;

        void Start()
        {
            lightSource = GetComponent<Light>();
            baseIntensity = lightSource.intensity;
            basePos = transform.localPosition;
            seed = Random.value * 100f;
        }

        void Update()
        {
            float t = Time.time * speed;
            float n = Mathf.PerlinNoise(seed, t);
            lightSource.intensity = baseIntensity * (1f + (n - 0.5f) * 2f * amount);
            transform.localPosition = basePos + new Vector3(
                Mathf.PerlinNoise(seed + 3f, t) - 0.5f, 0f, Mathf.PerlinNoise(seed + 7f, t) - 0.5f) * 0.06f;
        }
    }
}
