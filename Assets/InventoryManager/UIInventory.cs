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
        // Tab 键开关背包
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            Debug.Log(1);
            isOpen = !isOpen;
            inventoryPanel.SetActive(isOpen);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.TogglePause();
            }
        }
    }

    // 刷新 UI 显示
    // 在 UIInventory.cs 里
    private void RefreshUI()
    {
        if (InventoryManager.Instance == null) return;

        for (int i = 0; i < 30; i++)
        {
            int id = InventoryManager.Instance.GetItemID(i);
            int amount = InventoryManager.Instance.GetItemAmount(i);

            Transform slotTransform = slotUIObjects[i].transform;

            // 获取子物体组件
            TextMeshProUGUI nameText = slotTransform.GetChild(0).GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI amountText = slotTransform.GetChild(1).GetComponent<TextMeshProUGUI>();

            // 🌟 需要获取背景 Image 来显示图标
            UnityEngine.UI.Image iconImage = slotTransform.GetComponent<UnityEngine.UI.Image>();

            if (id == 0) // 空格子
            {
                nameText.text = "";
                amountText.text = "";
                if (iconImage != null) iconImage.sprite = null; // 清空图标
                iconImage.color = new Color(1, 1, 1, 0); // 隐藏图标背景
            }
            else
            {
                // 🌟 核心：查表！
                ItemData data = ItemDatabase.Instance.GetItem(id);

                if (data != null)
                {
                    nameText.text = data.itemName;
                    amountText.text = amount.ToString();

                    // 🌟 显示图标
                    if (iconImage != null)
                    {
                        iconImage.sprite = data.icon;
                        iconImage.color = new Color(1, 1, 1, 1); // 显示图标（不透明）
                    }
                }
                else
                {
                    nameText.text = "未知(ID:" + id + ")";
                    amountText.text = amount.ToString();
                }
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