using UnityEngine;

namespace ArenaDemo
{
    // 为 ArenaPlayer 和 ArenaCamera 提供共享参数。
    // 通过配置资源保存移动、翻滚和镜头设置。
    [CreateAssetMenu(menuName = "Arena/Movement Settings")]
    public sealed class ArenaSettings : ScriptableObject
    {
        // 设置玩家基础移动速度。
        [Min(0.1f)] public float moveSpeed = 5f;
        // 设置翻滚持续时间。
        [Min(0.05f)] public float rollDuration = 0.25f;
        // 设置完整翻滚距离。
        [Min(0.1f)] public float rollDistance = 3f;
        // 设置两次翻滚开始之间的冷却时间。
        [Min(0f)] public float rollCooldown = 1f;
        // 设置 ArenaPlayer.IsInvincible 使用的翻滚无敌时长。
        [Min(0f)] public float invincibleDuration = 0.15f;
        // 设置角色与障碍物的安全间隙。
        [Min(0.001f)] public float collisionSkin = 0.02f;
        // 设置镜头平滑跟随时间。
        [Min(0.01f)] public float cameraSmoothTime = 0.13f;
        // 设置镜头沿瞄准方向的前探距离。
        [Min(0f)] public float cameraLookAhead = 0.7f;
        // 设置角色模型的初始朝向偏移。
        [Tooltip("Neutral art facing in degrees, measured counterclockwise from world right.")]
        public float visualForwardAngle = 60f;
        // 设置正交相机的视野半高。
        [Min(1f)] public float cameraSize = 6.2f;
        // 设置限制镜头移动的竞技场半宽和半高。
        public Vector2 arenaHalfSize = new Vector2(14f, 9f);
    }
}
