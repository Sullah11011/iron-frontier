using System.Collections.Generic;
using UnityEngine;
/// <summary>Static prefab pool for bullets, grenades and explosions. Use ObjectPooler.Get(prefab,...) and PooledObject.Release().</summary>
public static class ObjectPooler
{
    static readonly Dictionary<GameObject, Queue<GameObject>> pools = new Dictionary<GameObject, Queue<GameObject>>();
    static Transform root;
    public static GameObject Get(GameObject prefab, Vector3 pos, Quaternion rot)
    {
        if (prefab == null) return null;
        if (root == null) root = new GameObject("_Pool").transform;
        if (!pools.TryGetValue(prefab, out var q)) pools[prefab] = q = new Queue<GameObject>();
        GameObject go = null;
        while (q.Count > 0 && go == null) go = q.Dequeue();
        if (go == null)
        {
            go = Object.Instantiate(prefab, root);
            var po = go.GetComponent<PooledObject>() ?? go.AddComponent<PooledObject>();
            po.prefab = prefab;
        }
        go.transform.SetPositionAndRotation(pos, rot);
        go.SetActive(true);
        return go;
    }
    public static void Return(GameObject go, GameObject prefab)
    {
        if (go == null) return;
        go.SetActive(false);
        if (prefab != null && pools.TryGetValue(prefab, out var q)) q.Enqueue(go);
    }
    public static void Clear() { pools.Clear(); root = null; }
}
