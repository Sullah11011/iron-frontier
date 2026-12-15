using System;
using UnityEngine;
using UnityEngine.SceneManagement;
/// <summary>Owns lives, score, checkpoint respawn, pause, level completion. One per level scene.</summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public int startLives = 3; public Transform playerSpawn; public GameObject playerPrefab;
    public int Lives { get; private set; } public int Score { get; private set; }
    public bool Paused { get; private set; } public bool Over { get; private set; } public bool Won { get; private set; }
    public Vector3 CheckpointPos { get; set; }
    public event Action Changed; public event Action<bool> Ended;   // Ended(true)=victory
    PlayerController player;
    public PlayerController Player => player;
    void Awake()
    {
        Instance = this; Time.timeScale = 1f; ObjectPooler.Clear();
        Lives = startLives; CheckpointPos = playerSpawn != null ? playerSpawn.position : Vector3.zero;
        if (FindObjectOfType<AudioManager>() == null) new GameObject("AudioManager").AddComponent<AudioManager>();
    }
    void Start() { SpawnPlayer(CheckpointPos); AudioManager.PlayMusic("level1"); }
    void Update() { if (!Over && !Won && ControlsConfig.Down(GameAction.Pause)) SetPaused(!Paused); }
    void SpawnPlayer(Vector3 pos)
    {
        if (playerPrefab == null) { Debug.LogError("GameManager: playerPrefab missing"); return; }
        var go = Instantiate(playerPrefab, pos, Quaternion.identity); player = go.GetComponent<PlayerController>();
        var cam = FindObjectOfType<CameraController>(); if (cam != null) cam.target = go.transform;
        Changed?.Invoke();
    }
    public void AddScore(int s) { Score += s; Changed?.Invoke(); }
    public void NotifyChanged() => Changed?.Invoke();
    public void PlayerDied()
    {
        Lives--; Changed?.Invoke();
        if (Lives <= 0) { Over = true; var d = SaveSystem.Load(); d.highScore = Mathf.Max(d.highScore, Score); SaveSystem.Save(d); Ended?.Invoke(false); return; }
        Invoke(nameof(Respawn), 1.6f);
    }
    void Respawn() { if (player != null) Destroy(player.gameObject); SpawnPlayer(CheckpointPos); }
    public void LevelComplete()
    {
        if (Won || Over) return; Won = true;
        var d = SaveSystem.Load(); d.highScore = Mathf.Max(d.highScore, Score); d.unlockedLevel = Mathf.Max(d.unlockedLevel, SceneManager.GetActiveScene().buildIndex + 1); SaveSystem.Save(d);
        Ended?.Invoke(true);
    }
    public void SetPaused(bool p) { Paused = p; Time.timeScale = p ? 0f : 1f; Changed?.Invoke(); }
    public void Restart() { Time.timeScale = 1f; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
    public void ToMenu() { Time.timeScale = 1f; SceneManager.LoadScene(0); }
    public bool HasNextLevel => SceneManager.GetActiveScene().buildIndex + 1 < SceneManager.sceneCountInBuildSettings;
    public void NextLevel() { Time.timeScale = 1f; if (HasNextLevel) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1); else ToMenu(); }
}
