using TMPro;
using UnityEngine;

public sealed class StationLabel : MonoBehaviour
{
    [SerializeField] private string caption;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField, Min(0f)] private float height = 1.1f;

    private GameObject labelObject;

    private void Start()
    {
        Camera camera = Camera.main;
        if (camera == null || font == null || string.IsNullOrEmpty(caption)) return;

        labelObject = new GameObject("Station Label", typeof(RectTransform));
        labelObject.transform.SetPositionAndRotation(transform.position + Vector3.up * height, camera.transform.rotation);
        TextMeshPro label = labelObject.AddComponent<TextMeshPro>();
        label.font = font;
        label.fontSize = 24f;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.text = caption;

        Vector2 size = label.GetPreferredValues(caption);
        label.rectTransform.sizeDelta = size + Vector2.one;
        float scale = Mathf.Min(1.5f / Mathf.Max(1f, size.x), 0.32f / Mathf.Max(1f, size.y));
        labelObject.transform.localScale = Vector3.one * scale;
    }

    private void OnDestroy()
    {
        if (labelObject != null) Destroy(labelObject);
    }
}
