using UnityEngine;
using System.Collections;

namespace ArenaDemo
{
    public class CameraShake : MonoBehaviour
    {
        public static CameraShake Instance { get; private set; }

        private Vector3 originalPos; // 记录相机的初始位置
        private Coroutine shakeCoroutine;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            originalPos = transform.localPosition;
        }

        /// <summary>
        /// 触发屏幕抖动
        /// </summary>
        /// <param name="duration">抖动持续时间（秒）</param>
        /// <param name="magnitude">抖动强度（偏移距离）</param>
        public void Shake(float duration = 0.2f, float magnitude = 0.2f)
        {
            // 如果之前已经在抖了，先打断，重新开始
            if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
            shakeCoroutine = StartCoroutine(ShakeRoutine(duration, magnitude));
        }

        private IEnumerator ShakeRoutine(float duration, float magnitude)
        {
            float elapsed = 0.0f;

            while (elapsed < duration)
            {
                // 在 (-1, 1) 之间随机生成偏移量
                float x = Random.Range(-1f, 1f) * magnitude;
                float y = Random.Range(-1f, 1f) * magnitude;

                // 更新相机位置（使用 unscaledDeltaTime，这样即使游戏暂停或者子弹时间，镜头也能正常抖）
                transform.localPosition = new Vector3(originalPos.x + x, originalPos.y + y, originalPos.z);

                elapsed += Time.unscaledDeltaTime;

                yield return null; // 等待下一帧
            }

            // 抖动结束，强行归位
            transform.localPosition = originalPos;
            shakeCoroutine = null;
        }
    }
}