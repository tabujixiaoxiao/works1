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
    private void RefreshUI()
    {
        if (InventoryManager.Instance == null) return;

        for (int i = 0; i < 30; i++)
        {
            int id = InventoryManager.Instance.GetItemID(i);
            int amount = InventoryManager.Instance.GetItemAmount(i);
            // 根据实际结构：根节点是背景，子物体 0 是 Name，子物体 1 是 Count
            Transform slotTransform = slotUIObjects[i].transform;
            TextMeshProUGUI nameText = slotTransform.GetChild(0).GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI amountText = slotTransform.GetChild(1).GetComponent<TextMeshProUGUI>();

            if (id == 0) // 空格子
            {
                nameText.text = "";
                amountText.text = "";
            }
            else
            {
                // 这里暂时写死名字，后面接入 ScriptableObject 配表后改成查表
                nameText.text = id == 1 ? "金币" : "物品" + id;
                amountText.text = amount.ToString();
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