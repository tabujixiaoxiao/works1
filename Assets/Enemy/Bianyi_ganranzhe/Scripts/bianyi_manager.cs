using UnityEngine;

namespace ArenaDemo
{
    public class ArenaEnemy : MonoBehaviour
    {
        public float maxHealth = 10f;
        private float currentHealth;

        private SpriteRenderer[] allRenderers;
        private Color[] originalColors;

        // 计时器变量
        private float flashTimer = 0f;
        private const float FLASH_DURATION = 0.1f;

        private void Awake()
        {
            allRenderers = GetComponentsInChildren<SpriteRenderer>();
            originalColors = new Color[allRenderers.Length];
            for (int i = 0; i < allRenderers.Length; i++)
            {
                originalColors[i] = allRenderers[i].color;
            }
        }

        private void OnEnable()
        {
            // 每次从池子拿出来，重置血量、重置计时、恢复颜色
            currentHealth = maxHealth;
            flashTimer = 0f;
            RestoreColors();
        }

        public void TakeDamage(float damage)
        {
            if (currentHealth <= 0) return; // 已经死了就别受伤了

            currentHealth -= damage;

            // 只要挨打，就把计时器重置回 0.1 秒
            flashTimer = FLASH_DURATION;
            SetColor(Color.red); // 瞬间变红

            if (currentHealth <= 0)
            {
                Die();
            }
        }

        private void Update()
        {
            // 如果计时器大于 0，说明正在受击状态
            if (flashTimer > 0)
            {
                flashTimer -= Time.deltaTime;

                // 计时结束，恢复颜色
                if (flashTimer <= 0)
                {
                    RestoreColors();
                }
            }
        }

        private void Die()
        {
            // 死亡时立刻恢复颜色，防止下次拿出来还是红的
            RestoreColors();

            // 核心：回收进池子
            ObjectPoolManager.Instance.Return(gameObject);
        }

        private void SetColor(Color color)
        {
            for (int i = 0; i < allRenderers.Length; i++)
            {
                allRenderers[i].color = color;
            }
        }

        private void RestoreColors()
        {
            for (int i = 0; i < allRenderers.Length; i++)
            {
                allRenderers[i].color = originalColors[i];
            }
        }
    }
}