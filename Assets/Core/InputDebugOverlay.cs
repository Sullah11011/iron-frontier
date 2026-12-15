using UnityEngine;

/// <summary>Small on-screen readout (top-left) showing what input Unity receives. Press F1 to hide/show.</summary>
public class InputDebugOverlay : MonoBehaviour
{
    bool show = true; string lastKeys = "";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if (FindObjectOfType<InputDebugOverlay>() == null) { var g = new GameObject("InputDebugOverlay"); g.AddComponent<InputDebugOverlay>(); DontDestroyOnLoad(g); } }
    void Update()
    {
        if (GameInput.GetKeyDown(KeyCode.F1)) show = !show;
        string s = "";
        foreach (var k in new[] { KeyCode.A, KeyCode.D, KeyCode.W, KeyCode.S, KeyCode.Space, KeyCode.LeftShift, KeyCode.LeftArrow, KeyCode.RightArrow })
            if (GameInput.GetKey(k)) s += k + " ";
        lastKeys = s;
    }
    void OnGUI()
    {
        if (!show) return;
        var m = GameInput.MousePosition;
        GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(new Rect(4, 4, 330, 74), Texture2D.whiteTexture); GUI.color = Color.yellow;
        GUI.Label(new Rect(10, 6, 320, 70), "INPUT: " + GameInput.Mode + "\nKeys held: " + lastKeys + "\nMouse: " + (int)m.x + "," + (int)m.y + "  LMB: " + GameInput.MouseHeld() + "\ntimeScale: " + Time.timeScale + "   (F1 hides)");
    }
}
