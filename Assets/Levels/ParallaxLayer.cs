using UnityEngine;
/// <summary>Scrolls a tiled background sprite at a fraction of camera speed. tileWidth = world width of one repeating tile.</summary>
public class ParallaxLayer : MonoBehaviour
{
    public float factor = 0.5f, tileWidth = 4, y; Transform cam;
    void LateUpdate()
    {
        if (cam == null) { if (Camera.main == null) return; cam = Camera.main.transform; }
        float cx = cam.position.x;
        transform.position = new Vector3(cx - Mathf.Repeat(cx * (1 - factor), tileWidth), y + (factor < 1 ? 0 : 0), transform.position.z);
    }
}
