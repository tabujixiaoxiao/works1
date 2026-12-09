using System;
using UnityEngine;
namespace ArenaDemo.EnemyAI {
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class EnemyAgent : MonoBehaviour {
        public EnemyAIConfig config;
        public EnemyBehavior behavior;
        public Vector2 Direction { get; set; }
        public Vector2 Position => body.position;
        public bool WindingUp { get; private set; }
        public event Action<EnemyAgent> Attack;
        public float NextDecision { get; set; }
        public float LastDecision { get; set; }
        Rigidbody2D body;
        float attackAt, nextAttack;
        SpriteRenderer[] sprites;
        Color[] colors;
        bool showing;
        void Awake() {
            body = GetComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic; body.gravityScale = 0;
            if (!behavior) behavior = GetComponent<EnemyBehavior>();
            sprites = GetComponentsInChildren<SpriteRenderer>(); colors = new Color[sprites.Length];
        }
        void OnEnable() {
            Direction = Vector2.zero; WindingUp = false; showing = false; nextAttack = 0;
            LastDecision = Time.time; NextDecision = Time.time + UnityEngine.Random.value * 0.5f;
            EnemyManager.RegisterWhenAvailable(this);
        }
        void OnDisable() { RestoreColors(); EnemyManager.UnregisterWhenAvailable(this); }
        public void TryBeginAttack() {
            if (WindingUp || Time.time < nextAttack) return;
            WindingUp = true; attackAt = Time.time + config.windup; Direction = Vector2.zero;
            for (int i = 0; i < sprites.Length; i++) { colors[i] = sprites[i].color; sprites[i].color = Color.yellow; }
            showing = true;
        }
        public void Tick(EnemyManager manager) {
            if (!config || !behavior || !manager.Target) return;
            Vector2 offset = (Vector2)manager.Target.position - Position;
            float d2 = offset.sqrMagnitude;
            if (WindingUp) {
                Direction = Vector2.zero;
                if (Time.time < attackAt) return;
                bool allowed = d2 <= config.attackRange * config.attackRange;
                if (allowed && behavior.RequiresLineOfSight) {
                    bool visible;
                    if (!manager.TryVisibility(Position, out visible)) return;
                    allowed = visible;
                }
                WindingUp = false; RestoreColors(); nextAttack = Time.time + config.cooldown;
                if (allowed) Attack?.Invoke(this);
                return;
            }
            behavior.Decide(this, manager, offset, d2);
        }
        public void Move(EnemyManager manager, float delta) {
            if (!config || Direction.sqrMagnitude < 0.0001f || WindingUp) return;
            Vector2 step = Vector2.ClampMagnitude(Direction, 1) * (config.speed * delta);
            float length = step.magnitude;
            if (length < 0.00001f) return;
            manager.WallSweeps++;
            RaycastHit2D hit = Physics2D.CircleCast(Position, config.collisionRadius, step / length, length + 0.02f, manager.wallMask);
            if (hit.collider) step = step.normalized * Mathf.Max(0, hit.distance - 0.02f);
            body.MovePosition(body.position + step);
        }
        void RestoreColors() {
            if (!showing || sprites == null) return;
            for (int i = 0; i < sprites.Length; i++) if (sprites[i]) sprites[i].color = colors[i];
            showing = false;
        }
    }
}
