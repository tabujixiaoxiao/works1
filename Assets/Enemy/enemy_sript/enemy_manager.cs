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
        private float damageMultiplier = 1f; // 当前怪物生成时的伤害倍率

        [Header("攻击配置")]
        public float meleeDamage = 10f;
        public float enemyAttackCooldown = 1.5f;
        public float rangedAttackDistance = 8f;
        public GameObject enemyBulletPrefab; // 远程怪用的子弹

        [Header("引用配置")]
        public LayerMask solidMask; // 墙的层
        public Transform playerTransform; // 可以在生成时直接赋值，也可以在OnEnable里找

        private float currentHealth;
        private float nextAttackTime = 0f;
        private float nextDecisionTime;
        private Rigidbody2D rb;
        private Animator animator;
        public GameObject dropPrefab;

        // 闪白相关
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
            nextDecisionTime = Time.time + Random.Range(0f, 0.1f);
            damageMultiplier = 1f; // 对象池复用时清除上一次的倍率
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
            damageMultiplier = multiplier; // 远程攻击与近战使用相同倍率
            maxHealth = baseMaxHealth * multiplier;
            currentHealth = maxHealth; // 血量回满
            moveSpeed = baseMoveSpeed * Mathf.Clamp(multiplier, 1f, 1.5f); // 移速最多涨1.5倍，不然太快了
            meleeDamage = baseMeleeDamage * multiplier;
        }

        public void TakeDamage(float damage)
        {
            if (currentHealth <= 0) return;
            currentHealth -= damage;

            // 闪红
            flashTimer = 0.1f;
            SetColor(Color.red);

            if (currentHealth <= 0) Die();
        }

        private void Update()
        {
            // 1. 处理受击闪白
            if (flashTimer > 0)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0) RestoreColors();
            }

            // 2. 如果游戏结束、玩家为空、或者自己死了，停止 AI
            //if (GameManager.Instance != null && GameManager.Instance.isGameOver) return;
            if (playerTransform == null || currentHealth <= 0 || (GameManager.Instance != null && GameManager.Instance.isGameOver)) return;
            // 对比测试时，分散怪物决策；速度保持到下次决策，不影响正常移动。
            if (StressTest.TargetCount > 0 && StressTest.Optimized)
            {
                if (Time.time < nextDecisionTime) return;
                nextDecisionTime = Time.time + 0.1f;
            }

            // 3. 向流场要方向
            Vector2 moveDir = FlowFieldManager.Instance.GetDirection(transform.position);

            // 4. 根据类型执行不同的 AI
            if (enemyType == EnemyType.Melee)
            {
                TickMelee(moveDir);
            }
            else
            {
                TickRanged(moveDir);
            }
        }

        // ================= 近战逻辑 =================
        // 【近战逻辑】：顺着流场追人，靠近了咬人
        private void TickMelee(Vector2 moveDir)
        {
            // 1. 顺着流场方向移动（这就是你要的追踪逻辑）
            rb.velocity = moveDir * moveSpeed;

            // 2. 如果有方向，就转身面朝移动方向
            if (moveDir != Vector2.zero) RotateToDirection(moveDir);

            // 3. 计算和玩家的距离
            float distance = Vector2.Distance(transform.position, playerTransform.position);

            // 4. 如果贴脸了，且攻击冷却好了，就咬人
            if (distance <= 1.2f && Time.time >= nextAttackTime)
            {
                rb.velocity = Vector2.zero; // 强制速度清零，防止流场方向导致的微调
                                            // 面朝玩家
                RotateToDirection((playerTransform.position - transform.position).normalized);
                nextAttackTime = Time.time + enemyAttackCooldown;


                // TODO: 扣玩家血，例如：
                playerTransform.GetComponent<SimplePlayerController>().TakeDamage(meleeDamage);
            }
        }

        // ================= 远程逻辑 =================
        private void TickRanged(Vector2 moveDir)
        {
            Vector2 dirToPlayer = (playerTransform.position - transform.position).normalized;
            float distance = Vector2.Distance(transform.position, playerTransform.position);

            // 视线检测
            RaycastHit2D hit = Physics2D.Raycast(transform.position, dirToPlayer, distance, solidMask);
            bool hasClearShot = (hit.collider == null);

            // 走位（放风筝）
            if (distance > rangedAttackDistance)
                rb.velocity = moveDir * moveSpeed; // 靠近
            else if (distance < 4f)
                rb.velocity = -moveDir * moveSpeed; // 后退
            else
                rb.velocity = Vector2.zero; // 站定

            RotateToDirection(dirToPlayer);

            // 开枪（有视线且冷却好）
            if (hasClearShot && distance <= rangedAttackDistance && Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + enemyAttackCooldown;


                if (enemyBulletPrefab != null)
                {
                    ArenaBullet bullet = ObjectPoolManager.Instance.Spawn<ArenaBullet>(
                        enemyBulletPrefab, transform.position, Quaternion.identity);
                    if (bullet != null)
                    {
                        // 从原始预制体取基础伤害，避免对象池复用时重复乘倍率。
                        ArenaBullet bulletConfig = enemyBulletPrefab.GetComponent<ArenaBullet>();
                        if (bulletConfig != null)
                            bullet.damage = bulletConfig.damage * damageMultiplier;

                        bullet.Init(dirToPlayer, true); // true代表是敌人子弹
                    }
                }
            }
        }

        // ================= 辅助方法 =================
        private void RotateToDirection(Vector2 dir)
        {
            float targetAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            // targetAngle += 90f; // 如果你的美术初始朝下，把这里解开
            float smoothAngle = Mathf.LerpAngle(transform.eulerAngles.z, targetAngle, Time.deltaTime * 15f);
            transform.rotation = Quaternion.Euler(0, 0, smoothAngle);
        }

        private void SetColor(Color c) { foreach (var r in allRenderers) r.color = c; }
        private void RestoreColors() { for (int i = 0; i < allRenderers.Length; i++) allRenderers[i].color = originalColors[i]; }

        [Header("随机掉落设置")]
        public GameObject[] dropPrefabs; // 🌟 变成一个数组，可以放多个

        private void Die()
        {
            if (GameManager.Instance != null) GameManager.Instance.AddKill();
            // 1. 如果有配置掉落物，且数组里确实有东西
            if (dropPrefabs != null && dropPrefabs.Length > 0)
            {
                // 🌟 核心：随机抽取一个索引
                int randomIndex = Random.Range(0, dropPrefabs.Length);
                GameObject chosenPrefab = dropPrefabs[randomIndex];

                // 2. 生成选中的那个掉落物
                ObjectPoolManager.Instance.Spawn<ItemDrop>(chosenPrefab, transform.position, Quaternion.identity);
            }

            if (EnemySpawner.Instance != null)
            {
                EnemySpawner.Instance.RemoveEnemy(this);
            }

            // 3. 怪物自己回池
            ObjectPoolManager.Instance.Return(gameObject);
        }
    }
}
