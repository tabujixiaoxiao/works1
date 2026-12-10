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
        public bool isGameOver = false;

        [Header("UI 引用")]
        public TextMeshProUGUI timerText;      // 倒计时文本
        public TextMeshProUGUI victoryText;    // 胜利文本
        public TextMeshProUGUI gameOverText;   // 失败文本

        private void Awake()
        {
            Instance = this;
            timeRemaining = matchDuration;

            // 开局隐藏胜利和失败文本
            if (victoryText != null) victoryText.gameObject.SetActive(false);
            if (gameOverText != null) gameOverText.gameObject.SetActive(false);
        }

        private void Update()
        {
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
            if (gameOverText != null) gameOverText.gameObject.SetActive(true);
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
    }
}