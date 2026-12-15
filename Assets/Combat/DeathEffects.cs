using UnityEngine;
/// <summary>Attach to destructibles (crates, barrels, trucks): optional explosion and item drop on death.</summary>
[RequireComponent(typeof(Health))]
public class DeathEffects : MonoBehaviour
{
    public GameObject explosionPrefab, dropPrefab; public float explodeRadius = 0, explodeDamage = 0;
    void Start() { GetComponent<Health>().Died += OnDied; }
    void OnDied()
    {
        if (explodeRadius > 0) Explosion.Spawn(explosionPrefab, transform.position, explodeRadius, explodeDamage, Team.Neutral);
        else if (explosionPrefab != null) Explosion.Spawn(explosionPrefab, transform.position, 1.2f, 0, Team.Neutral);
        if (dropPrefab != null) Instantiate(dropPrefab, transform.position + Vector3.up * 0.5f, Quaternion.identity);
        Destroy(gameObject);
    }
}
