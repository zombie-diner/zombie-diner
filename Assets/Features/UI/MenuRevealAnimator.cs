using UnityEngine;
using UnityEngine.UI;

// Animates the menu sidebar reveal and background gradient fade on enable.
public class MenuRevealAnimator : MonoBehaviour
{
    private static readonly int SidebarRevealId = Shader.PropertyToID("_SidebarReveal");
    private static readonly int GradientFadeId = Shader.PropertyToID("_GradientFade");

    [SerializeField] private Image backdropImage;
    [SerializeField] private CanvasGroup contentGroup;
    [SerializeField] private RectTransform contentRect;
    [SerializeField] private float sidebarDuration = 0.22f;
    [SerializeField] private AnimationCurve sidebarCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private float gradientDelay = 0.14f;
    [SerializeField] private float gradientDuration = 0.30f;
    [SerializeField] private AnimationCurve gradientCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private float slideOffsetX = -28f;

    private Material runtimeMaterial;
    private Vector2 restingPos;
    private float elapsed;
    private bool initialized;

    private void Awake()
    {
        EnsureInitialized();
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null) Destroy(runtimeMaterial);
    }

    private void OnEnable()
    {
        EnsureInitialized();
        elapsed = 0f;
        Apply(0f);
    }

    private void Update()
    {
        float total = Mathf.Max(sidebarDuration, gradientDelay + gradientDuration);
        if (elapsed >= total) return;

        elapsed += Time.unscaledDeltaTime;
        Apply(elapsed);
    }

    private void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;
        restingPos = contentRect.anchoredPosition;
        runtimeMaterial = new Material(backdropImage.material);
        backdropImage.material = runtimeMaterial;
    }

    private void Apply(float time)
    {
        float s = Mathf.Clamp01(time / Mathf.Max(0.001f, sidebarDuration));
        float easedS = sidebarCurve.Evaluate(s);

        float g = Mathf.Clamp01((time - gradientDelay) / Mathf.Max(0.001f, gradientDuration));
        float easedG = gradientCurve.Evaluate(g);

        runtimeMaterial.SetFloat(SidebarRevealId, easedS);
        runtimeMaterial.SetFloat(GradientFadeId, easedG);

        contentGroup.alpha = Mathf.Clamp01(easedS);
        contentRect.anchoredPosition = restingPos + new Vector2(Mathf.LerpUnclamped(slideOffsetX, 0f, easedS), 0f);
    }
}
