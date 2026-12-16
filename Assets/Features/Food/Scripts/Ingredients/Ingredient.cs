using UnityEngine;

// New types go at the END so existing prefabs keep their saved values
public enum IngredientType { Bun, RawPatty, CookedPatty, Lettuce, RawMeat, LettuceHead, BurntPatty }

public class Ingredient : MonoBehaviour
{
    public IngredientType type = IngredientType.Bun;

    [Tooltip("How tall item is for stacking purposes.")]
    public float stackHeight = 0.15f;
}
