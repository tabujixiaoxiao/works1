using System;
using UnityEngine;

namespace ArenaDemo
{
    // 绘制翻滚冷却、暂停界面和准星。
    // 读取 ArenaPlayer 的翻滚与暂停状态。
    public sealed class ArenaHud : MonoBehaviour
    {
        public ArenaPlayer player;
        public bool SqliteOk { get; private set; }
        public int SqliteVisits { get; private set; }
        GUIStyle text, big;
        readonly Color mint = new Color(0.38f, 0.95f, 0.78f);

        // 设置目标帧率，非压测模式下调用 SqliteProbe.Run() 验证存储。
        void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            if (StressTest.TargetCount > 0) return;
            try
            {
                SqliteVisits = SqliteProbe.Run();
                SqliteOk = true;
            }
            // 调用 Debug.LogError() 记录验证异常。
            catch (Exception ex)
            {
                Debug.LogError("DAY1_SQLITE_FAILED " + ex);
            }
        }

        // 创建并缓存界面文本样式。
        void Styles()
        {
            if (text != null) return;
            text = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = new Color(0.83f, 0.88f, 0.89f) } };
            big = new GUIStyle(GUI.skin.label) { fontSize = 38, fontStyle = FontStyle.Bold, normal = { textColor = Color.white }, alignment = TextAnchor.MiddleCenter };
        }

        // 调用 GUI.DrawTexture() 绘制纯色矩形。
        static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        // 按参考分辨率等比缩放界面。
        // 调用 ArenaPlayer.SetPaused() 恢复游戏。
        void OnGUI()
        {
            Styles();
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * scale);
            float w = Screen.width / scale, h = Screen.height / scale;
            Fill(new Rect(w - 280, 22, 258, 92), new Color(0.035f, 0.06f, 0.075f, 0.94f));
            GUI.Label(new Rect(w - 260, 35, 230, 25), "ROLL   " + (player.IsRolling ? "ACTIVE" : player.CooldownRemaining > 0 ? player.CooldownRemaining.ToString("0.0") + "s" : "READY"), text);
            Fill(new Rect(w - 260, 72, 216, 5), new Color(0.2f, 0.27f, 0.28f));
            // 根据 ArenaPlayer.CooldownRemaining 绘制冷却进度。
            Fill(new Rect(w - 260, 72, 216 * (1 - Mathf.Clamp01(player.CooldownRemaining / Mathf.Max(0.01f, player.settings.rollCooldown))), 5), mint);
            UIInventory inventory = player.Paused ? FindObjectOfType<UIInventory>() : null;
            if (player.Paused && (inventory == null || !inventory.IsOpen))
            {
                Fill(new Rect(0, 0, w, h), new Color(0.02f, 0.04f, 0.05f, 0.78f));
                GUI.Label(new Rect(0, h / 2 - 60, w, 60), "PAUSED", big);
                var centered = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter };
                GUI.Label(new Rect(0, h / 2 + 4, w, 30), "Press ESC to resume", centered);
                if (GUI.Button(new Rect(w / 2 - 80, h / 2 + 50, 160, 36), "Resume")) player.SetPaused(false);
            }
            // 还原 GUI 坐标系并绘制准星。
            GUI.matrix = previous;
            if (!player.Paused)
            {
                Vector2 p = Input.mousePosition;
                // 将鼠标纵坐标转换为 GUI 纵坐标。
                p.y = Screen.height - p.y;
                Fill(new Rect(p.x - 9, p.y - 1, 6, 2), mint);
                Fill(new Rect(p.x + 3, p.y - 1, 6, 2), mint);
                Fill(new Rect(p.x - 1, p.y - 9, 2, 6), mint);
                Fill(new Rect(p.x - 1, p.y + 3, 2, 6), mint);
            }
        }
    }
}
