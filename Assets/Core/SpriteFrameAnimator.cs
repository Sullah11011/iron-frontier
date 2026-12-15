using System;
using UnityEngine;
/// <summary>Lightweight frame animator (clip name -> sprite frames). Milestone 1 uses this instead of Animator Controllers; see README.</summary>
public class SpriteFrameAnimator : MonoBehaviour
{
    [Serializable] public class Clip { public string name; public Sprite[] frames; public float fps = 8; public bool loop = true; }
    public SpriteRenderer target; public Clip[] clips;
    public Action onFinished;
    Clip current; float t; string currentName; bool finished;
    void Awake() { if (target == null) target = GetComponent<SpriteRenderer>(); }
    public void Play(string name, bool restart = false)
    {
        if (name == currentName && !restart) return;
        currentName = name; t = 0; finished = false; current = null;
        foreach (var c in clips) if (c.name == name) { current = c; break; }
        if (current != null && current.frames.Length > 0 && target != null) target.sprite = current.frames[0];
    }
    void Update()
    {
        if (current == null || current.frames == null || current.frames.Length == 0 || finished) return;
        t += Time.deltaTime * current.fps;
        int i = (int)t;
        if (i >= current.frames.Length)
        {
            if (current.loop) i %= current.frames.Length;
            else { finished = true; target.sprite = current.frames[current.frames.Length - 1]; onFinished?.Invoke(); return; }
        }
        target.sprite = current.frames[i];
    }
}
