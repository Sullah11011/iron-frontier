using System.Collections;
using UnityEngine;
/// <summary>
/// Configurable enemy: Patrol -> detect -> chase/hold -> aim -> shoot (bursts), optional grenades, crouch-cover when hurt.
/// Different enemy types are just different values on this one component (see prefabs built by MilestoneBuilder).
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Health))]
public class EnemyAI : MonoBehaviour
{
    public enum State { Patrol, Chase, Attack, Dead }
    public SpriteRenderer body, gunSprite; public SpriteFrameAnimator anim; public Transform gunPivot, muzzle;
    public GameObject bulletPrefab, grenadePrefab;
    public float patrolRadius = 4, patrolSpeed = 1.5f, chaseSpeed = 2.8f, detectRange = 11, attackRange = 8, loseRange = 16;
    public float fireInterval = 1.2f, bulletDamage = 8, bulletSpeed = 12, burstCount = 1, burstDelay = 0.12f, accuracy = 4f;
    public float grenadeInterval = 0; public bool holdPosition;
    Rigidbody2D rb; Health hp; State state = State.Patrol; Transform player; float startX, dir = 1, nextShot, nextGrenade; bool shooting; Color baseColor = Color.white;
    void Awake() { rb = GetComponent<Rigidbody2D>(); hp = GetComponent<Health>(); hp.team = Team.Enemy; hp.Died += OnDied; hp.Damaged += _ => StartCoroutine(HitFlash()); }
    void Start() { if (body != null) baseColor = body.color; startX = transform.position.x; nextShot = Time.time + Random.Range(0.5f, 1.5f); nextGrenade = Time.time + 3; }
    IEnumerator HitFlash() { if (body == null) yield break; body.color = Color.red; yield return new WaitForSeconds(0.06f); if (!hp.IsDead) body.color = baseColor; }
    void OnDied()
    {
        state = State.Dead; AudioManager.Play("death");
        rb.SetVel(Vector2.zero); foreach (var c in GetComponents<Collider2D>()) c.enabled = false; rb.simulated = false;
        if (gunPivot != null) gunPivot.gameObject.SetActive(false);
        anim.Play("death"); Destroy(gameObject, 3f);
    }
    void Update()
    {
        if (state == State.Dead) return;
        if (player == null) { var gm = GameManager.Instance; if (gm != null && gm.Player != null) player = gm.Player.transform; else return; }
        var ph = player.GetComponent<Health>(); bool playerDead = ph != null && ph.IsDead;
        Vector2 to = (Vector2)player.position + Vector2.up * 1f - (Vector2)gunPivot.position; float dist = Mathf.Abs(player.position.x - transform.position.x);
        if (playerDead) state = State.Patrol;
        else if (dist < attackRange && Mathf.Abs(to.y) < 5) state = State.Attack;
        else if (dist < detectRange) state = holdPosition ? State.Attack : State.Chase;
        else if (dist > loseRange) state = State.Patrol;
        float vx = 0;
        switch (state)
        {
            case State.Patrol:
                if (transform.position.x > startX + patrolRadius) dir = -1; else if (transform.position.x < startX - patrolRadius) dir = 1;
                vx = dir * patrolSpeed; Face(dir); break;
            case State.Chase: dir = Mathf.Sign(player.position.x - transform.position.x); vx = dir * chaseSpeed; Face(dir); break;
            case State.Attack:
                Face(Mathf.Sign(to.x)); Aim(to);
                if (!shooting && Time.time >= nextShot) StartCoroutine(Burst(to.normalized));
                if (grenadeInterval > 0 && Time.time >= nextGrenade) { nextGrenade = Time.time + grenadeInterval; Lob(); }
                break;
        }
        rb.SetVel(new Vector2(vx, rb.Vel().y));
        anim.Play(Mathf.Abs(vx) > 0.1f ? "run" : "idle");
    }
    void Face(float d) { if (d == 0) return; body.flipX = d < 0; if (state != State.Attack) { gunPivot.right = new Vector2(d, 0); gunSprite.flipY = d < 0; } }
    void Aim(Vector2 to) { gunPivot.right = to; gunSprite.flipY = to.x < 0; }
    IEnumerator Burst(Vector2 dirToPlayer)
    {
        shooting = true;
        for (int i = 0; i < burstCount && state == State.Attack; i++)
        {
            Vector2 d = ((Vector2)player.position + Vector2.up * 1f - (Vector2)muzzle.position).normalized;
            float a = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + Random.Range(-accuracy, accuracy);
            d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
            var b = ObjectPooler.Get(bulletPrefab, muzzle.position, Quaternion.identity);
            if (b != null) b.GetComponent<Projectile>().Init(Team.Enemy, bulletDamage, d, bulletSpeed, attackRange + 8);
            AudioManager.Play("shoot_enemy"); yield return new WaitForSeconds(burstDelay);
        }
        nextShot = Time.time + fireInterval * Random.Range(0.8f, 1.2f); shooting = false;
    }
    void Lob()
    {
        var g = ObjectPooler.Get(grenadePrefab, muzzle.position, Quaternion.identity); if (g == null) return;
        float dx = player.position.x - transform.position.x; g.GetComponent<Grenade>().Throw(Team.Enemy, new Vector2(Mathf.Clamp(dx * 0.9f, -9, 9), 7f));
    }
}
