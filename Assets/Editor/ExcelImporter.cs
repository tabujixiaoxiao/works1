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

        // 确保你的 Resources 下有一个 ItemDatabase 资产
        ItemDatabase db = Resources.Load<ItemDatabase>("ItemDatabase");
        if (db == null) { Debug.LogError("找不到ItemDatabase资产！"); return; }

        db.allItems.Clear();

        for (int i = 1; i < lines.Length; i++) // 跳过表头
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            string[] cols = lines[i].Split(',');

            ItemData newItem = ScriptableObject.CreateInstance<ItemData>();
            newItem.itemID = int.Parse(cols[0]);
            newItem.itemName = cols[1];
            newItem.maxStack = int.Parse(cols[3]);

            // 自动加载图标
            newItem.icon = Resources.Load<Sprite>(cols[2]);

            // 存成 SO 资产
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