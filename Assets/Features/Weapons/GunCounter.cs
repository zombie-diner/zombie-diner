using UnityEngine;

[RequireComponent(typeof(TableSlot))]
public sealed class GunCounter : MonoBehaviour
{
    [SerializeField] private GunData gun;

    private void Start()
    {
        TableSlot counter = GetComponent<TableSlot>();
        if (counter.IsFree) Instantiate(gun.pickupPrefab).GetComponent<Carryable>().PlaceOn(counter);
    }
}
