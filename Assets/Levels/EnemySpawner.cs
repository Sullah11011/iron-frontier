using UnityEngine;
/// <summary>Spawns enemies when the player gets near (ambush trigger). Keeps a cap of live enemies.</summary>
public class EnemySpawner : MonoBehaviour
{
    public GameObject enemyPrefab; public int count = 3; public float interval = 2f, triggerDistance = 14f; int spawned; float t; bool active;
    void Update()
    {
        var gm = GameManager.Instance; if (gm == null || gm.Player == null) return;
        if (!active && Mathf.Abs(gm.Player.transform.position.x - transform.position.x) < triggerDistance) active = true;
        if (!active || spawned >= count) return;
        t -= Time.deltaTime; if (t > 0) return; t = interval; spawned++;
        Instantiate(enemyPrefab, transform.position, Quaternion.identity);
    }
}
