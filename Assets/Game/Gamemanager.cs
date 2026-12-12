using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro; // 如果你的Text是老版的，把这行删掉，换成 using UnityEngine.UI;

namespace ArenaDemo
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance;

        [Header("对局设置")]
        public float matchDuration = 10f; // 3分钟
        private float timeRemaining;
        public int killCount { get; private set; }
        public void AddKill() { killCount++; }
        public bool isGameOver = false;

        [Header("UI 引用")]
        public TextMeshProUGUI timerText;      // 倒计时文本
        public TextMeshProUGUI victoryText;    // 胜利文本
        public TextMeshProUGUI gameOverText;   // 失败文本

        private void Awake()
        {
            Instance = this;
            if (StressTest.TargetCount > 0) matchDuration = 600f;
            timeRemaining = matchDuration;

            // 开局隐藏胜利和失败文本
            if (victoryText != null) victoryText.gameObject.SetActive(false);
            if (gameOverText != null) gameOverText.gameObject.SetActive(false);
        }
        public bool IsPaused { get; private set; } = false; // 🌟 新增：记录是否暂停

        private void Update()
        {
            // 🌟 新增：无论是否游戏结束，按 ESC 都可以暂停/恢复（前提是游戏没结束）
            if (!isGameOver && Input.GetKeyDown(KeyCode.Escape))
            {
                UIInventory inventory = FindObjectOfType<UIInventory>();
                if (inventory == null || !inventory.IsOpen) TogglePause();
            }
            if (isGameOver)
            {
                // 游戏结束后，只检测按 R 重开
                if (Input.GetKeyDown(KeyCode.R))
                {
                    RestartGame();
                }
                return;
            }

            // 更新倒计时
            timeRemaining -= Time.deltaTime;
            if (timeRemaining <= 0f)
            {
                timeRemaining = 0f;
                Victory(); // 触发胜利
            }
            if (timerText != null)
            {
                float minutes = Mathf.FloorToInt(timeRemaining / 60);
                float seconds = Mathf.FloorToInt(timeRemaining % 60);
                timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
            }

            // 时间到了，触发胜利
            if (timeRemaining <= 0f)
            {
                Victory();
            }
        }

        // 玩家死亡时调用
        public void GameOver()
        {
            if (isGameOver) return;
            isGameOver = true;
            // 显示失败文本
            if (gameOverText != null)
            {
                Debug.Log("【通知 GameManager】准备弹出失败 UI");
                gameOverText.gameObject.SetActive(true);
            }
            EndGameAndPause();
        }

        // 存活3分钟时调用
        public void Victory()
        {
            if (isGameOver) return;
            isGameOver = true;

            // 显示胜利文本
            if (victoryText != null) victoryText.gameObject.SetActive(true);
            EndGameAndPause();
        }

        // 重开游戏（按 R 触发）
        private void RestartGame()
        {
            Time.timeScale = 1f; // 恢复时间
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        private void EndGameAndPause()
        {
            // 1. 停止刷怪器（自己找或者用单例）
            EnemySpawner spawner = FindObjectOfType<EnemySpawner>();
            if (spawner != null) spawner.StopSpawning();

            // 2. 冻结时间（所有怪瞬间定格，玩家也不能再动）
            Time.timeScale = 0f;
        }
        public void TogglePause()
        {
            SetPause(!IsPaused);

            // 如果你需要，还可以在这里加一句：如果暂停了，就把玩家脚本禁用
            // 但因为你 TimeScale = 0，玩家代码里的 Update 里如果用 Time.deltaTime 也会停，通常不需要额外禁用
        }
        public void SetPause(bool paused)
        {
            if (isGameOver) return;
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
        }
        public float GetDifficultyMultiplier()
        {
            // 进度从 0 到 1 (开局是0，3分钟快结束时是1)
            float progress = 1f - (timeRemaining / matchDuration);

            // 难度从 1.0 倍涨到 3.0 倍（你可以自己调）
            return 1f + (progress * 2f);
        }
    }
}