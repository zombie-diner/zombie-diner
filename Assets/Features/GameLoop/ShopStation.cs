using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Base for anything the player can buy with E (guns, healing...).
// Spins its display model and updates its price label. PlayerCarry calls Buy.
public abstract class ShopStation : MonoBehaviour
{
    public static readonly List<ShopStation> All = new List<ShopStation>();

    [SerializeField] private Transform display;
    [SerializeField] private TextMeshPro priceLabel;
    [SerializeField] private Color canBuyColor = Color.white;
    [SerializeField] private Color tooExpensiveColor = new Color(1f, 0.4f, 0.35f);
    [SerializeField] private AudioClip purchaseSound;

    private Camera cam;

    protected abstract int Price { get; }
    protected abstract string Label { get; }

    // Would buying it do anything right now? (not already full)
    protected abstract bool IsNeeded(PlayerShooting player);

    // Hand over the item. The money is already paid.
    protected abstract void Give(PlayerShooting player);

    private void OnEnable()
    {
        All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    private void Start()
    {
        cam = Camera.main;
        priceLabel.text = $"{Label}\n${Price}";
    }

    private void LateUpdate()
    {
        display.Rotate(0f, 60f * Time.deltaTime, 0f);
        priceLabel.transform.rotation = cam.transform.rotation;

        bool canAfford = GameManager.Instance.Money >= Price;
        priceLabel.color = canAfford ? canBuyColor : tooExpensiveColor;
    }

    public void Buy(PlayerShooting player)
    {
        if (!IsNeeded(player)) return;
        if (!GameManager.Instance.TrySpend(Price)) return;

        Give(player);
        if (purchaseSound != null) AudioSource.PlayClipAtPoint(purchaseSound, transform.position, 0.65f);
    }
}
