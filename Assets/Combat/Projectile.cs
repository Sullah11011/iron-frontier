using UnityEngine;
/// <summary>Pooled bullet. Moves at constant velocity, damages opposing Health, dies on ground or range.</summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Projectile : MonoBehaviour
{
    public Sprite playerSprite, enemySprite;
    Rigidbody2D rb; float damage, range, travelled; Team owner; SpriteRenderer sr;
    void Awake() { rb = GetComponent<Rigidbody2D>(); sr = GetComponent<SpriteRenderer>(); }
    public void Init(Team owner, float damage, Vector2 dir, float speed, float range)
    {
        this.owner = owner; this.damage = damage; this.range = range; travelled = 0;
        transform.right = dir; rb.SetVel(dir.normalized * speed);
        if (sr != null) sr.sprite = owner == Team.Player ? playerSprite : enemySprite;
    }
    void Update()
    {
        travelled += rb.Vel().magnitude * Time.deltaTime;
        if (travelled > range) GetComponent<PooledObject>().Release();
    }
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.isTrigger) return;
        var h = other.GetComponentInParent<Health>();
        if (h != null)
        {
            if (h.team == owner || h.IsDead) return;
            h.TakeDamage(damage);
            GetComponent<PooledObject>().Release(); return;
        }
        if (other.GetComponent<Ground>() != null) GetComponent<PooledObject>().Release();
    }
}
