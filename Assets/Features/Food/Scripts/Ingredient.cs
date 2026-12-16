using UnityEngine;

// New types go at the END so existing prefabs keep their saved values
public enum IngredientType {Bun, RawPatty, CookedPatty, Lettuce, RawMeat, LettuceHead, BurntPatty}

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
    [Tooltip("Optional mesh to swap in once cooked (skips raw/cooked color tinting when set)")]
    [SerializeField] private Mesh cookedMesh;

    [Header("Burning (if it stays on the heat after it's cooked)")]
    [SerializeField] private bool canBurn = true;
    [Tooltip("Grace period (seconds) after cooking before it starts burning")]
    [SerializeField] private float burnDelay = 3f;
    [Tooltip("Seconds after it's cooked before it burns")]
    [SerializeField] private float burnTime = 5f;
    [SerializeField] private IngredientType burntType = IngredientType.BurntPatty;
    [SerializeField] private Color burntColor = new Color(0.12f, 0.1f, 0.08f);
    [Tooltip("Optional mesh to swap in once burnt")]
    [SerializeField] private Mesh burntMesh;

    private float cookProgress;
    private float burnDelayElapsed;
    private float burnProgress;
    private bool cooked;
    private bool burnt;
    private Renderer render;
    private MeshFilter meshFilter;

    // Raw and still needs cooking (goes in a pan)
    public bool NeedsCooking => canCook && !cooked && !burnt;

    // Finished cooking and not burnt: ready for a plate
    public bool IsCooked => cooked && !burnt;

    public bool IsBurnt => burnt;

    // Burning only counts once it's cooked and only if this food can burn
    public bool CanBurn => canCook && canBurn;

    public float CookProgress => canCook ? Mathf.Clamp01(cookProgress / cookTime) : 1f;
    public float BurnProgress => canBurn && burnTime > 0f ? Mathf.Clamp01(burnProgress / burnTime) : 0f;

    private void Awake()
    {
        render = GetComponentInChildren<Renderer>();
        meshFilter = GetComponentInChildren<MeshFilter>();
        if (canCook && cookedMesh == null && render != null) render.material.color = rawColor;
    }

    // Called every frame this sits on the heat (in a pan on a stove)
    public void Cook(float deltaTime)
    {
        if (!canCook || burnt) return;

        if (!cooked)
        {
            cookProgress += deltaTime;
            float t = CookProgress;
            if (cookedMesh == null && render != null) render.material.color = Color.Lerp(rawColor, cookedColor, t);

            if (t >= 1f)
            {
                cooked = true;
                type = cookedType; //now acceptable ingredient for meal
                if (cookedMesh != null && meshFilter != null) meshFilter.sharedMesh = cookedMesh;
                Debug.Log(name + " finished cooking and is now " + type);
            }
            return;
        }

        // Already cooked: keep it on the heat too long and it burns
        if (!canBurn) return;

        if (burnDelayElapsed < burnDelay)
        {
            burnDelayElapsed += deltaTime;
            return;
        }

        burnProgress += deltaTime;
        if (burntMesh == null && render != null) render.material.color = Color.Lerp(cookedColor, burntColor, BurnProgress);

        if (BurnProgress >= 1f)
        {
            burnt = true;
            type = burntType; // no recipe uses this, so it can only go in the trash
            if (burntMesh != null && meshFilter != null) meshFilter.sharedMesh = burntMesh;
            Debug.Log(name + " burnt!");
        }
    }
}
