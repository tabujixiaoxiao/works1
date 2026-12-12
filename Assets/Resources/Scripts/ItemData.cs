using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "Game/ItemData")]
public class ItemData : ScriptableObject
{
    public int itemID;              // 指定 ItemDatabase.GetItem() 使用的物品编号。
    public string itemName;         // 设置背包显示的物品名称。
    public Sprite icon;             // 设置背包显示的物品图标。
    public int maxStack = 99;       // 设置单格物品堆叠上限。
    public GameObject dropPrefab;   // 保存物品对应的掉落预制体。
}