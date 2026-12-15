using System.Collections.Generic;
using UnityEngine;
/// <summary>Plays SFX/music from Resources/Audio/SFX and Resources/Audio/Music. AudioManager.Play("shoot").</summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }
    AudioSource sfx, music; readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    public static float SfxVolume { get => PlayerPrefs.GetFloat("sfxVol", 0.8f); set => PlayerPrefs.SetFloat("sfxVol", value); }
    public static float MusicVolume { get => PlayerPrefs.GetFloat("musVol", 0.4f); set => PlayerPrefs.SetFloat("musVol", value); }
    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this; DontDestroyOnLoad(gameObject);
        sfx = gameObject.AddComponent<AudioSource>(); music = gameObject.AddComponent<AudioSource>(); music.loop = true;
    }
    AudioClip Load(string folder, string n)
    {
        string key = folder + n;
        if (!cache.TryGetValue(key, out var c)) cache[key] = c = Resources.Load<AudioClip>("Audio/" + folder + "/" + n);
        return c;
    }
    public static void Play(string name, float pitchJitter = 0.06f)
    {
        if (Instance == null) return;
        var c = Instance.Load("SFX", name); if (c == null) return;
        Instance.sfx.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        Instance.sfx.PlayOneShot(c, SfxVolume);
    }
    public static void PlayMusic(string name)
    {
        if (Instance == null) return;
        var c = Instance.Load("Music", name); if (c == null) return;
        if (Instance.music.clip == c && Instance.music.isPlaying) return;
        Instance.music.clip = c; Instance.music.volume = MusicVolume; Instance.music.Play();
    }
}
