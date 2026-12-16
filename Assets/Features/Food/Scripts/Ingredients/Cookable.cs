using System;
using UnityEngine;

// Put on an ingredient that needs to be cooked in a pan (e.g. raw patty).
[RequireComponent(typeof(Ingredient))]
public class Cookable : MonoBehaviour
{
    [Header("Cooking")]
    [SerializeField] private float cookTime = 6f;
    [SerializeField] private IngredientType cookedType = IngredientType.CookedPatty;

    [Header("Burning (if left on the heat after cooking)")]
    [Tooltip("Grace period (seconds) after cooking before it starts burning")]
    [SerializeField] private float burnDelay = 3f;
    [Tooltip("Seconds after the grace period before it burns")]
    [SerializeField] private float burnTime = 5f;
    [SerializeField] private IngredientType burntType = IngredientType.BurntPatty;

    private Ingredient ingredient;
    private float cookProgress;
    private float burnDelayElapsed;
    private float burnProgress;
    private bool cooked;
    private bool burnt;

    public event Action Cooked;
    public event Action Burnt;

    public Ingredient Ingredient => ingredient;
    public bool NeedsCooking => !cooked && !burnt;
    public bool IsCooked => cooked && !burnt;
    public bool IsBurnt => burnt;

    public float CookProgress => cookTime > 0f ? Mathf.Clamp01(cookProgress / cookTime) : 1f;
    public float BurnProgress => burnTime > 0f ? Mathf.Clamp01(burnProgress / burnTime) : 0f;

    private void Awake()
    {
        ingredient = GetComponent<Ingredient>();
    }

    // Called every frame this sits on the heat (in a pan on a stove)
    public void Cook(float deltaTime)
    {
        if (burnt) return;

        if (!cooked)
        {
            cookProgress += deltaTime;
            if (CookProgress >= 1f)
            {
                cooked = true;
                ingredient.type = cookedType;
                Cooked?.Invoke();
            }
            return;
        }

        if (burnDelayElapsed < burnDelay)
        {
            burnDelayElapsed += deltaTime;
            return;
        }

        burnProgress += deltaTime;
        if (BurnProgress >= 1f)
        {
            burnt = true;
            ingredient.type = burntType;
            Burnt?.Invoke();
        }
    }
}
