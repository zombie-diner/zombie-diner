using UnityEngine;

public class ServingTable : TableSlot
{
    [SerializeField] private Recipe[] recipes;

    //Anyone can listen to this
    public static event System.Action<Recipe> Served;

    public override bool CanAccept(Carryable item)
    {
        if (!IsFree) return false;

        Plate plate = item.GetComponent<Plate>();
        return plate != null && FindMatching(plate) != null;
    }

    protected override void OnPlaced(Carryable item)
    {
        Plate plate = item.GetComponent<Plate>();
        Recipe served = plate != null ? FindMatching(plate) : null;

        if (served != null)
        {
            Debug.Log("Served: " + served.recipeName);
            Served?.Invoke(served);
        }
        Destroy(item.gameObject);
    }

    private Recipe FindMatching(Plate plate)
    {
        if (recipes == null) return null;

        foreach (Recipe recipe in recipes)
        {
            if (plate.Matches(recipe)) return recipe;
        }
        return null;
    }
}
