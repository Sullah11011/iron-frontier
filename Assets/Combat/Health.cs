using System;
using UnityEngine;
public enum Team { Player, Enemy, Neutral }
/// <summary>Generic health used by player, enemies, crates, barrels and vehicles.</summary>
public class Health : MonoBehaviour
{
    public Team team = Team.Enemy; public float maxHealth = 30; public int scoreValue = 100; public bool invulnerable;
    public float Current { get; private set; } public bool IsDead { get; private set; }
    public event Action<float> Damaged; public event Action Died;
    void Awake() { Current = maxHealth; }
    public void Heal(float a) { if (IsDead) return; Current = Mathf.Min(maxHealth, Current + a); Damaged?.Invoke(0); }
    public void TakeDamage(float amount)
    {
        if (IsDead || invulnerable || amount <= 0) return;
        Current -= amount; Damaged?.Invoke(amount);
        if (Current <= 0)
        {
            Current = 0; IsDead = true;
            if (team != Team.Player && GameManager.Instance != null) GameManager.Instance.AddScore(scoreValue);
            Died?.Invoke();
        }
    }
}
