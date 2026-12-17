using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

// Animates a left-to-right hover/selection fill and label shift on a menu button.
public class DivisionButton : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, IPointerClickHandler,
    ISelectHandler, IDeselectHandler, IMoveHandler, ISubmitHandler
{
    public static bool UseSelectionHighlight { get; set; }

    [SerializeField] private RectTransform fillBar;
    [SerializeField] private Image fillImage;
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private Color idleTextColor = new Color(0.985f, 0.957f, 0.894f, 1f);
    [SerializeField] private Color hoverTextColor = new Color(0.08f, 0.065f, 0.055f, 1f);
    [SerializeField] private Color fillColor = new Color(0.95f, 0.43f, 0.10f, 0.96f);
    [SerializeField] private Color pressedFillColor = new Color(0.78f, 0.33f, 0.07f, 0.98f);
    [SerializeField] private float fillSpeed = 14f;
    [SerializeField] private AnimationCurve fillCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private float idleLeftPadding = 20f;
    [SerializeField] private float hoverLeftPadding = 28f;

    [Header("Audio")]
    [SerializeField] private AudioClip selectSound;
    [SerializeField] private AudioClip enterSound;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 0.6f;

    private bool isHovered;
    private bool isSelected;
    private bool isPressed;
    private float fillAmount;
    private float enabledTime;

    private void OnEnable()
    {
        isHovered = false;
        isSelected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
        isPressed = false;
        fillAmount = 0f;
        enabledTime = Time.unscaledTime;
        ApplyVisual(0f);
    }

    private void Update()
    {
        if (UseSelectionHighlight && Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 4f)
            UseSelectionHighlight = false;

        bool highlighted = UseSelectionHighlight ? isSelected : isHovered;
        float target = highlighted ? 1f : 0f;
        if (!Mathf.Approximately(fillAmount, target))
        {
            fillAmount = Mathf.MoveTowards(fillAmount, target, fillSpeed * Time.unscaledDeltaTime);
            ApplyVisual(fillAmount);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        UseSelectionHighlight = false;
        if (!isHovered) SoundManager.Instance.Play(selectSound, SoundChannel.Sfx, soundVolume);
        isHovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)  { isHovered = false; isPressed = false; ApplyPressColor(); }
    public void OnPointerDown(PointerEventData eventData)  { isPressed = true; ApplyPressColor(); }
    public void OnPointerUp(PointerEventData eventData)    { isPressed = false; ApplyPressColor(); }

    public void OnPointerClick(PointerEventData eventData)
    {
        SoundManager.Instance.Play(enterSound, SoundChannel.Sfx, soundVolume);
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (eventData is AxisEventData)
            UseSelectionHighlight = true;
        if (!isSelected && UseSelectionHighlight && Time.unscaledTime > enabledTime)
            SoundManager.Instance.Play(selectSound, SoundChannel.Sfx, soundVolume);
        isSelected = true;
    }

    public void OnDeselect(BaseEventData eventData)        { isSelected = false; isPressed = false; ApplyPressColor(); }
    public void OnMove(AxisEventData eventData)            { UseSelectionHighlight = true; }

    public void OnSubmit(BaseEventData eventData)
    {
        SoundManager.Instance.Play(enterSound, SoundChannel.Sfx, soundVolume);
    }

    private void ApplyVisual(float t)
    {
        float eased = fillCurve.Evaluate(t);
        fillBar.localScale = new Vector3(eased, 1f, 1f);
        label.color = Color.LerpUnclamped(idleTextColor, hoverTextColor, eased);

        RectTransform rt = label.rectTransform;
        rt.offsetMin = new Vector2(Mathf.LerpUnclamped(idleLeftPadding, hoverLeftPadding, eased), rt.offsetMin.y);
        ApplyPressColor();
    }

    private void ApplyPressColor()
    {
        fillImage.color = isPressed ? pressedFillColor : fillColor;
    }
}
