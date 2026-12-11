using UnityEngine;
using Mono.Data.Sqlite;
using System.IO;
using System;
using System.Collections.Generic;
using System.Data;
using Unity.VisualScripting.Dependencies.Sqlite;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance;
    public int maxSlots = 30;
    public int maxStackSize = 99;

    // 内存数据
    private int[] itemIDs;
    private int[] itemAmounts;

    public event Action OnInventoryChanged;

    private string dbPath;

    private void Awake()
    {
        Instance = this;
        itemIDs = new int[maxSlots];
        itemAmounts = new int[maxSlots];
    }

    private void Start()
    {
        // 数据库路径（测试题指定路径）
        dbPath = "URI=file:" + Path.Combine(Application.persistentDataPath, "Backpack.db");

        CreateTable(); // 建表
        LoadInventory(); // 启动时读取
    }

    private void CreateTable()
    {
        using (var conn = new SqliteConnection(dbPath))
        {
            conn.Open();
            using (var cmd = conn.CreateCommand())
            {
                // 包含测试题要求的：格子编号、物品ID、数量、版本
                cmd.CommandText = @"CREATE TABLE IF NOT EXISTS Inventory (
                                    SlotIndex INTEGER PRIMARY KEY, 
                                    ItemID INTEGER, 
                                    Amount INTEGER, 
                                    Version INTEGER)";
                cmd.ExecuteNonQuery();
            }
        }
    }

    public bool TryAddItem(int id, int amount)
    {
        if (id <= 0 || amount <= 0) return false;

        // 1. 先补堆叠
        for (int i = 0; i < maxSlots; i++)
        {
            if (itemIDs[i] == id && itemAmounts[i] < maxStackSize)
            {
                int space = maxStackSize - itemAmounts[i];
                int addAmount = Mathf.Min(space, amount);
                itemAmounts[i] += addAmount;
                amount -= addAmount;
                if (amount <= 0)
                {
                    OnInventoryChanged?.Invoke();
                    SaveInventory(); // 存入数据库
                    return true;
                }
            }
        }

        // 2. 占空格
        for (int i = 0; i < maxSlots; i++)
        {
            if (itemIDs[i] == 0)
            {
                itemIDs[i] = id;
                int addAmount = Mathf.Min(maxStackSize, amount);
                itemAmounts[i] = addAmount;
                amount -= addAmount;
                if (amount <= 0)
                {
                    OnInventoryChanged?.Invoke();
                    SaveInventory(); // 存入数据库
                    return true;
                }
            }
        }

        OnInventoryChanged?.Invoke();
        return false; // 满了
    }

    public void SaveInventory()
    {
        using (var conn = new SqliteConnection(dbPath))
        {
            conn.Open();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "DELETE FROM Inventory";
                cmd.ExecuteNonQuery();

                for (int i = 0; i < maxSlots; i++)
                {
                    if (itemIDs[i] != 0)
                    {
                        cmd.CommandText = $"INSERT INTO Inventory (SlotIndex, ItemID, Amount, Version) VALUES ({i}, {itemIDs[i]}, {itemAmounts[i]}, 1)";
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }
        Debug.Log("【SQLite】背包已保存到：" + dbPath);
    }

    public void LoadInventory()
    {
        // 清空内存
        for (int i = 0; i < maxSlots; i++) { itemIDs[i] = 0; itemAmounts[i] = 0; }

        using (var conn = new SqliteConnection(dbPath))
        {
            conn.Open();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT SlotIndex, ItemID, Amount FROM Inventory";
                using (IDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int slot = reader.GetInt32(0);
                        int id = reader.GetInt32(1);
                        int amount = reader.GetInt32(2);

                        if (slot >= 0 && slot < maxSlots)
                        {
                            itemIDs[slot] = id;
                            itemAmounts[slot] = amount;
                        }
                    }
                }
            }
        }
        Debug.Log("【SQLite】背包已从本地恢复！");
        OnInventoryChanged?.Invoke(); // 刷新 UI
    }

    public int GetItemID(int slotIndex) => itemIDs[slotIndex];
    public int GetItemAmount(int slotIndex) => itemAmounts[slotIndex];

    private void OnApplicationQuit()
    {
        SaveInventory(); // 退出时自动保存
    }
}