using UnityEngine;
using TMPro; // 使用 TextMeshPro 需要这个命名空间

public class HUDController : MonoBehaviour
{
    public TextMeshProUGUI hpText; // 在面板里把 HPText 拖进来
    public SimplePlayerController player; // 在面板里把玩家拖进来

    void Start()
    {
        // 订阅玩家的血量变化事件
        if (player != null)
        {
            player.OnHealthChanged += UpdateHPUI;
        }
    }

    // 当玩家血量变化时，自动调用这个方法
    private void UpdateHPUI(float current, float max)
    {
        if (hpText != null)
        {
            int displayCurrent = Mathf.CeilToInt(current);
            int displayMax = Mathf.CeilToInt(max);

            hpText.text = $"HP: {displayCurrent} / {displayMax}";
        }
    }

    // 销毁时取消订阅，防止内存泄漏
    private void OnDestroy()
    {
        if (player != null)
        {
            player.OnHealthChanged -= UpdateHPUI;
        }
    }
}