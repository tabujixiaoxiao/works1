using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "ItemDatabase", menuName = "Game/ItemDatabase")]
public class ItemDatabase : ScriptableObject
{
    public List<ItemData> allItems = new List<ItemData>();

    // 🌟 新增：单例访问器
    private static ItemDatabase _instance;
    public static ItemDatabase Instance
    {
        get
        {
            // 如果是空的，就去 Resources 文件夹里找名为 "ItemDatabase" 的资产
            if (_instance == null)
            {
                _instance = Resources.Load<ItemDatabase>("ItemDatabase");
            }
            return _instance;
        }
    }

    // 提供通过 ID 查物品的方法
    public ItemData GetItem(int id)
    {
        return allItems.Find(x => x.itemID == id);
    }
}