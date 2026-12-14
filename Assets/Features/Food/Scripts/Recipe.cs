using UnityEngine;

[CreateAssetMenu(fileName = "NewRecipe", menuName = "Food/Recipe")]
public class Recipe : ScriptableObject
{
    public string recipeName = "Burger";

    [Tooltip("Ingredients from bottom to top")]
    public IngredientType[] layers = 
    {
        IngredientType.Bun,
        IngredientType.CookedPatty,
        IngredientType.Lettuce,
        IngredientType.Bun
    };
}
