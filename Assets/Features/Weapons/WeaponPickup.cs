using UnityEngine;

[RequireComponent(typeof(Carryable))]
public sealed class WeaponPickup : MonoBehaviour
{
    [SerializeField] private Weapon weapon;

    public Weapon Weapon => weapon;
}
