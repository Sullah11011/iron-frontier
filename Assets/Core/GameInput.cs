using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Single input entry point. Uses the classic Input Manager when it is enabled, otherwise the new Input System,
/// so keyboard/mouse work whatever "Active Input Handling" is set to.
/// </summary>
public static class GameInput
{
    public static string Mode
    {
        get
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return "Legacy Input Manager";
#elif ENABLE_INPUT_SYSTEM
            return "New Input System";
#else
            return "No input backend";
#endif
        }
    }

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
    static readonly Dictionary<KeyCode, Key> map = new Dictionary<KeyCode, Key> {
        {KeyCode.A, Key.A}, {KeyCode.D, Key.D}, {KeyCode.S, Key.S}, {KeyCode.G, Key.G}, {KeyCode.R, Key.R},
        {KeyCode.E, Key.E}, {KeyCode.Q, Key.Q}, {KeyCode.W, Key.W}, {KeyCode.Space, Key.Space},
        {KeyCode.LeftShift, Key.LeftShift}, {KeyCode.RightShift, Key.RightShift}, {KeyCode.Escape, Key.Escape},
        {KeyCode.LeftArrow, Key.LeftArrow}, {KeyCode.RightArrow, Key.RightArrow}, {KeyCode.UpArrow, Key.UpArrow},
        {KeyCode.DownArrow, Key.DownArrow}, {KeyCode.Return, Key.Enter}, {KeyCode.KeypadEnter, Key.NumpadEnter},
        {KeyCode.F1, Key.F1}, {KeyCode.LeftControl, Key.LeftCtrl}, {KeyCode.Tab, Key.Tab}
    };
    static bool TryKey(KeyCode k, out UnityEngine.InputSystem.Controls.KeyControl c)
    {
        c = null; var kb = Keyboard.current; if (kb == null || !map.TryGetValue(k, out var key)) return false;
        c = kb[key]; return true;
    }
#endif

    public static bool GetKey(KeyCode k)
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKey(k);
#elif ENABLE_INPUT_SYSTEM
        return TryKey(k, out var c) && c.isPressed;
#else
        return false;
#endif
    }
    public static bool GetKeyDown(KeyCode k)
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(k);
#elif ENABLE_INPUT_SYSTEM
        return TryKey(k, out var c) && c.wasPressedThisFrame;
#else
        return false;
#endif
    }
    public static bool MouseHeld()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButton(0);
#elif ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
        return false;
#endif
    }
    public static bool MouseDown()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButtonDown(0);
#elif ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        return false;
#endif
    }
    public static Vector3 MousePosition
    {
        get
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.mousePosition;
#elif ENABLE_INPUT_SYSTEM
            if (Mouse.current != null) { var p = Mouse.current.position.ReadValue(); return new Vector3(p.x, p.y, 0); }
            if (Touchscreen.current != null) { var p = Touchscreen.current.primaryTouch.position.ReadValue(); return new Vector3(p.x, p.y, 0); }
            return Vector3.zero;
#else
            return Vector3.zero;
#endif
        }
    }
}
