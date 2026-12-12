using UnityEngine;
using UnityEngine.SceneManagement;

// 对局结束后调用 SceneManager.LoadScene() 返回主菜单。
public sealed class ReturnToMenu : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }
    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Arena" && FindObjectOfType<ReturnToMenu>() == null)
            new GameObject("Return To Menu").AddComponent<ReturnToMenu>();
    }
    GUIStyle menuButton;
    void OnGUI()
    {
        if (ArenaDemo.GameManager.Instance == null || !ArenaDemo.GameManager.Instance.isGameOver) return;
        if (menuButton == null)
        {
            menuButton = new GUIStyle(GUI.skin.button);
            menuButton.font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 20);
            menuButton.fontSize = 20;
        }
        if (GUI.Button(new Rect(Screen.width / 2f - 90, Screen.height / 2f + 80, 180, 45), "返回主界面", menuButton))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }
    }
}
