using UnityEngine;
using UnityEngine.Rendering;

namespace ArenaDemo
{
    // 玩家控制器：挂在 Player 根物体上，视觉模型在子物体 Neo Visual 中。
    // Update 采集输入，FixedUpdate 计算位移和碰撞，LateUpdate 更新显示顺序。
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class ArenaPlayer : MonoBehaviour
    {
        // 场景创建工具负责绑定下面这些引用，也可以在 Inspector 中手动指定。
        public ArenaSettings settings;
        public Transform visual;
        public Animator animator;
        public SortingGroup sortingGroup;
        public LineRenderer aimLine;
        public Camera worldCamera;
        // 只检测第 8 层 ArenaSolid 的实体障碍，不将装饰物和触发器作为墙体。
        public LayerMask solidMask = 1 << 8;
        // 自动检查开启时，跳过真实键鼠输入，改由 FeedInput 提供测试输入。
        public bool TestInput { get; set; }
        public bool IsRolling { get; private set; }
        // 无敌只在翻滚前段有效；撞墙或翻滚结束后立即失效。
        public bool IsInvincible => IsRolling && rollElapsed < settings.invincibleDuration;
        public float CooldownRemaining => Mathf.Max(0, nextRollTime - Time.time);
        public Vector2 AimDirection { get; private set; } = Vector2.right;
        public Vector2 Position => body.position;
        private bool localPaused;
        public bool Paused => GameManager.Instance != null ? GameManager.Instance.IsPaused : localPaused;

        Rigidbody2D body;
        CircleCollider2D shape;
        ContactFilter2D filter;
        // 复用碰撞结果数组，避免每个物理帧重新分配；当前最多接收 16 个命中。
        readonly RaycastHit2D[] hits = new RaycastHit2D[16];
        // movement 是当前移动输入；rollDirection 在翻滚开始时锁定。
        Vector2 movement, rollDirection;
        Vector3 visualScale;
        // 在渲染帧记录按键，交给下一个物理帧消费，防止漏掉短按。
        bool rollRequested;
        float rollElapsed, nextRollTime;
        float rollClipDuration = 0.8333333f;
        string currentAnimation;
        Vector2 spawn;

        // 缓存组件、出生点和素材大小，并读取翻滚动画原始时长。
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

        // 每个渲染帧读取输入；暂停开关必须放在暂停返回之前，才能恢复游戏。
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
                    // GetAxisRaw 不做输入平滑，起停更直接；限制向量长度避免斜向移动更快。
                    movement = Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1);
                    // 将鼠标屏幕坐标转换成世界坐标；鼠标过于靠近角色时保留原朝向。
                    Vector2 mouse = worldCamera.ScreenToWorldPoint(Input.mousePosition);
                    if ((mouse - body.position).sqrMagnitude > 0.02f) AimDirection = (mouse - body.position).normalized;//防止角色离鼠标太近乱抖
                    // Queue only an available press; holding space cannot repeatedly roll.
                    if (Input.GetKeyDown(KeyCode.Space) && !IsRolling && Time.time >= nextRollTime) rollRequested = true;
                }
            }
            if (Paused) return;
            // 压缩或拉伸翻滚动画，使完整片段时长与配置的翻滚时间一致。
            animator.speed = IsRolling ? rollClipDuration / Mathf.Max(0.05f, settings.rollDuration) : 1f;
            visual.localScale = visualScale;
            // 只旋转视觉子物体，不旋转用于碰撞的根物体；减去素材原始朝向偏移。
            visual.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(AimDirection.y, AimDirection.x) * Mathf.Rad2Deg - settings.visualForwardAngle);
            string state = IsRolling ? "neo2_avoid" : movement.sqrMagnitude > 0.01f ? "neo2_run" : "neo2_idle";
            // 只在状态变化时切动画，避免每帧重播导致动画停在第一帧。
            if (state != currentAnimation)
            {
                animator.CrossFadeInFixedTime(state, IsRolling ? 0.025f : 0.07f);
                currentAnimation = state;
            }
        }

        // 在固定物理步长下更新运动，减少渲染帧率变化对移动距离的影响。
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
                    // 有移动输入时沿移动方向翻滚，否则沿鼠标瞄准方向翻滚。
                    rollDirection = movement.sqrMagnitude > 0.01f ? movement.normalized : AimDirection;
                    nextRollTime = Time.time + settings.rollCooldown;
                }
            }
            if (IsRolling)
            {
                // 最后一帧只走剩余时间，避免时长不能整除物理步长时多走一段。
                float step = Mathf.Min(Time.fixedDeltaTime, settings.rollDuration - rollElapsed);
                bool blocked = MoveSafely(rollDirection * (settings.rollDistance / settings.rollDuration * step), false);
                rollElapsed += step;
                if (blocked || rollElapsed >= settings.rollDuration - 0.0001f) IsRolling = false;
            }
            else MoveSafely(movement * ((settings.moveSpeed + PlayerStats.SpeedBonus) * Time.fixedDeltaTime), true);
        }

        // 安全位移：用整个圆形碰撞体扫过预期路径，返回本次位移是否受阻。
        // 普通移动允许沿墙滑动；翻滚不滑动，命中障碍后由调用方结束翻滚。
        // 前提是起点不在障碍内部；此方法不负责将重叠的出生点推出墙外。
        bool MoveSafely(Vector2 delta, bool slide)
        {
            float distance = delta.magnitude;
            if (distance < 0.00001f) return false;
            Vector2 direction = delta / distance;
            // 先检测路径再移动，比只检查终点更能避免高速翻滚穿过薄墙。
            int count = shape.Cast(direction, filter, hits, distance + settings.collisionSkin);
            float allowed = distance;
            Vector2 normal = Vector2.zero;
            // 不依赖命中结果的排列顺序，选取最短可行距离并扣除安全间隙。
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
                // 从剩余位移中去掉朝墙面法线的分量，只保留沿墙切线的位移。
                Vector2 tangent = remaining - Vector2.Dot(remaining, normal) * normal;
                // Second sweep from the actual contact point prevents diagonal corner cutting.
                body.position += travel;
                Physics2D.SyncTransforms();
                // 滑动也要再做碰撞检测；禁止继续递归滑动，避免在墙角反复递归。
                MoveSafely(tangent, false);
            }
            else body.position += travel;
            return blocked;
        }

        // 按角色脚下的 Y 坐标调整整体绘制顺序，维持俯视场景的前后遮挡。
        // 瞄准线目前是方向提示，并非已实现的枪口或弹道。
        void LateUpdate()
        {
            sortingGroup.sortingOrder = 100 - Mathf.RoundToInt(transform.position.y * 10);
            Vector3 origin = transform.position + Vector3.up * 0.35f;
            aimLine.SetPosition(0, origin + (Vector3)AimDirection * 0.65f);
            aimLine.SetPosition(1, origin + (Vector3)AimDirection * 1.2f);
            aimLine.startColor = aimLine.endColor = IsInvincible ? Color.white : new Color(0.35f, 1f, 0.85f, 0.8f);
        }

        // 测试入口：模拟方向和一次翻滚按下，仍经过实际的运动与碰撞逻辑。
        public void FeedInput(Vector2 move, Vector2 aim, bool roll = false)
        {
            movement = Vector2.ClampMagnitude(move, 1);
            if (aim.sqrMagnitude > 0.01f) AimDirection = aim.normalized;
            if (roll && !Paused && !IsRolling && Time.time >= nextRollTime) rollRequested = true;
        }

        // 暂停依赖 Time.timeScale；同时清空输入，防止恢复时执行旧的翻滚请求。
        // 此方法只恢复到正常速度 1，不实现慢动作或多级暂停管理。
        public void SetPaused(bool value)
        {
            localPaused = value;
            if (GameManager.Instance != null) GameManager.Instance.SetPause(value);
            else Time.timeScale = value ? 0 : 1;
            movement = Vector2.zero;
            rollRequested = false;
        }

        // 用于重置和测试：直接设置位置，不做沿途碰撞检测；调用方必须选合法落点。
        // 同步刚体、Transform 和物理世界，并清除上一段移动及翻滚状态。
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
        // 退出场景或停用角色时恢复时间，避免编辑器或下一场景保持暂停。
        void OnDisable() { if (GameManager.Instance == null || !GameManager.Instance.isGameOver) Time.timeScale = 1; }
        // 正常试玩失焦自动暂停；自动检查不依赖窗口焦点。
        void OnApplicationFocus(bool focused) { if (!focused && !TestInput) SetPaused(true); }
    }
}
