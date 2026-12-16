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
        IngredientType.Lettuce
    };

    [Header("Orders")]
    [Tooltip("Money earned for serving this dish")]
    public int reward = 20;

    [Tooltip("Seconds the player has to serve an order for this dish")]
    public float orderTime = 90f;

    [Tooltip("Customers start ordering this dish from this wave on")]
    [Min(1)] public int firstWave = 1;
}
