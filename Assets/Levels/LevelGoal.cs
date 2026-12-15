using UnityEngine;
/// <summary>Level completion trigger. Optionally locked until all required enemies are dead.</summary>
public class LevelGoal : MonoBehaviour
{
    public Health[] required;
    void OnTriggerEnter2D(Collider2D o)
    {
        if (o.GetComponentInParent<PlayerController>() == null) return;
        foreach (var h in required) if (h != null && !h.IsDead) return;
        GameManager.Instance.LevelComplete();
    }
}
