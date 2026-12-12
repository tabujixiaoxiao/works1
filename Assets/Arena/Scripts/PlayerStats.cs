using UnityEngine;

// 升级只保存等级；实际属性由基础值和等级计算，不修改共享配置资源。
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
