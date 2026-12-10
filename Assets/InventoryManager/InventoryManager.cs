using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    // 单例（方便任何地方调用）
    public static InventoryManager Instance;

    // 定义一个格子的数据结构
    [System.Serializable]
    public struct Slot
    {
        public int itemID;  // 物品ID（0 表示空格子）
        public int amount;  // 物品数量
    }

    // 🌟 核心：这就是那 30 个格子！
    public Slot[] slots = new Slot[30];

    private void Awake()
    {
        Instance = this;
    }

    // 玩家捡东西时，调用这个方法
    public bool TryAddItem(int id, int count, int maxStack)
    {
        // 1. 先找有没有已经放了同样物品，且没满的格子（先补堆叠）
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i].itemID == id && slots[i].amount < maxStack)
            {
                slots[i].amount += count;
                // 这里可以触发事件通知 UI 更新
                return true;
            }
        }

        // 2. 如果没有，就找空格子（占空格）
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i].itemID == 0) // 0代表空
            {
                slots[i].itemID = id;
                slots[i].amount = count;
                return true;
            }
        }

        // 3. 如果上面都没执行，说明背包满了
        Debug.Log("背包已满！");
        return false;
    }
}