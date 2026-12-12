using System;
using System.IO;
using System.Linq;
using ArenaDemo;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// 实现竞技场场景生成和 Windows 客户端构建。
// 调用 Setup() 创建场景，调用 Build() 打包。
[InitializeOnLoad]
public static class DayOneTools
{
    const string Root = "Assets/Arena";
    const string ScenePath = Root + "/Scenes/Arena.unity";
    // 指定编辑器任务请求文件。
    const string RequestPath = "Library/day1-request.txt";
    static Sprite white;
    static Material spriteMaterial;
    static Transform environment;
    static double nextPoll;

    // 注册 Poll() 轮询构建请求。
    static DayOneTools() { EditorApplication.update += Poll; }
    // 限制检查频率并跳过编译、导入和播放阶段。
    static void Poll()
    {
        if (EditorApplication.timeSinceStartup < nextPoll || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        nextPoll = EditorApplication.timeSinceStartup + 1;
        if (!File.Exists(RequestPath)) return;
        string request = File.ReadAllText(RequestPath).Trim();
        // 删除已读取的任务请求。
        File.Delete(RequestPath);
        try
        {
            if (request == "setup") Setup();
            else if (request == "build") Build();
            else if (request == "setup-build") { Setup(); Build(); }
            else throw new ArgumentException("Unknown Day One request: " + request);
        }
        catch (Exception ex)
        {
            File.WriteAllText("Library/day1-result.txt", "FAILED\n" + ex);
            Debug.LogException(ex);
        }
    }

    // 检查场景文件和未保存的修改。
    [MenuItem("Arena/Day One/1 - Create Scene (only if missing)")]
    public static void Setup()
    {
        if (File.Exists(ScenePath)) throw new InvalidOperationException("Arena scene already exists; edit it directly. Setup does not overwrite it.");
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save your current scene before creating Arena.");
        foreach (string directory in new[] { "Scenes", "Art", "Config", "Prefabs" }) Directory.CreateDirectory(Root + "/" + directory);
        AssetDatabase.Refresh();

        // 生成地面和墙体使用的白色精灵。
        var texture = new Texture2D(4, 4);
        texture.SetPixels(Enumerable.Repeat(Color.white, 16).ToArray());
        texture.Apply();
        string whitePath = Root + "/Art/Solid.png";
        File.WriteAllBytes(whitePath, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(whitePath);
        var importer = (TextureImporter)AssetImporter.GetAtPath(whitePath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spritePixelsPerUnit = 4;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        white = AssetDatabase.LoadAssetAtPath<Sprite>(whitePath);
        // 调用 Shader.Find() 加载无光照着色器。
        spriteMaterial = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
        AssetDatabase.CreateAsset(spriteMaterial, Root + "/Art/ArenaUnlit.mat");
        var lineMaterial = new Material(Shader.Find("Sprites/Default"));
        AssetDatabase.CreateAsset(lineMaterial, Root + "/Art/AimLine.mat");
        var settings = ScriptableObject.CreateInstance<ArenaSettings>();
        AssetDatabase.CreateAsset(settings, Root + "/Config/MovementSettings.asset");

        // 为实体障碍配置 ArenaSolid 图层。
        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layer = tags.FindProperty("layers").GetArrayElementAtIndex(8);
        if (!string.IsNullOrEmpty(layer.stringValue) && layer.stringValue != "ArenaSolid") throw new InvalidOperationException("Layer 8 is already in use.");
        layer.stringValue = "ArenaSolid";
        tags.ApplyModifiedProperties();

        // 调用 EditorSceneManager.NewScene() 创建竞技场。
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        environment = new GameObject("Environment").transform;
        Rect("Floor", Vector2.zero, new Vector2(28, 18), new Color(0.16f, 0.21f, 0.22f), -1000);
        // 绘制地面网格。
        for (int x = -13; x <= 13; x++) Rect("Grid X " + x, new Vector2(x, 0), new Vector2(0.018f, 18), new Color(0.19f, 0.25f, 0.25f), -990);
        for (int y = -8; y <= 8; y++) Rect("Grid Y " + y, new Vector2(0, y), new Vector2(28, 0.018f), new Color(0.19f, 0.25f, 0.25f), -990);
        Rect("Spawn lane", new Vector2(0, -5), new Vector2(5.3f, 0.04f), new Color(0.3f, 0.65f, 0.57f), -980);
        for (int i = -2; i <= 2; i++) Rect("Spawn marker", new Vector2(i * 0.35f, -5.65f), new Vector2(0.18f, 0.12f), new Color(0.4f, 0.85f, 0.69f), -980);

        Wall("North boundary", new Vector2(0, 9.35f), new Vector2(28.7f, 0.7f));
        Wall("South boundary", new Vector2(0, -9.35f), new Vector2(28.7f, 0.7f));
        Wall("West boundary", new Vector2(-14.35f, 0), new Vector2(0.7f, 18));
        Wall("East boundary", new Vector2(14.35f, 0), new Vector2(0.7f, 18));
        Wall("Central cover", new Vector2(0, 0.5f), new Vector2(2.8f, 2.5f));
        Wall("West passage left", new Vector2(-8, 0), new Vector2(1.7f, 4.6f));
        Wall("West passage right", new Vector2(-4, 0), new Vector2(1.7f, 4.6f));
        Wall("East corner horizontal", new Vector2(7, 3.5f), new Vector2(5, 0.8f));
        Wall("East corner vertical", new Vector2(9.1f, 1.6f), new Vector2(0.8f, 3f));

        Art("Assets/Arts/changjing/pinzhuang/2_zawu/zawu_common/zhawu_muxiang.prefab", new Vector2(5, -2), 1.4f, true);
        Art("Assets/Arts/changjing/pinzhuang/2_zawu/zawu_common/zhawu_muxiang.prefab", new Vector2(6.2f, -2.1f), 1.1f, true);
        Art("Assets/Arts/changjing/pinzhuang/2_zawu/zawu_common/zhawu_muxiang.prefab", new Vector2(-10.8f, 5.6f), 1.5f, true);
        Label("OUTPOST  /  01", new Vector2(0, 6.8f), 0.10f, new Color(0.52f, 0.68f, 0.64f));
        Label("NARROW PASSAGE", new Vector2(-6, -3.4f), 0.045f, new Color(0.57f, 0.68f, 0.64f));
        Label("START", new Vector2(0, -6.4f), 0.065f, new Color(0.42f, 0.86f, 0.71f));

        // 创建正交相机并配置 ArenaCamera 跟随目标。
        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        var camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = settings.cameraSize;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.07f, 0.10f, 0.12f);
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 100;
        camera.transform.position = new Vector3(0, -2.8f, -10);
        cameraObject.AddComponent<AudioListener>();
        cameraObject.AddComponent<UniversalAdditionalCameraData>();

        // 创建玩家根节点和角色显示节点。
        var playerObject = new GameObject("Player");
        playerObject.transform.position = new Vector3(0, -5, 0);
        var body = playerObject.AddComponent<Rigidbody2D>();
        // 配置运动学刚体和角色碰撞体。
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        var circle = playerObject.AddComponent<CircleCollider2D>();
        circle.radius = 0.3f;
        var player = playerObject.AddComponent<ArenaPlayer>();
        player.settings = settings;
        player.worldCamera = camera;
        // 调用 PrefabUtility.InstantiatePrefab() 创建角色模型。
        var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Arts/zhujue/neo/neo.prefab"));
        visual.name = "Neo Visual";
        visual.transform.SetParent(playerObject.transform, false);
        NormalizeArt(visual);
        player.visual = visual.transform;
        player.animator = visual.GetComponent<Animator>();
        player.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        player.sortingGroup = playerObject.AddComponent<SortingGroup>();
        player.sortingGroup.sortingOrder = 150;
        var aim = new GameObject("Aim direction");
        aim.transform.SetParent(playerObject.transform, false);
        var line = aim.AddComponent<LineRenderer>();
        line.sharedMaterial = lineMaterial;
        line.positionCount = 2;
        line.startWidth = 0.045f;
        line.endWidth = 0.015f;
        line.sortingOrder = 30000;
        player.aimLine = line;
        var follow = cameraObject.AddComponent<ArenaCamera>();
        follow.target = player;
        follow.settings = settings;
        // 绑定 ArenaHud 和 DayOneVerification 的玩家引用。
        var systems = new GameObject("Arena Systems");
        var hud = systems.AddComponent<ArenaHud>();
        hud.player = player;
        var verification = systems.AddComponent<DayOneVerification>();
        verification.player = player;
        verification.hud = hud;

        // 设置公司名和产品名。
        PlayerSettings.companyName = "LocalPrototype";
        PlayerSettings.productName = "Arena Day One";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        EditorSceneManager.SaveScene(scene, ScenePath);
        // 将生成的竞技场设为当前构建中唯一启用的场景。
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
            .Concat(EditorBuildSettings.scenes.Where(s => s.path != ScenePath).Select(s => new EditorBuildSettingsScene(s.path, false))).ToArray();
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = playerObject;
        if (SceneView.lastActiveSceneView != null)
        {
            SceneView.lastActiveSceneView.in2DMode = true;
            SceneView.lastActiveSceneView.LookAt(new Vector3(0, -1, 0), Quaternion.identity, 11, true, true);
        }
        File.WriteAllText("Library/day1-result.txt", "SCENE_READY\n" + ScenePath);
        Debug.Log("DAY1_SCENE_READY " + ScenePath);
    }

    // 创建指定尺寸和颜色的矩形。
    static GameObject Rect(string name, Vector2 position, Vector2 size, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(environment, false);
        go.transform.position = position;
        go.transform.localScale = new Vector3(size.x, size.y, 1);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = white;
        renderer.sharedMaterial = spriteMaterial;
        renderer.color = color;
        renderer.sortingOrder = order;
        return go;
    }

    // 调用 Wall() 生成墙体外观和实体碰撞体。
    static void Wall(string name, Vector2 position, Vector2 size)
    {
        Rect(name + " shadow", position + new Vector2(0.12f, -0.16f), size + Vector2.one * 0.12f, new Color(0.08f, 0.12f, 0.13f), -900);
        var wall = Rect(name, position, size, new Color(0.34f, 0.39f, 0.39f), -800);
        wall.layer = 8;
        wall.AddComponent<BoxCollider2D>();
        Rect(name + " rim", position + new Vector2(0, size.y / 2 - 0.06f), new Vector2(size.x, 0.1f), new Color(0.75f, 0.62f, 0.36f), -790);
    }

    // 统一精灵排序层并保留绘制顺序。
    static void NormalizeArt(GameObject go)
    {
        foreach (var renderer in go.GetComponentsInChildren<SpriteRenderer>(true))
        {
            renderer.sortingLayerID = 0;
            renderer.sharedMaterial = spriteMaterial;
        }
    }

    // 调用 NormalizeArt() 设置素材排序并按目标宽度缩放。
    // 为指定素材创建独立碰撞体。
    static void Art(string path, Vector2 position, float width, bool collision)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetParent(environment, false);
        go.transform.position = position;
        NormalizeArt(go);
        var renderer = go.GetComponentInChildren<SpriteRenderer>();
        float scale = width / Mathf.Max(0.1f, renderer.bounds.size.x);
        go.transform.localScale = Vector3.one * scale;
        var group = go.AddComponent<SortingGroup>();
        group.sortingOrder = 100 - Mathf.RoundToInt(position.y * 10);
        if (collision)
        {
            var solid = new GameObject("Crate collision");
            solid.transform.SetParent(environment, false);
            solid.transform.position = position;
            solid.layer = 8;
            var box = solid.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width * 0.8f, width * 0.45f);
            box.offset = new Vector2(0, width * 0.15f);
        }
    }

    // 创建场景中的文字标记。
    static void Label(string value, Vector2 position, float size, Color color)
    {
        var go = new GameObject(value);
        go.transform.SetParent(environment, false);
        go.transform.position = position;
        var label = go.AddComponent<TextMesh>();
        label.text = value;
        label.fontSize = 72;
        label.characterSize = size;
        label.anchor = TextAnchor.MiddleCenter;
        label.color = color;
        go.GetComponent<MeshRenderer>().sortingOrder = -950;
    }

    // 检查竞技场文件并创建构建目录。
    [MenuItem("Arena/Day One/2 - Build Windows x64")]
    public static void Build()
    {
        if (!File.Exists(ScenePath)) throw new FileNotFoundException("Create Arena scene first.");
        string output = "Builds/DayOne/ArenaDayOne.exe";
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        // 调用 BuildPipeline.BuildPlayer() 构建 Windows x64 开发版。
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath }, locationPathName = output,
            target = BuildTarget.StandaloneWindows64, options = BuildOptions.Development | BuildOptions.CleanBuildCache
        });
        // 写入构建结果、警告和错误信息。
        string result = report.summary.result + "\nerrors=" + report.summary.totalErrors + "\nwarnings=" + report.summary.totalWarnings + "\nbytes=" + report.summary.totalSize + "\nseconds=" + report.summary.totalTime.TotalSeconds + "\n" + Path.GetFullPath(output);
        foreach (var step in report.steps)
            foreach (var message in step.messages)
                if (message.type == LogType.Warning || message.type == LogType.Error) result += "\n" + message.type + ": " + message.content;
        File.WriteAllText("Library/day1-result.txt", result);
        Debug.Log("DAY1_BUILD " + result);
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Windows build failed: " + result);
    }
}
