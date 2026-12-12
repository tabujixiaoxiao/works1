using UnityEngine;

namespace ArenaDemo
{
    public class ItemDrop : MonoBehaviour
    {
        public int itemID = 1;
        public int amount = 1;
        private Rigidbody2D rb;

        // 核心标记：防止玩家在触碰的同一帧多次触发
        private bool isPickedUp = false;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
        }
        private void OnEnable()
        {
            // 每次从对象池拿出来，重置状态
            isPickedUp = false;

            // 可选：如果 15 秒没被捡走，自动回池，防卡死
            CancelInvoke();
            Invoke(nameof(ReturnToPool), 15f);
            if (rb != null)
            {
                // X轴随机 -4 到 4，Y轴随机 3 到 6（向上弹）
                Debug.Log("弹出");
                Vector2 randomDir = new Vector2(Random.Range(-4f, 4f), Random.Range(3f, 6f));
                rb.velocity = randomDir;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // 1. 如果已经捡过了，直接返回
            if (isPickedUp) return;

            // 2. 判断撞到的是不是玩家
            if (other.CompareTag("Player"))
            {
                // 压测保留掉落与回收，测试物品不进入正式背包。
                if (StressTest.TargetCount > 0)
                {
                    isPickedUp = true;
                    ReturnToPool();
                    return;
                }
                if (InventoryManager.Instance == null) return;

                // 3. 尝试放进背包（注意这里可能需要你补全第三个参数，视你的 InventoryManager 而定）
                bool success = InventoryManager.Instance.TryAddItem(itemID, amount);

                if (success)
                {
                    isPickedUp = true; // 标记为已捡起
                    Debug.Log($"成功捡起物品 ID:{itemID}，数量:{amount}");
                    ReturnToPool(); // 捡起成功后，回收掉落物
                }
                else
                {
                    // 🌟 核心考点：背包满了，物品留在原地不消失
                    Debug.Log("背包已满，无法拾取！");

                    // 这里可以加一行 UI 提示代码，比如：UIManager.Instance.ShowTip("背包已满");
                }
            }
        }

        // 统一回收
        private void ReturnToPool()
        {
            CancelInvoke();
            ObjectPoolManager.Instance.Return(gameObject);
        }
    }
}