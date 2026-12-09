using UnityEngine;
namespace ArenaDemo.EnemyAI {
    // 行为策略只生成意图，统一管理器负责调度和移动。
    public abstract class EnemyBehavior : MonoBehaviour {
        public abstract void Decide(EnemyAgent agent, EnemyManager manager, Vector2 offset, float distanceSquared);
        public virtual bool RequiresLineOfSight => false;
    }
}
