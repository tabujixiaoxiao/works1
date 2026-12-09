using UnityEngine;

namespace ArenaDemo
{
    public class ArenaBullet : MonoBehaviour
    {
        public float speed = 20f;
        private Rigidbody2D rb;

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
            if (other.CompareTag("Wall") || other.CompareTag("Enemy"))
            {
                // 回收子弹
                ObjectPoolManager.Instance.Return(gameObject);
            }
        }
    }
}