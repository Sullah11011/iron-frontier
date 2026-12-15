using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
/// <summary>Builds arcade-style UI (TextMeshPro) from code so scenes need no manual wiring.</summary>
public static class UIFactory
{
    public static readonly Color Panel = new Color(0.08f, 0.09f, 0.12f, 0.92f), Steel = new Color(0.62f, 0.68f, 0.76f), Red = new Color(0.8f, 0.15f, 0.12f), Orange = new Color(1f, 0.6f, 0.1f);
    public static Canvas MakeCanvas(string name, int order = 0)
    {
        var go = new GameObject(name); var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
        var s = go.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1280, 720); s.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        if (Object.FindObjectOfType<EventSystem>() == null) { var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); 
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
 }
        return c;
    }
    public static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform)); var r = go.GetComponent<RectTransform>(); r.SetParent(parent, false);
        r.anchorMin = anchorMin; r.anchorMax = anchorMax; r.pivot = (anchorMin + anchorMax) / 2f; r.anchoredPosition = pos; r.sizeDelta = size; return r;
    }
    public static Image Img(Transform parent, string name, Vector2 a, Vector2 pos, Vector2 size, Color c, Sprite s = null)
    {
        var r = Rect(parent, name, a, a, pos, size); var i = r.gameObject.AddComponent<Image>(); i.color = c; i.sprite = s; return i;
    }
    public static TextMeshProUGUI Text(Transform parent, string name, string text, Vector2 a, Vector2 pos, float size, TextAlignmentOptions al = TextAlignmentOptions.Center, Color? col = null)
    {
        var r = Rect(parent, name, a, a, pos, new Vector2(700, size * 1.6f)); var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = size; t.alignment = al; t.color = col ?? Color.white; t.fontStyle = FontStyles.Bold; t.raycastTarget = false; t.outlineWidth = 0.2f; t.outlineColor = Color.black; return t;
    }
    public static Button MakeButton(Transform parent, string label, Vector2 pos, UnityAction onClick)
    {
        var img = Img(parent, "Btn_" + label, new Vector2(0.5f, 0.5f), pos, new Vector2(320, 54), new Color(0.55f, 0.6f, 0.68f));
        var b = img.gameObject.AddComponent<Button>(); b.targetGraphic = img;
        var cb = b.colors; cb.highlightedColor = new Color(1f, 0.85f, 0.5f); cb.pressedColor = Color.gray; b.colors = cb;
        var inner = Img(img.transform, "Inner", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(312, 46), new Color(0.82f, 0.86f, 0.92f)); inner.raycastTarget = false;
        var t = Text(img.transform, "Label", label.ToUpper(), new Vector2(0.5f, 0.5f), Vector2.zero, 28, TextAlignmentOptions.Center, new Color(0.7f, 0.1f, 0.08f));
        t.outlineWidth = 0; b.onClick.AddListener(() => AudioManager.Play("click")); b.onClick.AddListener(onClick); return b;
    }
}
