using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ArenaDemo
{
    // 通过 --day1-verify 参数启动客户端自动验证。
    // 验证完成后保存检查结果并退出。
    public sealed class DayOneVerification : MonoBehaviour
    {
        // 定义 verification.json 的环境数据与检查结果。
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

        // 读取输出目录并启动场景验证协程。
        IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "--day1-verify");
            if (index < 0) yield break;
            output = index + 1 < args.Length ? args[index + 1] : Application.persistentDataPath;
            Directory.CreateDirectory(output);
            running = true;
            Application.logMessageReceived += CaptureError;
            // 启用 ArenaPlayer.TestInput 并调用 SetPaused() 解除暂停。
            player.TestInput = true;
            player.SetPaused(false);
            yield return null;
            Check("SQLite create/write/close/reopen/read", hud.SqliteOk);
            // 比较不同帧率上限下的角色移动距离。
            int[] caps = { 30, 60, 120 };
            foreach (int cap in caps)
            {
                Application.targetFrameRate = cap;
                player.Teleport(new Vector2(-10, -5));
                player.FeedInput(Vector2.right, Vector2.right);
                // 调用 Steps() 等待指定数量的物理帧。
                yield return Steps(50);
                float distance = player.Position.x + 10;
                Check("Move 1 second at cap " + cap + ": " + distance.ToString("F3"), Mathf.Abs(distance - 5) < 0.16f);
                player.FeedInput(Vector2.zero, Vector2.right);
                Vector2 stopped = player.Position;
                yield return Steps(5);
                Check("Stop without drift at " + cap, Vector2.Distance(stopped, player.Position) < 0.001f);

                // 调用 ArenaPlayer.FeedInput() 模拟斜向移动。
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

            // 验证中央障碍对角色移动的阻挡效果。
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
            // 调用 WaitForSecondsRealtime 等待并检查暂停期间的位置。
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
            // 调用 ScreenCapture.CaptureScreenshot() 保存截图并导出验证结果。
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "arena-preview.png"));
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(0.3f);
            var result = new Result { passed = passed, sqliteVisits = hud.SqliteVisits, sqlitePath = SqliteProbe.DatabasePath, unityVersion = Application.unityVersion, gpu = SystemInfo.graphicsDeviceName, checks = checks.ToArray() };
            File.WriteAllText(Path.Combine(output, "verification.json"), JsonUtility.ToJson(result, true));
            Debug.Log("DAY1_VERIFICATION " + (passed ? "PASS" : "FAIL"));
            running = false;
            Application.logMessageReceived -= CaptureError;
            // 调用 Application.Quit() 返回验证状态码。
            Application.Quit(passed ? 0 : 1);
        }

        // 按指定次数等待物理帧更新。
        IEnumerator Steps(int count) { for (int i = 0; i < count; i++) yield return new WaitForFixedUpdate(); }
        // 汇总单项结果并记录验证失败状态。
        void Check(string name, bool ok) { checks.Add((ok ? "PASS " : "FAIL ") + name); passed &= ok; }
        // 将错误、异常和断言失败传给 Check()。
        void CaptureError(string condition, string stack, LogType type)
        {
            if (running && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)) Check(condition, false);
        }
    }
}
