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

    // 保存各格子的物品编号和数量。
    private int[] itemIDs;
    private int[] itemAmounts;

    public event Action OnInventoryChanged;

    private string dbPath;
    private bool testInventory;
    public int[] UpgradeLevels { get; private set; } = new int[3];
    public bool IsReady { get; private set; }

    private void Awake()
    {
        Instance = this;
        testInventory = StressTest.TargetCount > 0 && gameObject.scene.name == "Arena";
        itemIDs = new int[maxSlots];
        itemAmounts = new int[maxSlots];
    }

    private void Start()
    {
        // 设置 Backpack.db 的持久化路径。
        dbPath = "URI=file:" + Path.Combine(Application.persistentDataPath, "Backpack.db");

        if (testInventory)
        {
            // 压测时只读加载已有存档，无存档时初始化空背包。
            if (!File.Exists(Path.Combine(Application.persistentDataPath, "Backpack.db"))) { IsReady = true; return; }
            dbPath += ";Read Only=True;FailIfMissing=True";
        }
        else CreateTable();
        LoadInventory(); // 调用 LoadInventory() 恢复背包格子数据。
        LoadUpgrades();
        IsReady = true;
    }

    private void CreateTable()
    {
        using (var conn = new SqliteConnection(dbPath))
        {
            conn.Open();
            using (var cmd = conn.CreateCommand())
            {
                // 创建保存格子索引、物品编号、数量和版本的 Inventory 表。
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
        if (testInventory || id <= 0 || amount <= 0) return false;

        // 调用 ItemDatabase.GetItem() 查询物品堆叠上限。
        ItemData data = ItemDatabase.Instance != null ? ItemDatabase.Instance.GetItem(id) : null;
        int itemMaxStack = data != null ? data.maxStack : 99; // 缺少配置时使用默认堆叠上限 99。

        // 统计当前物品可用的背包容量。
        int totalSpace = 0;
        for (int i = 0; i < maxSlots; i++)
        {
            if (itemIDs[i] == 0)
            {
                totalSpace += itemMaxStack; // 累加空格可容纳的数量。
            }
            else if (itemIDs[i] == id)
            {
                totalSpace += (itemMaxStack - itemAmounts[i]); // 累加同类物品剩余的堆叠空间。
            }
        }

        // 容量不足时拒绝本次入包。
        if (totalSpace < amount)
        {
            return false;
        }

        // 按已有堆叠和空格的顺序分配物品。

        // 优先补充未满的同类物品堆叠。
        for (int i = 0; i < maxSlots; i++)
        {
            if (itemIDs[i] == id && itemAmounts[i] < itemMaxStack)
            {
                int space = itemMaxStack - itemAmounts[i];
                int addAmount = Mathf.Min(space, amount);
                itemAmounts[i] += addAmount;
                amount -= addAmount;
                if (amount <= 0) break; // 分配完成后结束堆叠遍历。
            }
        }

        // 将剩余物品分配到空格。
        if (amount > 0)
        {
            for (int i = 0; i < maxSlots; i++)
            {
                if (itemIDs[i] == 0)
                {
                    itemIDs[i] = id;
                    int addAmount = Mathf.Min(itemMaxStack, amount);
                    itemAmounts[i] = addAmount;
                    amount -= addAmount;
                    if (amount <= 0) break; // 分配完成后结束空格遍历。
                }
            }
        }

        // 触发 OnInventoryChanged 事件并调用 SaveInventory() 保存背包。
        OnInventoryChanged?.Invoke();
        SaveInventory();
        return true;
    }

    public void SaveInventory()
    {
        if (testInventory) return;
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
        // 读取存档前重置内存中的格子数据。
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
        OnInventoryChanged?.Invoke(); // 触发 OnInventoryChanged 事件通知 UIInventory 刷新。
    }

    public int GetItemID(int slotIndex) => itemIDs[slotIndex];
    public int GetItemAmount(int slotIndex) => itemAmounts[slotIndex];

    private void LoadUpgrades()
    {
        using (var conn = new SqliteConnection(dbPath))
        {
            conn.Open();
            using (var cmd = conn.CreateCommand())
            {
                if (testInventory)
                {
                    cmd.CommandText = "SELECT 1 FROM sqlite_master WHERE type='table' AND name='Upgrades'";
                    if (cmd.ExecuteScalar() == null) return;
                }
                else
                {
                    cmd.CommandText = "CREATE TABLE IF NOT EXISTS Upgrades (Kind INTEGER PRIMARY KEY, Level INTEGER NOT NULL)";
                    cmd.ExecuteNonQuery();
                }
                cmd.CommandText = "SELECT Kind, Level FROM Upgrades";
                using (var reader = cmd.ExecuteReader())
                    while (reader.Read())
                    {
                        int kind = reader.GetInt32(0);
                        if (kind >= 0 && kind < UpgradeLevels.Length)
                            UpgradeLevels[kind] = Mathf.Clamp(reader.GetInt32(1), 0, 5);
                    }
            }
        }
    }

    public int CountItem(int id)
    {
        int count = 0;
        for (int i = 0; i < maxSlots; i++) if (itemIDs[i] == id) count += itemAmounts[i];
        return count;
    }

    // 调用 CountItem() 核对材料，在同一事务中扣除材料并保存升级等级。
    public string TryUpgrade(int kind)
    {
        if (testInventory) return "压测中不能升级";
        if (!IsReady) return "背包尚未加载";
        if (kind < 0 || kind >= 3) return "升级类型无效";
        if (UpgradeLevels[kind] >= 5) return "已满级";
        int id = kind == 0 ? 4 : kind == 1 ? 1 : 5;
        if (CountItem(id) < 5) return "材料不足";
        int[] ids = (int[])itemIDs.Clone();
        int[] amounts = (int[])itemAmounts.Clone();
        int remain = 5;
        for (int i = 0; i < maxSlots && remain > 0; i++)
        {
            if (ids[i] != id) continue;
            int used = Mathf.Min(remain, amounts[i]);
            amounts[i] -= used; remain -= used;
            if (amounts[i] == 0) ids[i] = 0;
        }
        int level = UpgradeLevels[kind] + 1;
        try
        {
            using (var conn = new SqliteConnection(dbPath))
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = tx;
                    cmd.CommandText = "DELETE FROM Inventory";
                    cmd.ExecuteNonQuery();
                    for (int i = 0; i < maxSlots; i++)
                    {
                        if (ids[i] == 0) continue;
                        cmd.CommandText = $"INSERT INTO Inventory (SlotIndex, ItemID, Amount, Version) VALUES ({i}, {ids[i]}, {amounts[i]}, 1)";
                        cmd.ExecuteNonQuery();
                    }
                    cmd.CommandText = $"INSERT OR REPLACE INTO Upgrades (Kind, Level) VALUES ({kind}, {level})";
                    cmd.ExecuteNonQuery();
                    tx.Commit();
                }
            }
        }
        catch (Exception e) { Debug.LogError("升级保存失败: " + e); return "保存失败，请重试"; }
        itemIDs = ids; itemAmounts = amounts; UpgradeLevels[kind] = level;
        OnInventoryChanged?.Invoke();
        return "升级成功";
    }

    private void OnApplicationQuit()
    {
        if (IsReady) SaveInventory(); // 背包初始化完成后调用 SaveInventory() 保存数据。
    }
}
