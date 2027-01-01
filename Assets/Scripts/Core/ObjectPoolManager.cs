using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroS25.Core
{
    [Serializable]
    public sealed class PoolEntry
    {
        public PooledVfxType Type;
        public GameObject Prefab;
        public int InitialCapacity = 32;
        public int MaxCapacity = 128;
    }

    /// <summary>
    /// Zero-GC object pool for projectiles, tracers, muzzle flashes, shell casings, sparks, and decals.
    /// Pre-warms all queues during Awake so gameplay Update/FixedUpdate never allocates.
    /// </summary>
    public sealed class ObjectPoolManager : MonoBehaviour
    {
        public static ObjectPoolManager Instance { get; private set; }

        [SerializeField] private PoolEntry[] entries;

        private readonly Dictionary<PooledVfxType, Queue<GameObject>> _available = new(8);
        private readonly Dictionary<PooledVfxType, PoolEntry> _config = new(8);
        private readonly Dictionary<int, PooledVfxType> _instanceToType = new(256);
        private readonly Dictionary<int, IPoolable> _poolableCache = new(256);
        private readonly List<ActiveTimedItem> _timedReturns = new(128);
        private readonly Dictionary<PooledVfxType, int> _createdCounts = new(8);

        private struct ActiveTimedItem
        {
            public GameObject Instance;
            public float ReturnAtTime;
        }

        private Transform _root;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _root = transform;
            WarmAllPools();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void WarmAllPools()
        {
            if (entries == null)
            {
                return;
            }

            for (int i = 0; i < entries.Length; i++)
            {
                PoolEntry entry = entries[i];
                if (entry == null || entry.Prefab == null)
                {
                    continue;
                }

                _config[entry.Type] = entry;
                var queue = new Queue<GameObject>(entry.InitialCapacity);
                _available[entry.Type] = queue;

                for (int j = 0; j < entry.InitialCapacity; j++)
                {
                    GameObject instance = CreateNewInstance(entry);
                    queue.Enqueue(instance);
                }
            }
        }

        private GameObject CreateNewInstance(PoolEntry entry)
        {
            GameObject instance = Instantiate(entry.Prefab, _root);
            instance.SetActive(false);

            _createdCounts.TryGetValue(entry.Type, out int created);
            _createdCounts[entry.Type] = created + 1;

            int id = instance.GetInstanceID();
            _instanceToType[id] = entry.Type;

            IPoolable poolable = instance.GetComponent<IPoolable>();
            if (poolable != null)
            {
                _poolableCache[id] = poolable;
            }

            return instance;
        }

        public GameObject Spawn(PooledVfxType type, Vector3 position, Quaternion rotation, float autoReturnSeconds = 0f)
        {
            if (!_available.TryGetValue(type, out Queue<GameObject> queue))
            {
                return null;
            }

            GameObject instance;
            if (queue.Count > 0)
            {
                instance = queue.Dequeue();
            }
            else if (_config.TryGetValue(type, out PoolEntry entry) && entry.Prefab != null &&
                     CanGrow(entry))
            {
                instance = CreateNewInstance(entry);
            }
            else
            {
                // Pool is at MaxCapacity: silently skip the VFX instead of allocating without bound.
                return null;
            }

            Transform t = instance.transform;
            t.SetPositionAndRotation(position, rotation);
            instance.SetActive(true);

            int id = instance.GetInstanceID();
            if (_poolableCache.TryGetValue(id, out IPoolable poolable))
            {
                poolable.OnSpawnFromPool();
            }

            if (autoReturnSeconds > 0f)
            {
                _timedReturns.Add(new ActiveTimedItem
                {
                    Instance = instance,
                    ReturnAtTime = Time.time + autoReturnSeconds
                });
            }

            return instance;
        }

        /// <summary>True while this channel has not reached its MaxCapacity.</summary>
        private bool CanGrow(PoolEntry entry)
        {
            int cap = entry.MaxCapacity > 0 ? entry.MaxCapacity : int.MaxValue;
            _createdCounts.TryGetValue(entry.Type, out int created);
            return created < cap;
        }

        public void Return(GameObject instance)
        {
            if (instance == null)
            {
                return;
            }

            int id = instance.GetInstanceID();
            if (!_instanceToType.TryGetValue(id, out PooledVfxType type))
            {
                return;
            }

            if (!instance.activeSelf)
            {
                return;
            }

            if (_poolableCache.TryGetValue(id, out IPoolable poolable))
            {
                poolable.OnReturnToPool();
            }

            instance.SetActive(false);
            instance.transform.SetParent(_root, false);

            if (_available.TryGetValue(type, out Queue<GameObject> queue))
            {
                queue.Enqueue(instance);
            }
        }

        private void Update()
        {
            float now = Time.time;
            for (int i = _timedReturns.Count - 1; i >= 0; i--)
            {
                ActiveTimedItem item = _timedReturns[i];
                if (item.Instance == null || !item.Instance.activeSelf)
                {
                    int last = _timedReturns.Count - 1;
                    _timedReturns[i] = _timedReturns[last];
                    _timedReturns.RemoveAt(last);
                    continue;
                }

                if (now >= item.ReturnAtTime)
                {
                    GameObject go = item.Instance;
                    int last = _timedReturns.Count - 1;
                    _timedReturns[i] = _timedReturns[last];
                    _timedReturns.RemoveAt(last);
                    Return(go);
                }
            }
        }
    }
}
