using UnityEngine;

[CreateAssetMenu(fileName = "NewRecipe", menuName = "Food/Recipe")]
public class Recipe : ScriptableObject
{
    public string recipeName = "Burger";
    [Min(1)] public int payout = 45;
    [Range(0f, 1f)] public float bonusChance;
    public Carryable bonusItem;

    [Tooltip("Ingredients from bottom to top")]
    public IngredientType[] layers = 
    {
        IngredientType.Bun,
        IngredientType.CookedPatty,
        IngredientType.Lettuce,
        IngredientType.Bun
    };
}
