using UnityEngine;
/// <summary>Smooth horizontal-scrolling follow camera with look-ahead, bounds and screen shake.</summary>
public class CameraController : MonoBehaviour
{
    public Transform target; public float smooth = 6f, yOffset = 2.5f, minX = 0, maxX = 1000, fixedY = 3.5f, lookAhead = 2f;
    float shakeT, shakeMag; float maxReached;
    void LateUpdate()
    {
        if (target == null) return;
        float want = Mathf.Clamp(target.position.x + (GameInput.MousePosition.x > Screen.width / 2f ? lookAhead : -lookAhead), minX, maxX);
        float x = Mathf.Lerp(transform.position.x, want, 1 - Mathf.Exp(-smooth * Time.unscaledDeltaTime));
        float y = Mathf.Lerp(transform.position.y, Mathf.Max(fixedY, target.position.y + 1.5f), 1 - Mathf.Exp(-smooth * Time.unscaledDeltaTime));
        Vector3 p = new Vector3(x, y, -10);
        if (shakeT > 0) { shakeT -= Time.unscaledDeltaTime; p += (Vector3)Random.insideUnitCircle * shakeMag; }
        transform.position = p;
    }
    public void Shake(float mag, float time) { shakeMag = Mathf.Max(shakeMag * (shakeT > 0 ? 1 : 0), mag); shakeT = Mathf.Max(shakeT, time); }
}
