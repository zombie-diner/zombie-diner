using UnityEngine;

public class CookingPan : TableSlot
{
    private Ingredient cooking;

    public override bool CanAccept(Carryable item)
    {
        if (!IsFree) return false;

        Ingredient ingredient = item.GetComponent<Ingredient>();
        return ingredient != null && ingredient.NeedsCooking;
    }

    protected override void OnPlaced(Carryable item)
    {
        cooking = item.GetComponent<Ingredient>();
        Debug.Log(name + ": started cooking " + item.name);
    }

    protected override void OnCleared(Carryable item)
    {
        cooking = null;
    }

    private void Update()
    {
        if (cooking == null || !cooking.NeedsCooking) return;

        cooking.Cook(Time.deltaTime);
    }
}
