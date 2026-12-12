using UnityEngine;

namespace ArenaDemo
{
    // 实现镜头跟随、受击震动和地图边界限制。
    [RequireComponent(typeof(Camera))]
    public sealed class ArenaCamera : MonoBehaviour
    {
        public ArenaPlayer target;
        public ArenaSettings settings;
        // 保存 Vector3.SmoothDamp() 的跟随速度。
        Vector3 velocity;
        Vector3 followPosition;
        Camera lens;
        void Awake()
        {
            lens = GetComponent<Camera>();
            followPosition = transform.position;
        }
        // 在 LateUpdate() 中更新未暂停时的镜头位置。
        void LateUpdate()
        {
            if (!target || target.Paused) return;
            lens.orthographicSize = settings.cameraSize;
            // 读取 ArenaPlayer.AimDirection 计算镜头前探位置。
            Vector2 desired = (Vector2)target.transform.position + target.AimDirection * settings.cameraLookAhead;
            // 根据地图尺寸和相机视野计算移动边界。
            // 将视野超出地图的轴固定在地图中心。
            float extentX = Mathf.Max(0, settings.arenaHalfSize.x - lens.orthographicSize * lens.aspect);
            float extentY = Mathf.Max(0, settings.arenaHalfSize.y - lens.orthographicSize);
            desired.x = Mathf.Clamp(desired.x, -extentX, extentX);
            desired.y = Mathf.Clamp(desired.y, -extentY, extentY);
            // 调用 Vector3.SmoothDamp() 平滑跟随目标。
            followPosition = Vector3.SmoothDamp(followPosition, new Vector3(desired.x, desired.y, -10), ref velocity, settings.cameraSmoothTime);
            // 调用 CameraShake.GetOffset() 叠加受击偏移。
            var p = followPosition;
            if (CameraShake.Instance != null) p += CameraShake.Instance.GetOffset();
            p.x = Mathf.Clamp(p.x, -extentX, extentX);
            p.y = Mathf.Clamp(p.y, -extentY, extentY);
            transform.position = p;
        }
    }
}
