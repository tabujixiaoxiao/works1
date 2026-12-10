using System.Collections.Generic;
using UnityEngine;

namespace ArenaDemo
{
    public class FlowFieldManager : MonoBehaviour
    {
        public static FlowFieldManager Instance { get; private set; }

        [Header("网格设置")]
        public float cellSize = 1f; // 每个格子的大小（1米）
        public Vector2 gridSize = new Vector2(40, 30); // 地图总格子数 (宽x高)
        public Vector2 originPosition = new Vector2(-20, -15); // 网格左下角的世界坐标
        public LayerMask wallMask; // 墙的图层 (ArenaSolid)

        private int width;
        private int height;
        public Transform playerTransform; // 直接在 Inspector 里把 Player 拖进来

        // 核心数据：距离场（存每个格子离玩家有多远）
        private int[,] distanceField;
        // 导航方向（存每个格子该往哪走）
        private Vector2[,] directionField;

        // 用于 BFS 的队列（复用，避免产生 GC）
        private Queue<Vector2Int> bfsQueue = new Queue<Vector2Int>();

        // 玩家所在的格子坐标（终点）
        private Vector2Int playerGridPos = new Vector2Int(-1, -1);

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            width = Mathf.RoundToInt(gridSize.x);
            height = Mathf.RoundToInt(gridSize.y);

            distanceField = new int[width, height];
            directionField = new Vector2[width, height];

            // 定时更新流场（每 0.2 秒算一次，不要每帧算！）
            InvokeRepeating(nameof(UpdateFlowField), 0f, 0.2f);
        }

        // 由怪物调用：传入怪物位置，获取该往哪走
        public Vector2 GetDirection(Vector2 worldPosition)
        {
            Vector2Int gridPos = WorldToGrid(worldPosition);

            if (IsInBounds(gridPos) && distanceField[gridPos.x, gridPos.y] != -1)
            {
                return directionField[gridPos.x, gridPos.y];
            }
            return Vector2.zero; // 墙里或者没路
        }

        private void UpdateFlowField()
        {
            if (playerTransform == null) return;

            // 获取玩家当前的精确世界坐标
            playerGridPos = WorldToGrid(playerTransform.position);

            // 2. 重置距离场为 -1（-1 代表未探索）
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    distanceField[x, y] = -1;

            // 3. BFS 广度优先搜索（水波纹扩散）
            bfsQueue.Clear();
            bfsQueue.Enqueue(playerGridPos);
            distanceField[playerGridPos.x, playerGridPos.y] = 0;

            // 四个方向（上下左右）
            // 八个方向（上下左右 + 四个对角线）
            Vector2Int[] dirs = {
            Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right,
            new Vector2Int(1, 1), new Vector2Int(1, -1),
            new Vector2Int(-1, 1), new Vector2Int(-1, -1)
};

            while (bfsQueue.Count > 0)
            {
                Vector2Int current = bfsQueue.Dequeue();
                int currentDist = distanceField[current.x, current.y];

                foreach (var dir in dirs)
                {
                    Vector2Int next = current + dir;

                    // 如果在网格内、未被探索、且不是墙
                    if (IsInBounds(next) && distanceField[next.x, next.y] == -1)
                    {
                        if (!IsWall(next))
                        {
                            distanceField[next.x, next.y] = currentDist + 1;
                            bfsQueue.Enqueue(next);
                        }
                    }
                }
            }

            // 4. 根据距离场生成方向场（每个格子指向距离更小的邻居）
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (distanceField[x, y] > 0) // 不是墙，且不是玩家所在格
                    {
                        Vector2Int current = new Vector2Int(x, y);
                        Vector2Int bestNext = current;
                        int bestDist = distanceField[x, y];

                        foreach (var dir in dirs)
                        {
                            Vector2Int neighbor = current + dir;
                            if (IsInBounds(neighbor) && distanceField[neighbor.x, neighbor.y] != -1)
                            {
                                if (distanceField[neighbor.x, neighbor.y] < bestDist)
                                {
                                    bestDist = distanceField[neighbor.x, neighbor.y];
                                    bestNext = neighbor;
                                }
                            }
                        }

                        // 算出指向下一个格子的单位向量
                        if (bestNext != current)
                        {
                            directionField[x, y] = ((Vector2)(bestNext - current)).normalized;
                        }
                        else
                        {
                            directionField[x, y] = Vector2.zero;
                        }
                    }
                }
            }
        }

        // ===== 工具方法 =====
        private Vector2Int WorldToGrid(Vector2 worldPos)
        {
            int x = Mathf.FloorToInt((worldPos.x - originPosition.x) / cellSize);
            int y = Mathf.FloorToInt((worldPos.y - originPosition.y) / cellSize);
            return new Vector2Int(x, y);
        }

        private bool IsInBounds(Vector2Int gridPos)
        {
            return gridPos.x >= 0 && gridPos.x < width && gridPos.y >= 0 && gridPos.y < height;
        }

        private bool IsWall(Vector2Int gridPos)
        {
            // 将格子坐标转回世界坐标中心点，做圆形检测
            Vector2 worldPos = new Vector2(
                originPosition.x + gridPos.x * cellSize + cellSize / 2,
                originPosition.y + gridPos.y * cellSize + cellSize / 2
            );
            // 如果这个格子中心有墙，就认为是墙
            return Physics2D.OverlapCircle(worldPos, cellSize * 0.4f, wallMask) != null;
        }

        // 画线可视化（方便调试）
        private void OnDrawGizmos()
        {
            if (directionField == null) return;
            Gizmos.color = Color.green;
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (directionField[x, y] != Vector2.zero)
                    {
                        Vector3 center = new Vector3(
                            originPosition.x + x * cellSize + cellSize / 2,
                            originPosition.y + y * cellSize + cellSize / 2,
                            0
                        );
                        Gizmos.DrawRay(center, (Vector3)directionField[x, y] * cellSize * 0.5f);
                    }
                }
            }
        }
    }
}