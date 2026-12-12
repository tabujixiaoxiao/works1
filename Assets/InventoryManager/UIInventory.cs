using UnityEngine;
using TMPro;
using UnityEngine.UI;
using ArenaDemo;

public class UIInventory : MonoBehaviour
{
    [Header("UI 引用")]
    public GameObject inventoryPanel; // 控制背包面板的显示状态。
    public Transform slotParent;     // 指定生成背包格子的父节点。
    public GameObject slotPrefab;    // 指定实例化背包格子使用的预制体。
    public SimplePlayerController playerController; // 保存玩家控制器引用。

    private bool isOpen = false;
    private bool wasPausedBeforeOpen;
    public bool IsOpen => isOpen;
    private GameObject[] slotUIObjects;

    private void Start()
    {
        // 调用 Instantiate() 创建 30 个背包格子。
        slotUIObjects = new GameObject[30];
        for (int i = 0; i < 30; i++)
        {
            slotUIObjects[i] = Instantiate(slotPrefab, slotParent);
        }

        // 订阅 InventoryManager.OnInventoryChanged 事件并绑定 RefreshUI()。
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged += RefreshUI;
        }

        inventoryPanel.SetActive(false); // 初始化时隐藏背包面板。
        RefreshUI();
    }

    private void Update()
    {
        // 调用 GameManager.SetPause() 暂停对局或恢复打开背包前的状态。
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

    // 调用 InventoryManager.GetItemID() 和 GetItemAmount() 获取各格数据。
    private void RefreshUI()
    {
        // 检查背包管理器和格子数组的初始化状态。
        if (InventoryManager.Instance == null || slotUIObjects == null)
            return;

        // 设置空格和已占用格子的背景色。
        Color emptyColor = new Color32(153, 145, 163, 255);
        Color occupiedColor = new Color32(90, 65, 110, 255);

        for (int i = 0; i < slotUIObjects.Length; i++)
        {
            int id = InventoryManager.Instance.GetItemID(i);
            int amount = InventoryManager.Instance.GetItemAmount(i);

            Transform slot = slotUIObjects[i].transform;

            // 调用 Transform.Find() 查找背景、图标、数量和名称节点。
            Transform backgroundTransform = slot.Find("Background");
            Transform iconTransform = slot.Find("icon");
            Transform countTransform = slot.Find("Count");
            Transform nameTransform = slot.Find("Name");

            // 检查格子子节点并记录缺失信息。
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

            // 重置格子的背景、图标和文本。
            backgroundImage.color = emptyColor;
            iconImage.sprite = null;
            iconImage.enabled = false;
            countText.text = "";
            nameText.text = "";

            // 跳过物品编号为零的空格。
            if (id == 0)
                continue;

            // 设置已占用格子的背景色并显示物品数量。
            backgroundImage.color = occupiedColor;
            countText.text = amount.ToString();

            // 调用 ItemDatabase.GetItem() 查询物品名称和图标。
            ItemDatabase database = ItemDatabase.Instance;
            ItemData data = database != null ? database.GetItem(id) : null;

            if (data == null)
            {
                // 未找到配置时显示物品编号。
                nameText.text = "未知 " + id;
                continue;
            }

            nameText.text = data.itemName;

            // 图标资源存在时启用图标组件。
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