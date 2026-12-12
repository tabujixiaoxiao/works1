using UnityEngine;

namespace ArenaDemo
{
    public class CameraShake : MonoBehaviour
    {
        public static CameraShake Instance { get; private set; }

        float startTime;
        float shakeDuration;
        float strength;

        void Awake() { Instance = this; }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // 记录震动起始时间、持续时间和强度。
        public void Shake(float duration = 0.2f, float magnitude = 0.2f)
        {
            startTime = Time.time;
            shakeDuration = duration;
            strength = magnitude;
        }

        // 为 ArenaCamera.LateUpdate() 提供随时间衰减的镜头偏移。
        public Vector3 GetOffset()
        {
            float elapsed = Time.time - startTime;
            if (elapsed >= shakeDuration) return Vector3.zero;

            float amplitude = strength * (1f - elapsed / shakeDuration);
            return new Vector3(Mathf.Cos(elapsed * 105f), Mathf.Sin(elapsed * 80f), 0f) * amplitude;
        }
    }
}
