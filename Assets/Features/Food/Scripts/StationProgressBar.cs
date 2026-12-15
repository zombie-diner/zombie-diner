using UnityEngine;

// A small progress bar that floats above a station (chopping board, stove) and faces the camera.
// It builds itself at runtime, so just add this component to the station. Hidden while empty.
public class StationProgressBar : MonoBehaviour
{
    [SerializeField] private Vector3 offset = new Vector3(0f, 1.5f, 0f);
    [SerializeField] private float width = 1f;
    [SerializeField] private float height = 0.15f;
    [SerializeField] private Color backgroundColor = new Color(0.1f, 0.1f, 0.1f);
    [SerializeField] private Color fillColor = new Color(0.3f, 0.85f, 0.3f);

    private Transform root;
    private Transform fill;
    private Renderer fillRenderer;
    private Camera cam;

    // How far above this object the bar floats
    public Vector3 Offset
    {
        get => offset;
        set => offset = value;
    }

    private void Awake()
    {
        root = new GameObject("ProgressBar").transform;
        root.SetParent(transform, false);

        CreateQuad("Background", backgroundColor, 0f).localScale = new Vector3(width, height, 1f);
        fill = CreateQuad("Fill", fillColor, -0.01f);
        fillRenderer = fill.GetComponent<Renderer>();

        SetProgress(0f);
    }

    // Change the fill color (e.g. red for "about to burn")
    public void SetColor(Color color)
    {
        fillRenderer.material.color = color;
    }

    // 0 hides the bar, anything above 0 shows it filled that much (1 = full)
    public void SetProgress(float progress)
    {
        progress = Mathf.Clamp01(progress);
        root.gameObject.SetActive(progress > 0f);

        // Grow the fill from the left edge
        fill.localScale = new Vector3(width * progress, height * 0.7f, 1f);
        fill.localPosition = new Vector3((-width + width * progress) * 0.5f, 0f, -0.01f);
    }

    private void LateUpdate()
    {
        if (cam == null) cam = Camera.main;

        root.position = transform.position + offset;
        if (cam != null) root.rotation = cam.transform.rotation; // always face the camera
    }

    private Transform CreateQuad(string quadName, Color color, float z)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = quadName;
        Destroy(quad.GetComponent<Collider>()); // must not block the player or bullets

        Renderer quadRenderer = quad.GetComponent<Renderer>();
        quadRenderer.material.color = color;
        quadRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        quadRenderer.receiveShadows = false;

        quad.transform.SetParent(root, false);
        quad.transform.localPosition = new Vector3(0f, 0f, z);
        return quad.transform;
    }
}
