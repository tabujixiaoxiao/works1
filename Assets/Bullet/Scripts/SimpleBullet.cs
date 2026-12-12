using UnityEngine;

namespace ArenaDemo
{
    public class ArenaBullet : MonoBehaviour
    {
        public float speed = 20f;
        private Rigidbody2D rb;
        public float damage = 5f;
        private bool isEnemyBullet = false;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
        }

        public void Init(Vector2 direction, bool fromEnemy = false)
        {
            isEnemyBullet = fromEnemy;

            // 调用 Rigidbody2D.WakeUp() 唤醒子弹刚体。
            rb.WakeUp();

            // 根据飞行方向设置子弹朝向。
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, angle);

            // 按发射方向和速度设置刚体速度。
            rb.velocity = direction * speed;

        }
        void Update()
        {
            // 调用 Transform.Translate() 沿子弹本地横轴移动。
            transform.Translate(Vector3.right * speed * Time.deltaTime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.gameObject.layer == LayerMask.NameToLayer("ArenaSolid") || other.CompareTag("Enemy"))
            {
                // 处理子弹命中障碍或怪物后的回收。
                // 根据 Enemy 标签判断命中对象。
                if (other.CompareTag("Enemy")) // 进入怪物命中处理。
                {
                    // 获取命中对象的 ArenaEnemy 组件。
                    ArenaEnemy enemy = other.GetComponent<ArenaEnemy>();
                    if (enemy != null)
                    {
                        enemy.TakeDamage(damage); // 调用 ArenaEnemy.TakeDamage() 结算伤害。
                    }
                }

                ObjectPoolManager.Instance.Return(gameObject);
            }
            else if (isEnemyBullet && other.CompareTag("Player"))
            {
                // 调用 SimplePlayerController.TakeDamage() 扣血并调用 ObjectPoolManager.Return() 回收敌方子弹。
                Debug.Log("玩家被射中啦！");
                other.GetComponent<SimplePlayerController>().TakeDamage(damage);
                ObjectPoolManager.Instance.Return(gameObject);
                Debug.Log("回收子弹");
            }
        }
    }
}