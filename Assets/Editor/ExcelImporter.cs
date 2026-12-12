using UnityEngine;
using UnityEditor;
using System.IO;
using NUnit.Framework.Interfaces;

public class ExcelImporter : Editor
{
    [MenuItem("Tools/导入CSV数据")]
    public static void ImportCSV()
    {
        string csvPath = Application.dataPath + "/Resources/Items.csv";
        if (!File.Exists(csvPath)) { Debug.LogError("找不到CSV文件！"); return; }

        string[] lines = File.ReadAllLines(csvPath);

        // 调用 Resources.Load() 读取 ItemDatabase 配置。
        ItemDatabase db = Resources.Load<ItemDatabase>("ItemDatabase");
        if (db == null) { Debug.LogError("找不到ItemDatabase资产！"); return; }

        db.allItems.Clear();

        for (int i = 1; i < lines.Length; i++) // 跳过 CSV 表头并逐行解析物品。
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            string[] cols = lines[i].Split(',');

            ItemData newItem = ScriptableObject.CreateInstance<ItemData>();
            newItem.itemID = int.Parse(cols[0]);
            newItem.itemName = cols[1];
            newItem.maxStack = int.Parse(cols[3]);

            // 调用 Resources.Load() 加载物品图标。
            newItem.icon = Resources.Load<Sprite>(cols[2]);

            // 调用 AssetDatabase.CreateAsset() 创建物品配置资源。
            string savePath = $"Assets/Resources/Items/Item_{newItem.itemID}.asset";
            AssetDatabase.CreateAsset(newItem, savePath);
            db.allItems.Add(newItem);
        }

        EditorUtility.SetDirty(db);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"导入成功！共导入了 {db.allItems.Count} 个物品。");
    }
}