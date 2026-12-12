using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class MainMenu : MonoBehaviour
{
    bool upgrades;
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
        GUI.Label(new Rect(390, 90, 500, 65), upgrades ? "角色升级" : "战斗竞技场", title);
        var inventory = InventoryManager.Instance;
        if (!upgrades)
        {
            if (GUI.Button(new Rect(490, 200, 300, 60), "开始游戏", button))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene("Arena");
            }
            if (GUI.Button(new Rect(490, 285, 300, 60), "性能测试", button)) message = "性能测试功能开发中";
            if (GUI.Button(new Rect(490, 370, 300, 60), "角色升级", button)) { upgrades = true; message = ""; }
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
        if (upgrades && GUI.Button(new Rect(490, 500, 300, 55), "返回", button)) { upgrades = false; message = ""; }
        GUI.Label(new Rect(410, 565, 480, 40), message, label);
        GUI.matrix = previous;
    }
}
