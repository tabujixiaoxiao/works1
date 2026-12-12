using System;
using UnityEngine;

namespace ArenaDemo
{
    // 第一天原型的即时模式界面（OnGUI），显示操作、翻滚冷却、FPS 和数据库状态。
    // 界面读取角色状态，不另外维护一份移动或冷却数据。
    public sealed class ArenaHud : MonoBehaviour
    {
        public ArenaPlayer player;
        public bool SqliteOk { get; private set; }
        public int SqliteVisits { get; private set; }
        string storageStatus;
        float frameSeconds;
        GUIStyle title, text, small, big;
        readonly Color mint = new Color(0.38f, 0.95f, 0.78f);

        // 关闭垂直同步，让目标帧率设置生效；启动时执行一次 SQLite 可行性验证。
        void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            if (StressTest.TargetCount > 0)
            {
                storageStatus = "STRESS TEST  /  READ ONLY";
                return;
            }
            try
            {
                SqliteVisits = SqliteProbe.Run();
                SqliteOk = true;
                storageStatus = "SQLITE  /  VERIFIED  /  OPEN #" + SqliteVisits;
            }
            // 存档验证失败时记录日志并显示 FAILED，不阻止玩家继续试用移动场景。
            catch (Exception ex)
            {
                storageStatus = "SQLITE  /  FAILED - see Player.log";
                Debug.LogError("DAY1_SQLITE_FAILED " + ex);
            }
        }

        // 使用不受暂停影响的帧时间平滑估算 FPS；该值不是正式性能测试报告。
        void Update() { frameSeconds = Mathf.Lerp(frameSeconds, Time.unscaledDeltaTime, 0.05f); }

        // 首次绘制时创建并缓存样式，后续 OnGUI 调用复用。
        void Styles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            text = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = new Color(0.83f, 0.88f, 0.89f) } };
            small = new GUIStyle(text) { fontSize = 12 };
            big = new GUIStyle(title) { fontSize = 38, alignment = TextAnchor.MiddleCenter };
        }

        // 用白色贴图绘制纯色矩形；画完恢复 GUI.color，避免影响后续控件。
        static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        // 以 1280×720 为参考尺寸等比缩放界面，适应不同窗口大小。
        // OnGUI 可能一帧调用多次，所以移动与冷却计算放在角色脚本里。
        void OnGUI()
        {
            Styles();
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * scale);
            float w = Screen.width / scale, h = Screen.height / scale;
            Fill(new Rect(22, 22, 330, 92), new Color(0.035f, 0.06f, 0.075f, 0.94f));
            Fill(new Rect(22, 22, 4, 92), mint);
            GUI.Label(new Rect(40, 31, 300, 33), "OUTPOST / 01", title);
            GUI.Label(new Rect(40, 70, 300, 24), "KILLS: " + (GameManager.Instance != null ? GameManager.Instance.killCount : 0), small);
            Fill(new Rect(w - 280, 22, 258, 92), new Color(0.035f, 0.06f, 0.075f, 0.94f));
            GUI.Label(new Rect(w - 260, 35, 230, 25), "ROLL   " + (player.IsRolling ? "ACTIVE" : player.CooldownRemaining > 0 ? player.CooldownRemaining.ToString("0.0") + "s" : "READY"), text);
            Fill(new Rect(w - 260, 72, 216, 5), new Color(0.2f, 0.27f, 0.28f));
            // 进度条表示冷却恢复程度；避免配置为 0 时出现除零。
            Fill(new Rect(w - 260, 72, 216 * (1 - Mathf.Clamp01(player.CooldownRemaining / Mathf.Max(0.01f, player.settings.rollCooldown))), 5), mint);
            Fill(new Rect(22, h - 90, w - 44, 68), new Color(0.035f, 0.06f, 0.075f, 0.94f));
            GUI.Label(new Rect(40, h - 81, w - 70, 25), "WASD  Move     MOUSE  Aim     SPACE  Roll     ESC  Pause     R  Reset position", text);
            GUI.Label(new Rect(40, h - 53, w - 70, 22), storageStatus + "    |    " + Mathf.RoundToInt(1f / Mathf.Max(0.001f, frameSeconds)) + " FPS    |    F1 / F2 / F3: 30 / 60 / 120 FPS", small);
            UIInventory inventory = player.Paused ? FindObjectOfType<UIInventory>() : null;
            if (player.Paused && (inventory == null || !inventory.IsOpen))
            {
                Fill(new Rect(0, 0, w, h), new Color(0.02f, 0.04f, 0.05f, 0.78f));
                GUI.Label(new Rect(0, h / 2 - 60, w, 60), "PAUSED", big);
                var centered = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter };
                GUI.Label(new Rect(0, h / 2 + 4, w, 30), "Press ESC to resume", centered);
                if (GUI.Button(new Rect(w / 2 - 80, h / 2 + 50, 160, 36), "Resume")) player.SetPaused(false);
            }
            // 恢复坐标矩阵后用实际屏幕像素绘制准星，避免鼠标位置被重复缩放。
            GUI.matrix = previous;
            if (!player.Paused)
            {
                Vector2 p = Input.mousePosition;
                // Input 的屏幕原点在左下角，OnGUI 的原点在左上角，需要翻转 Y。
                p.y = Screen.height - p.y;
                Fill(new Rect(p.x - 9, p.y - 1, 6, 2), mint);
                Fill(new Rect(p.x + 3, p.y - 1, 6, 2), mint);
                Fill(new Rect(p.x - 1, p.y - 9, 2, 6), mint);
                Fill(new Rect(p.x - 1, p.y + 3, 2, 6), mint);
            }
        }
    }
}
