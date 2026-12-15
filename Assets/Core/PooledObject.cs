using UnityEngine;
public class PooledObject : MonoBehaviour
{
    [HideInInspector] public GameObject prefab;
    public void Release() => ObjectPooler.Return(gameObject, prefab);
}
