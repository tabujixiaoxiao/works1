using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace ArenaDemo.EnemyAI {
    // 单场景共享调度器：决策分帧，位移在固定物理步统一执行。
    public sealed class EnemyManager : MonoBehaviour {
        public static EnemyManager Instance { get; private set; }
        public Transform target;
        public Transform Target => target;
        public LayerMask wallMask = 1 << 8;
        public int decisionBudget = 150, rayBudget = 80;
        public float nearInterval = 0.1f, middleInterval = 0.25f, farInterval = 0.5f;
        public float nearDistance = 6, middleDistance = 12;
        public float cellSize = 0.5f, mapHalfWidth = 14, mapHalfHeight = 9, clearance = 0.3f, refreshInterval = 0.2f;
        public int WallSweeps { get; set; }
        public int RaysThisFrame { get; private set; }
        public int FlowUpdates { get; private set; }
        public float MaxDecisionInterval { get; private set; }
        public float DecisionMilliseconds { get; private set; }
        public float MovementMilliseconds { get; private set; }
        public int Count => agents.Count;
        readonly List<EnemyAgent> agents = new List<EnemyAgent>();
        static readonly List<EnemyAgent> pending = new List<EnemyAgent>();
        readonly Stopwatch timer = new Stopwatch();
        int cursor, priorityCursor, width, height, goal = -1, raysLeft;
        float nextFlow;
        bool[] blocked;
        int[] distance, queue;
        static readonly int[] dx = { 1, -1, 0, 0 };
        static readonly int[] dy = { 0, 0, 1, -1 };

        public static void RegisterWhenAvailable(EnemyAgent a) {
            if (Instance) Instance.Register(a);
            else if (!pending.Contains(a)) pending.Add(a);
        }
        public static void UnregisterWhenAvailable(EnemyAgent a) {
            pending.Remove(a);
            if (Instance) Instance.Unregister(a);
        }
        void Register(EnemyAgent a) { if (a && !agents.Contains(a)) agents.Add(a); }
        void Unregister(EnemyAgent a) {
            int index = agents.IndexOf(a);
            if (index < 0) return;
            agents.RemoveAt(index);
            if (index < cursor) cursor--;
            if (index < priorityCursor) priorityCursor--;
            cursor = Mathf.Max(0, cursor); priorityCursor = Mathf.Max(0, priorityCursor);
        }
        void Awake() {
            if (Instance && Instance != this) { enabled = false; UnityEngine.Debug.LogError("Only one EnemyManager is supported."); return; }
            Instance = this;
            foreach (var a in pending) Register(a);
            pending.Clear();
            if (!target) { var p = FindObjectOfType<ArenaPlayer>(); if (p) target = p.transform; }
            BuildGrid();
        }
        void OnDestroy() { if (Instance == this) Instance = null; }
        void BuildGrid() {
            cellSize = Mathf.Max(0.2f, cellSize);
            width = Mathf.CeilToInt(mapHalfWidth * 2 / cellSize); height = Mathf.CeilToInt(mapHalfHeight * 2 / cellSize);
            int n = width * height; blocked = new bool[n]; distance = new int[n]; queue = new int[n];
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++) {
                Vector2 p = Center(x, y);
                blocked[y * width + x] = Physics2D.OverlapCircle(p, clearance, wallMask);
                distance[y * width + x] = -1;
            }
        }
        Vector2 Center(int x, int y) => new Vector2(-mapHalfWidth + (x + .5f) * cellSize, -mapHalfHeight + (y + .5f) * cellSize);
        int Cell(Vector2 p) {
            int x = Mathf.FloorToInt((p.x + mapHalfWidth) / cellSize), y = Mathf.FloorToInt((p.y + mapHalfHeight) / cellSize);
            return x < 0 || y < 0 || x >= width || y >= height ? -1 : y * width + x;
        }
        void RefreshFlow() {
            if (!target || Time.time < nextFlow) return;
            int next = Cell(target.position);
            if (next < 0 || next == goal || blocked[next]) return;
            nextFlow = Time.time + Mathf.Max(0.02f, refreshInterval); goal = next; FlowUpdates++;
            for (int i = 0; i < distance.Length; i++) distance[i] = -1;
            int head = 0, tail = 0; queue[tail++] = goal; distance[goal] = 0;
            while (head < tail) {
                int c = queue[head++], x = c % width, y = c / width;
                for (int k = 0; k < 4; k++) {
                    int nx = x + dx[k], ny = y + dy[k];
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                    int n = ny * width + nx;
                    if (blocked[n] || distance[n] >= 0) continue;
                    distance[n] = distance[c] + 1; queue[tail++] = n;
                }
            }
        }
        public Vector2 FlowDirection(Vector2 p) {
            int c = Cell(p);
            if (c < 0 || distance[c] < 0) return Vector2.zero;
            if (c == goal) return ((Vector2)target.position - p).normalized;
            int x = c % width, y = c / width, best = c;
            for (int k = 0; k < 4; k++) {
                int nx = x + dx[k], ny = y + dy[k];
                if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                int n = ny * width + nx;
                if (distance[n] >= 0 && distance[n] < distance[best]) best = n;
            }
            return best == c ? Vector2.zero : (Center(best % width, best / width) - p).normalized;
        }
        public bool TryVisibility(Vector2 origin, out bool visible) {
            visible = false;
            if (!target || raysLeft <= 0) return false;
            raysLeft--; RaysThisFrame++;
            Vector2 delta = (Vector2)target.position - origin;
            visible = !Physics2D.Raycast(origin, delta.normalized, delta.magnitude, wallMask);
            return true;
        }
        void Update() {
            if (Time.timeScale == 0 || !target) return;
            timer.Restart(); RefreshFlow(); raysLeft = Mathf.Max(0, rayBudget); RaysThisFrame = 0;
            int budget = Mathf.Max(0, decisionBudget), count = agents.Count;
            // 前摇完成优先，但保留一半预算给普通轮询，防止远处饥饿。
            int priority = Mathf.Min(budget / 2, count);
            for (int n = 0; n < count && priority > 0 && agents.Count > 0; n++) {
                priorityCursor %= agents.Count; var a = agents[priorityCursor++];
                if (!a || !a.WindingUp || a.NextDecision > Time.time) continue;
                Run(a); priority--; budget--;
            }
            for (int n = 0; n < count && budget > 0 && agents.Count > 0; n++) {
                cursor %= agents.Count; var a = agents[cursor++];
                if (!a || a.NextDecision > Time.time) continue;
                Run(a); budget--;
            }
            timer.Stop(); DecisionMilliseconds = (float)timer.Elapsed.TotalMilliseconds;
        }
        void Run(EnemyAgent a) {
            float elapsed = Time.time - a.LastDecision;
            MaxDecisionInterval = Mathf.Max(MaxDecisionInterval, elapsed);
            a.LastDecision = Time.time;
            float d2 = ((Vector2)target.position - a.Position).sqrMagnitude;
            float interval = a.WindingUp || d2 < nearDistance * nearDistance ? nearInterval : d2 < middleDistance * middleDistance ? middleInterval : farInterval;
            a.NextDecision = Time.time + Mathf.Max(0.02f, interval);
            a.Tick(this);
        }
        void FixedUpdate() {
            if (Time.timeScale == 0) return;
            timer.Restart(); WallSweeps = 0;
            for (int i = 0; i < agents.Count; i++) if (agents[i]) agents[i].Move(this, Time.fixedDeltaTime);
            timer.Stop(); MovementMilliseconds = (float)timer.Elapsed.TotalMilliseconds;
        }
    }
}
