using UnityEngine;

public class CookableVisuals : MonoBehaviour
{
    [SerializeField] private Cookable cookable;
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private MeshFilter targetMeshFilter;

    [Header("Cooking")]
    [SerializeField] private Color rawColor = new Color(0.85f, 0.45f, 0.45f);
    [SerializeField] private Color cookedColor = new Color(0.45f, 0.25f, 0.12f);
    [Tooltip("Optional mesh to swap in once cooked (skips raw/cooked color tinting when set)")]
    [SerializeField] private Mesh cookedMesh;

    [Header("Burning")]
    [SerializeField] private Color burntColor = new Color(0.12f, 0.1f, 0.08f);
    [Tooltip("Optional mesh to swap in once burnt")]
    [SerializeField] private Mesh burntMesh;

    private void Awake()
    {
        if (cookedMesh == null) targetRenderer.material.color = rawColor;
    }

    private void OnEnable()
    {
        cookable.Cooked += OnCooked;
        cookable.Burnt += OnBurnt;
    }

    private void OnDisable()
    {
        cookable.Cooked -= OnCooked;
        cookable.Burnt -= OnBurnt;
    }

    private void LateUpdate()
    {
        if (cookable.IsBurnt) return;

        if (!cookable.IsCooked)
        {
            if (cookedMesh == null)
                targetRenderer.material.color = Color.Lerp(rawColor, cookedColor, cookable.CookProgress);
            return;
        }

        if (burntMesh == null && cookable.BurnProgress > 0f)
        {
            targetRenderer.material.color = Color.Lerp(cookedColor, burntColor, cookable.BurnProgress);
        }
    }

    private void OnCooked()
    {
        if (cookedMesh != null) targetMeshFilter.sharedMesh = cookedMesh;
    }

    private void OnBurnt()
    {
        if (burntMesh != null) targetMeshFilter.sharedMesh = burntMesh;
    }
}
