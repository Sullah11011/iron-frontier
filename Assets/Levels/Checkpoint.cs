using UnityEngine;
/// <summary>Touch to set respawn point.</summary>
public class Checkpoint : MonoBehaviour
{
    public SpriteRenderer flag; bool used;
    void OnTriggerEnter2D(Collider2D o)
    {
        if (used || o.GetComponentInParent<PlayerController>() == null) return;
        used = true; GameManager.Instance.CheckpointPos = transform.position + Vector3.up * 0.3f; if (flag != null) flag.color = new Color(0.5f, 1f, 0.5f); AudioManager.Play("pickup");
    }
}
