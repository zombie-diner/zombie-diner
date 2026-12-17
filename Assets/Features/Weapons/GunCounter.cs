using UnityEngine;

[RequireComponent(typeof(TableSlot))]
public sealed class GunCounter : MonoBehaviour
{
    [SerializeField] private GunData gun;

    private void Start()
    {
        TableSlot counter = GetComponent<TableSlot>();
        if (counter.IsFree) CoopSession.Spawn(gun.pickupPrefab, Vector3.zero, Quaternion.identity).GetComponent<Carryable>().PlaceOn(counter);
    }
}
