using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Highlights a settings slider and its label on hover or keyboard/controller selection.
public class DivisionSlider : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    ISelectHandler, IDeselectHandler, IMoveHandler
{
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image handleImage;

    [SerializeField] private Color idleLabelColor = new Color(0.985f, 0.957f, 0.894f, 1f);
    [SerializeField] private Color highlightLabelColor = new Color(0.95f, 0.43f, 0.10f, 1f);
    [SerializeField] private Color idleBackgroundColor = new Color(0.08f, 0.07f, 0.065f, 0.65f);
    [SerializeField] private Color highlightBackgroundColor = new Color(0.28f, 0.16f, 0.09f, 0.92f);
    [SerializeField] private Color idleHandleColor = new Color(0.985f, 0.957f, 0.894f, 1f);
    [SerializeField] private Color highlightHandleColor = new Color(1f, 0.56f, 0.22f, 1f);
    [SerializeField] private float highlightHandleScale = 1.25f;
    [SerializeField] private float highlightLabelOffset = 8f;
    [SerializeField] private float transitionSpeed = 14f;

    [Header("Audio")]
    [SerializeField] private AudioClip selectSound;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 0.6f;

    private bool isHovered;
    private bool isSelected;
    private float amount;
    private float enabledTime;
    private float baseLabelX;
    private bool baseLabelCaptured;

    private void Awake()
    {
        CaptureBaseLabelX();
    }

    private void OnEnable()
    {
        CaptureBaseLabelX();
        isHovered = false;
        isSelected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
        amount = 0f;
        enabledTime = Time.unscaledTime;
        ApplyVisual(0f);
    }

    private void Update()
    {
        if (DivisionButton.UseSelectionHighlight && Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 4f)
            DivisionButton.UseSelectionHighlight = false;

        bool highlighted = DivisionButton.UseSelectionHighlight ? isSelected : isHovered;
        float target = highlighted ? 1f : 0f;
        if (!Mathf.Approximately(amount, target))
        {
            amount = Mathf.MoveTowards(amount, target, transitionSpeed * Time.unscaledDeltaTime);
            ApplyVisual(amount);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        DivisionButton.UseSelectionHighlight = false;
        if (!isHovered) SoundManager.Instance.Play(selectSound, SoundChannel.Sfx, soundVolume);
        isHovered = true;
    }

    public void OnPointerExit(PointerEventData eventData) { isHovered = false; }

    public void OnSelect(BaseEventData eventData)
    {
        if (eventData is AxisEventData)
            DivisionButton.UseSelectionHighlight = true;
        if (!isSelected && DivisionButton.UseSelectionHighlight && Time.unscaledTime > enabledTime)
            SoundManager.Instance.Play(selectSound, SoundChannel.Sfx, soundVolume);
        isSelected = true;
    }

    public void OnDeselect(BaseEventData eventData) { isSelected = false; }
    public void OnMove(AxisEventData eventData) { DivisionButton.UseSelectionHighlight = true; }

    private void CaptureBaseLabelX()
    {
        if (baseLabelCaptured) return;
        baseLabelX = label.rectTransform.anchoredPosition.x;
        baseLabelCaptured = true;
    }

    private void ApplyVisual(float t)
    {
        label.color = Color.LerpUnclamped(idleLabelColor, highlightLabelColor, t);
        Vector2 pos = label.rectTransform.anchoredPosition;
        pos.x = baseLabelX + highlightLabelOffset * t;
        label.rectTransform.anchoredPosition = pos;

        backgroundImage.color = Color.LerpUnclamped(idleBackgroundColor, highlightBackgroundColor, t);
        handleImage.color = Color.LerpUnclamped(idleHandleColor, highlightHandleColor, t);
        handleImage.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(1f, highlightHandleScale, t);
    }
}
