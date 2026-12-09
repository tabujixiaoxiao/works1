using UnityEngine;

namespace ArenaDemo
{
    public class ArenaBullet : MonoBehaviour
    {
        public float speed = 20f;
        private Rigidbody2D rb;
        public float damage = 5f;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
        }

        public void Init(Vector2 direction)
        {
            // 因为生成时已经旋转好了，这里可以直接用 transform.right 飞
            // 或者为了保险，继续用传入的 direction * speed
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
                    Debug.Log("zaochengshanghai ");
                    ArenaEnemy enemy = other.GetComponent<ArenaEnemy>();
                    if (enemy != null)
                    {
                        enemy.TakeDamage(damage); // 造成伤害
                    }
                }

                ObjectPoolManager.Instance.Return(gameObject);
            }
        }
    }
}