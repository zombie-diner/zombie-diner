using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class HurtVigenette : MonoBehaviour
{
    [SerializeField] private Volume volume;
    [SerializeField, Range(0f, 1f)] private float intensity = 0.45f;
    [SerializeField, Min(0f)] private float duration = 0.6f;
    [SerializeField, Range(0f, 1f)] private float deathPeakIntensity = 0.85f;
    [SerializeField, Range(0f, 1f)] private float deathRestingIntensity = 0.35f;
    [SerializeField, Min(0f)] private float deathDuration = 1.2f;

    [SerializeField] private AnimationCurve fadeCurve;

    private Vignette vignette;
    private float elapsed;
    private bool deathFlash;
    private bool flashing;

    void Awake()
    {
        if (volume != null && volume.profile.TryGet(out vignette))
            vignette.intensity.value = 0f;
    }

    void Update()
    {
        if (!flashing) return;

        elapsed += Time.unscaledDeltaTime;
        float flashDuration = deathFlash ? deathDuration : duration;
        if (elapsed >= flashDuration)
        {
            vignette.intensity.value = deathFlash ? deathRestingIntensity : 0f;
            flashing = false;
            return;
        }

        float progress = elapsed / flashDuration;
        float weight = fadeCurve != null && fadeCurve.length > 0
            ? fadeCurve.Evaluate(progress)
            : 1f - progress;
        float restingIntensity = deathFlash ? deathRestingIntensity : 0f;
        float peak = deathFlash ? deathPeakIntensity : intensity;
        vignette.intensity.value = Mathf.Lerp(restingIntensity, peak, weight);
    }

    public void Flash()
    {
        if (deathFlash || vignette == null) return;
        StartFlash(intensity);
    }

    public void FlashOnDeath()
    {
        if (deathFlash || vignette == null) return;
        deathFlash = true;
        StartFlash(deathPeakIntensity);
    }

    private void StartFlash(float peak)
    {
        elapsed = 0f;
        flashing = true;
        vignette.intensity.value = peak;
    }
}
