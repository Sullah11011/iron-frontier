#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Imports TextMeshPro Essentials (default font) so UI text renders. Menu: Iron Frontier > Import TextMeshPro Essentials.</summary>
public static class TmpSetup
{
    [MenuItem("Iron Frontier/1 - Import TextMeshPro Essentials")]
    public static void Import()
    {
        if (Directory.Exists("Assets/TextMesh Pro")) { Debug.Log("Iron Frontier: TextMeshPro Essentials already imported."); return; }
        var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
        if (info == null) { Debug.LogWarning("Iron Frontier: com.unity.ugui package not found. Install 'Unity UI' in Window > Package Manager."); return; }
        string path = Path.Combine(info.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
        if (File.Exists(path)) AssetDatabase.ImportPackage(path, false);
        else Debug.LogWarning("Iron Frontier: use Window > TextMeshPro > Import TMP Essential Resources.");
    }
}
#endif
