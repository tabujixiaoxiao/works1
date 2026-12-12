using UnityEngine;

namespace ArenaDemo
{
    public class ArenaEnemy : MonoBehaviour
    {
        public enum EnemyType { Melee, Ranged }

        [Header("基础属性")]
        public EnemyType enemyType;
        public float maxHealth = 10f;
        public float moveSpeed = 3f;
        private float baseMaxHealth;
        private float baseMoveSpeed;
        private float baseMeleeDamage;
        private float damageMultiplier = 1f; // 保存本次生成的伤害倍率。

        [Header("攻击配置")]
        public float meleeDamage = 10f;
        public float enemyAttackCooldown = 1.5f;
        public float rangedAttackDistance = 8f;
        public GameObject enemyBulletPrefab; // 指定远程攻击使用的子弹预制体。

        [Header("引用配置")]
        public LayerMask solidMask; // 指定射线检测的障碍层。
        public Transform playerTransform; // 保存追击和攻击使用的玩家引用。

        private float currentHealth;
        private float nextAttackTime = 0f;
        private float meleeResumeTime;
        private float nextDecisionTime;
        private Rigidbody2D rb;
        private Animator animator;
        public GameObject dropPrefab;

        // 缓存渲染组件、原始颜色和受击闪红时间。
        private SpriteRenderer[] allRenderers;
        private Color[] originalColors;
        private float flashTimer = 0f;

        private void Awake()
        {
            baseMaxHealth = maxHealth;
            baseMoveSpeed = moveSpeed;
            baseMeleeDamage = meleeDamage;
            rb = GetComponent<Rigidbody2D>();
            animator = GetComponentInChildren<Animator>();
            allRenderers = GetComponentsInChildren<SpriteRenderer>();
            originalColors = new Color[allRenderers.Length];
            for (int i = 0; i < allRenderers.Length; i++)
                originalColors[i] = allRenderers[i].color;
        }


        private void OnEnable()
        {
            nextAttackTime = 0f;
            meleeResumeTime = 0f;
            nextDecisionTime = Time.time + Random.Range(0f, 0.1f);
            damageMultiplier = 1f; // 重置本次生成的伤害倍率。
            maxHealth = baseMaxHealth;
            moveSpeed = baseMoveSpeed;
            meleeDamage = baseMeleeDamage;
            currentHealth = maxHealth;
            flashTimer = 0f;
            RestoreColors();

            if (playerTransform == null)
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) playerTransform = p.transform;
            }
        }
        public void ApplyDifficulty(float multiplier)
        {
            damageMultiplier = multiplier; // 保存远程子弹伤害计算所需的倍率。
            maxHealth = baseMaxHealth * multiplier;
            currentHealth = maxHealth; // 按调整后的生命上限恢复血量。
            moveSpeed = baseMoveSpeed * Mathf.Clamp(multiplier, 1f, 1.5f); // 将移速限制在基础速度的 1 至 1.5 倍。
            meleeDamage = baseMeleeDamage * multiplier;
        }

        public void TakeDamage(float damage)
        {
            if (currentHealth <= 0) return;
            currentHealth -= damage;

            // 调用 SetColor() 显示受击闪红。
            flashTimer = 0.1f;
            SetColor(Color.red);

            if (currentHealth <= 0) Die();
        }

        private void Update()
        {
            // 闪红结束后调用 RestoreColors() 恢复原色。
            if (flashTimer > 0)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0) RestoreColors();
            }

            // 检查追击目标、自身生命和对局状态。
            if (playerTransform == null || currentHealth <= 0 || (GameManager.Instance != null && GameManager.Instance.isGameOver)) return;
            // 近战后摇期间暂停移动和转向。
            if (Time.time < meleeResumeTime)
            {
                rb.velocity = Vector2.zero;
                return;
            }
            // 压测分帧模式下按决策时间更新怪物行为。
            if (StressTest.TargetCount > 0 && StressTest.Optimized)
            {
                if (Time.time < nextDecisionTime) return;
                nextDecisionTime = Time.time + 0.1f;
            }

            // 调用 FlowFieldManager.GetDirection() 获取追击方向。
            Vector2 moveDir = FlowFieldManager.Instance.GetDirection(transform.position);

            // 根据怪物类型调用 TickMelee() 或 TickRanged()。
            if (enemyType == EnemyType.Melee)
            {
                TickMelee(moveDir);
            }
            else
            {
                TickRanged(moveDir);
            }
        }

        // 实现近战追击和攻击。
        // 攻击后暂停追击 0.2 秒。
        private void TickMelee(Vector2 moveDir)
        {
            // 根据流场方向设置追击速度。
            rb.velocity = moveDir * moveSpeed;

            // 调用 RotateToDirection() 转向移动方向。
            if (moveDir != Vector2.zero) RotateToDirection(moveDir);

            // 计算怪物与玩家的距离。
            float distance = Vector2.Distance(transform.position, playerTransform.position);

            // 进入攻击范围且冷却结束后调用 SimplePlayerController.TakeDamage()。
            if (distance <= 1.2f && Time.time >= nextAttackTime)
            {
                rb.velocity = Vector2.zero; // 清零攻击时的移动速度。
                                            // 调用 RotateToDirection() 转向玩家。
                RotateToDirection((playerTransform.position - transform.position).normalized);
                nextAttackTime = Time.time + enemyAttackCooldown;
                meleeResumeTime = Time.time + 0.2f;
                playerTransform.GetComponent<SimplePlayerController>().TakeDamage(meleeDamage);
            }
        }

        // 实现远程距离控制和视线检测。
        private void TickRanged(Vector2 moveDir)
        {
            Vector2 dirToPlayer = (playerTransform.position - transform.position).normalized;
            float distance = Vector2.Distance(transform.position, playerTransform.position);

            // 调用 Physics2D.Raycast() 检查射击路径上的障碍物。
            RaycastHit2D hit = Physics2D.Raycast(transform.position, dirToPlayer, distance, solidMask);
            bool hasClearShot = (hit.collider == null);

            // 根据玩家距离切换移动状态。
            if (distance > rangedAttackDistance)
                rb.velocity = moveDir * moveSpeed; // 沿流场接近玩家。
            else if (distance < 4f)
                rb.velocity = -moveDir * moveSpeed; // 沿流场反方向后退。
            else
                rb.velocity = Vector2.zero; // 保持当前射击位置。

            RotateToDirection(dirToPlayer);

            // 射击条件满足时调用 ObjectPoolManager.Spawn() 获取子弹。
            if (hasClearShot && distance <= rangedAttackDistance && Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + enemyAttackCooldown;


                if (enemyBulletPrefab != null)
                {
                    ArenaBullet bullet = ObjectPoolManager.Instance.Spawn<ArenaBullet>(
                        enemyBulletPrefab, transform.position, Quaternion.identity);
                    if (bullet != null)
                    {
                        // 按子弹预制体的基础伤害和难度倍率计算本次伤害。
                        ArenaBullet bulletConfig = enemyBulletPrefab.GetComponent<ArenaBullet>();
                        if (bulletConfig != null)
                            bullet.damage = bulletConfig.damage * damageMultiplier;

                        bullet.Init(dirToPlayer, true); // 调用 ArenaBullet.Init() 设置发射方向和敌方标记。
                    }
                }
            }
        }

        // 实现怪物朝向的平滑旋转。
        private void RotateToDirection(Vector2 dir)
        {
            float targetAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float smoothAngle = Mathf.LerpAngle(transform.eulerAngles.z, targetAngle, Time.deltaTime * 15f);
            transform.rotation = Quaternion.Euler(0, 0, smoothAngle);
        }

        private void SetColor(Color c) { foreach (var r in allRenderers) r.color = c; }
        private void RestoreColors() { for (int i = 0; i < allRenderers.Length; i++) allRenderers[i].color = originalColors[i]; }

        [Header("随机掉落设置")]
        public GameObject[] dropPrefabs; // 保存可随机生成的掉落物预制体。

        private void Die()
        {
            if (GameManager.Instance != null) GameManager.Instance.AddKill();
            // 检查可用的掉落物配置。
            if (dropPrefabs != null && dropPrefabs.Length > 0)
            {
                // 调用 Random.Range() 选择掉落物索引。
                int randomIndex = Random.Range(0, dropPrefabs.Length);
                GameObject chosenPrefab = dropPrefabs[randomIndex];

                // 调用 ObjectPoolManager.Spawn() 生成选中的掉落物。
                ObjectPoolManager.Instance.Spawn<ItemDrop>(chosenPrefab, transform.position, Quaternion.identity);
            }

            if (EnemySpawner.Instance != null)
            {
                EnemySpawner.Instance.RemoveEnemy(this);
            }

            // 调用 ObjectPoolManager.Return() 回收死亡怪物。
            ObjectPoolManager.Instance.Return(gameObject);
        }
    }
}
