using System.Collections.Generic;
using UnityEngine;

public sealed class ShopOffer : MonoBehaviour
{
    internal static readonly List<ShopOffer> All = new List<ShopOffer>();

    [SerializeField] private GameManager gameManager;
    [SerializeField] private PlayerWallet wallet;
    [SerializeField, Min(1)] private int price = 15;
    [SerializeField] private Weapon weapon;
    [SerializeField] private WeaponPickup pickupPrefab;
    [SerializeField, Min(1f)] private float healAmount = 45f;
    [SerializeField] private AudioClip purchaseSound;

    public bool IsHealthOffer => weapon == null;
    public string OfferName => IsHealthOffer ? "Health refill" : weapon.name;
    public int Price => price;
    public bool IsOpen => gameManager.IsIntermission;
    public bool CanAfford => wallet.Balance >= price;

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    public bool IsAvailable(PlayerCarry buyer)
    {
        return IsHealthOffer ? buyer.TryGetComponent<Health>(out var health) && health.CanHeal :
            pickupPrefab != null;
    }

    public void TryPurchase(PlayerCarry buyer)
    {
        if (!IsOpen || !IsAvailable(buyer) || buyer.Held != null || !wallet.TrySpend(price)) return;
        WorldAudio.Play(purchaseSound, transform.position);

        if (IsHealthOffer)
        {
            buyer.GetComponent<Health>().Heal(healAmount);
            return;
        }

        Transform holdPoint = buyer.HoldPoint;
        WeaponPickup pickup = Instantiate(pickupPrefab, holdPoint.position, holdPoint.rotation);
        pickup.SetWeapon(weapon);
        buyer.Grab(pickup.GetComponent<Carryable>());
    }
}
