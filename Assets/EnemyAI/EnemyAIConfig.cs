using UnityEngine;
namespace ArenaDemo.EnemyAI {
    // 每类怪物使用独立的配置资源。
    [CreateAssetMenu(menuName = "Arena/Enemy AI Config")]
    public sealed class EnemyAIConfig : ScriptableObject {
        [Min(0)] public float speed = 2.5f;
        [Min(0.1f)] public float attackRange = 1.2f;
        [Min(0)] public float retreatRange = 3f, desiredRange = 5f;
        [Min(0)] public float windup = 0.5f, cooldown = 1.5f;
        [Min(0.05f)] public float collisionRadius = 0.3f;
    }
}
