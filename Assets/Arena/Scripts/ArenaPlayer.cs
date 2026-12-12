using UnityEngine;
using UnityEngine.Rendering;

namespace ArenaDemo
{
    // 实现玩家移动、瞄准、翻滚和墙体碰撞检测。
    // 通过 Update() 采集输入、FixedUpdate() 处理移动、LateUpdate() 更新显示。
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class ArenaPlayer : MonoBehaviour
    {
        // 引用角色配置、显示组件和相机。
        public ArenaSettings settings;
        public Transform visual;
        public Animator animator;
        public SortingGroup sortingGroup;
        public LineRenderer aimLine;
        public Camera worldCamera;
        // 指定移动检测使用的实体障碍层。
        public LayerMask solidMask = 1 << 8;
        // 启用 FeedInput() 提供的测试输入。
        public bool TestInput { get; set; }
        public bool IsRolling { get; private set; }
        // 根据翻滚时间判断角色是否无敌。
        public bool IsInvincible => IsRolling && rollElapsed < settings.invincibleDuration;
        public float CooldownRemaining => Mathf.Max(0, nextRollTime - Time.time);
        public Vector2 AimDirection { get; private set; } = Vector2.right;
        public Vector2 Position => body.position;
        private bool localPaused;
        public bool Paused => GameManager.Instance != null ? GameManager.Instance.IsPaused : localPaused;

        Rigidbody2D body;
        CircleCollider2D shape;
        ContactFilter2D filter;
        // 缓存碰撞体扫掠结果。
        readonly RaycastHit2D[] hits = new RaycastHit2D[16];
        // 保存移动输入和翻滚方向。
        Vector2 movement, rollDirection;
        Vector3 visualScale;
        // 缓存待物理帧处理的翻滚请求。
        bool rollRequested;
        float rollElapsed, nextRollTime;
        float rollClipDuration = 0.8333333f;
        string currentAnimation;
        Vector2 spawn;

        // 获取角色组件、出生点和翻滚动画时长。
        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            shape = GetComponent<CircleCollider2D>();
            filter = new ContactFilter2D { useLayerMask = true, layerMask = solidMask, useTriggers = false };
            spawn = body.position;
            visualScale = visual.localScale;
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
                if (clip.name == "neo2_avoid") rollClipDuration = clip.length;
        }

        // 处理玩家输入、角色朝向和动画切换。
        void Update()
        {
            if (GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.isGameOver))
            {
                return;
            }
            if (!TestInput)
            {
                if (Input.GetKeyDown(KeyCode.R) && !Paused) ResetToSpawn();
                if (Input.GetKeyDown(KeyCode.F1)) Application.targetFrameRate = 30;
                if (Input.GetKeyDown(KeyCode.F2)) Application.targetFrameRate = 60;
                if (Input.GetKeyDown(KeyCode.F3)) Application.targetFrameRate = 120;
                if (!Paused)
                {
                    // 调用 Input.GetAxisRaw() 获取移动输入并限制向量长度。
                    movement = Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1);
                    // 调用 Camera.ScreenToWorldPoint() 计算鼠标世界坐标。
                    Vector2 mouse = worldCamera.ScreenToWorldPoint(Input.mousePosition);
                    if ((mouse - body.position).sqrMagnitude > 0.02f) AimDirection = (mouse - body.position).normalized;// 鼠标靠近角色时保留原瞄准方向。
                    // 冷却结束后接收单次翻滚输入。
                    if (Input.GetKeyDown(KeyCode.Space) && !IsRolling && Time.time >= nextRollTime) rollRequested = true;
                }
            }
            if (Paused) return;
            // 根据配置的翻滚时长调整动画速度。
            animator.speed = IsRolling ? rollClipDuration / Mathf.Max(0.05f, settings.rollDuration) : 1f;
            visual.localScale = visualScale;
            // 按瞄准方向和素材角度偏移旋转角色模型。
            visual.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(AimDirection.y, AimDirection.x) * Mathf.Rad2Deg - settings.visualForwardAngle);
            string state = IsRolling ? "neo2_avoid" : movement.sqrMagnitude > 0.01f ? "neo2_run" : "neo2_idle";
            // 调用 Animator.CrossFadeInFixedTime() 切换动画状态。
            if (state != currentAnimation)
            {
                animator.CrossFadeInFixedTime(state, IsRolling ? 0.025f : 0.07f);
                currentAnimation = state;
            }
        }

        // 根据固定时间步长计算位移并调用 MoveSafely()。
        void FixedUpdate()
        {
            if (Paused) return;
            if (rollRequested)
            {
                rollRequested = false;
                if (!IsRolling && Time.time >= nextRollTime)
                {
                    IsRolling = true;
                    rollElapsed = 0;
                    // 优先沿移动方向翻滚，静止时沿瞄准方向翻滚。
                    rollDirection = movement.sqrMagnitude > 0.01f ? movement.normalized : AimDirection;
                    nextRollTime = Time.time + settings.rollCooldown;
                }
            }
            if (IsRolling)
            {
                // 按翻滚剩余时间限制本次位移。
                float step = Mathf.Min(Time.fixedDeltaTime, settings.rollDuration - rollElapsed);
                bool blocked = MoveSafely(rollDirection * (settings.rollDistance / settings.rollDuration * step), false);
                rollElapsed += step;
                if (blocked || rollElapsed >= settings.rollDuration - 0.0001f) IsRolling = false;
            }
            else MoveSafely(movement * ((settings.moveSpeed + PlayerStats.SpeedBonus) * Time.fixedDeltaTime), true);
        }

        // 检测移动路径上的障碍并返回受阻状态。
        // 普通移动受阻时沿墙滑动，翻滚受阻时结束翻滚。
        bool MoveSafely(Vector2 delta, bool slide)
        {
            float distance = delta.magnitude;
            if (distance < 0.00001f) return false;
            Vector2 direction = delta / distance;
            // 调用碰撞体的 Cast() 检测前方障碍。
            int count = shape.Cast(direction, filter, hits, distance + settings.collisionSkin);
            float allowed = distance;
            Vector2 normal = Vector2.zero;
            // 根据最近碰撞点和安全间隙计算可移动距离。
            for (int i = 0; i < count; i++)
            {
                if (hits[i].distance - settings.collisionSkin < allowed)
                {
                    allowed = Mathf.Max(0, hits[i].distance - settings.collisionSkin);
                    normal = hits[i].normal;
                }
            }
            Vector2 travel = direction * allowed;
            bool blocked = allowed < distance - 0.0001f;
            if (blocked && slide)
            {
                Vector2 remaining = delta - travel;
                // 调用 Vector2.Dot() 计算沿墙的剩余位移。
                Vector2 tangent = remaining - Vector2.Dot(remaining, normal) * normal;
                // 从接触位置再次检测滑动路径。
                body.position += travel;
                Physics2D.SyncTransforms();
                // 调用 MoveSafely() 执行单次沿墙滑动。
                MoveSafely(tangent, false);
            }
            else body.position += travel;
            return blocked;
        }

        // 根据角色纵坐标更新绘制顺序。
        // 调用 LineRenderer.SetPosition() 更新瞄准线。
        void LateUpdate()
        {
            sortingGroup.sortingOrder = 100 - Mathf.RoundToInt(transform.position.y * 10);
            Vector3 origin = transform.position + Vector3.up * 0.35f;
            aimLine.SetPosition(0, origin + (Vector3)AimDirection * 0.65f);
            aimLine.SetPosition(1, origin + (Vector3)AimDirection * 1.2f);
            aimLine.startColor = aimLine.endColor = IsInvincible ? Color.white : new Color(0.35f, 1f, 0.85f, 0.8f);
        }

        // 接收 DayOneVerification 提供的移动与翻滚输入。
        public void FeedInput(Vector2 move, Vector2 aim, bool roll = false)
        {
            movement = Vector2.ClampMagnitude(move, 1);
            if (aim.sqrMagnitude > 0.01f) AimDirection = aim.normalized;
            if (roll && !Paused && !IsRolling && Time.time >= nextRollTime) rollRequested = true;
        }

        // 调用 GameManager.SetPause() 设置暂停状态并清空输入。
        // 未绑定 GameManager 时直接设置游戏时间缩放。
        public void SetPaused(bool value)
        {
            localPaused = value;
            if (GameManager.Instance != null) GameManager.Instance.SetPause(value);
            else Time.timeScale = value ? 0 : 1;
            movement = Vector2.zero;
            rollRequested = false;
        }

        // 实现角色传送和移动状态重置。
        // 调用 Physics2D.SyncTransforms() 同步碰撞位置。
        public void Teleport(Vector2 position)
        {
            body.position = position;
            transform.position = position;
            body.velocity = Vector2.zero;
            IsRolling = false;
            rollElapsed = nextRollTime = 0;
            rollRequested = false;
            movement = Vector2.zero;
            Physics2D.SyncTransforms();
        }

        public void ResetToSpawn() => Teleport(spawn);
        // 停用角色时按对局状态恢复时间缩放。
        void OnDisable() { if (GameManager.Instance == null || !GameManager.Instance.isGameOver) Time.timeScale = 1; }
        // 非测试模式下失去窗口焦点时调用 SetPaused() 暂停。
        void OnApplicationFocus(bool focused) { if (!focused && !TestInput) SetPaused(true); }
    }
}
