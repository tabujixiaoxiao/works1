using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using ArenaDemo;

// 记录压测帧时间和完成状态，调用 Save() 导出报告。
public class StressTest : MonoBehaviour
{
    public static int TargetCount;
    public static bool Optimized;
    public static bool ProtectPlayer;
    private EnemySpawner spawner;
    private GameManager game;
    private readonly List<float> frameTimes = new List<float>();
    private float warmup;
    private float recorded;
    private bool started;
    private bool saved;
    private int minEnemies = int.MaxValue;
    private int maxEnemies;
    private string status = "正在生成怪物";
    private string filePath = "";
    private GUIStyle style;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Arena" && TargetCount > 0 && FindObjectOfType<StressTest>() == null)
            new GameObject("Stress Test").AddComponent<StressTest>();
    }

    private void Start()
    {
        spawner = FindObjectOfType<EnemySpawner>();
        game = GameManager.Instance;
        if (spawner == null) status = "未找到刷怪器，无法测试";
    }

    private void Update()
    {
        if (saved || spawner == null || game == null) return;
        if (game.isGameOver) { Save(false, "玩家死亡或对局结束"); return; }
        if (Time.timeScale == 0) return;

        // 每帧调用 EnemySpawner.SpawnStressEnemy() 最多补充 20 只怪物。
        int attempts = 0;
        while (spawner.ActiveEnemyCount < TargetCount && attempts++ < 20)
            if (!spawner.SpawnStressEnemy()) break;

        int count = spawner.ActiveEnemyCount;
        if (!started)
        {
            if (count < TargetCount) { status = "生成中 " + count + " / " + TargetCount; return; }
            started = true;
        }
        if (warmup < 10f)
        {
            warmup += Time.unscaledDeltaTime;
            status = "预热 " + Mathf.Min(10, Mathf.FloorToInt(warmup)) + " / 10 秒";
            return;
        }
        float dt = Time.unscaledDeltaTime;
        if (dt <= 0f) return;
        frameTimes.Add(dt);
        recorded += dt;
        minEnemies = Mathf.Min(minEnemies, count);
        maxEnemies = Mathf.Max(maxEnemies, count);
        status = "记录 " + Mathf.Min(60, Mathf.FloorToInt(recorded)) + " / 60 秒，活跃 " + count;
        if (recorded >= 60f) Save(true, "正常完成");
    }

    private void Save(bool complete, string reason)
    {
        if (saved) return;
        saved = true;
        frameTimes.Sort();
        float average = recorded > 0 ? frameTimes.Count / recorded : 0;
        int index = frameTimes.Count > 0 ? Mathf.Clamp(Mathf.CeilToInt(frameTimes.Count * 0.99f) - 1, 0, frameTimes.Count - 1) : 0;
        float low = frameTimes.Count > 0 && frameTimes[index] > 0 ? 1f / frameTimes[index] : 0;
        StringBuilder report = new StringBuilder();
        report.AppendLine("压力测试：" + (complete ? "完成" : "未完成") + "（" + reason + "）");
        report.AppendLine("时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        report.AppendLine("模式：" + (Optimized ? "分帧决策（约 0.1 秒）" : "每帧决策"));
        report.AppendLine("测试保护：" + (ProtectPlayer ? "开启（玩家不扣血）" : "关闭"));
        report.AppendLine("目标数量：" + TargetCount + "；记录期间实际活跃：" + (minEnemies == int.MaxValue ? 0 : minEnemies) + " - " + maxEnemies);
        report.AppendLine("预热秒数：" + warmup.ToString("F1") + "；记录秒数：" + recorded.ToString("F1"));
        report.AppendLine("平均 FPS：" + average.ToString("F1") + "；1% 低帧率近似值：" + low.ToString("F1"));
        report.AppendLine("CPU：" + SystemInfo.processorType + "；内存 MB：" + SystemInfo.systemMemorySize);
        report.AppendLine("GPU：" + SystemInfo.graphicsDeviceName + "；分辨率：" + Screen.width + "x" + Screen.height);
        report.AppendLine("目标帧率：" + Application.targetFrameRate + "；垂直同步：" + QualitySettings.vSyncCount);
        report.AppendLine("说明：帧率根据每帧耗时统计；CPU、GPU 和物理耗时需用 Unity Profiler 另行分析。");
        try
        {
            string directory = Path.Combine(Application.persistentDataPath, "PerformanceReports");
            Directory.CreateDirectory(directory);
            filePath = Path.Combine(directory, DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + "_" + TargetCount + ".txt");
            File.WriteAllText(filePath, report.ToString(), Encoding.UTF8);
            status = complete ? "测试完成，报告已保存" : "测试中断，已保存已有数据";
            Debug.Log("压力测试报告：" + filePath);
        }
        catch (Exception e) { status = "报告保存失败：" + e.Message; Debug.LogError(status); }
    }

    private void OnGUI()
    {
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label);
            style.font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 18);
            style.fontSize = 18;
            style.normal.textColor = Color.white;
        }
        GUI.Box(new Rect(10, 125, 520, saved ? 100 : 60), "");
        GUI.Label(new Rect(20, 130, 500, 25), "压测 " + TargetCount + "只 / " + (Optimized ? "分帧" : "每帧") + (ProtectPlayer ? " / 玩家保护" : ""), style);
        GUI.Label(new Rect(20, 155, 500, 25), status, style);
        if (saved) GUI.Label(new Rect(20, 180, 500, 35), "报告目录：" + Path.GetDirectoryName(filePath), style);
    }

    private void OnDestroy()
    {
        if (!saved && TargetCount > 0 && spawner != null) Save(false, "退出或重开");
    }
}
