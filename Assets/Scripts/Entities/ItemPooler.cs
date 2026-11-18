/*using System;
using System.Collections.Generic;
using UnityEngine;

public class ItemPooler : MonoBehaviour
{
    public static ItemPooler Instance { get; private set; }

    [Serializable]
    public class PoolDef
    {
        public string id;
        public GameObject prefab;
        public int initialSize = 20;
    }

    [Header("Pools")]
    [SerializeField] private PoolDef[] pools;
    [SerializeField] private Transform container;

    private readonly Dictionary<string, Queue<GameObject>> _pool = new();
    private readonly Dictionary<string, GameObject> _prefabs = new();

    private readonly Dictionary<string, List<GameObject>> _activeById = new();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (!container) container = this.transform;

        BuildPools();
    }

    private void BuildPools()
    {
        _pool.Clear();
        _prefabs.Clear();
        _activeById.Clear();

        foreach (var p in pools)
        {
            if (p == null || string.IsNullOrWhiteSpace(p.id) || p.prefab == null) continue;

            _prefabs[p.id] = p.prefab;

            if (!_pool.ContainsKey(p.id))
                _pool[p.id] = new Queue<GameObject>(p.initialSize);

            if (!_activeById.ContainsKey(p.id))
                _activeById[p.id] = new List<GameObject>(Mathf.Max(16, p.initialSize));

            for (int i = 0; i < Mathf.Max(0, p.initialSize); i++)
            {
                var go = CreateInstance(p.id);
                Return(p.id, go);
            }
        }
    }

    private GameObject CreateInstance(string id)
    {
        var prefab = _prefabs[id];
        var go = Instantiate(prefab, container);
        go.name = $"{prefab.name} (Pooled:{id})";
        go.SetActive(false);

        // item davranışı için zorunlu component
        var item = go.GetComponent<PooledItem>();
        if (!item) item = go.AddComponent<PooledItem>();
        item.Bind(this, id);

        // Audience projectiles havada ilerlediği için pickup sunum efektlerine dahil edilmez.
        // Coin, booster, ability ve gem prefabları tek noktadan parıltı + blob shadow kazanır.
        if (!id.StartsWith("aud_", StringComparison.OrdinalIgnoreCase))
            PickupPresentationFX.Ensure(go, id);

        return go;
    }

    private List<GameObject> GetActiveList(string id)
    {
        if (!_activeById.TryGetValue(id, out var list))
        {
            list = new List<GameObject>(64);
            _activeById[id] = list;
        }
        return list;
    }

    public GameObject Spawn(string id, Vector3 pos, Quaternion rot)
    {
        if (!_prefabs.ContainsKey(id))
        {
            Debug.LogError($"[ItemPooler] Unknown pool id: {id}");
            return null;
        }

        if (!_pool.TryGetValue(id, out var q))
            _pool[id] = q = new Queue<GameObject>();

        GameObject go = (q.Count > 0) ? q.Dequeue() : CreateInstance(id);

        go.transform.SetPositionAndRotation(pos, rot);
        go.SetActive(true);

        // ✅ aktif listesine ekle (duplicate güvenliği)
        var activeList = GetActiveList(id);
        if (!activeList.Contains(go))
            activeList.Add(go);

        var item = go.GetComponent<PooledItem>();
        item?.OnSpawned();

        return go;
    }

    public void Return(string id, GameObject go)
    {
        if (go == null) return;

        // ✅ aktif listesinden çıkar
        if (!string.IsNullOrEmpty(id) && _activeById.TryGetValue(id, out var activeList))
        {
            // Remove() O(n) ama coin sayıları küçük/orta; yeterli.
            activeList.Remove(go);
        }

        go.SetActive(false);
        go.transform.SetParent(container, true);

        if (!_pool.TryGetValue(id, out var q))
            _pool[id] = q = new Queue<GameObject>();

        q.Enqueue(go);
    }

    // ✅ NEW: id havuzundaki aktif objeleri filtreyle topluca despawn et
    public int DespawnActiveWhere(string id, Predicate<GameObject> predicate)
    {
        if (string.IsNullOrEmpty(id)) return 0;
        if (!_activeById.TryGetValue(id, out var list) || list.Count == 0) return 0;

        int despawned = 0;

        // sondan dön: RemoveAt güvenli
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var go = list[i];

            if (!go)
            {
                list.RemoveAt(i);
                continue;
            }

            if (!go.activeInHierarchy)
            {
                list.RemoveAt(i);
                continue;
            }

            if (predicate != null && !predicate(go))
                continue;

            // Return zaten listeden çıkarıyor, ama biz burada RemoveAt yapmıyoruz.
            Return(id, go);
            despawned++;
        }

        return despawned;
    }

    // (opsiyonel) debug için
    public int GetActiveCount(string id)
    {
        return _activeById.TryGetValue(id, out var list) ? list.Count : 0;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}*/


using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ItemPooler : MonoBehaviour
{
    public static ItemPooler Instance { get; private set; }

    [Serializable]
    public class PoolDef
    {
        public string id;
        public GameObject prefab;
        public int initialSize = 20;
    }

    [Header("Pools")]
    [SerializeField] private PoolDef[] pools;
    [SerializeField] private Transform container;

    [Header("Shot Cleanup")]
    [SerializeField, Min(0f)]
    private float shotCleanupDuration = 0.4f;

    private readonly Dictionary<string, Queue<GameObject>> _pool = new();
    private readonly Dictionary<string, GameObject> _prefabs = new();

    private readonly Dictionary<string, List<GameObject>> _activeById = new();

    // Her itemin orijinal scale değeri.
    private readonly Dictionary<GameObject, Vector3> _originalScales = new();

    private bool _shotCleanupStarted;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }

        if (!container)
            container = transform;

        BuildPools();
    }

    private void BuildPools()
    {
        _pool.Clear();
        _prefabs.Clear();
        _activeById.Clear();
        _originalScales.Clear();

        _shotCleanupStarted = false;

        foreach (var p in pools)
        {
            if (p == null ||
                string.IsNullOrWhiteSpace(p.id) ||
                p.prefab == null)
                continue;

            _prefabs[p.id] = p.prefab;

            if (!_pool.ContainsKey(p.id))
                _pool[p.id] = new Queue<GameObject>(p.initialSize);

            if (!_activeById.ContainsKey(p.id))
                _activeById[p.id] =
                    new List<GameObject>(Mathf.Max(16, p.initialSize));

            for (int i = 0; i < Mathf.Max(0, p.initialSize); i++)
            {
                var go = CreateInstance(p.id);
                Return(p.id, go);
            }
        }
    }

    private GameObject CreateInstance(string id)
    {
        var prefab = _prefabs[id];

        var go = Instantiate(prefab, container);
        go.name = $"{prefab.name} (Pooled:{id})";
        go.SetActive(false);

        var item = go.GetComponent<PooledItem>();

        if (!item)
            item = go.AddComponent<PooledItem>();

        item.Bind(this, id);

        // Audience projectile'lar pickup FX kullanmaz.
        if (!id.StartsWith("aud_", StringComparison.OrdinalIgnoreCase))
            PickupPresentationFX.Ensure(go, id);

        // Oluşturulan itemin gerçek başlangıç scale'i.
        _originalScales[go] = go.transform.localScale;

        return go;
    }

    private List<GameObject> GetActiveList(string id)
    {
        if (!_activeById.TryGetValue(id, out var list))
        {
            list = new List<GameObject>(64);
            _activeById[id] = list;
        }

        return list;
    }

    public GameObject Spawn(string id, Vector3 pos, Quaternion rot)
    {
        // Şut sekansına girildiyse yeni item üretme.
        if (_shotCleanupStarted)
            return null;

        if (!_prefabs.ContainsKey(id))
        {
            Debug.LogError($"[ItemPooler] Unknown pool id: {id}");
            return null;
        }

        if (!_pool.TryGetValue(id, out var q))
            _pool[id] = q = new Queue<GameObject>();

        GameObject go = q.Count > 0
            ? q.Dequeue()
            : CreateInstance(id);

        // Önceki ScaleDown işleminden etkilenmemesi için.
        if (_originalScales.TryGetValue(go, out var originalScale))
            go.transform.localScale = originalScale;

        go.transform.SetPositionAndRotation(pos, rot);
        go.SetActive(true);

        var activeList = GetActiveList(id);

        if (!activeList.Contains(go))
            activeList.Add(go);

        var item = go.GetComponent<PooledItem>();
        item?.OnSpawned();

        return go;
    }

    public void Return(string id, GameObject go)
    {
        if (go == null)
            return;

        if (!string.IsNullOrEmpty(id) &&
            _activeById.TryGetValue(id, out var activeList))
        {
            activeList.Remove(go);
        }

        go.SetActive(false);
        go.transform.SetParent(container, true);

        // Pool'a döndüğünde orijinal scale'ine geri getir.
        if (_originalScales.TryGetValue(go, out var originalScale))
            go.transform.localScale = originalScale;

        if (!_pool.TryGetValue(id, out var q))
            _pool[id] = q = new Queue<GameObject>();

        q.Enqueue(go);
    }

    public int DespawnActiveWhere(
        string id,
        Predicate<GameObject> predicate)
    {
        if (string.IsNullOrEmpty(id))
            return 0;

        if (!_activeById.TryGetValue(id, out var list) ||
            list.Count == 0)
            return 0;

        int despawned = 0;

        for (int i = list.Count - 1; i >= 0; i--)
        {
            var go = list[i];

            if (!go)
            {
                list.RemoveAt(i);
                continue;
            }

            if (!go.activeInHierarchy)
            {
                list.RemoveAt(i);
                continue;
            }

            if (predicate != null && !predicate(go))
                continue;

            Return(id, go);
            despawned++;
        }

        return despawned;
    }

    // =====================================================
    // SHOT CLEANUP
    // =====================================================

    public void ClearForShot()
    {
        // Aynı şut sekansında ikinci kez çalışmasın.
        if (_shotCleanupStarted)
            return;

        // Spawn kapısını hemen kapat.
        _shotCleanupStarted = true;

        StartCoroutine(ClearForShotRoutine());
    }

    private IEnumerator ClearForShotRoutine()
    {
        // Sadece o anda aktif olan itemleri yakala.
        var items = new List<PooledItem>();
        var startScales = new List<Vector3>();

        foreach (var pair in _activeById)
        {
            var list = pair.Value;

            for (int i = 0; i < list.Count; i++)
            {
                var go = list[i];

                if (go == null || !go.activeInHierarchy)
                    continue;

                var pooledItem = go.GetComponent<PooledItem>();

                if (pooledItem == null)
                    continue;

                items.Add(pooledItem);
                startScales.Add(go.transform.localScale);
            }
        }

        float elapsed = 0f;

        while (elapsed < shotCleanupDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / shotCleanupDuration
            );

            // Daha yumuşak bir küçülme.
            float eased = Mathf.SmoothStep(0f, 1f, t);

            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];

                // Bu sırada item zaten toplandıysa dokunma.
                if (item == null || !item.gameObject.activeInHierarchy)
                    continue;

                item.transform.localScale = Vector3.LerpUnclamped(
                    startScales[i],
                    Vector3.zero,
                    eased
                );
            }

            yield return null;
        }

        // Animasyon bitti, itemleri pool'a iade et.
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];

            if (item == null || !item.gameObject.activeInHierarchy)
                continue;

            item.Despawn();
        }
    }

    public int GetActiveCount(string id)
    {
        return _activeById.TryGetValue(id, out var list)
            ? list.Count
            : 0;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
