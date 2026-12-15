using UnityEngine;
/// <summary>JSON save in PlayerPrefs: highest unlocked level and high score.</summary>
[System.Serializable] public class SaveData { public int unlockedLevel = 1; public int highScore; }
public static class SaveSystem
{
    const string Key = "commando_save";
    public static SaveData Load() => PlayerPrefs.HasKey(Key) ? JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key)) : new SaveData();
    public static void Save(SaveData d) { PlayerPrefs.SetString(Key, JsonUtility.ToJson(d)); PlayerPrefs.Save(); }
    public static void Delete() { PlayerPrefs.DeleteKey(Key); }
}
