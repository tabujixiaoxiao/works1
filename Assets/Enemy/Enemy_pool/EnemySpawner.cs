using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ArenaDemo
{
    public class EnemySpawner : MonoBehaviour
    {
        [Header("生成设置")]
        // 把单个 Prefab 改成了数组，你可以把 3 只不同的怪都拖进来
        public GameObject[] enemyPrefabs;
        public float spawnInterval = 1f;
        public int maxEnemyCount = 40;

        [Header("生成区域")]
        public Vector2 spawnAreaMin;
        public Vector2 spawnAreaMax;
        public static EnemySpawner Instance;

        [Header("检查可通行")]
        public LayerMask wallMask;
        public float enemyRadius = 0.5f;

        private List<ArenaEnemy> activeEnemies = new List<ArenaEnemy>();
        public int ActiveEnemyCount => activeEnemies.Count;
        private void Awake()
        {
            // 🌟 在 Awake 里赋值
            Instance = this;
        }

        private void Start()
        {
            if (StressTest.TargetCount == 0) StartCoroutine(SpawnRoutine());
        }

        // 当怪物死亡时，由怪物调用此方法，把怪物从存活列表中移除
        public void RemoveEnemy(ArenaEnemy enemy)
        {
            if (activeEnemies.Contains(enemy))
            {
                activeEnemies.Remove(enemy);
            }
        }
        private IEnumerator SpawnRoutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(spawnInterval);

                if (activeEnemies.Count >= maxEnemyCount) continue;

                Vector2 spawnPos = GetValidSpawnPosition();
                if (spawnPos != Vector2.zero)
                {
                    // 1. 确保数组里真的有东西
                    if (enemyPrefabs != null && enemyPrefabs.Length > 0)
                    {
                        // 2. 随机从数组里抽一个怪物 Prefab
                        GameObject randomPrefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];

                        // 3. 用抽出来的 Prefab 去对象池生成
                        ArenaEnemy enemy = ObjectPoolManager.Instance.Spawn<ArenaEnemy>(
                            randomPrefab,
                            spawnPos,
                            Quaternion.identity
                        );

                        if (enemy != null)
                        {
                            float diff = GameManager.Instance.GetDifficultyMultiplier();
                            enemy.ApplyDifficulty(diff);
                            activeEnemies.Add(enemy);
                        }
                    }
                }
            }
        }

        // 压测复用原来的怪物和对象池，尽量避开墙与玩家。
        public bool SpawnStressEnemy()
        {
            if (enemyPrefabs == null || enemyPrefabs.Length == 0 || ObjectPoolManager.Instance == null) return false;
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            for (int i = 0; i < 30; i++)
            {
                Vector2 pos = new Vector2(Random.Range(-12f, 12f), Random.Range(-8f, 8f));
                if (Physics2D.OverlapCircle(pos, enemyRadius, wallMask) != null) continue;
                if (player != null && ((Vector2)player.transform.position - pos).sqrMagnitude < 4f) continue;
                GameObject prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];
                if (prefab == null) continue;
                ArenaEnemy enemy = ObjectPoolManager.Instance.Spawn<ArenaEnemy>(prefab, pos, Quaternion.identity);
                if (enemy == null) continue;
                enemy.ApplyDifficulty(GameManager.Instance != null ? GameManager.Instance.GetDifficultyMultiplier() : 1f);
                activeEnemies.Add(enemy);
                return true;
            }
            return false;
        }

        private Vector2 GetValidSpawnPosition()
        {
            for (int i = 0; i < 30; i++)
            {
                float randomX = Random.Range(spawnAreaMin.x, spawnAreaMax.x);
                float randomY = Random.Range(spawnAreaMin.y, spawnAreaMax.y);
                Vector2 randomPos = new Vector2(randomX, randomY);

                Collider2D hit = Physics2D.OverlapCircle(randomPos, enemyRadius, wallMask);
                if (hit == null)
                {
                    return randomPos;
                }
            }
            return Vector2.zero;
        }
        public void StopSpawning()
        {
            StopAllCoroutines(); // 直接停掉生成怪物的协程
            Debug.Log("刷怪已停止！");
        }
    }
}