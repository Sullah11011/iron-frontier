using System.Collections;
using UnityEngine;
/// <summary>Player-specific health reactions: hit flash, brief invulnerability, death and life loss.</summary>
[RequireComponent(typeof(Health))]
public class PlayerHealth : MonoBehaviour
{
    public SpriteRenderer body; Health h;
    void Awake() { h = GetComponent<Health>(); h.team = Team.Player; h.Damaged += OnDamaged; h.Died += OnDied; StartCoroutine(Invuln(1.5f)); }
    void OnDamaged(float a) { if (a > 0) { AudioManager.Play("hurt"); StartCoroutine(Invuln(0.8f)); } GameManager.Instance?.NotifyChanged(); }
    void OnDied() { AudioManager.Play("death"); GameManager.Instance?.PlayerDied(); }
    IEnumerator Invuln(float t)
    {
        h.invulnerable = true; float e = 0;
        while (e < t) { e += 0.08f; if (body != null) body.enabled = !body.enabled; yield return new WaitForSeconds(0.08f); }
        if (body != null) body.enabled = true; if (!h.IsDead) h.invulnerable = false;
    }
}
