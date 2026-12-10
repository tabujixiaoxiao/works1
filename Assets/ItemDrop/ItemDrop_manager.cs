using UnityEngine;

namespace ArenaDemo
{
    public class ItemDrop : MonoBehaviour
    {
        public int itemID = 1;
        public int amount = 1;
        public int MaxStack;

        // 当玩家踩到的时候（配合玩家的按键检测，或者直接碰触）
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                // 逻辑：尝试捡起
                bool pickedUp = InventoryManager.Instance.TryAddItem(itemID, amount,MaxStack);

                if (pickedUp)
                {
                    // 捡起成功了，回收进池子
                    ObjectPoolManager.Instance.Return(gameObject);
                }
                else
                {
                    Debug.Log("背包满了，捡不起来！");
                }
            }
        }
    }
}
