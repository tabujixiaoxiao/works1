using System.Collections.Generic;
using UnityEngine;

namespace ArenaDemo
{
    public class ObjectPoolManager : MonoBehaviour
    {
        // 全局单例，方便任何地方调用
        public static ObjectPoolManager Instance { get; private set; }

        // 字典：Key是预制体，Value是对应的队列
        private Dictionary<GameObject, Queue<GameObject>> poolDict = new Dictionary<GameObject, Queue<GameObject>>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            // 切换场景时不销毁（根据你的需求，如果你只有一个场景可以不写）
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// 从池子里获取对象（泛型版，直接返回组件，免去外部 GetComponent）
        /// </summary>
        public T Spawn<T>(GameObject prefab, Vector3 position, Quaternion rotation) where T : Component
        {
            if (prefab == null) return null;

            if (!poolDict.ContainsKey(prefab))
            {
                poolDict.Add(prefab, new Queue<GameObject>());
            }

            GameObject objToSpawn;

            // 清除切换场景时已销毁的池内对象。
            while (poolDict[prefab].Count > 0 && poolDict[prefab].Peek() == null)
                poolDict[prefab].Dequeue();

            if (poolDict[prefab].Count > 0)
            {
                // 池子有存货，拿出来激活
                objToSpawn = poolDict[prefab].Dequeue();
                objToSpawn.transform.position = position;
                objToSpawn.transform.rotation = rotation;
                objToSpawn.SetActive(true);
            }
            else
            {
                // 池子没存货，实例化一个新的，并打上“身份证”
                objToSpawn = Instantiate(prefab, position, rotation);
                var poolItem = objToSpawn.AddComponent<PoolItem>();
                poolItem.originalPrefab = prefab;
            }

            // 通知物体被取出来了
            var item = objToSpawn.GetComponent<PoolItem>();
            if (item != null) item.OnSpawn();

            return objToSpawn.GetComponent<T>();
        }

        /// <summary>
        /// 将对象回收进池子
        /// </summary>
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

            // 通知物体被回收了（重置状态，比如清空速度等）
            item.OnDespawn();

            // 隐藏并放回队列
            obj.SetActive(false);
            poolDict[item.originalPrefab].Enqueue(obj);
        }
    }

    /// <summary>
    /// 所有需要池化的物体身上会自动挂载这个辅助组件
    /// </summary>
    public class PoolItem : MonoBehaviour
    {
        [HideInInspector] public GameObject originalPrefab;

        // 这个物体被从池子拿出来时调用
        public void OnSpawn()
        {
            // 留给具体的子类重写或者使用事件，基础版留空即可
        }

        // 这个物体被回收进池子时调用
        public void OnDespawn()
        {
            // 留给具体的子类重写或者使用事件，基础版留空即可
        }
    }
}