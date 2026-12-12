using UnityEngine;

// 读取 InventoryManager.UpgradeLevels 计算攻击、生命和移速加成。
public sealed class PlayerStats : MonoBehaviour
{
    public static int Level(int kind)
    {
        var inventory = InventoryManager.Instance;
        return inventory != null && inventory.IsReady ? inventory.UpgradeLevels[kind] : 0;
    }
    public static float AttackBonus => Level(0) * 2f;
    public static float HealthBonus => Level(1) * 10f;
    public static float SpeedBonus => Level(2) * 0.2f;
}
