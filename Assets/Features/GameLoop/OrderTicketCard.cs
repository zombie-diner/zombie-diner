using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OrderTicketCard : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI dishText;
    [SerializeField] private TextMeshProUGUI ingredientsText;
    [SerializeField] private TextMeshProUGUI timeText;
    [SerializeField] private RectTransform timerFill;
    [SerializeField] private Image timerFillImage;

    public void Initialize(string dishName, string ingredients)
    {
        dishText.text = dishName;
        ingredientsText.text = ingredients;
    }

    public void UpdateTimer(float fractionLeft, float timeLeftSeconds)
    {
        timerFill.anchorMax = new Vector2(fractionLeft, 1f);

        // Green -> yellow -> red as time runs out
        timerFillImage.color = fractionLeft > 0.5f
            ? Color.Lerp(Color.yellow, new Color(0.3f, 0.8f, 0.3f), (fractionLeft - 0.5f) * 2f)
            : Color.Lerp(new Color(0.9f, 0.2f, 0.2f), Color.yellow, fractionLeft * 2f);

        timeText.text = Mathf.CeilToInt(Mathf.Max(0f, timeLeftSeconds)) + "s";
    }
}
