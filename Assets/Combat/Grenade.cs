using UnityEngine;
/// <summary>Thrown grenade: physics arc, fuse, then area damage. Used by player and Grenadier enemies.</summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Grenade : MonoBehaviour
{
    public GameObject explosionPrefab; public float fuse = 1.6f, radius = 2.6f, damage = 70;
    Rigidbody2D rb; Team owner; float t;
    void Awake() { rb = GetComponent<Rigidbody2D>(); }
    public void Throw(Team owner, Vector2 velocity) { this.owner = owner; t = 0; rb.SetVel(velocity); rb.angularVelocity = 360f; }
    void Update()
    {
        t += Time.deltaTime;
        if (t >= fuse) { Explosion.Spawn(explosionPrefab, transform.position, radius, damage, owner); GetComponent<PooledObject>().Release(); }
    }
}
