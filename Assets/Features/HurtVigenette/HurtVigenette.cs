using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class HurtVigenette : MonoBehaviour
{
    [SerializeField] private Volume volume;
    [SerializeField] private float intensity = 0.45f;
    [SerializeField] private float duration = 0.6f;

    [SerializeField] private AnimationCurve fadeCurve;

    private Vignette vignette;
    private float elapsed;

    void Awake()
    {
        volume.profile.TryGet(out vignette);
        elapsed = duration;

        if (vignette != null)
            vignette.intensity.value = 0f;
    }

    void Update()
    {
        if (vignette == null || elapsed >= duration)
            return;

        elapsed += Time.unscaledDeltaTime;

        float t = Mathf.Clamp01(elapsed / duration);
        vignette.intensity.value = fadeCurve.Evaluate(t) * intensity;
    }

    public void Flash()
    {
        elapsed = 0f;

        if (vignette != null)
            vignette.intensity.value = fadeCurve.Evaluate(0f) * intensity;
    }
}
