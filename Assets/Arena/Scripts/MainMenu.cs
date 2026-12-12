using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class MainMenu : MonoBehaviour
{
    bool upgrades;
    bool performance;
    bool optimized = true;
    bool protectPlayer = true;
    string message = "";
    GUIStyle button;
    GUIStyle textButton;
    void Awake() { Time.timeScale = 1f; }
    void OnGUI()
    {
        if (button == null)
        {
            Font font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 24);
            button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 20 };
            textButton = new GUIStyle
            {
                font = font,
                fontSize = 20,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white },
                hover = { textColor = new Color(1f, 0.9f, 0.6f) },
                active = { textColor = new Color(0.8f, 0.8f, 0.8f) }
            };
        }
        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        var previous = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * scale) / 2, (Screen.height - 720 * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
        var inventory = InventoryManager.Instance;
        if (!upgrades && !performance)
        {
            if (GUI.Button(new Rect(490, 200, 300, 60), "开始游戏", textButton))
            {
                StressTest.TargetCount = 0;
                Time.timeScale = 1f;
                SceneManager.LoadScene("Arena");
            }
            if (GUI.Button(new Rect(490, 285, 300, 60), "性能测试", button)) { performance = true; message = ""; }
            if (GUI.Button(new Rect(490, 370, 300, 60), "角色升级", textButton)) { upgrades = true; message = ""; }
        }
        else if (performance)
        {
            int[] counts = { 100, 500, 1000 };
            for (int i = 0; i < counts.Length; i++)
            {
                if (GUI.Button(new Rect(400 + i * 160, 225, 145, 55), counts[i] + " 只", button))
                {
                    StressTest.TargetCount = counts[i];
                    StressTest.Optimized = optimized;
                    StressTest.ProtectPlayer = protectPlayer;
                    Time.timeScale = 1f;
                    SceneManager.LoadScene("Arena");
                }
            }
            if (GUI.Button(new Rect(460, 325, 360, 55), optimized ? "更新方式：分帧" : "更新方式：每帧" , button)) optimized = !optimized;
            if (GUI.Button(new Rect(460, 395, 360, 45), protectPlayer ? "测试保护：开" : "测试保护：关", button)) protectPlayer = !protectPlayer;
        }
        else if (inventory != null && inventory.IsReady)
        {
            string[] names = { "攻击 +2 / 生铁", "生命 +10 / 胶带", "移动 +0.2 / 羽毛" };
            int[] ids = { 4, 1, 5 };
            for (int i = 0; i < 3; i++)
            {
                float y = 185 + 95 * i;
                string text = $"升级  {names[i]} ×5    Lv.{inventory.UpgradeLevels[i]}/5    持有 {inventory.CountItem(ids[i])}";
                if (GUI.Button(new Rect(390, y, 500, 55), text, button)) message = inventory.TryUpgrade(i);
            }
        }
        if (upgrades || performance)
        {
            string status = upgrades && (inventory == null || !inventory.IsReady) ? "背包未就绪" : message;
            string back = status == "" ? "返回" : status + "  |  返回";
            if (GUI.Button(new Rect(490, 500, 300, 55), back, button)) { upgrades = false; performance = false; message = ""; }
        }
        GUI.matrix = previous;
    }
}
