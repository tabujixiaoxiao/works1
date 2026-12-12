using UnityEngine;
using TMPro;
using UnityEngine.UI;
using ArenaDemo;

public class UIInventory : MonoBehaviour
{
    [Header("UI 引用")]
    public GameObject inventoryPanel; // 整个背包面板（默认隐藏）
    public Transform slotParent;     // 你的 Grid Layout Group 所在位置
    public GameObject slotPrefab;    // 刚才做的 Slot_0 格子 Prefab
    public SimplePlayerController playerController; // 玩家控制器（用来防误触）

    private bool isOpen = false;
    private bool wasPausedBeforeOpen;
    public bool IsOpen => isOpen;
    private GameObject[] slotUIObjects;

    private void Start()
    {
        // 初始化时，生成 30 个格子
        slotUIObjects = new GameObject[30];
        for (int i = 0; i < 30; i++)
        {
            slotUIObjects[i] = Instantiate(slotPrefab, slotParent);
        }

        // 监听背包数据变化
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged += RefreshUI;
        }

        inventoryPanel.SetActive(false); // 默认隐藏
        RefreshUI();
    }

    private void Update()
    {
        // 背包打开时暂停，关闭后恢复打开前的暂停状态。
        if (GameManager.Instance != null && GameManager.Instance.isGameOver) return;
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            isOpen = !isOpen;
            inventoryPanel.SetActive(isOpen);
            if (GameManager.Instance != null)
            {
                if (isOpen) { wasPausedBeforeOpen = GameManager.Instance.IsPaused; GameManager.Instance.SetPause(true); }
                else GameManager.Instance.SetPause(wasPausedBeforeOpen);
            }
        }
    }

    // 刷新 UI 显示
    // 在 UIInventory.cs 里
    private void RefreshUI()
    {
        // 背包数据或格子尚未准备好时，不刷新。
        if (InventoryManager.Instance == null || slotUIObjects == null)
            return;

        // 空格和有物品时的背景颜色。
        Color emptyColor = new Color32(153, 145, 163, 255);
        Color occupiedColor = new Color32(90, 65, 110, 255);

        for (int i = 0; i < slotUIObjects.Length; i++)
        {
            int id = InventoryManager.Instance.GetItemID(i);
            int amount = InventoryManager.Instance.GetItemAmount(i);

            Transform slot = slotUIObjects[i].transform;

            // 按子物体名称查找，不依赖它们在 Hierarchy 中的顺序。
            Transform backgroundTransform = slot.Find("Background");
            Transform iconTransform = slot.Find("icon");
            Transform countTransform = slot.Find("Count");
            Transform nameTransform = slot.Find("Name");

            // 如果 Prefab 层级或名称不对，给出明确报错。
            if (backgroundTransform == null ||
                iconTransform == null ||
                countTransform == null ||
                nameTransform == null)
            {
                Debug.LogError(
                    "背包格子缺少子物体，请检查 Background、icon、Count、Name。",
                    slot.gameObject
                );
                continue;
            }

            Image backgroundImage = backgroundTransform.GetComponent<Image>();
            Image iconImage = iconTransform.GetComponent<Image>();
            TextMeshProUGUI countText = countTransform.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI nameText = nameTransform.GetComponent<TextMeshProUGUI>();

            if (backgroundImage == null ||
                iconImage == null ||
                countText == null ||
                nameText == null)
            {
                Debug.LogError(
                    "背包格子组件缺失：Background 和 icon 需要 Image，" +
                    "Count 和 Name 需要 TextMeshProUGUI。",
                    slot.gameObject
                );
                continue;
            }

            // 默认先按空格处理，避免刷新时残留上一次的图标或文字。
            backgroundImage.color = emptyColor;
            iconImage.sprite = null;
            iconImage.enabled = false;
            countText.text = "";
            nameText.text = "";

            // ID 为 0 表示空格。
            if (id == 0)
                continue;

            // 有物品时换成深紫色背景，并显示数量。
            backgroundImage.color = occupiedColor;
            countText.text = amount.ToString();

            // 根据 ID 查询物品名称和图标。
            ItemDatabase database = ItemDatabase.Instance;
            ItemData data = database != null ? database.GetItem(id) : null;

            if (data == null)
            {
                // 配置不存在时保留 ID，方便排查。
                nameText.text = "未知 " + id;
                continue;
            }

            nameText.text = data.itemName;

            // 有图标才显示 Image，防止空 Sprite 显示白块。
            if (data.icon != null)
            {
                iconImage.sprite = data.icon;
                iconImage.color = Color.white;
                iconImage.enabled = true;
                iconImage.preserveAspect = true;
            }
        }
    }

    private void OnDestroy()
    {
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged -= RefreshUI;
        }
    }
}