using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "ItemDatabase", menuName = "Game/ItemDatabase")]
public class ItemDatabase : ScriptableObject
{
    public List<ItemData> allItems = new List<ItemData>();

    // 提供物品配置的单例访问入口。
    private static ItemDatabase _instance;
    public static ItemDatabase Instance
    {
        get
        {
            // 调用 Resources.Load() 加载 ItemDatabase 资源。
            if (_instance == null)
            {
                _instance = Resources.Load<ItemDatabase>("ItemDatabase");
            }
            return _instance;
        }
    }

    // 根据物品编号查找并返回 ItemData 配置。
    public ItemData GetItem(int id)
    {
        return allItems.Find(x => x.itemID == id);
    }
}