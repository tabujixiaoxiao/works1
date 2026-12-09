using UnityEngine;
using System.Collections;
using System.Collections.Generic;
namespace ArenaDemo.EnemyAI {
    // 调试入口：按 1/2/3 创建 100/500/1000 个，使用独立对象池，不修改原生成器。
    public sealed class EnemyStressTest : MonoBehaviour {
        public EnemyAgent meleePrefab, rangedPrefab;
        public EnemyManager manager;
        public bool drawPanel = true;
        readonly List<EnemyAgent> active = new List<EnemyAgent>();
        Coroutine running;
        public void SetCount(int count) {
            if (running != null) StopCoroutine(running);
            running = StartCoroutine(Replace(count));
        }
        IEnumerator Replace(int count) {
            foreach (var a in active) if (a && a.gameObject.activeSelf) ObjectPoolManager.Instance.Return(a.gameObject);
            active.Clear();
            for (int i = 0; i < count; i++) {
                Vector2 p = Vector2.zero; bool found = false;
                for (int trial = 0; trial < 100; trial++) {
                    p = new Vector2(Random.Range(-12f, 12f), Random.Range(-7.5f, 7.5f));
                    if (((Vector2)manager.Target.position - p).sqrMagnitude < 4f || Physics2D.OverlapCircle(p, 0.35f, manager.wallMask)) continue;
                    found = true; break;
                }
                if (!found) { Debug.LogWarning("Stress test: no valid spawn location"); break; }
                var prefab = i % 2 == 0 ? meleePrefab : rangedPrefab;
                var agent = ObjectPoolManager.Instance.Spawn<EnemyAgent>(prefab.gameObject, p, Quaternion.identity);
                active.Add(agent);
                if (i % 25 == 24) yield return null;
            }
            running = null;
        }
        void Update() {
            if (Input.GetKeyDown(KeyCode.Alpha1)) SetCount(100);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SetCount(500);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SetCount(1000);
        }
        void OnGUI() {
            if (!drawPanel || !manager) return;
            GUI.Box(new Rect(10, 120, 370, 130), "Enemy AI stress: 1 / 2 / 3 = 100 / 500 / 1000");
            GUI.Label(new Rect(20, 145, 350, 25), "Active: " + manager.Count + " | Rays/frame: " + manager.RaysThisFrame);
            GUI.Label(new Rect(20, 170, 350, 25), "Decision ms: " + manager.DecisionMilliseconds.ToString("F2") + " | Move ms: " + manager.MovementMilliseconds.ToString("F2"));
            GUI.Label(new Rect(20, 195, 350, 25), "Max decision interval: " + manager.MaxDecisionInterval.ToString("F2") + "s");
            GUI.Label(new Rect(20, 220, 350, 25), "Wall sweeps: " + manager.WallSweeps + " | Flow updates: " + manager.FlowUpdates);
        }
    }
}
