using UnityEngine;
/// <summary>Configurable key bindings, persisted in PlayerPrefs. Rebind with ControlsConfig.Rebind(action, key).</summary>
public enum GameAction { Left, Right, Jump, Crouch, Run, Grenade, Reload, NextWeapon, PrevWeapon, Pause }
public static class ControlsConfig
{
    static readonly KeyCode[] defaults = {
        KeyCode.A, KeyCode.D, KeyCode.Space, KeyCode.S, KeyCode.LeftShift,
        KeyCode.G, KeyCode.R, KeyCode.E, KeyCode.Q, KeyCode.Escape };
    static KeyCode Get(GameAction a) => (KeyCode)PlayerPrefs.GetInt("key_" + a, (int)defaults[(int)a]);
    public static void Rebind(GameAction a, KeyCode k) { PlayerPrefs.SetInt("key_" + a, (int)k); PlayerPrefs.Save(); }
    public static void ResetAll() { foreach (GameAction a in System.Enum.GetValues(typeof(GameAction))) PlayerPrefs.DeleteKey("key_" + a); }
    public static bool Held(GameAction a)
    {
        if (GameInput.GetKey(Get(a))) return true;
        return (a == GameAction.Left && GameInput.GetKey(KeyCode.LeftArrow)) || (a == GameAction.Right && GameInput.GetKey(KeyCode.RightArrow)) || (a == GameAction.Crouch && GameInput.GetKey(KeyCode.DownArrow));
    }
    public static bool Down(GameAction a) => GameInput.GetKeyDown(Get(a)) || (a == GameAction.Jump && GameInput.GetKeyDown(KeyCode.UpArrow));
    public static string Label(GameAction a) => Get(a).ToString();
}
