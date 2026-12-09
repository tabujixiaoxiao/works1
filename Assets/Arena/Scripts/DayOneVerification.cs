using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ArenaDemo
{
    // 独立客户端自动检查入口：只有带 --day1-verify 参数时才接管角色并自动退出。
    // 正常试玩虽然挂有此组件，但不会运行测试流程。
    public sealed class DayOneVerification : MonoBehaviour
    {
        // 输出 verification.json 的数据结构，记录总结果、环境和每条检查。
        [Serializable] public class Result
        {
            public bool passed;
            public int sqliteVisits;
            public string sqlitePath;
            public string unityVersion;
            public string gpu;
            public string[] checks;
        }
        public ArenaPlayer player;
        public ArenaHud hud;
        readonly List<string> checks = new List<string>();
        bool passed = true;
        bool running;
        string output;

        // 用协程按顺序驱动真实场景；参数后可跟输出目录，不提供则使用持久化目录。
        IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "--day1-verify");
            if (index < 0) yield break;
            output = index + 1 < args.Length ? args[index + 1] : Application.persistentDataPath;
            Directory.CreateDirectory(output);
            running = true;
            Application.logMessageReceived += CaptureError;
            // 屏蔽真实键鼠及失焦暂停，保证自动检查不受用户鼠标位置干扰。
            player.TestInput = true;
            player.SetPaused(false);
            yield return null;
            Check("SQLite create/write/close/reopen/read", hud.SqliteOk);
            // 比较不同渲染帧率上限；运动仍采用固定物理步长，并不代表压力测试。
            int[] caps = { 30, 60, 120 };
            foreach (int cap in caps)
            {
                Application.targetFrameRate = cap;
                player.Teleport(new Vector2(-10, -5));
                player.FeedInput(Vector2.right, Vector2.right);
                // 当前工程物理步长为 0.02 秒，50 步对应 1 秒；改变步长需同步调整测试。
                yield return Steps(50);
                float distance = player.Position.x + 10;
                Check("Move 1 second at cap " + cap + ": " + distance.ToString("F3"), Mathf.Abs(distance - 5) < 0.16f);
                player.FeedInput(Vector2.zero, Vector2.right);
                Vector2 stopped = player.Position;
                yield return Steps(5);
                Check("Stop without drift at " + cap, Vector2.Distance(stopped, player.Position) < 0.001f);

                // 斜向距离检查从无障碍区域出发，避免把墙体阻挡误判为速度异常。
                player.Teleport(new Vector2(-12, -7));
                player.FeedInput(Vector2.one, Vector2.right);
                yield return Steps(50);
                Check("Diagonal speed normalized at " + cap, Mathf.Abs(Vector2.Distance(new Vector2(-12, -7), player.Position) - 5) < 0.16f);

                player.Teleport(new Vector2(-10, -5));
                player.FeedInput(Vector2.zero, Vector2.right, true);
                yield return Steps(1);
                Check("Roll invulnerability begins at " + cap, player.IsInvincible);
                yield return Steps(20);
                Check("Roll 3-unit distance at " + cap + ": " + (player.Position.x + 10).ToString("F3"), Mathf.Abs(player.Position.x + 7) < 0.06f && !player.IsRolling && !player.IsInvincible);
                stopped = player.Position;
                player.FeedInput(Vector2.zero, Vector2.right, true);
                yield return Steps(5);
                Check("Roll cooldown rejects another press at " + cap, Vector2.Distance(stopped, player.Position) < 0.001f);
            }
            Application.targetFrameRate = 60;
            player.Teleport(new Vector2(12.5f, 0));
            player.FeedInput(Vector2.zero, Vector2.right, true);
            yield return Steps(20);
            Check("Roll stops at east wall", player.Position.x > 12.5f && player.Position.x < 13.75f && !player.IsRolling);
            player.FeedInput(Vector2.right, Vector2.right);
            yield return Steps(60);
            Check("Walking cannot cross east wall", player.Position.x < 13.75f);

            // 中央障碍检查起点位于两面墙之间的合法空隙，不能与邻墙重叠。
            player.Teleport(new Vector2(-2.5f, 0));
            player.FeedInput(Vector2.right, Vector2.right);
            yield return Steps(50);
            Check("Central obstacle blocks walking x=" + player.Position.x.ToString("F3"), player.Position.x < -1.6f && player.Position.x > -2);

            player.Teleport(new Vector2(-6, -6));
            player.FeedInput(Vector2.up, Vector2.up);
            yield return Steps(100);
            Check("Narrow passage remains traversable", player.Position.y > 3.8f);

            player.FeedInput(Vector2.zero, Vector2.left);
            yield return null;
            Vector3 neutralForward = new Vector3(Mathf.Cos(player.settings.visualForwardAngle * Mathf.Deg2Rad), Mathf.Sin(player.settings.visualForwardAngle * Mathf.Deg2Rad), 0);
            Check("Mouse-equivalent aim rotates character toward target", Vector2.Dot(player.visual.TransformDirection(neutralForward), Vector2.left) > 0.99f && player.AimDirection.x < -0.99f);
            player.SetPaused(true);
            Vector2 beforePause = player.Position;
            // 暂停时游戏时间不前进，必须用真实时间等待，否则测试会卡住。
            yield return new WaitForSecondsRealtime(0.2f);
            Check("Pause freezes movement", Vector2.Distance(beforePause, player.Position) < 0.001f && Time.timeScale == 0);
            player.SetPaused(false);
            player.Teleport(new Vector2(12.5f, 7));
            yield return new WaitForSeconds(0.7f);
            var camera = player.worldCamera;
            float maxX = Mathf.Max(0, player.settings.arenaHalfSize.x - camera.orthographicSize * camera.aspect);
            float maxY = Mathf.Max(0, player.settings.arenaHalfSize.y - camera.orthographicSize);
            Check("Camera stays within arena bounds", Mathf.Abs(camera.transform.position.x) <= maxX + 0.01f && Mathf.Abs(camera.transform.position.y) <= maxY + 0.01f);
            player.ResetToSpawn();
            player.FeedInput(Vector2.zero, Vector2.right);
            yield return new WaitForSeconds(0.6f);
            Check("Reset returns to spawn", Vector2.Distance(player.Position, new Vector2(0, -5)) < 0.01f);
            // 截取最终画面，再等待帧结束和短暂落盘时间后写入结果。
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "arena-preview.png"));
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(0.3f);
            var result = new Result { passed = passed, sqliteVisits = hud.SqliteVisits, sqlitePath = SqliteProbe.DatabasePath, unityVersion = Application.unityVersion, gpu = SystemInfo.graphicsDeviceName, checks = checks.ToArray() };
            File.WriteAllText(Path.Combine(output, "verification.json"), JsonUtility.ToJson(result, true));
            Debug.Log("DAY1_VERIFICATION " + (passed ? "PASS" : "FAIL"));
            running = false;
            Application.logMessageReceived -= CaptureError;
            // 仅自动检查模式会退出客户端；退出码 0 表示通过，1 表示失败。
            Application.Quit(passed ? 0 : 1);
        }

        // 等待指定数量的物理更新，而不是依赖渲染帧数。
        IEnumerator Steps(int count) { for (int i = 0; i < count; i++) yield return new WaitForFixedUpdate(); }
        // 累计结果：只要出现一次失败，总结果就保持失败。
        void Check(string name, bool ok) { checks.Add((ok ? "PASS " : "FAIL ") + name); passed &= ok; }
        // 将测试期间收到的错误、异常和断言失败也计入结果，避免只看位置断言。
        void CaptureError(string condition, string stack, LogType type)
        {
            if (running && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)) Check(condition, false);
        }
    }
}
