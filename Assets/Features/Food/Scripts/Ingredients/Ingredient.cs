using UnityEngine;

// New types go at the END so existing prefabs keep their saved values
public enum IngredientType
{
    Bun, RawPatty, CookedPatty, Lettuce, RawMeat, LettuceHead, BurntPatty,
    Tomato, TomatoSlice, Onion, OnionRings, Cheese, CheeseSlice
}

[RequireComponent(typeof(Carryable))]
public class Ingredient : MonoBehaviour, IInteractable
{
    public IngredientType type = IngredientType.Bun;

    [Tooltip("How tall item is for stacking purposes.")]
    public float stackHeight = 0.15f;

    private Carryable carryable;

    public int InteractPriority => 20;

    private void Awake()
    {
        carryable = GetComponent<Carryable>();
    }

    public bool CanInteract(PlayerCarry player)
    {
        if (carryable.IsHeld || carryable.InContainer || player.Held == null) return false;
        Plate heldPlate = player.Held.GetComponent<Plate>();
        return heldPlate != null && heldPlate.CanAccept(this);
    }

    public void Interact(PlayerCarry player)
    {
        player.Held.GetComponent<Plate>().Add(this);
    }
}
