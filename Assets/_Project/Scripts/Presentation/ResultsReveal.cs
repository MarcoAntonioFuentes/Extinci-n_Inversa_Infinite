using UnityEngine;

public sealed class ResultsReveal : MonoBehaviour
{
    public CanvasGroup content;
    float elapsed;
    void OnEnable() { elapsed = 0; if (content) content.alpha = 0; }
    void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        if (content) content.alpha = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / 1.4f));
    }
    void OnDisable() { if (content) content.alpha = 1; }
}
