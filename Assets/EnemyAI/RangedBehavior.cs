using UnityEngine;
namespace ArenaDemo.EnemyAI {
    public sealed class RangedBehavior : EnemyBehavior {
        public override bool RequiresLineOfSight => true;
        public override void Decide(EnemyAgent a, EnemyManager m, Vector2 offset, float d2) {
            float near = a.config.retreatRange, far = a.config.desiredRange;
            if (d2 < near * near) a.Direction = -offset.normalized;
            else if (d2 > far * far) a.Direction = m.FlowDirection(a.Position);
            else a.Direction = Vector2.zero;
            bool visible;
            if (d2 <= a.config.attackRange * a.config.attackRange && m.TryVisibility(a.Position, out visible) && visible) a.TryBeginAttack();
        }
    }
}
