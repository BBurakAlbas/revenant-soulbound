using UnityEngine;

namespace Revenant
{
    /// <summary>Ana menü dekorunda yavaşça salınan kamera.</summary>
    public class MenuCamera : MonoBehaviour
    {
        public Transform focus;
        public float distance = 9f;
        public float height = 3.2f;
        public float baseYaw = 200f;
        public float swing = 10f;
        public float speed = 0.12f;

        void LateUpdate()
        {
            if (focus == null) return;
            float yaw = baseYaw + Mathf.Sin(Time.time * speed) * swing;
            Vector3 offset = Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, -distance);
            transform.position = focus.position + offset + Vector3.up * (height + Mathf.Sin(Time.time * speed * 1.7f) * 0.2f);
            transform.LookAt(focus.position + Vector3.up * 1.2f);
        }
    }
}
