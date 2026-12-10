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

            // 1. 强行唤醒
            rb.WakeUp();

            // 2. 核心：让子弹的旋转角度对准它的飞行方向！
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, angle);

            // 3. 给速度
            rb.velocity = direction * speed;

        }
        void Update()
        {
            // 一直朝着自己的前方飞
            transform.Translate(Vector3.right * speed * Time.deltaTime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.gameObject.layer == LayerMask.NameToLayer("ArenaSolid") || other.CompareTag("Enemy"))
            {
                // 回收子弹
                // 如果撞到的是敌人
                if (other.CompareTag("Enemy")) // 记得给你的怪物Prefab打上 "Enemy" 标签
                {
                    // 获取怪物身上的脚本，调用扣血方法
                    ArenaEnemy enemy = other.GetComponent<ArenaEnemy>();
                    if (enemy != null)
                    {
                        enemy.TakeDamage(damage); // 造成伤害
                    }
                }

                ObjectPoolManager.Instance.Return(gameObject);
            }
            else if (isEnemyBullet && other.CompareTag("Player"))
            {
                // 敌人的子弹打玩家
                Debug.Log("玩家被射中啦！");
                other.GetComponent<SimplePlayerController>().TakeDamage(damage);
                ObjectPoolManager.Instance.Return(gameObject);
                Debug.Log("回收子弹");
            }
        }
    }
}