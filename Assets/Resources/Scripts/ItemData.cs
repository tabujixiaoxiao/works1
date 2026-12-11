using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "Game/ItemData")]
public class ItemData : ScriptableObject
{
    public int itemID;              // 物品ID
    public string itemName;         // 物品名字
    public Sprite icon;             // 物品图标
    public int maxStack = 99;       // 最大堆叠数量
    public GameObject dropPrefab;   // 掉落物Prefab（给怪物掉落用的）
}