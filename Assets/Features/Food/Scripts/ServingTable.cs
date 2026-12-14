using System.Collections.Generic;
using UnityEngine;

public class ServingTable : TableSlot
{
    [SerializeField] private Recipe[] recipes;
    [SerializeField] private OrderQueue orders;
    [SerializeField] private AudioClip serveSound;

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

        if (served == null || (orders != null && !orders.TryFulfill(served))) return;

        Debug.Log("Served: " + served.recipeName);
        WorldAudio.Play(serveSound, transform.position);
        if (served.bonusItem != null && (served.bonusChance >= 1f || Random.value < served.bonusChance))
        {
            Vector3 dropPoint = transform.position + transform.forward * 1.25f + Vector3.up * 0.2f;
            Instantiate(served.bonusItem, dropPoint, Quaternion.identity);
        }
        Served?.Invoke(served);
        Destroy(item.gameObject);
    }

    private Recipe FindMatching(Plate plate)
    {
        IReadOnlyList<Recipe> candidates = orders != null ? orders.Pending : recipes;
        if (candidates == null) return null;

        foreach (Recipe recipe in candidates)
        {
            if (plate.Matches(recipe)) return recipe;
        }
        return null;
    }
}
