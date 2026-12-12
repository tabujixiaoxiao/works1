using System.Collections.Generic;
using UnityEngine;

namespace ArenaDemo
{
    public class FlowFieldManager : MonoBehaviour
    {
        public static FlowFieldManager Instance { get; private set; }

        [Header("网格设置")]
        public float cellSize = 1f; // 设置流场网格的单格边长。
        public Vector2 gridSize = new Vector2(40, 30); // 设置网格覆盖范围。
        public Vector2 originPosition = new Vector2(-20, -15); // 指定 WorldToGrid() 使用的网格原点。
        public LayerMask wallMask; // 设置障碍物检测图层。

        private int width;
        private int height;
        public Transform playerTransform; // 指定流场追踪的玩家目标。

        // 设置检测墙角通行空间的半径。
        private const float BodyRadius = 0.71f;
        private bool[,] walkable;
        private bool[,] reached;
        private Vector2Int[,] nextCell;
        private readonly Queue<Vector2Int> queue = new Queue<Vector2Int>();
        private static readonly Vector2Int[] Steps = {
            Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right,
            new Vector2Int(1, 1), new Vector2Int(1, -1),
            new Vector2Int(-1, 1), new Vector2Int(-1, -1)
        };

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            width = Mathf.RoundToInt(gridSize.x);
            height = Mathf.RoundToInt(gridSize.y);
            walkable = new bool[width, height];
            reached = new bool[width, height];
            nextCell = new Vector2Int[width, height];
        }

        private void Start()
        {
            // 调用 Physics2D.OverlapCircle() 缓存各网格的通行状态。
            Physics2D.SyncTransforms();
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    walkable[x, y] = Physics2D.OverlapCircle(Center(new Vector2Int(x, y)), BodyRadius, wallMask) == null;
            InvokeRepeating(nameof(UpdateFlowField), 0f, 0.2f);
        }

        private void UpdateFlowField()
        {
            System.Array.Clear(reached, 0, reached.Length);
            if (playerTransform == null) return;
            Vector2 target = playerTransform.position;
            Vector2Int goal = WorldToGrid(target);
            // 玩家所在格不可通行时调用 FindOpenNeighbor() 选择邻近终点。
            if (!IsOpen(goal) && !FindOpenNeighbor(target, false, out goal)) return;
            queue.Clear();
            queue.Enqueue(goal);
            reached[goal.x, goal.y] = true;
            nextCell[goal.x, goal.y] = goal;

            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();
                foreach (Vector2Int step in Steps)
                {
                    Vector2Int next = cell + step;
                    if (!IsOpen(next) || reached[next.x, next.y]) continue;
                    // 检查斜向路径两侧网格的通行状态。
                    if (step.x != 0 && step.y != 0 &&
                        (!walkable[next.x, cell.y] || !walkable[cell.x, next.y])) continue;
                    reached[next.x, next.y] = true;
                    nextCell[next.x, next.y] = cell;
                    queue.Enqueue(next);
                }
            }
        }

        public Vector2 GetDirection(Vector2 position)
        {
            Vector2Int cell = WorldToGrid(position);
            if (!IsOpen(cell))
            {
                // 调用 FindOpenNeighbor() 引导贴墙怪物回到可达网格。
                if (!FindOpenNeighbor(position, true, out Vector2Int exit)) return Vector2.zero;
                return (Center(exit) - position).normalized;
            }
            if (!reached[cell.x, cell.y] || playerTransform == null) return Vector2.zero;
            Vector2Int next = nextCell[cell.x, cell.y];
            if (next == cell) return ((Vector2)playerTransform.position - position).normalized;
            Vector2 center = Center(cell);
            Vector2 destination = Center(next);
            // 计算横向偏移，引导偏离路线的怪物回到格子中心。
            Vector2 axis = (destination - center).normalized;
            Vector2 offset = position - center;
            if ((offset - Vector2.Dot(offset, axis) * axis).sqrMagnitude > 0.01f * cellSize * cellSize)
                return (center - position).normalized;
            return (destination - position).normalized;
        }

        private bool FindOpenNeighbor(Vector2 position, bool mustBeReached, out Vector2Int result)
        {
            Vector2Int cell = WorldToGrid(position);
            float best = float.PositiveInfinity;
            result = cell;
            foreach (Vector2Int step in Steps)
            {
                Vector2Int n = cell + step;
                if (!IsOpen(n) || (mustBeReached && !reached[n.x, n.y])) continue;
                Vector2 center = Center(n);
                float distance = (center - position).sqrMagnitude;
                if (distance >= best || Physics2D.Linecast(position, center, wallMask).collider != null) continue;
                best = distance;
                result = n;
            }
            return best < float.PositiveInfinity;
        }

        private bool IsOpen(Vector2Int cell)
        {
            return cell.x >= 0 && cell.y >= 0 && cell.x < width && cell.y < height && walkable[cell.x, cell.y];
        }

        private Vector2Int WorldToGrid(Vector2 position)
        {
            return Vector2Int.FloorToInt((position - originPosition) / cellSize);
        }

        private Vector2 Center(Vector2Int cell)
        {
            return originPosition + ((Vector2)cell + Vector2.one * 0.5f) * cellSize;
        }

        private void OnDrawGizmos()
        {
            if (reached == null) return;
            Gizmos.color = Color.green;
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    if (reached[x, y]) Gizmos.DrawLine(Center(new Vector2Int(x, y)), Center(nextCell[x, y]));
        }
    }
}
