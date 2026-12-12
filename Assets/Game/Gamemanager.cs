using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro; // 引入倒计时和结算文本使用的 TMPro 类型。

namespace ArenaDemo
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance;

        [Header("对局设置")]
        public float matchDuration = 10f; // 设置单局持续时间。
        private float timeRemaining;
        public int killCount { get; private set; }
        public void AddKill() { killCount++; }
        public bool isGameOver = false;

        [Header("UI 引用")]
        public TextMeshProUGUI timerText;      // 显示本局剩余时间。
        public TextMeshProUGUI victoryText;    // 显示胜利提示。
        public TextMeshProUGUI gameOverText;   // 显示失败提示。

        private void Awake()
        {
            Instance = this;
            if (StressTest.TargetCount > 0) matchDuration = 600f;
            timeRemaining = matchDuration;

            // 初始化对局时隐藏结算文本。
            if (victoryText != null) victoryText.gameObject.SetActive(false);
            if (gameOverText != null) gameOverText.gameObject.SetActive(false);
        }
        public bool IsPaused { get; private set; } = false; // 记录当前暂停状态。

        private void Update()
        {
            // 背包关闭且对局未结束时，按 Esc 调用 TogglePause()。
            if (!isGameOver && Input.GetKeyDown(KeyCode.Escape))
            {
                UIInventory inventory = FindObjectOfType<UIInventory>();
                if (inventory == null || !inventory.IsOpen) TogglePause();
            }
            if (isGameOver)
            {
                // 对局结束后按 R 调用 RestartGame() 重开。
                if (Input.GetKeyDown(KeyCode.R))
                {
                    RestartGame();
                }
                return;
            }

            // 按游戏时间更新倒计时。
            timeRemaining -= Time.deltaTime;
            if (timeRemaining <= 0f)
            {
                timeRemaining = 0f;
                Victory(); // 调用 Victory() 处理胜利。
            }
            if (timerText != null)
            {
                float minutes = Mathf.FloorToInt(timeRemaining / 60);
                float seconds = Mathf.FloorToInt(timeRemaining % 60);
                timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
            }

            // 倒计时结束时检查胜利条件。
            if (timeRemaining <= 0f)
            {
                Victory();
            }
        }

        // 供 SimplePlayerController.Die() 调用，处理玩家死亡结算。
        public void GameOver()
        {
            if (isGameOver) return;
            isGameOver = true;
            // 显示失败提示并调用 EndGameAndPause()。
            if (gameOverText != null)
            {
                Debug.Log("【通知 GameManager】准备弹出失败 UI");
                gameOverText.gameObject.SetActive(true);
            }
            EndGameAndPause();
        }

        // 实现倒计时结束后的胜利结算。
        public void Victory()
        {
            if (isGameOver) return;
            isGameOver = true;

            // 显示胜利提示并调用 EndGameAndPause()。
            if (victoryText != null) victoryText.gameObject.SetActive(true);
            EndGameAndPause();
        }

        // 调用 SceneManager.LoadScene() 重新加载当前场景。
        private void RestartGame()
        {
            Time.timeScale = 1f; // 恢复游戏时间缩放。
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        private void EndGameAndPause()
        {
            // 调用 EnemySpawner.StopSpawning() 停止生成怪物。
            EnemySpawner spawner = FindObjectOfType<EnemySpawner>();
            if (spawner != null) spawner.StopSpawning();

            // 将游戏时间缩放设为零。
            Time.timeScale = 0f;
        }
        public void TogglePause()
        {
            SetPause(!IsPaused);

        }
        public void SetPause(bool paused)
        {
            if (isGameOver) return;
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
        }
        public float GetDifficultyMultiplier()
        {
            // 根据剩余时间计算本局进度。
            float progress = 1f - (timeRemaining / matchDuration);

            // 按对局进度将难度倍率从 1 提升到 3。
            return 1f + (progress * 2f);
        }
    }
}