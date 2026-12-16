using UnityEngine;

public class PanProgressBar : MonoBehaviour
{
    [SerializeField] private Pan pan;
    [SerializeField] private StationProgressBar progressBar;

    [Header("Bar colors")]
    [SerializeField] private Color cookingColor = new Color(0.3f, 0.85f, 0.3f);
    [SerializeField] private Color warningColor = new Color(1f, 0.6f, 0.1f);
    [SerializeField] private Color dangerColor = new Color(0.95f, 0.15f, 0.1f);

    private void LateUpdate()
    {
        Ingredient food = pan.Contents;
        if (food == null || food.IsBurnt)
        {
            progressBar.SetProgress(0f);
            return;
        }

        if (!food.IsCooked)
        {
            progressBar.SetColor(cookingColor);
            progressBar.SetProgress(food.CookProgress < 1f ? food.CookProgress : 0f);
            return;
        }

        float danger = food.BurnProgress;
        if (!food.CanBurn || danger <= 0f)
        {
            progressBar.SetProgress(0f);
            return;
        }

        progressBar.SetColor(Color.Lerp(warningColor, dangerColor, danger));
        progressBar.SetProgress(Mathf.Max(danger, 0.05f));
    }
}