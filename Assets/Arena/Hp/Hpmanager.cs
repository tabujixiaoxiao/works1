using UnityEngine;
using TMPro; // 引入血量文本使用的 TMPro 类型。

public class HUDController : MonoBehaviour
{
    public TextMeshProUGUI hpText; // 显示当前生命和最大生命。
    public SimplePlayerController player; // 引用提供血量事件的 SimplePlayerController。

    void Start()
    {
        // 订阅 SimplePlayerController.OnHealthChanged 事件。
        if (player != null)
        {
            player.OnHealthChanged += UpdateHPUI;
        }
    }

    // 调用 UpdateHPUI() 更新血量文本。
    private void UpdateHPUI(float current, float max)
    {
        if (hpText != null)
        {
            int displayCurrent = Mathf.CeilToInt(current);
            int displayMax = Mathf.CeilToInt(max);

            hpText.text = $"HP: {displayCurrent} / {displayMax}";
        }
    }

    // 取消血量事件订阅。
    private void OnDestroy()
    {
        if (player != null)
        {
            player.OnHealthChanged -= UpdateHPUI;
        }
    }
}