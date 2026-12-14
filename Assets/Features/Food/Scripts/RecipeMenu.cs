using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Food/Menu")]
public sealed class RecipeMenu : ScriptableObject
{
    [SerializeField] private Recipe[] recipes = new Recipe[0];

    public IReadOnlyList<Recipe> Recipes => recipes;
}
