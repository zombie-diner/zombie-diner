using UnityEngine;

public class ServingTable : TableSlot
{
    [SerializeField] private Recipe[] recipes;
    [SerializeField] private AudioClip serveSound;

    //Anyone can listen to this
    public static event System.Action<Recipe> Served;

    public override bool CanAccept(Carryable item)
    {
        if (!IsFree) return false;

        Plate plate = item.GetComponent<Plate>();
        if (plate == null) return false;

        Recipe recipe = FindMatching(plate);
        if (recipe == null) return false;

        // With an OrderManager in the scene, only take dishes someone actually ordered
        return OrderManager.Instance == null || OrderManager.Instance.WantsDish(recipe);
    }

    protected override void OnPlaced(Carryable item)
    {
        Plate plate = item.GetComponent<Plate>();
        Recipe served = plate != null ? FindMatching(plate) : null;

        if (served != null)
        {
            Debug.Log("Served: " + served.recipeName);
            if (OrderManager.Instance != null) OrderManager.Instance.TryServe(served);
            if (serveSound != null) AudioSource.PlayClipAtPoint(serveSound, transform.position, 0.65f);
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
