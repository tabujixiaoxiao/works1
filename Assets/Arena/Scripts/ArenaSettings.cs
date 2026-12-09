using UnityEngine;

namespace ArenaDemo
{
    // 配置资源：数值保存在 MovementSettings.asset，由角色和相机共同引用。
    // 在 Inspector 中调整配置即可改变手感，不需要修改脚本里的默认值。
    [CreateAssetMenu(menuName = "Arena/Movement Settings")]
    public sealed class ArenaSettings : ScriptableObject
    {
        // 普通移动速度，单位为世界单位/秒；斜向输入会归一化。
        [Min(0.1f)] public float moveSpeed = 5f;
        // 一次完整翻滚的持续时间（秒），实际速度由距离除以时长计算。
        [Min(0.05f)] public float rollDuration = 0.25f;
        // 无障碍时的翻滚总距离；撞墙会提前结束，因此实际距离可能更短。
        [Min(0.1f)] public float rollDistance = 3f;
        // 从开始翻滚的时刻计时，而不是从翻滚结束后计时。
        [Min(0f)] public float rollCooldown = 1f;
        // 翻滚起始阶段的无敌时间；当前仅提供状态，尚未接入伤害系统。
        [Min(0f)] public float invincibleDuration = 0.15f;
        // 角色与墙面保留的小间隙，降低浮点误差造成的贴墙抖动或重叠。
        [Min(0.001f)] public float collisionSkin = 0.02f;
        // 镜头平滑跟随的近似响应时间，越小跟随越紧。
        [Min(0.01f)] public float cameraSmoothTime = 0.13f;
        // 沿瞄准方向偏移的镜头距离，给玩家前方留出更多视野。
        [Min(0f)] public float cameraLookAhead = 0.7f;
        // 素材未旋转时的朝向角度：世界向右为 0 度，逆时针为正。
        [Tooltip("Neutral art facing in degrees, measured counterclockwise from world right.")]
        public float visualForwardAngle = 60f;
        // 正交相机可见区域的半高；半宽还需要乘以画面宽高比。
        [Min(1f)] public float cameraSize = 6.2f;
        // 以世界原点为中心的竞技场半宽、半高，用于限制镜头。
        public Vector2 arenaHalfSize = new Vector2(14f, 9f);
    }
}
