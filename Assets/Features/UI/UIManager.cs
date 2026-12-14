using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    [Header("Player HUD")]
    [SerializeField] private Slider healthSlider;
    [SerializeField] private TextMeshProUGUI ammoText;
    [SerializeField] private TextMeshProUGUI cashText;

    [Header("Wave Info")]
    [SerializeField] private TextMeshProUGUI waveText;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private RevenueQuota quota;
    [SerializeField] private TextMeshProUGUI quotaText;

    [Header("Kitchen")]
    [SerializeField] private PlayerWallet wallet;
    [SerializeField] private OrderQueue orders;
    [SerializeField] private TextMeshProUGUI ordersText;
    [SerializeField] private PlayerCarry playerCarry;
    [SerializeField] private TextMeshProUGUI interactionHintText;

    private int lastIntermissionSecond = -1;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void OnEnable()
    {
        if (wallet != null)
        {
            wallet.BalanceChanged += UpdateCash;
            UpdateCash(wallet.Balance);
        }
        if (orders != null)
        {
            orders.Changed += UpdateOrders;
            UpdateOrders();
        }
    }

    private void OnDisable()
    {
        if (wallet != null) wallet.BalanceChanged -= UpdateCash;
        if (orders != null) orders.Changed -= UpdateOrders;
    }

    private void LateUpdate()
    {
        if (gameManager != null && gameManager.IsIntermission)
        {
            int seconds = Mathf.Max(0, Mathf.CeilToInt(gameManager.IntermissionEndsAt - Time.time));
            if (seconds != lastIntermissionSecond)
            {
                lastIntermissionSecond = seconds;
                UpdateWave($"Shop open · {seconds}s");
            }
        }
        else
        {
            lastIntermissionSecond = -1;
        }
        if (quotaText != null && quota != null)
        {
            string income = $"Revenue ${quota.Earned} / ${quota.Target}";
            string quotaStatus = quota.IsMet ? "Quota met · clear the wave" :
                $"{Mathf.Max(0, Mathf.CeilToInt(quota.EndsAt - Time.time))}s left";
            string status = quota.IsRunning ? $"{income}\n{quotaStatus}" : string.Empty;
            if (quotaText.text != status) quotaText.text = status;
        }

        if (interactionHintText == null || playerCarry == null) return;

        string hint = playerCarry.isActiveAndEnabled ? GetInteractionHint() : string.Empty;
        if (interactionHintText.text != hint) interactionHintText.text = hint;
    }

    private string GetInteractionHint()
    {
        ShopOffer offer = playerCarry.FindNearbyShop();
        if (offer != null) return GetShopHint(offer);

        Component station = playerCarry.FindNearbyKitchenStation();
        if (station is CookingPan pan && pan.Item != null)
            return pan.Progress < 1f ? $"Patty cooking · {pan.Progress:P0}" : "Patty ready";
        if (station is FoodCrate) return $"{station.name}\nSpace / Cross to pick up";
        if (station is ServingTable) return $"{station.name}\nE / Square to serve a completed order";
        return station != null ? station.name : string.Empty;
    }

    private string GetShopHint(ShopOffer offer)
    {
        if (offer == null) return string.Empty;

        string label = $"{offer.OfferName} · ${offer.Price}";
        if (!offer.IsOpen) return $"{label}\nShop opens between waves";
        if (playerCarry.Held != null) return $"{label}\nPut down the held item to buy";
        if (!offer.IsAvailable(playerCarry))
            return offer.IsHealthOffer ? $"{label}\nHealth is full" : $"{label}\nUnavailable";
        if (!offer.CanAfford) return $"{label}\nNeed more cash";
        return $"{label}\nE / Square to buy";
    }

    private void UpdateOrders()
    {
        if (ordersText == null) return;

        var text = new StringBuilder("Orders");
        if (orders.Pending.Count == 0) text.Append("\nWaiting for an order");
        foreach (Recipe recipe in orders.Pending)
        {
            text.Append("\n").Append(recipe.recipeName).Append(" · $").Append(recipe.payout);
            foreach (IngredientType layer in recipe.layers)
            {
                text.Append("  ").Append(layer == IngredientType.CookedPatty ? "Cooked patty" : layer.ToString());
            }
        }
        ordersText.text = text.ToString();
    }

    public void UpdateHealth(float currentHealth, float maxHealth)
    {
        healthSlider.value = currentHealth / maxHealth;
    }

    public void UpdateAmmo(int currentAmmo, int reserveAmmo, bool isInfinite = false)
    {
        ammoText.text = isInfinite ? "∞" : $"{currentAmmo} / {reserveAmmo}";
    }

    public void UpdateWeapon(string weaponName)
    {
        ammoText.text = $"{weaponName} · ∞";
    }

    public void UpdateCash(int amount)
    {
        cashText.text = $"${amount}";
    }

    public void UpdateWave(string statusText)
    {
        waveText.text = statusText;
    }
}
