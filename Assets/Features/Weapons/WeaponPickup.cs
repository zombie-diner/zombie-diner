using UnityEngine;

[RequireComponent(typeof(Carryable))]
public sealed class WeaponPickup : MonoBehaviour
{
    [SerializeField] private Weapon weapon;

    public Weapon Weapon => weapon;

    public void SetWeapon(Weapon definition)
    {
        weapon = definition;
        gameObject.name = definition.name;
    }
}
