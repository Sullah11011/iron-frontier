using UnityEngine;
/// <summary>Health / ammo / grenade pickup. Bobs gently; collected on touch by the player.</summary>
public class Pickup : MonoBehaviour
{
    public enum Kind { Health, Ammo, Grenade } public Kind kind; public int amount = 30; Vector3 start;
    void Start() { start = transform.position; }
    void Update() { transform.position = start + Vector3.up * Mathf.Sin(Time.time * 3f) * 0.1f; }
    void OnTriggerEnter2D(Collider2D o)
    {
        var p = o.GetComponentInParent<PlayerController>(); if (p == null) return;
        switch (kind)
        {
            case Kind.Health: p.GetComponent<Health>().Heal(amount); break;
            case Kind.Ammo: p.GetComponent<PlayerCombat>().AddAmmo(amount); break;
            case Kind.Grenade: p.GetComponent<PlayerCombat>().AddGrenades(amount); break;
        }
        AudioManager.Play("pickup"); GameManager.Instance?.AddScore(50); Destroy(gameObject);
    }
}
