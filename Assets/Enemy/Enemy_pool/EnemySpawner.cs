using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ArenaDemo
{
    public class EnemySpawner : MonoBehaviour
    {
        [Header("生成设置")]
        public GameObject enemyPrefab;
        public float spawnInterval = 1f; // 每1.5秒刷一只
        public int maxEnemyCount = 40;     // 测试题要求：最多40只

        [Header("生成区域（手动设个范围）")]
        public Vector2 spawnAreaMin; // 比如 (-12, -8)
        public Vector2 spawnAreaMax; // 比如 (12, 8)


        [Header("检查可通行")]
        public LayerMask wallMask; // 把 ArenaSolid 层勾上
        public float enemyRadius = 0.5f; // 怪物自身的半径，用来防止卡墙

        // 记录当前活着的怪物
        private List<ArenaEnemy> activeEnemies = new List<ArenaEnemy>();

        private void Start()
        {
            StartCoroutine(SpawnRoutine());
        }

        private IEnumerator SpawnRoutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(spawnInterval);

                // 1. 检查是否达到上限
                // 注意：如果怪物死了，你需要把它们从 activeEnemies 里移除
                // (为了简化，这里只记录数量)
                if (activeEnemies.Count >= maxEnemyCount) continue;

                // 2. 找一个合法的生成点
                Vector2 spawnPos = GetValidSpawnPosition();
                if (spawnPos != Vector2.zero) // 找到了合法点
                {
                    // 3. 从池子生成怪物
                    Debug.Log("zhaodao");
                    ArenaEnemy enemy = ObjectPoolManager.Instance.Spawn<ArenaEnemy>(
                        enemyPrefab,
                        spawnPos,
                        Quaternion.identity
                    );

                    // 记录到列表里
                    activeEnemies.Add(enemy);
                }
            }
        }

        // 核心逻辑：防止刷在墙里
        private Vector2 GetValidSpawnPosition()
        {
            // 尝试 30 次找位置，找不到就算了
            for (int i = 0; i < 30; i++)
            {
                float randomX = Random.Range(spawnAreaMin.x, spawnAreaMax.x);
                float randomY = Random.Range(spawnAreaMin.y, spawnAreaMax.y);
                Vector2 randomPos = new Vector2(randomX, randomY);

                // 用 Physics2D.OverlapCircle 检查这个点周围有没有墙
                Collider2D hit = Physics2D.OverlapCircle(randomPos, enemyRadius, wallMask);

                if (hit == null) // 周围没墙，说明这个点是空地
                {
                    return randomPos;
                }
            }
            return Vector2.zero; // 实在找不到就返回零（你可以加点容错逻辑）
        }
    }
}