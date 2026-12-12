using UnityEngine;

namespace ArenaDemo
{
    public class ItemDrop : MonoBehaviour
    {
        public int itemID = 1;
        public int amount = 1;
        private Rigidbody2D rb;

        // 记录掉落物的拾取状态，拦截重复拾取。
        private bool isPickedUp = false;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
        }
        private void OnEnable()
        {
            // 对象启用时重置拾取状态。
            isPickedUp = false;

            // 调用 Invoke() 安排 15 秒后执行 ReturnToPool()。
            CancelInvoke();
            Invoke(nameof(ReturnToPool), 15f);
            if (rb != null)
            {
                // 调用 Random.Range() 设置掉落物的随机弹出速度。
                Debug.Log("弹出");
                Vector2 randomDir = new Vector2(Random.Range(-4f, 4f), Random.Range(3f, 6f));
                rb.velocity = randomDir;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // 跳过已经拾取的掉落物。
            if (isPickedUp) return;

            // 调用 CompareTag() 判断碰撞对象是否为玩家。
            if (other.CompareTag("Player"))
            {
                // 压测时直接调用 ReturnToPool() 回收掉落物。
                if (StressTest.TargetCount > 0)
                {
                    isPickedUp = true;
                    ReturnToPool();
                    return;
                }
                if (InventoryManager.Instance == null) return;

                // 调用 InventoryManager.TryAddItem() 尝试将物品放入背包。
                bool success = InventoryManager.Instance.TryAddItem(itemID, amount);

                if (success)
                {
                    isPickedUp = true; // 入包成功后更新拾取状态。
                    Debug.Log($"成功捡起物品 ID:{itemID}，数量:{amount}");
                    ReturnToPool(); // 调用 ReturnToPool() 回收已拾取的物品。
                }
                else
                {
                    // 背包容量不足时保留掉落物，等待再次拾取或超时回收。
                    Debug.Log("背包已满，无法拾取！");

                }
            }
        }

        // 取消定时任务并调用 ObjectPoolManager.Return() 回收物品。
        private void ReturnToPool()
        {
            CancelInvoke();
            ObjectPoolManager.Instance.Return(gameObject);
        }
    }
}