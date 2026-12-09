using UnityEngine;

namespace ArenaDemo
{
    // 挂在 Main Camera 上：用正交相机跟随玩家，限制可见区域不越出地图边界。
    [RequireComponent(typeof(Camera))]
    public sealed class ArenaCamera : MonoBehaviour
    {
        public ArenaPlayer target;
        public ArenaSettings settings;
        // SmoothDamp 的内部速度缓存，需要跨帧保留，不能每帧重置。
        Vector3 velocity;
        Camera lens;
        void Awake() { lens = GetComponent<Camera>(); }
        // 在玩家完成本帧更新后跟随；暂停时保持镜头位置不变。
        void LateUpdate()
        {
            if (!target || target.Paused) return;
            lens.orthographicSize = settings.cameraSize;
            // 目标位置 = 玩家位置 + 瞄准方向前探距离。
            Vector2 desired = (Vector2)target.transform.position + target.AimDirection * settings.cameraLookAhead;
            // 相机中心可移动范围 = 地图半尺寸 - 相机视野半尺寸。
            // 视野比地图还大时，将该方向中心固定在 0；此时仍可能看到地图外背景。
            float extentX = Mathf.Max(0, settings.arenaHalfSize.x - lens.orthographicSize * lens.aspect);
            float extentY = Mathf.Max(0, settings.arenaHalfSize.y - lens.orthographicSize);
            desired.x = Mathf.Clamp(desired.x, -extentX, extentX);
            desired.y = Mathf.Clamp(desired.y, -extentY, extentY);
            // 先约束目标点再平滑跟随，Z 固定为 -10，保持相机朝向 2D 场景。
            transform.position = Vector3.SmoothDamp(transform.position, new Vector3(desired.x, desired.y, -10), ref velocity, settings.cameraSmoothTime);
            // Clamp the smoothed result too, including after a window/aspect-ratio change.
            var p = transform.position;
            p.x = Mathf.Clamp(p.x, -extentX, extentX);
            p.y = Mathf.Clamp(p.y, -extentY, extentY);
            transform.position = p;
        }
    }
}
