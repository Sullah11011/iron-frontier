using UnityEngine;
/// <summary>Pooled explosion visual + radial damage. Explosion.Spawn(prefab,pos,radius,damage,team).</summary>
[RequireComponent(typeof(SpriteFrameAnimator))]
public class Explosion : MonoBehaviour
{
    public static void Spawn(GameObject prefab, Vector2 pos, float radius, float damage, Team owner)
    {
        var go = ObjectPooler.Get(prefab, pos, Quaternion.identity); if (go == null) return;
        go.transform.localScale = Vector3.one * Mathf.Max(0.6f, radius / 2f);
        go.GetComponent<SpriteFrameAnimator>().Play("boom", true);
        AudioManager.Play("explosion");
        var cam = FindObjectOfType<CameraController>(); if (cam != null) cam.Shake(radius * 0.12f, 0.3f);
        if (damage <= 0) return;
        foreach (var c in Physics2D.OverlapCircleAll(pos, radius))
        {
            if (c.isTrigger) continue;
            var h = c.GetComponentInParent<Health>(); if (h == null || h.IsDead) continue;
            if (owner == Team.Player && c.GetComponentInParent<PlayerController>() != null) continue;   // no self-damage from own grenades
            float falloff = 1f - Mathf.Clamp01(Vector2.Distance(pos, c.ClosestPoint(pos)) / radius) * 0.5f;
            h.TakeDamage(damage * falloff);
        }
    }
    void OnEnable() { GetComponent<SpriteFrameAnimator>().onFinished = () => GetComponent<PooledObject>().Release(); }
}
