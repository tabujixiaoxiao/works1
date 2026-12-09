using System.IO;
using ArenaDemo;
using ArenaDemo.EnemyAI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class EnemyAISetup {
    const string Root = "Assets/EnemyAI";
    const string SourceScene = "Assets/Arena/Scenes/Arena.unity";
    const string TestScene = Root + "/EnemyAITest.unity";
    const string SourcePrefab = "Assets/Arts/guaiwu/bianyi_ganranzhe_sanjieduan/bianyi_ganranzhe_sanjieduan.prefab";
    [MenuItem("Arena/Enemy AI/Create Separate Test Scene")]
    public static void Create() {
        if (File.Exists(TestScene)) { Debug.LogError("Test scene already exists; refusing to overwrite it."); return; }
        for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) { Debug.LogError("Save your open scenes before creating the test scene."); return; }
        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tags.FindProperty("layers"); int layer = -1;
        for (int i = 8; i < 32; i++) if (layers.GetArrayElementAtIndex(i).stringValue == "Enemy") layer = i;
        if (layer < 0) for (int i = 9; i < 32; i++) if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue)) { layer = i; break; }
        if (layer < 0) throw new System.InvalidOperationException("No free layer for Enemy");
        layers.GetArrayElementAtIndex(layer).stringValue = "Enemy"; tags.ApplyModifiedProperties();
        Physics2D.IgnoreLayerCollision(layer, layer, true);
        Directory.CreateDirectory(Root + "/Generated");
        var melee = MakePrefab(false, layer); var ranged = MakePrefab(true, layer);
        if (!AssetDatabase.CopyAsset(SourceScene, TestScene)) throw new System.Exception("Cannot copy scene");
        var scene = EditorSceneManager.OpenScene(TestScene, OpenSceneMode.Single);
        var player = Object.FindObjectOfType<ArenaPlayer>();
        if (!player) throw new System.Exception("Arena player missing");
        var managerObject = new GameObject("Enemy AI Manager");
        var manager = managerObject.AddComponent<EnemyManager>(); manager.target = player.transform;
        if (!Object.FindObjectOfType<ObjectPoolManager>()) managerObject.AddComponent<ObjectPoolManager>();
        var stress = managerObject.AddComponent<EnemyStressTest>(); stress.manager = manager; stress.meleePrefab = melee; stress.rangedPrefab = ranged;
        // 只停用测试场景中的旧生成器，原场景和生成器文件均不修改。
        foreach (var old in Object.FindObjectsOfType<EnemySpawner>()) old.enabled = false;
        EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Debug.Log("Enemy AI scene created: " + TestScene);
    }
    static EnemyAgent MakePrefab(bool isRanged, int layer) {
        string kind = isRanged ? "Ranged" : "Melee";
        string configPath = Root + "/Generated/" + kind + "Config.asset";
        string prefabPath = Root + "/Generated/" + kind + ".prefab";
        if (File.Exists(configPath) || File.Exists(prefabPath)) throw new System.InvalidOperationException("Generated asset already exists: " + kind);
        var config = ScriptableObject.CreateInstance<EnemyAIConfig>();
        if (isRanged) { config.attackRange = 7; config.desiredRange = 5; config.retreatRange = 3; }
        AssetDatabase.CreateAsset(config, configPath);
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefab);
        if (!source) throw new System.IO.FileNotFoundException(SourcePrefab);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
        instance.layer = layer;
        var body = instance.GetComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic; body.gravityScale = 0; body.useFullKinematicContacts = true;
        EnemyBehavior behavior = isRanged ? (EnemyBehavior)instance.AddComponent<RangedBehavior>() : instance.AddComponent<MeleeBehavior>();
        var agent = instance.AddComponent<EnemyAgent>(); agent.config = config; agent.behavior = behavior;
        var result = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        Object.DestroyImmediate(instance);
        return result.GetComponent<EnemyAgent>();
    }
}
