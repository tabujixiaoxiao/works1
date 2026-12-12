using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class MainMenuSetup
{
    const string ScenePath = "Assets/Arena/Scenes/MainMenu.unity";
    const string Request = "Library/main-menu-setup-request.txt";
    static MainMenuSetup() { EditorApplication.update += Poll; }
    static void Poll()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try { Create(); File.WriteAllText("Library/main-menu-setup-result.txt", "OK"); }
        catch (Exception e) { File.WriteAllText("Library/main-menu-setup-result.txt", e.ToString()); Debug.LogException(e); }
    }
    [MenuItem("Arena/Create Main Menu")]
    public static void Create()
    {
        if (File.Exists(ScenePath)) throw new InvalidOperationException("Main menu already exists; refusing to overwrite.");
        Scene prior = SceneManager.GetActiveScene();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            var camera = new GameObject("Main Camera");
            SceneManager.MoveGameObjectToScene(camera, scene);
            camera.AddComponent<Camera>().backgroundColor = new Color(0.08f, 0.10f, 0.16f);
            var systems = new GameObject("Menu Systems");
            SceneManager.MoveGameObjectToScene(systems, scene);
            systems.AddComponent<InventoryManager>();
            systems.AddComponent<MainMenu>();
            systems.AddComponent<PlayerStats>();
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Saving menu scene failed");
        }
        finally
        {
            if (prior.IsValid() && prior.isLoaded) SceneManager.SetActiveScene(prior);
            EditorSceneManager.CloseScene(scene, true);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
            .Concat(EditorBuildSettings.scenes.Where(s => s.path != ScenePath)).ToArray();
        AssetDatabase.SaveAssets();
    }
}
