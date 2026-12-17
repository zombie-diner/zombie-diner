using UnityEngine;

// A small progress bar that floats above a station (chopping board, stove) and faces the camera.
public class StationProgressBar : MonoBehaviour
{
    [SerializeField] private Vector3 offset = new Vector3(0f, 1.5f, 0f);
    [SerializeField] private float width = 1f;
    [SerializeField] private float height = 0.15f;
    [SerializeField] private Transform barRoot;
    [SerializeField] private Transform fill;
    [SerializeField] private Renderer fillRenderer;

    private Camera cam;
    internal float Progress { get; private set; }
    internal Color BarColor { get; private set; } = Color.white;

    public Vector3 Offset
    {
        get => offset;
        set => offset = value;
    }

    private void Awake()
    {
        SetProgress(0f);
    }

    // Change the fill color (e.g. red for "about to burn")
    public void SetColor(Color color)
    {
        if (BarColor == color) return;
        BarColor = color;
        fillRenderer.material.color = color;
    }

    // 0 hides the bar, anything above 0 shows it filled that much (1 = full)
    public void SetProgress(float progress)
    {
        progress = Mathf.Clamp01(progress);
        Progress = progress;
        barRoot.gameObject.SetActive(progress > 0f);

        // Grow the fill from the left edge
        fill.localScale = new Vector3(width * progress, height * 0.7f, 1f);
        fill.localPosition = new Vector3((-width + width * progress) * 0.5f, 0f, -0.01f);
    }

    private void LateUpdate()
    {
        if (cam == null) cam = Camera.main;

        barRoot.position = transform.position + offset;
        barRoot.rotation = cam.transform.rotation; // always face the camera
    }
}
