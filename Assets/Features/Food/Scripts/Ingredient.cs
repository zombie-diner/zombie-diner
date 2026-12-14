using UnityEngine;

public enum IngredientType {Bun, RawPatty, CookedPatty, Lettuce}

//specified for only burger right now

public class Ingredient : MonoBehaviour
{
    public IngredientType type = IngredientType.Bun;
    
    [Tooltip("How tall item is for stacking purposes.")]
    public float stackHeight = 0.15f;

    [Header("Cooking (only for items that can be cooked, like a raw patty)")]
    [SerializeField] private bool canCook = false;
    [SerializeField] private float cookTime = 6f;
    [SerializeField] private IngredientType cookedType = IngredientType.CookedPatty;
    [SerializeField] private Color rawColor = new Color(0.85f, 0.45f, 0.45f);
    [SerializeField] private Color cookedColor = new Color(0.45f, 0.25f, 0.12f);

    private float cookProgress;
    private Renderer render;

    public bool NeedsCooking
    {
        get { return canCook; }
    }

    public float CookProgress
    {
        get { return Mathf.Clamp01(cookProgress / cookTime); }
    }

    private void Awake()
    {
        render = GetComponentInChildren<Renderer>();
        if (canCook && render != null) render.material.color = rawColor;
    }

    public void Cook(float deltaTime)
    {
        if (!canCook) return;

        cookProgress += deltaTime;
        float t = CookProgress;
        if (render != null) render.material.color = Color.Lerp(rawColor, cookedColor, t);

        if (t >= 1f)
        {
            type = cookedType; //now acceptable ingredient for meal
            canCook = false;
            Debug.Log(name + " finished cooking and is now " + type);
        }
    }


}
