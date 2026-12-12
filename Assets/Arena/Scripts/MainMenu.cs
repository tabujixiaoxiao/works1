using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class MainMenu : MonoBehaviour
{
    bool upgrades;
    bool performance;
    bool optimized = true;
    bool protectPlayer = true;
    string message = "";
    GUIStyle label, title, button;
    void Awake() { Time.timeScale = 1f; }
    void OnGUI()
    {
        if (label == null)
        {
            Font font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 24);
            label = new GUIStyle(GUI.skin.label) { font = font, fontSize = 20, normal = { textColor = Color.white } };
            title = new GUIStyle(label) { fontSize = 35, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 20 };
        }
        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        var previous = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * scale) / 2, (Screen.height - 720 * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
        GUI.Box(new Rect(360, 65, 560, 590), GUIContent.none);
        GUI.Label(new Rect(390, 90, 500, 65), upgrades ? "角色升级" : performance ? "性能测试" : "战斗竞技场", title);
        var inventory = InventoryManager.Instance;
        if (!upgrades && !performance)
        {
            if (GUI.Button(new Rect(490, 200, 300, 60), "开始游戏", button))
            {
                StressTest.TargetCount = 0;
                Time.timeScale = 1f;
                SceneManager.LoadScene("Arena");
            }
            if (GUI.Button(new Rect(490, 285, 300, 60), "性能测试", button)) { performance = true; message = ""; }
            if (GUI.Button(new Rect(490, 370, 300, 60), "角色升级", button)) { upgrades = true; message = ""; }
        }
        else if (performance)
        {
            GUI.Label(new Rect(400, 165, 500, 36), "选择怪物数量和 AI 更新方式", label);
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
            GUI.Label(new Rect(390, 455, 500, 35), "预热 10 秒，记录 60 秒。", label);
        }
        else if (inventory == null || !inventory.IsReady)
            GUI.Label(new Rect(410, 220, 460, 40), "正在读取背包，或存档加载失败", label);
        else
        {
            string[] names = { "攻击 +2 / 生铁", "生命 +10 / 胶带", "移动 +0.2 / 羽毛" };
            int[] ids = { 4, 1, 5 };
            for (int i = 0; i < 3; i++)
            {
                float y = 185 + 95 * i;
                GUI.Label(new Rect(395, y, 350, 30), names[i] + " ×5   Lv." + inventory.UpgradeLevels[i] + "/5", label);
                GUI.Label(new Rect(395, y + 35, 230, 28), "当前材料：" + inventory.CountItem(ids[i]), label);
                if (GUI.Button(new Rect(750, y, 120, 55), "升级", button)) message = inventory.TryUpgrade(i);
            }
        }
        if ((upgrades || performance) && GUI.Button(new Rect(490, 500, 300, 55), "返回", button)) { upgrades = false; performance = false; message = ""; }
        GUI.Label(new Rect(410, 565, 480, 40), message, label);
        GUI.matrix = previous;
    }
}
