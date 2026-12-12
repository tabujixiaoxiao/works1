using System.Collections.Generic;
using UnityEngine;

namespace ArenaDemo
{
    public class ObjectPoolManager : MonoBehaviour
    {
        // 提供对象池的全局访问入口。
        public static ObjectPoolManager Instance { get; private set; }

        // 按预制体分别保存可复用对象队列。
        private Dictionary<GameObject, Queue<GameObject>> poolDict = new Dictionary<GameObject, Queue<GameObject>>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            // 调用 DontDestroyOnLoad() 跨场景保留对象池管理器。
            DontDestroyOnLoad(gameObject);
        }

        // 调用 Spawn<T>() 获取对象并返回指定组件。
        public T Spawn<T>(GameObject prefab, Vector3 position, Quaternion rotation) where T : Component
        {
            if (prefab == null) return null;

            if (!poolDict.ContainsKey(prefab))
            {
                poolDict.Add(prefab, new Queue<GameObject>());
            }

            GameObject objToSpawn;

            // 移除队列中已经销毁的对象。
            while (poolDict[prefab].Count > 0 && poolDict[prefab].Peek() == null)
                poolDict[prefab].Dequeue();

            if (poolDict[prefab].Count > 0)
            {
                // 从队列取出对象，设置位置和朝向后激活。
                objToSpawn = poolDict[prefab].Dequeue();
                objToSpawn.transform.position = position;
                objToSpawn.transform.rotation = rotation;
                objToSpawn.SetActive(true);
            }
            else
            {
                // 调用 Instantiate() 创建对象并通过 PoolItem 记录来源预制体。
                objToSpawn = Instantiate(prefab, position, rotation);
                var poolItem = objToSpawn.AddComponent<PoolItem>();
                poolItem.originalPrefab = prefab;
            }

            // 调用 PoolItem.OnSpawn() 通知对象已取出。
            var item = objToSpawn.GetComponent<PoolItem>();
            if (item != null) item.OnSpawn();

            return objToSpawn.GetComponent<T>();
        }

        // 调用 Return() 将对象放回对应预制体的队列。
        public void Return(GameObject obj)
        {
            if (obj == null) return;

            var item = obj.GetComponent<PoolItem>();
            if (item == null)
            {
                Debug.LogError($"物体 {obj.name} 不是从对象池生成的，没有 PoolItem 组件，直接销毁！");
                Destroy(obj);
                return;
            }

            // 调用 PoolItem.OnDespawn() 通知对象即将回收。
            item.OnDespawn();

            // 停用对象并加入复用队列。
            obj.SetActive(false);
            poolDict[item.originalPrefab].Enqueue(obj);
        }
    }

    // 通过 PoolItem 记录池化对象所属的预制体。
    public class PoolItem : MonoBehaviour
    {
        [HideInInspector] public GameObject originalPrefab;

        // 提供 ObjectPoolManager.Spawn() 调用的出池回调。
        public void OnSpawn()
        {
        }

        // 提供 ObjectPoolManager.Return() 调用的回收回调。
        public void OnDespawn()
        {
        }
    }
}