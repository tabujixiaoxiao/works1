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

        // 1×1 的怪物会转身，用半对角线给墙角留出空间。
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
            // 竞技场墙体固定，只在开局检测一次。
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
            // 玩家可以比怪物更贴近墙，选择同侧最近的可走格作为终点。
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
                    // 斜行时两侧必须同时畅通，避免贴墙抄近路。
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
                // 偶尔会刷在贴墙位置，先走回同侧可达的格子。
                if (!FindOpenNeighbor(position, true, out Vector2Int exit)) return Vector2.zero;
                return (Center(exit) - position).normalized;
            }
            if (!reached[cell.x, cell.y] || playerTransform == null) return Vector2.zero;
            Vector2Int next = nextCell[cell.x, cell.y];
            if (next == cell) return ((Vector2)playerTransform.position - position).normalized;
            Vector2 center = Center(cell);
            Vector2 destination = Center(next);
            // 入弯时先靠近路线中心，避免刚跨格就提前切向墙角。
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
