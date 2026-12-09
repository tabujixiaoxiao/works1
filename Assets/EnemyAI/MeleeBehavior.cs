using UnityEngine;
namespace ArenaDemo.EnemyAI {
    public sealed class MeleeBehavior : EnemyBehavior {
        public override void Decide(EnemyAgent a, EnemyManager m, Vector2 offset, float distanceSquared) {
            float range = a.config.attackRange;
            if (distanceSquared <= range * range) { a.Direction = Vector2.zero; a.TryBeginAttack(); }
            else a.Direction = m.FlowDirection(a.Position);
        }
    }
}
