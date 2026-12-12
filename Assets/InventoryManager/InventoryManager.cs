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
        // 数据库路径（测试题指定路径）
        dbPath = "URI=file:" + Path.Combine(Application.persistentDataPath, "Backpack.db");

        if (testInventory)
        {
            // 使用现有物品和升级等级参加压测；首次没有存档时使用空背包。
            if (!File.Exists(Path.Combine(Application.persistentDataPath, "Backpack.db"))) { IsReady = true; return; }
            dbPath += ";Read Only=True;FailIfMissing=True";
        }
        else CreateTable();
        LoadInventory(); // 启动时读取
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
        if (testInventory || id <= 0 || amount <= 0) return false;

        // 🌟 1. 从数据库读取该物品的配置（解决堆叠上限问题）
        ItemData data = ItemDatabase.Instance != null ? ItemDatabase.Instance.GetItem(id) : null;
        int itemMaxStack = data != null ? data.maxStack : 99; // 如果没查到，默认99

        // 🌟 2. 预判容量：先算算背包到底能不能装下这么多！
        int totalSpace = 0;
        for (int i = 0; i < maxSlots; i++)
        {
            if (itemIDs[i] == 0)
            {
                totalSpace += itemMaxStack; // 空格子能装的最大数量
            }
            else if (itemIDs[i] == id)
            {
                totalSpace += (itemMaxStack - itemAmounts[i]); // 已有的同类物品还能装多少
            }
        }

        // 🌟 3. 如果剩余空间不够，直接拒绝，防止“部分装入”刷物品！
        if (totalSpace < amount)
        {
            return false;
        }

        // ==========================================
        // 空间绝对够了，开始正式放入（拆分成两步，逻辑非常安全）
        // ==========================================

        // 4. 先补已有堆叠
        for (int i = 0; i < maxSlots; i++)
        {
            if (itemIDs[i] == id && itemAmounts[i] < itemMaxStack)
            {
                int space = itemMaxStack - itemAmounts[i];
                int addAmount = Mathf.Min(space, amount);
                itemAmounts[i] += addAmount;
                amount -= addAmount;
                if (amount <= 0) break; // 放完了就跳出循环
            }
        }

        // 5. 再占空格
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
                    if (amount <= 0) break; // 放完了就跳出循环
                }
            }
        }

        // 🌟 6. 统一处理通知和存档（因为前面已经预判了容量，走到这里绝对是放进去的）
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

    // 升级与扣材料一次提交，失败时原内存和数据库均保持不变。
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
        if (IsReady) SaveInventory(); // 读取成功后才保存，避免加载失败时覆盖旧背包
    }
}
