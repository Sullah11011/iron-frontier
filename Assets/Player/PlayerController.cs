using UnityEngine;
/// <summary>Movement, jump, crouch, mouse aim (any direction), animation state. Shooting is in PlayerCombat.</summary>
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(Health))]
public class PlayerController : MonoBehaviour
{
    public float walkSpeed = 5f, runSpeed = 8f, jumpVelocity = 14f;
    public SpriteRenderer body; public SpriteFrameAnimator anim; public Transform gunPivot;
    public Vector2 standSize = new Vector2(0.8f, 1.8f), crouchSize = new Vector2(0.8f, 1.1f);
    Rigidbody2D rb; BoxCollider2D col; Health health; PlayerCombat combat;
    bool grounded, crouching; float coyote; Vector3 gunStandPos;
    public bool Grounded => grounded;
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>(); col = GetComponent<BoxCollider2D>(); health = GetComponent<Health>(); combat = GetComponent<PlayerCombat>();
        if (gunPivot != null) gunStandPos = gunPivot.localPosition;
    }
    void Update()
    {
        if (Time.timeScale == 0) return;
        if (health.IsDead) { rb.SetVel(new Vector2(0, rb.Vel().y)); anim.Play("death"); return; }
        GroundCheck();
        float x = (ControlsConfig.Held(GameAction.Right) ? 1 : 0) - (ControlsConfig.Held(GameAction.Left) ? 1 : 0);
        crouching = grounded && ControlsConfig.Held(GameAction.Crouch);
        float speed = crouching ? 0f : (ControlsConfig.Held(GameAction.Run) ? runSpeed : walkSpeed);
        rb.SetVel(new Vector2(x * speed, rb.Vel().y));
        if (ControlsConfig.Down(GameAction.Jump) && coyote > 0 && !crouching) { rb.SetVel(new Vector2(rb.Vel().x, jumpVelocity)); coyote = 0; AudioManager.Play("jump"); }
        // Crouch collider
        var size = crouching ? crouchSize : standSize; col.size = size; col.offset = new Vector2(0, size.y / 2f);
        if (gunPivot != null) gunPivot.localPosition = gunStandPos + (crouching ? Vector3.down * 0.5f : Vector3.zero);
        // Aim with mouse
        var cam = Camera.main; Vector2 aim = Vector2.right;
        if (cam != null) { Vector3 m = cam.ScreenToWorldPoint(GameInput.MousePosition); aim = (Vector2)(m - gunPivot.position); }
        if (aim.sqrMagnitude < 0.01f) aim = Vector2.right * (body.flipX ? -1 : 1);
        aim.Normalize(); combat.SetAim(aim);
        gunPivot.right = aim; var gsr = combat.gunSprite; if (gsr != null) gsr.flipY = aim.x < 0;
        body.flipX = aim.x < 0;
        // Animation
        if (!grounded) anim.Play("jump");
        else if (crouching) anim.Play("crouch");
        else if (Mathf.Abs(x) > 0.1f) anim.Play("run");
        else anim.Play("idle");
    }
    void GroundCheck()
    {
        grounded = false;
        // Any solid, non-trigger collider counts as ground (own collider and other characters excluded),
        // so jumping works even if a Ground marker component is missing in an old scene.
        foreach (var c in Physics2D.OverlapBoxAll((Vector2)transform.position + Vector2.down * 0.05f, new Vector2(standSize.x * 0.9f, 0.12f), 0))
        {
            if (c.isTrigger || c.gameObject == gameObject) continue;
            bool isGround = c.GetComponent<Ground>() != null || c.GetComponent<Health>() == null;
            if (isGround && rb.Vel().y <= 0.1f) { grounded = true; break; }
        }
        coyote = grounded ? 0.1f : coyote - Time.deltaTime;
    }
}
