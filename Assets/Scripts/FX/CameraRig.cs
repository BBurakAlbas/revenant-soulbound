using UnityEngine;

namespace Revenant
{
    /// <summary>İzometrik takip kamerası: fareye doğru bakış payı ve travma tabanlı sarsıntı.</summary>
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig I { get; private set; }

        public Transform target;
        public PlayerController player;
        public float distance = 22f;
        public float pitch = 52f;
        public float yaw = 45f;
        public float smoothTime = 0.12f;
        public float lookAhead = 0.22f;
        public float maxLookAhead = 3.5f;
        public float shakeMagnitude = 0.6f;
        public float shakeDecay = 1.8f;

        Vector3 focus, velocity;
        float trauma, seed;

        void Awake()
        {
            I = this;
            seed = Random.value * 100f;
        }

        void Start() => Snap();

        public static void Shake(float amount)
        {
            if (I != null && SaveData.ScreenShake) I.trauma = Mathf.Clamp01(I.trauma + amount);
        }

        /// <summary>Oda geçişlerinde kamerayı yumuşatmadan hedefe ışınla.</summary>
        public void Snap()
        {
            if (target == null) return;
            focus = target.position;
            velocity = Vector3.zero;
            Apply(Vector3.zero, 0f);
        }

        void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.unscaledDeltaTime;

            Vector3 desired = target.position;
            if (player != null && !player.IsDead && !GameManager.InputBlocked)
            {
                Vector3 off = player.AimPoint - target.position;
                off.y = 0f;
                desired += Vector3.ClampMagnitude(off * lookAhead, maxLookAhead);
            }
            focus = Vector3.SmoothDamp(focus, desired, ref velocity, smoothTime, Mathf.Infinity, dt);

            trauma = Mathf.Max(0f, trauma - shakeDecay * dt);
            float s = trauma * trauma * shakeMagnitude;
            float t = Time.unscaledTime * 25f;
            Vector3 shake = new Vector3(
                Mathf.PerlinNoise(seed, t) - 0.5f,
                Mathf.PerlinNoise(seed + 1f, t) - 0.5f,
                Mathf.PerlinNoise(seed + 2f, t) - 0.5f) * 2f * s;
            Apply(shake, (Mathf.PerlinNoise(seed + 3f, t) - 0.5f) * s * 4f);
        }

        void Apply(Vector3 shake, float roll)
        {
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(focus - rot * Vector3.forward * distance + shake,
                rot * Quaternion.Euler(0f, 0f, roll));
        }
    }
}
