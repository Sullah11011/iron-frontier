using UnityEngine;
/// <summary>Instantly kills anything with Health that falls into it (pits).</summary>
public class KillZone : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D o) { var h = o.GetComponentInParent<Health>(); if (h != null) { h.invulnerable = false; h.TakeDamage(99999); } }
}
